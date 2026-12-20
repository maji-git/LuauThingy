using System.Runtime.InteropServices;
using LuauThingy.Native;

namespace LuauThingy;

/// <summary>
/// Callbacks that can be used to reconfigure behavior of the VM dynamically, represented in the C API as <c>lua_Callbacks</c>.
/// </summary>
/// <remarks>
/// These are shared between all threads of the VM. <see cref="Interrupt"/> is allowed to be set from an OS thread separate from the one
/// running the VM, all other callbacks can only be changed when the VM is not running any code.
/// </remarks>
public sealed unsafe class LuaCallbacks
{
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate short NativeUserAtom(nint state, byte* value, nuint length);

	private readonly NativeCallbacks* _callbacks;
	private volatile LuaInterrupt? _interrupt;
	private NativeUserAtom? _nativeUserAtom;

	internal LuaCallbacks(nint state)
	{
		_callbacks = LuauNative.lua_callbacks(state);
	}

	/// <summary>
	/// Arbitrary userdata pointer that is never overwritten by Luau.
	/// </summary>
	public IntPtr UserData
	{
		get => _callbacks->UserData;
		set => _callbacks->UserData = value;
	}

	/// <summary>
	/// Gets called at safepoints (loop back edges, call/ret, gc) if set.
	/// </summary>
	/// <remarks>
	/// Can be used to interrupt and terminate hanging scripts by throwing an exception.
	/// </remarks>
	public LuaInterrupt? Interrupt
	{
		get => _interrupt;
		set
		{
			_interrupt = value;
			Volatile.Write(ref _callbacks->Interrupt, value is null ? 0 : LuauNative.Trampolines.Interrupt);
		}
	}

	/// <summary>
	/// Gets called when an unprotected error is raised. The process is aborted when the callback returns.
	/// </summary>
	/// <remarks>
	/// Errors raised by the bindings are always protected and reported as a <see cref="LuaException"/>, so this is only reachable from
	/// native code that uses the VM directly.
	/// </remarks>
	public LuaPanic? Panic
	{
		get;
		set => _callbacks->Panic = ToPointer(field = value);
	}

	/// <summary>
	/// Gets called when a thread is created or destroyed.
	/// </summary>
	public LuaUserThread? UserThread
	{
		get;
		set => _callbacks->UserThread = ToPointer(field = value);
	}

	/// <summary>
	/// Gets called when a string is created to assign an atom id.
	/// </summary>
	public LuaUserAtom? UserAtom
	{
		get;
		set
		{
			field = value;
			_nativeUserAtom = value is null ? null : (state, data, length) => value(state, new ReadOnlySpan<byte>(data, (int)length));
			_callbacks->UserAtom = ToPointer(_nativeUserAtom);
		}
	}

	/// <summary>
	/// Gets called when breakpoint is encountered.
	/// </summary>
	public LuaHook? DebugBreak
	{
		get;
		set
		{
			field = value;
			_callbacks->DebugBreak = value is null ? 0 : LuauNative.Trampolines.DebugBreak;
		}
	}

	/// <summary>
	/// Gets called before each instruction in single-step mode.
	/// </summary>
	public LuaHook? DebugStep
	{
		get;
		set
		{
			field = value;
			_callbacks->DebugStep = value is null ? 0 : LuauNative.Trampolines.DebugStep;
		}
	}

	/// <summary>
	/// Gets called when thread execution is interrupted by break in another thread.
	/// </summary>
	public LuaHook? DebugInterrupt
	{
		get;
		set
		{
			field = value;
			_callbacks->DebugInterrupt = value is null ? 0 : LuauNative.Trampolines.DebugInterrupt;
		}
	}

	/// <summary>
	/// Gets called when an error happens inside a protected call.
	/// </summary>
	/// <remarks>
	/// Only called when the thread is yieldable, see <see cref="LuaState.IsYieldable"/>.
	/// </remarks>
	public LuaProtectedError? DebugProtectedError
	{
		get;
		set
		{
			field = value;
			_callbacks->DebugProtectedError = value is null ? 0 : LuauNative.Trampolines.DebugProtectedError;
		}
	}

	/// <summary>
	/// Gets called when memory is allocated with arguments similar to <see cref="LuaAllocator"/>.
	/// </summary>
	public LuaOnAllocate? OnAllocate
	{
		get;
		set => _callbacks->OnAllocate = ToPointer(field = value);
	}

	/// <summary>
	/// Gets called before a heap object or array is freed.
	/// </summary>
	public LuaOnFree? OnFree
	{
		get;
		set => _callbacks->OnFree = ToPointer(field = value);
	}

	private static nint ToPointer<T>(T? callback)
		where T : Delegate => callback is null ? 0 : Marshal.GetFunctionPointerForDelegate(callback);
}
