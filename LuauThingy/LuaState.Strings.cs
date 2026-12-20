using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using LuauThingy.Native;

namespace LuauThingy;

public sealed unsafe partial class LuaState
{
	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is a string or a number (<c>lua_isstring</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is a string or a number.</returns>
	public bool IsString(int index) => LuauNative.lua_isstring(L, index) != 0;

	/// <summary>
	/// Converts the string or number at the index to a string (<c>lua_tostring</c>).
	/// </summary>
	/// <remarks>
	/// Luau strings can contain arbitrary data, this function decodes them as UTF-8. Use <see cref="ToStringSpan"/> to access the data
	/// without conversion.
	/// <para>
	/// Note: if the value on the stack is a number, it is coerced to a string value, changing the value at the index.
	/// </para>
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <returns>The string on success and <see langword="null"/> on failure.</returns>
	public string? ToString(int index)
	{
		nuint length;
		byte* data = ToStringPointer(index, &length);
		return data is null ? null : Encoding.UTF8.GetString(data, (int)length);
	}

	/// <summary>
	/// Converts the string or number at the index to a span of string data (<c>lua_tolstring</c>).
	/// </summary>
	/// <remarks>
	/// The span refers to memory owned by Luau and is only valid while the string is referenced from the VM.
	/// <para>
	/// Note: if the value on the stack is a number, it is coerced to a string value, changing the value at the index.
	/// </para>
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <returns>String data on success and an empty span on failure.</returns>
	public ReadOnlySpan<byte> ToStringSpan(int index)
	{
		nuint length;
		byte* data = ToStringPointer(index, &length);
		return new ReadOnlySpan<byte>(data, data is null ? 0 : (int)length);
	}

	/// <summary>
	/// Converts the string at the index to a string (<c>lua_tolstringatom</c>). Unlike <see cref="ToString(int)"/>, number values will not be
	/// converted.
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <param name="atom">
	/// Set to the 'atom' identifier of the string, set by <see cref="LuaCallbacks.UserAtom"/> callback. Unspecified on failure.
	/// </param>
	/// <returns>The string on success and <see langword="null"/> on failure.</returns>
	public string? ToStringAtom(int index, out int atom)
	{
		nuint length;
		int result = 0;
		byte* data = LuauNative.lua_tolstringatom(L, index, &length, &result);
		atom = result;
		return data is null ? null : Encoding.UTF8.GetString(data, (int)length);
	}

	/// <summary>
	/// When a method is invoked using Luau's <c>__namecall</c> metamethod (for <c>obj:method(args)</c> on userdata), this function returns the
	/// name of the method being called (<c>lua_namecallatom</c>). Should only be used inside the metamethod implementation, otherwise the
	/// value is unspecified.
	/// </summary>
	/// <param name="atom">Set to the 'atom' identifier of the string, set by <see cref="LuaCallbacks.UserAtom"/> callback.</param>
	/// <returns>The name of the method.</returns>
	public string? NameCallAtom(out int atom)
	{
		int result = 0;
		byte* data = LuauNative.lua_namecallatom(L, &result);
		atom = result;
		return ToString(data);
	}

	/// <summary>
	/// Place a string value with the data <paramref name="s"/> on top of the stack (<c>lua_pushlstring</c>).
	/// </summary>
	/// <param name="s">String data.</param>
	public void PushString(ReadOnlySpan<byte> s)
	{
		fixed (byte* data = &MemoryMarshal.GetReference(s.IsEmpty ? "\0"u8 : s))
			Check(LuauNative.luauthingy_pushlstring(L, data, (nuint)s.Length));
	}

	/// <summary>
	/// Place a string value of string <paramref name="s"/> encoded as UTF-8 on top of the stack (<c>lua_pushstring</c>). If
	/// <paramref name="s"/> is <see langword="null"/>, <c>nil</c> value is placed instead.
	/// </summary>
	/// <remarks>
	/// Use string interpolation in place of <c>lua_pushfstring</c>.
	/// </remarks>
	/// <param name="s">String to push.</param>
	public void PushString(string? s)
	{
		if (s is null)
			PushNil();
		else
			Check(TryPushString(L, s));
	}

	/// <summary>
	/// Same as <see cref="ObjLen"/>, for code compatibility with an older Lua API (<c>lua_strlen</c>). Note that it works on all value types
	/// and not only strings.
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>The size of the object.</returns>
	public int StrLen(int index) => ObjLen(index);

	/// <summary>
	/// Concatenate top <paramref name="n"/> elements on the stack into a string, similar to applying operator <c>..</c> on all the elements
	/// (<c>lua_concat</c>). This pops <paramref name="n"/> elements from the stack and pushes the result on top. When <paramref name="n"/> is
	/// 0, no elements are popped and an empty string is pushed on the top.
	/// </summary>
	/// <remarks>
	/// For values that are neither string nor number, <c>__concat</c> metamethod call will be made, with an error thrown if the metamethod is
	/// not available.
	/// </remarks>
	/// <param name="n">Number of elements.</param>
	public void Concat(int n) => Check(LuauNative.luauthingy_concat(L, n));

	/// <summary>
	/// Checks that the argument is a string or a number and throws an invalid argument type error otherwise (<c>luaL_checkstring</c>).
	/// </summary>
	/// <remarks>
	/// Note: if the value on the stack is a number, it is coerced to a string value, changing the value at the index.
	/// </remarks>
	/// <param name="narg">Argument number.</param>
	/// <returns>The string value.</returns>
	public string CheckString(int narg)
	{
		string? result = ToString(narg);

		if (result is null)
			TypeError(narg, "string");

		return result!;
	}

	/// <summary>
	/// Same as <see cref="CheckString"/>, but returns the string data without conversion (<c>luaL_checklstring</c>).
	/// </summary>
	/// <remarks>
	/// The span refers to memory owned by Luau and is only valid while the string is referenced from the VM.
	/// </remarks>
	/// <param name="narg">Argument number.</param>
	/// <returns>String data.</returns>
	public ReadOnlySpan<byte> CheckStringSpan(int narg)
	{
		nuint length;
		byte* data = ToStringPointer(narg, &length);

		if (data is null)
			TypeError(narg, "string");

		return new ReadOnlySpan<byte>(data, (int)length);
	}

	/// <summary>
	/// Checks for an optional string argument (<c>luaL_optstring</c>). If the argument is not provided or <c>nil</c>, returns the
	/// <paramref name="defaultValue"/> string verbatim, otherwise calls <see cref="CheckString"/>.
	/// </summary>
	/// <param name="narg">Argument number.</param>
	/// <param name="defaultValue">Value to use when the argument is missing.</param>
	/// <returns>The string value.</returns>
	public string? OptString(int narg, string? defaultValue) => IsNoneOrNil(narg) ? defaultValue : CheckString(narg);

	/// <summary>
	/// Converts the value at the index into a string that is placed on top of the stack (original is kept on the stack)
	/// (<c>luaL_tolstring</c>).
	/// </summary>
	/// <remarks>
	/// This conversion supports the <c>__tostring</c> metamethod of the value.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <returns>The string that was placed on the stack.</returns>
	public string ToDisplayString(int index)
	{
		nuint length;
		byte* data;
		Check(LuauNative.luauthingy_auxtolstring(L, index, &length, &data));
		return Encoding.UTF8.GetString(data, (int)length);
	}

	/// <summary>
	/// Returns which string option out of the list of strings <paramref name="options"/> matches the string or a number argument
	/// (<c>luaL_checkoption</c>).
	/// </summary>
	/// <remarks>
	/// When default value <paramref name="defaultValue"/> is not <see langword="null"/>, a string check using <see cref="OptString"/> is made,
	/// otherwise, <see cref="CheckString"/> is used.
	/// <para>
	/// If the string check was successful, but the string was not found in the list, <c>"invalid option '{name}'"</c> error is thrown.
	/// </para>
	/// </remarks>
	/// <param name="narg">Argument number.</param>
	/// <param name="defaultValue">Value to use when the argument is missing.</param>
	/// <param name="options">List of valid options.</param>
	/// <returns>Index of the matching option.</returns>
	public int CheckOption(int narg, string? defaultValue, params ReadOnlySpan<string> options)
	{
		string name = defaultValue is null ? CheckString(narg) : OptString(narg, defaultValue)!;
		int option = options.IndexOf(name);

		if (option < 0)
			ArgError(narg, $"invalid option '{name}'");

		return option;
	}

	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is a vector (<c>lua_isvector</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is a vector.</returns>
	public bool IsVector(int index) => Type(index) == LuaType.Vector;

	/// <summary>
	/// Returns the vector at the index (<c>lua_tovector</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>The vector, or <see langword="null"/> if the value is not a vector.</returns>
	public Vector3? ToVector(int index)
	{
		float* data = LuauNative.lua_tovector(L, index);
		return data is null ? null : new Vector3(data[0], data[1], data[2]);
	}

	/// <summary>
	/// Place a vector value with the components x, y and z on the top of the stack (<c>lua_pushvector</c>).
	/// </summary>
	/// <param name="x">The x component.</param>
	/// <param name="y">The y component.</param>
	/// <param name="z">The z component.</param>
	public void PushVector(float x, float y, float z) => Check(LuauNative.luauthingy_pushvector(L, x, y, z));

	/// <summary>
	/// Place a vector value on the top of the stack (<c>lua_pushvector</c>).
	/// </summary>
	/// <param name="vector">Value to push.</param>
	public void PushVector(Vector3 vector) => PushVector(vector.X, vector.Y, vector.Z);

	/// <summary>
	/// Checks for a vector argument, and throws an invalid argument type error otherwise (<c>luaL_checkvector</c>).
	/// </summary>
	/// <param name="narg">Argument number.</param>
	/// <returns>The vector value.</returns>
	public Vector3 CheckVector(int narg)
	{
		CheckType(narg, LuaType.Vector);
		return ToVector(narg).GetValueOrDefault();
	}

	/// <summary>
	/// Checks for an optional vector argument (<c>luaL_optvector</c>). If the argument is not provided or <c>nil</c>, returns the
	/// <paramref name="defaultValue"/> verbatim, otherwise calls <see cref="CheckVector"/>.
	/// </summary>
	/// <param name="narg">Argument number.</param>
	/// <param name="defaultValue">Value to use when the argument is missing.</param>
	/// <returns>The vector value.</returns>
	public Vector3 OptVector(int narg, Vector3 defaultValue) => IsNoneOrNil(narg) ? defaultValue : CheckVector(narg);

	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is a buffer (<c>lua_isbuffer</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is a buffer.</returns>
	public bool IsBuffer(int index) => Type(index) == LuaType.Buffer;

	/// <summary>
	/// Returns the data of the buffer at the index (<c>lua_tobuffer</c>).
	/// </summary>
	/// <remarks>
	/// The span refers to memory owned by Luau and is only valid while the buffer is referenced from the VM.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <returns>The buffer data, or an empty span if the value is not a buffer.</returns>
	public Span<byte> ToBuffer(int index)
	{
		nuint length = 0;
		nint data = LuauNative.lua_tobuffer(L, index, &length);
		return data == 0 ? default : new Span<byte>((void*)data, (int)length);
	}

	/// <summary>
	/// Creates a new buffer value of size <paramref name="size"/> and places it on the top of the stack (<c>lua_newbuffer</c>). Buffer data is
	/// zero-initialized.
	/// </summary>
	/// <remarks>
	/// Error is thrown when buffer size exceeds the implementation-specified limit (1 GiB).
	/// <para>
	/// The span refers to memory owned by Luau and is only valid while the buffer is referenced from the VM.
	/// </para>
	/// </remarks>
	/// <param name="size">Size of the buffer.</param>
	/// <returns>The buffer data.</returns>
	public Span<byte> NewBuffer(int size)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(size);
		nint data;
		Check(LuauNative.luauthingy_newbuffer(L, (nuint)size, &data));
		return new Span<byte>((void*)data, size);
	}

	/// <summary>
	/// Creates a new buffer value with a copy of <paramref name="data"/> and places it on the top of the stack.
	/// </summary>
	/// <param name="data">Data of the buffer.</param>
	public void PushBuffer(ReadOnlySpan<byte> data) => data.CopyTo(NewBuffer(data.Length));

	/// <summary>
	/// Checks for a buffer argument, and throws an invalid argument type error otherwise (<c>luaL_checkbuffer</c>).
	/// </summary>
	/// <remarks>
	/// The span refers to memory owned by Luau and is only valid while the buffer is referenced from the VM.
	/// </remarks>
	/// <param name="narg">Argument number.</param>
	/// <returns>The buffer data.</returns>
	public Span<byte> CheckBuffer(int narg)
	{
		CheckType(narg, LuaType.Buffer);
		return ToBuffer(narg);
	}

	private byte* ToStringPointer(int index, nuint* length)
	{
		byte* data;
		Check(LuauNative.luauthingy_tolstring(L, index, length, &data));
		return data;
	}
}
