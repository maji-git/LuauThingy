using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using LuauThingy.Native;

namespace LuauThingy;

/// <summary>
/// A Luau thread of execution, represented in the C API as <c>lua_State</c>.
/// </summary>
/// <remarks>
/// Instances created with <see cref="LuaState()"/> or <see cref="LuaState(LuaAllocator, IntPtr)"/> own the Luau VM and have to be
/// disposed. All other instances are lightweight references to a thread and do not control its lifetime.
/// <para>
/// Stack manipulation is done within the stack area of the active call frame. There is always an implicit top call frame present to use
/// for arguments of the initial call of the thread. Stack items can be selected using an index:
/// </para>
/// <list type="bullet">
/// <item><description>Negative indices refer to items counting from the top (-1 is the top element, -2 is one below it)</description></item>
/// <item><description>
/// Positive indices refer to items counting from the base of the stack (useful for function arguments, where 1 is the first argument)
/// </description></item>
/// <item><description>
/// 0 is not a valid stack index unless explicitly stated to carry a special meaning in the function description
/// </description></item>
/// <item><description><see cref="LUA_REGISTRYINDEX"/> pseudo index of the global registry table</description></item>
/// <item><description><see cref="LUA_ENVIRONINDEX"/> pseudo index of the environment table</description></item>
/// <item><description><see cref="LUA_GLOBALSINDEX"/> pseudo index of the global table</description></item>
/// <item><description>
/// Function upvalues can be referred to using pseudo indices produced by the <see cref="UpvalueIndex"/> function
/// </description></item>
/// </list>
/// <para>
/// Any function that raises an error in the C API throws a <see cref="LuaException"/> instead. Values the function would have removed
/// from the stack are still removed when that happens.
/// </para>
/// <para>
/// A VM and all of its threads must only be used by one OS thread at a time.
/// </para>
/// </remarks>
public sealed unsafe partial class LuaState : IDisposable
{
	/// <summary>
	/// Option for multiple returns in <see cref="Call"/> and <see cref="PCall"/>.
	/// </summary>
	public const int LUA_MULTRET = -1;

	/// <summary>
	/// The maximum number of stack slots a single C function may use.
	/// </summary>
	public const int LUAI_MAXCSTACK = 8000;

	/// <summary>
	/// Pseudo index of the global registry table.
	/// </summary>
	public const int LUA_REGISTRYINDEX = -LUAI_MAXCSTACK - 2000;

	/// <summary>
	/// Pseudo index of the environment table.
	/// </summary>
	public const int LUA_ENVIRONINDEX = -LUAI_MAXCSTACK - 2001;

	/// <summary>
	/// Pseudo index of the global table.
	/// </summary>
	public const int LUA_GLOBALSINDEX = -LUAI_MAXCSTACK - 2002;

	/// <summary>
	/// A constant that can be used to represent an invalid reference.
	/// </summary>
	public const int LUA_NOREF = -1;

	/// <summary>
	/// A constant for a reference representing the <c>nil</c> value.
	/// </summary>
	public const int LUA_REFNIL = 0;

	/// <summary>
	/// Number of valid userdata tags.
	/// </summary>
	public const int LUA_UTAG_LIMIT = 128;

	/// <summary>
	/// Number of valid lightuserdata tags.
	/// </summary>
	public const int LUA_LUTAG_LIMIT = 128;

	/// <summary>
	/// Available number of separate memory categories.
	/// </summary>
	public const int LUA_MEMORY_CATEGORIES = 256;

	/// <summary>
	/// The number of components of a vector value.
	/// </summary>
	public const int LUA_VECTOR_SIZE = 3;

	/// <summary>
	/// The maximum size for the description of the source in <see cref="LuaDebug.ShortSource"/>.
	/// </summary>
	public const int LUA_IDSIZE = 256;

	/// <summary>
	/// Starting reserved size of a <see cref="LuaStringBuffer"/>.
	/// </summary>
	public const int LUA_BUFFERSIZE = 512;

	private const int MaxUpvalues = 254;

	private static long _lastErrorId;

	private readonly VirtualMachine? _machine;
	private nint _state;

	/// <summary>
	/// Create a new instance of the Luau VM (<c>luaL_newstate</c>), represented as a handle to the main Luau thread of execution.
	/// </summary>
	/// <remarks>
	/// Luau will use default <c>realloc</c> and <c>free</c> functions for memory management.
	/// </remarks>
	/// <exception cref="OutOfMemoryException">The VM could not be allocated.</exception>
	public LuaState()
		: this(LuauNative.luaL_newstate(), null)
	{
	}

	/// <summary>
	/// Create a new instance of the Luau VM (<c>lua_newstate</c>), represented as a handle to the main Luau thread of execution.
	/// </summary>
	/// <param name="allocator">Memory allocation function.</param>
	/// <param name="userData">Custom data pointer for the allocation function.</param>
	/// <exception cref="OutOfMemoryException">The VM could not be allocated.</exception>
	public LuaState(LuaAllocator allocator, IntPtr userData = 0)
		: this(LuauNative.lua_newstate(Marshal.GetFunctionPointerForDelegate(allocator), userData), allocator)
	{
	}

