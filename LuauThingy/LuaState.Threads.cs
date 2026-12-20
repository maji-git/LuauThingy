using LuauThingy.Native;

namespace LuauThingy;

public sealed unsafe partial class LuaState
{
	/// <summary>
	/// Creates a new thread of execution, placing it on top of the stack (<c>lua_newthread</c>).
	/// </summary>
	/// <remarks>
	/// Optional <see cref="LuaCallbacks.UserThread"/> callback will be called.
	/// <para>
	/// It is important to note that Luau threads are not OS threads and are not executed in parallel. The thread is garbage-collected when
	/// it is no longer referenced from the VM, use <see cref="Ref"/> to keep it alive after it is removed from the stack.
	/// </para>
	/// </remarks>
	/// <returns>The created thread.</returns>
	public LuaState NewThread()
	{
		nint thread;
		Check(LuauNative.luauthingy_newthread(L, &thread));
		return new LuaState(thread);
	}

	/// <summary>
	/// Returns the main thread of execution that the thread belongs to (<c>lua_mainthread</c>). When called on main thread, returns itself.
	/// </summary>
	/// <returns>The main thread.</returns>
	public LuaState MainThread()
	{
		nint main = LuauNative.lua_mainthread(L);
		return main == _state ? this : new LuaState(main);
	}

	/// <summary>
	/// Returns the status of the thread (<c>lua_status</c>).
	/// </summary>
	/// <returns>The status of the thread.</returns>
	public LuaStatus Status() => (LuaStatus)LuauNative.lua_status(L);

	/// <summary>
	/// Reset the state of a thread for use to run new code (<c>lua_resetthread</c>).
	/// </summary>
	/// <remarks>
	/// Reset can only be made on threads that are not executing.
	/// </remarks>
	public void ResetThread() => LuauNative.lua_resetthread(L);

	/// <summary>
	/// Check if a thread has been reset or has not started executing any code yet (<c>lua_isthreadreset</c>).
	/// </summary>
	/// <returns><see langword="true"/> if the thread is reset.</returns>
	public bool IsThreadReset() => LuauNative.lua_isthreadreset(L) != 0;

	/// <summary>
	/// Associate custom data with an individual thread (<c>lua_setthreaddata</c>).
	/// </summary>
	/// <param name="data">Custom data pointer.</param>
	public void SetThreadData(IntPtr data) => LuauNative.lua_setthreaddata(L, data);

	/// <summary>
	/// Retrieves the custom data associated with a specific thread (<c>lua_getthreaddata</c>).
	/// </summary>
	/// <returns>Custom data pointer.</returns>
	public IntPtr GetThreadData() => LuauNative.lua_getthreaddata(L);
}
