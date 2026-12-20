namespace LuauThingy;

/// <summary>
/// 'Coroutine' status of a thread, represented in the C API as <c>lua_CoStatus</c>.
/// </summary>
public enum LuaCoStatus
{
	/// <summary>Coroutine is currently running (<c>LUA_CORUN</c>).</summary>
	Running = 0,
	/// <summary>Coroutine is currently suspended: yielded, or not started yet (<c>LUA_COSUS</c>).</summary>
	Suspended = 1,
	/// <summary>Coroutine is running, but is not the current thread of execution (<c>LUA_CONOR</c>).</summary>
	Normal = 2,
	/// <summary>Coroutine execution has completed (<c>LUA_COFIN</c>).</summary>
	Finished = 3,
	/// <summary>Coroutine execution has completed with an error (<c>LUA_COERR</c>).</summary>
	FinishedWithError = 4,
}
