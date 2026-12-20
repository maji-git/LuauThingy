namespace LuauThingy;

/// <summary>
/// Status of a thread or of a protected call, represented in the C API as <c>lua_Status</c>.
/// </summary>
public enum LuaStatus
{
	/// <summary>No error (<c>LUA_OK</c>).</summary>
	OK = 0,
	/// <summary>Thread is currently yielded and can be resumed (<c>LUA_YIELD</c>).</summary>
	Yield = 1,
	/// <summary>Thread has experienced a runtime error (<c>LUA_ERRRUN</c>).</summary>
	ErrRun = 2,
	/// <summary>Legacy error code, preserved for compatibility (<c>LUA_ERRSYNTAX</c>).</summary>
	ErrSyntax = 3,
	/// <summary>Thread has experienced an out of memory error (<c>LUA_ERRMEM</c>).</summary>
	ErrMem = 4,
	/// <summary>Thread has experienced an error during error handling (<c>LUA_ERRERR</c>).</summary>
	ErrErr = 5,
	/// <summary>Thread is currently waiting on a breakpoint and can be resumed (<c>LUA_BREAK</c>).</summary>
	Break = 6,
}
