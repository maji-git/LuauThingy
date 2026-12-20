namespace LuauThingy;

/// <summary>
/// Name and function pair for <see cref="LuaState.Register(string, ReadOnlySpan{LuaRegister})"/>, represented in the C API as
/// <c>luaL_Reg</c>.
/// </summary>
/// <param name="Name">Name of the function, also used as the function debug name.</param>
/// <param name="Function">Function to register.</param>
public readonly record struct LuaRegister(string Name, LuaFunction Function);
