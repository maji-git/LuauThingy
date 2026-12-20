namespace LuauThingy;

/// <summary>
/// Luau value types, represented in the C API as <c>lua_Type</c> enumeration constants.
/// </summary>
public enum LuaType
{
	/// <summary>No value (<c>LUA_TNONE</c>).</summary>
	None = -1,
	/// <summary>The <c>nil</c> value (<c>LUA_TNIL</c>).</summary>
	Nil = 0,
	/// <summary>A boolean value (<c>LUA_TBOOLEAN</c>).</summary>
	Boolean = 1,
	/// <summary>A light userdata value (<c>LUA_TLIGHTUSERDATA</c>).</summary>
	LightUserData = 2,
	/// <summary>A number value, representing a <see cref="double"/> type (<c>LUA_TNUMBER</c>).</summary>
	Number = 3,
	/// <summary>
	/// A vector value, representing a <see cref="LuaState.LUA_VECTOR_SIZE"/> component type (<c>LUA_TVECTOR</c>).
	/// </summary>
	Vector = 4,
	/// <summary>A string value (<c>LUA_TSTRING</c>).</summary>
	String = 5,
	/// <summary>A table value (<c>LUA_TTABLE</c>).</summary>
	Table = 6,
	/// <summary>A function value (<c>LUA_TFUNCTION</c>).</summary>
	Function = 7,
	/// <summary>A userdata value (<c>LUA_TUSERDATA</c>).</summary>
	UserData = 8,
	/// <summary>A thread value (<c>LUA_TTHREAD</c>).</summary>
	Thread = 9,
	/// <summary>A buffer value (<c>LUA_TBUFFER</c>).</summary>
	Buffer = 10,
	/// <summary>A class value (<c>LUA_TCLASS</c>, experimental).</summary>
	Class = 11,
	/// <summary>An object value (<c>LUA_TOBJECT</c>, experimental).</summary>
	Object = 12,
}