	/// <summary>
	/// Wraps a pointer to an existing thread without taking ownership of it.
	/// </summary>
	/// <param name="state">Pointer to the thread (<c>lua_State*</c>).</param>
	/// <exception cref="ArgumentNullException"><paramref name="state"/> is <see cref="IntPtr.Zero"/>.</exception>
	public LuaState(IntPtr state)
	{
		ArgumentNullException.ThrowIfNull((void*)state, nameof(state));
		_state = state;
	}

	private LuaState(nint state, LuaAllocator? allocator)
	{
		if (state == 0)
			throw new OutOfMemoryException("Luau failed to allocate memory for the VM.");

		_state = state;
		_machine = VirtualMachine.Create(state);

		if (allocator is not null)
			_machine.PinnedDelegates.Add(allocator);
	}

	/// <summary>
	/// Pointer to the thread (<c>lua_State*</c>), or <see cref="IntPtr.Zero"/> when the instance has been disposed.
	/// </summary>
	public IntPtr State => _state;

	private nint L
	{
		get
		{
			nint state = _state;
			ObjectDisposedException.ThrowIf(state == 0, this);
			return state;
		}
	}

	/// <summary>
	/// Wraps a pointer to an existing thread without taking ownership of it. Used to access the thread inside of a
	/// <see cref="LuaFunction"/>.
	/// </summary>
	/// <param name="state">Pointer to the thread (<c>lua_State*</c>).</param>
	/// <returns>The thread.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="state"/> is <see cref="IntPtr.Zero"/>.</exception>
	public static LuaState FromIntPtr(IntPtr state) => new(state);

	/// <summary>
	/// Retrieves the allocation function and its data pointer (<c>lua_getallocf</c>).
	/// </summary>
	/// <param name="userData">Receives the custom data pointer for the allocation function.</param>
	/// <returns>The allocation function.</returns>
	public LuaAllocator GetAllocator(out IntPtr userData)
	{
		nint data;
		nint allocator = LuauNative.lua_getallocf(L, &data);
		userData = data;
		return Marshal.GetDelegateForFunctionPointer<LuaAllocator>(allocator);
	}

	/// <summary>
	/// Destroy a Luau VM and all its threads of execution (<c>lua_close</c>).
	/// </summary>
	/// <remarks>
	/// Only has an effect on the VM when this instance owns it, otherwise the reference to the thread is cleared. All other references to
	/// threads of the VM become invalid.
	/// </remarks>
	public void Close() => Dispose();

	/// <inheritdoc cref="Close"/>
	public void Dispose()
	{
		nint state = _state;
		_state = 0;

		if (state == 0 || _machine is null)
			return;

		LuauNative.lua_close(state);
		VirtualMachine.Remove(state, _machine);
		GC.KeepAlive(_machine);
	}

	internal static void Check(nint state, int status)
	{
		if (status != 0)
			Throw(state, (LuaStatus)status);
	}

	internal static int TryPushString(nint state, string value)
	{
		byte[]? rented = null;
		int size = Encoding.UTF8.GetMaxByteCount(value.Length);
		Span<byte> buffer = size <= 512 ? stackalloc byte[512] : rented = ArrayPool<byte>.Shared.Rent(size);

		try
		{
			int length = Encoding.UTF8.GetBytes(value, buffer);

			fixed (byte* data = buffer)
				return LuauNative.luauthingy_pushlstring(state, data, (nuint)length);
		}
		finally
		{
			if (rented is not null)
				ArrayPool<byte>.Shared.Return(rented);
		}
	}

	[DoesNotReturn]
	private static void Throw(nint state, LuaStatus status)
	{
		string message = DescribeError(state);
		long id = Interlocked.Increment(ref _lastErrorId);

		if (LuauNative.luauthingy_storeerror(state, id) != 0)
		{
			_ = LuauNative.luauthingy_settop(state, -2);
			id = 0;
		}

		throw new LuaException(status, message, id);
	}

	private static string DescribeError(nint state)
	{
		nuint length;
		byte* message;

		if (LuauNative.lua_type(state, -1) == (int)LuaType.String)
		{
			message = LuauNative.lua_tolstringatom(state, -1, &length, null);
			return Encoding.UTF8.GetString(message, (int)length);
		}

		string? result = null;

		if (LuauNative.luauthingy_auxtolstring(state, -1, &length, &message) == 0)
			result = Encoding.UTF8.GetString(message, (int)length);

		_ = LuauNative.luauthingy_settop(state, -2);
		return result ?? $"(error object is a {ToString(LuauNative.luaL_typename(state, -1))} value)";
	}

	private static string? ToString(byte* value) => Marshal.PtrToStringUTF8((nint)value);

	private void Check(int status)
	{
		if (status != 0)
			Throw(_state, (LuaStatus)status);
	}
}
