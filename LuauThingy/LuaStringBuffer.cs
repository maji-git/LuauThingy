using System.Runtime.InteropServices;
using System.Text;
using LuauThingy.Native;

namespace LuauThingy;

/// <summary>
/// String builder that avoids creation of intermediary strings while formatting, represented in the C API as <c>luaL_Strbuf</c>.
/// </summary>
/// <remarks>
/// This buffer uses a starting reserved size of <see cref="LuaState.LUA_BUFFERSIZE"/> characters.
/// <para>
/// When internal buffer storage is exhausted, a mutable string value 'storage' will be placed on the stack. In general, functions expect the
/// mutable string buffer to be located on top of the stack. With the exception of <see cref="AddValue"/> that expects the value at the top and
/// string buffer after that.
/// </para>
/// <para>
/// It is invalid to use the internal string storage as a string.
/// </para>
/// </remarks>
public sealed unsafe class LuaStringBuffer : IDisposable
{
	private readonly nint _state;
	private NativeStringBuffer* _buffer;

	/// <summary>
	/// Initializes the buffer for use (<c>luaL_buffinit</c>).
	/// </summary>
	/// <param name="state">Thread to use the buffer with.</param>
	public LuaStringBuffer(LuaState state)
	{
		_state = state.State;
		ObjectDisposedException.ThrowIf(_state == 0, state);
		_buffer = (NativeStringBuffer*)NativeMemory.Alloc((nuint)sizeof(NativeStringBuffer));
		LuauNative.luaL_buffinit(_state, _buffer);
	}

	/// <summary>
	/// Initializes the buffer with reserved size of at least <paramref name="size"/> for use (<c>luaL_buffinitsize</c>).
	/// </summary>
	/// <param name="state">Thread to use the buffer with.</param>
	/// <param name="size">Size to reserve.</param>
	public LuaStringBuffer(LuaState state, int size)
		: this(state)
	{
		PrepareSize(size);
	}

	/// <summary>
	/// Releases the memory of a buffer that was not finished with <see cref="PushResult"/>.
	/// </summary>
	~LuaStringBuffer() => Free();

	private NativeStringBuffer* B
	{
		get
		{
			ObjectDisposedException.ThrowIf(_buffer is null, this);
			return _buffer;
		}
	}

	/// <summary>
	/// Reserve <paramref name="size"/> bytes to be added to the buffer (<c>luaL_prepbuffsize</c>).
	/// </summary>
	/// <remarks>
	/// Use <see cref="PushResultSize"/> to finish the buffer with the bytes that were written. The span is invalidated by any other operation on
	/// the buffer.
	/// </remarks>
	/// <param name="size">Size to reserve.</param>
	/// <returns>The current buffer position with <paramref name="size"/> bytes that are writable.</returns>
	public Span<byte> PrepareSize(int size)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(size);
		byte* data;
		LuaState.Check(_state, LuauNative.luauthingy_prepbuffsize(B, (nuint)size, &data));
		return new Span<byte>(data, size);
	}

	/// <summary>
	/// Appends a single character to the buffer (<c>luaL_addchar</c>).
	/// </summary>
	/// <param name="c">Character to append.</param>
	public void AddChar(byte c)
	{
		NativeStringBuffer* buffer = B;

		if (buffer->Position >= buffer->End)
			PrepareSize(1);

		*buffer->Position++ = c;
	}

	/// <summary>
	/// Appends string data to the buffer (<c>luaL_addlstring</c>).
	/// </summary>
	/// <param name="s">String data to append.</param>
	public void AddString(ReadOnlySpan<byte> s)
	{
		fixed (byte* data = s)
			LuaState.Check(_state, LuauNative.luauthingy_addlstring(B, data, (nuint)s.Length));
	}

	/// <summary>
	/// Appends a string encoded as UTF-8 to the buffer (<c>luaL_addstring</c>).
	/// </summary>
	/// <param name="s">String to append.</param>
	public void AddString(string s) => AddString(Encoding.UTF8.GetBytes(s));

	/// <summary>
	/// Appends string or number on top of the stack to the buffer and removes it from the stack (<c>luaL_addvalue</c>). If value on top of the
	/// stack was neither string nor number, the function is a no-op (leaving the value on the stack).
	/// </summary>
	public void AddValue() => LuaState.Check(_state, LuauNative.luauthingy_addvalue(B));

	/// <summary>
	/// Appends the string representation of the value at the index to the buffer (<c>luaL_addvalueany</c>). The value at the index must exist.
	/// </summary>
	/// <remarks>
	/// This conversion supports the <c>__tostring</c> metamethod of the value.
	/// <para>
	/// Be careful with relative stack indices as any buffer operation might place internal string storage object on the stack.
	/// </para>
	/// </remarks>
	/// <param name="index">Stack index.</param>
	public void AddValueAny(int index) => LuaState.Check(_state, LuauNative.luauthingy_addvalueany(B, index));

	/// <summary>
	/// Places the accumulated string on top of the stack (<c>luaL_pushresult</c>). If internal string storage object was used, it is removed from
	/// the stack. The buffer cannot be used after that.
	/// </summary>
	public void PushResult() => PushResultSize(0);

	/// <summary>
	/// Advances the accumulated buffer position by <paramref name="size"/> bytes and places the accumulated string on top of the stack
	/// (<c>luaL_pushresultsize</c>). If internal string storage object was used, it is removed from the stack. The buffer cannot be used after
	/// that.
	/// </summary>
	/// <param name="size">Number of bytes written to the result of <see cref="PrepareSize"/>.</param>
	public void PushResultSize(int size)
	{
		NativeStringBuffer* buffer = B;
		ArgumentOutOfRangeException.ThrowIfNegative(size);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(size, buffer->End - buffer->Position);
		LuaState.Check(_state, LuauNative.luauthingy_pushresultsize(buffer, (nuint)size));
		Dispose();
	}

	/// <summary>
	/// Releases the memory of the buffer. Does not remove the internal string storage object from the stack.
	/// </summary>
	public void Dispose()
	{
		Free();
		GC.SuppressFinalize(this);
	}

	private void Free()
	{
		NativeMemory.Free(_buffer);
		_buffer = null;
	}
}
