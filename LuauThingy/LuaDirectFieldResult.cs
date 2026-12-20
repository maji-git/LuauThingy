using LuauThingy.Native;

namespace LuauThingy;

/// <summary>
/// Receiver of the return value of a <see cref="LuaUserDataDirectFieldGet"/> callback.
/// </summary>
public readonly ref struct LuaDirectFieldResult
{
	private readonly nint _result;

	internal LuaDirectFieldResult(nint result)
	{
		_result = result;
	}

	/// <summary>
	/// Set a number return value (<c>lua_userdatadirectfield_setnumber</c>).
	/// </summary>
	/// <param name="n">Number to return.</param>
	public void SetNumber(double n) => LuauNative.lua_userdatadirectfield_setnumber(_result, n);

	/// <summary>
	/// Set a vector return value (<c>lua_userdatadirectfield_setvector</c>).
	/// </summary>
	/// <param name="x">The x component.</param>
	/// <param name="y">The y component.</param>
	/// <param name="z">The z component.</param>
	public void SetVector(float x, float y, float z) => LuauNative.lua_userdatadirectfield_setvector(_result, x, y, z);

	/// <summary>
	/// Set a boolean return value (<c>lua_userdatadirectfield_setboolean</c>).
	/// </summary>
	/// <param name="b">Boolean to return.</param>
	public void SetBoolean(bool b) => LuauNative.lua_userdatadirectfield_setboolean(_result, b ? 1 : 0);

	/// <summary>
	/// Set a <c>nil</c> return value (<c>lua_userdatadirectfield_setnil</c>).
	/// </summary>
	public void SetNil() => LuauNative.lua_userdatadirectfield_setnil(_result);
}
