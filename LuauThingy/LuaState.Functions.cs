using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LuauThingy.Native;

namespace LuauThingy;

public sealed unsafe partial class LuaState
{
	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is a C function (<c>lua_iscfunction</c>). Functions created from a
	/// <see cref="LuaFunction"/> are C functions.
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is a C function.</returns>
	public bool IsCFunction(int index) => LuauNative.lua_iscfunction(L, index) != 0;

	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is a Luau function (<c>lua_isLfunction</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is a Luau function.</returns>
	public bool IsLFunction(int index) => LuauNative.lua_isLfunction(L, index) != 0;

	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is a C or Luau function (<c>lua_isfunction</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is a function.</returns>
	public bool IsFunction(int index) => Type(index) == LuaType.Function;

	/// <summary>
	/// Converts the C function at the index to a C function pointer (<c>lua_tocfunction</c>).
	/// </summary>
	/// <remarks>
	/// Functions created from a <see cref="LuaFunction"/> share a single pointer, use <see cref="ToFunction"/> for them instead.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <returns>The function pointer, or <see cref="IntPtr.Zero"/> if the value is not a C function.</returns>
	public IntPtr ToCFunction(int index) => LuauNative.lua_tocfunction(L, index);

	/// <summary>
	/// Returns the <see cref="LuaFunction"/> that the C function at the index was created from.
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>The function, or <see langword="null"/> if the value was not created from a <see cref="LuaFunction"/>.</returns>
	public LuaFunction? ToFunction(int index)
	{
		nint handle = LuauNative.luauthingy_tofunction(L, index);
		return handle == 0 ? null : Unsafe.As<ManagedFunction>(GCHandle.FromIntPtr(handle).Target!).Function;
	}

	/// <summary>
	/// Creates a function from a <see cref="LuaFunction"/> and places it on top of the stack (<c>lua_pushcclosurek</c>).
	/// </summary>
	/// <remarks>
	/// When <paramref name="upvalueCount"/> is not zero, the specified number of upvalues are popped from the stack to be stored in the
	/// function object. They can be accessed with <see cref="UpvalueIndex"/>.
	/// <para>
	/// The delegates are kept alive until the function object is garbage-collected by Luau.
	/// </para>
	/// </remarks>
	/// <param name="function">The function.</param>
	/// <param name="debugName">Optional name to be associated with the function.</param>
	/// <param name="upvalueCount">Number of upvalues that the function has, up to 254.</param>
	/// <param name="continuation">Continuation function; optional unless the function wants to support yielding.</param>
	public void PushCClosureK(LuaFunction function, string? debugName, int upvalueCount, LuaContinuation? continuation)
	{
		ArgumentNullException.ThrowIfNull(function);
		ArgumentOutOfRangeException.ThrowIfNegative(upvalueCount);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(upvalueCount, MaxUpvalues);

		nint state = L;
		GCHandle handle = GCHandle.Alloc(new ManagedFunction(function, continuation));
		int status = LuauNative.luauthingy_pushfunction(state, GCHandle.ToIntPtr(handle), debugName, upvalueCount, continuation is null ? 0 : 1);

		if (status != 0)
			handle.Free();

		Check(status);
	}

	/// <summary>
	/// Creates a function from a C function pointer and places it on top of the stack (<c>lua_pushcclosurek</c>).
	/// </summary>
	/// <remarks>
	/// When <paramref name="upvalueCount"/> is not zero, the specified number of upvalues are popped from the stack to be stored in the
	/// function object.
	/// <para>
	/// When the pointers refer to managed code, Luau errors and exceptions must not leave it. Prefer
	/// <see cref="PushCClosureK(LuaFunction, string?, int, LuaContinuation?)"/>, which handles both.
	/// </para>
	/// </remarks>
	/// <param name="function">
	/// Pointer to the C function (<c>int (*)(lua_State* L)</c>), cannot be <see cref="IntPtr.Zero"/>.
	/// </param>
	/// <param name="debugName">Optional name to be associated with the function.</param>
	/// <param name="upvalueCount">Number of upvalues that the function has.</param>
	/// <param name="continuation">
	/// C continuation function (<c>int (*)(lua_State* L, int status)</c>); optional unless the C function wants to support yielding.
	/// </param>
	public void PushCClosureK(IntPtr function, string? debugName, int upvalueCount, IntPtr continuation)
	{
		ArgumentNullException.ThrowIfNull((void*)function, nameof(function));
		Check(LuauNative.luauthingy_pushcclosurek(L, function, debugName, upvalueCount, continuation));
	}

	/// <summary>
	/// Same as <see cref="PushCClosureK(LuaFunction, string?, int, LuaContinuation?)"/>, but does not support the continuation function
	/// (<c>lua_pushcclosure</c>).
	/// </summary>
	/// <param name="function">The function.</param>
	/// <param name="debugName">Optional name to be associated with the function.</param>
	/// <param name="upvalueCount">Number of upvalues that the function has, up to 254.</param>
	public void PushCClosure(LuaFunction function, string? debugName, int upvalueCount) => PushCClosureK(function, debugName, upvalueCount, null);

	/// <summary>
	/// Same as <see cref="PushCClosure"/>, but does not use upvalues (<c>lua_pushcfunction</c>).
	/// </summary>
	/// <param name="function">The function.</param>
	/// <param name="debugName">Optional name to be associated with the function.</param>
	public void PushCFunction(LuaFunction function, string? debugName = null) => PushCClosureK(function, debugName, 0, null);

	/// <summary>
	/// Clones the function at the specified index and places it on the stack (<c>lua_clonefunction</c>). The function can only be used on Luau
	/// functions. The cloned function environment is set to the current thread's globals table, while upvalues are copied over.
	/// </summary>
	/// <param name="index">Stack index.</param>
	public void CloneFunction(int index) => Check(LuauNative.luauthingy_clonefunction(L, index));

	/// <summary>
	/// Returns whether the call frame at level has custom execution data set (<c>lua_hascustomexecution</c>).
	/// </summary>
	/// <param name="level">Call frame level.</param>
	/// <returns><see langword="true"/> if custom execution data is set.</returns>
	public bool HasCustomExecution(int level) => LuauNative.lua_hascustomexecution(L, level) != 0;

	/// <summary>
	/// Returns whether the call frame level is currently in a custom execution mode (<c>lua_incustomexecution</c>).
	/// </summary>
	/// <param name="level">Call frame level.</param>
	/// <returns><see langword="true"/> if the call frame is in a custom execution mode.</returns>
	public bool InCustomExecution(int level) => LuauNative.lua_incustomexecution(L, level) != 0;
}
