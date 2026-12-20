using LuauThingy.Native;

namespace LuauThingy;

public sealed unsafe partial class LuaState
{
	/// <summary>
	/// Returns the type of the value at the index (<c>lua_type</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>The type of the value.</returns>
	public LuaType Type(int index) => (LuaType)LuauNative.lua_type(L, index);

	/// <summary>
	/// Returns the name for the type (<c>lua_typename</c>).
	/// </summary>
	/// <param name="type">Type of a value.</param>
	/// <returns>
	/// One of <c>"nil"</c>, <c>"boolean"</c>, <c>"number"</c>, <c>"vector"</c>, <c>"string"</c>, <c>"table"</c>, <c>"function"</c>,
	/// <c>"userdata"</c>, <c>"thread"</c>, <c>"buffer"</c>, <c>"class"</c> (experimental) or <c>"object"</c> (experimental).
	/// <c>"no value"</c> is returned if the type corresponds to a missing value (see <see cref="IsNone"/>).
	/// </returns>
	public string TypeName(LuaType type) => ToString(LuauNative.lua_typename(L, (int)type))!;

	/// <summary>
	/// Returns the type name of the object (<c>luaL_typename</c>).
	/// </summary>
	/// <remarks>
	/// For userdata objects that have a metatable with the <c>__type</c> field and are defined by the host (not <c>newproxy</c>), returns the
	/// value for that key. For tagged light userdata objects, returns either the value registered by <see cref="SetLightUserDataName"/> or
	/// <c>"userdata"</c>. For userdata objects created by <c>newproxy</c>, this function returns <c>"userdata"</c> to make sure host-defined
	/// types can not be spoofed. <c>"no value"</c> is returned if there is no value at the index.
	/// <para>
	/// Values other than userdata can have a shared metatable set with a <c>__type</c> value overriding the built-in default name of the type
	/// (for tables, this would be the typename of all tables, an individual table's <c>__type</c> metatable key is not looked up).
	/// </para>
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <returns>The type name of the object.</returns>
	public string TypeName(int index) => ToString(LuauNative.luaL_typename(L, index))!;

	/// <summary>
	/// Checks for an argument to be of the type <paramref name="type"/>, and throws an invalid argument type error otherwise
	/// (<c>luaL_checktype</c>).
	/// </summary>
	/// <param name="narg">Argument number.</param>
	/// <param name="type">Expected type.</param>
	public void CheckType(int narg, LuaType type)
	{
		if (Type(narg) != type)
			TypeError(narg, TypeName(type));
	}

	/// <summary>
	/// Converts the value at the index into an opaque C pointer (<c>lua_topointer</c>). Value can be a string, userdata (including light
	/// userdata), table, function, thread, buffer, class or object.
	/// </summary>
	/// <remarks>
	/// The pointer can be used for debugging and cannot be converted back to a Luau object.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <returns>The pointer, or <see cref="IntPtr.Zero"/> for other types.</returns>
	public IntPtr ToPointer(int index) => LuauNative.lua_topointer(L, index);

	/// <summary>
	/// Returns the size of the object at the index (<c>lua_objlen</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>
	/// For string - byte length; for table - the raw length of the table, similar to <c>#</c> operator and ignoring the <c>__len</c>
	/// metamethod; for buffer - the buffer size in bytes; for userdata - the size of the userdata data block in bytes; otherwise, the return
	/// value is 0.
	/// </returns>
	public int ObjLen(int index) => LuauNative.lua_objlen(L, index);

	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is <c>nil</c> (<c>lua_isnil</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is <c>nil</c>.</returns>
	public bool IsNil(int index) => Type(index) == LuaType.Nil;

	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is a boolean (<c>lua_isboolean</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is a boolean.</returns>
	public bool IsBoolean(int index) => Type(index) == LuaType.Boolean;

	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is a number or a string convertible to a number (<c>lua_isnumber</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is convertible to a number.</returns>
	public bool IsNumber(int index) => LuauNative.lua_isnumber(L, index) != 0;

	/// <summary>
	/// Returns <see langword="true"/> if there is no value at the index (out of range of the current stack) (<c>lua_isnone</c>). This is
	/// useful to detect missing optional arguments of a function.
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if there is no value.</returns>
	public bool IsNone(int index) => Type(index) == LuaType.None;

	/// <summary>
	/// Returns <see langword="true"/> if there is no value at the index (out of range of the current stack) or it is <c>nil</c>
	/// (<c>lua_isnoneornil</c>). This is useful to detect missing optional arguments of a function, when <c>nil</c> is also considered a
	/// missing value.
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if there is no value or it is <c>nil</c>.</returns>
	public bool IsNoneOrNil(int index) => Type(index) <= LuaType.Nil;

	/// <summary>
	/// Checks for an argument to be present (not <see cref="IsNone"/>), and throws a missing argument error otherwise
	/// (<c>luaL_checkany</c>).
	/// </summary>
	/// <param name="narg">Argument number.</param>
	public void CheckAny(int narg)
	{
		if (IsNone(narg))
			Error($"missing argument #{narg}");
	}

	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is truthy, meaning that it is not <c>false</c> and not <c>nil</c>
	/// (<c>lua_toboolean</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is truthy.</returns>
	public bool ToBoolean(int index) => LuauNative.lua_toboolean(L, index) != 0;

	/// <summary>
	/// Same as <see cref="ToNumberX"/> but does not provide information if the conversion was successful (<c>lua_tonumber</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>The number, or 0.0 if the value is not convertible to a number.</returns>
	public double ToNumber(int index) => LuauNative.lua_tonumberx(L, index, null);

	/// <summary>
	/// Converts value at the index to a <see cref="double"/> number (<c>lua_tonumberx</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>
	/// The number, or <see langword="null"/> if the value at the index is not a number and not a string convertible to a number.
	/// </returns>
	public double? ToNumberX(int index)
	{
		int isNumber;
		double result = LuauNative.lua_tonumberx(L, index, &isNumber);
		return isNumber != 0 ? result : null;
	}

	/// <summary>
	/// Same as <see cref="ToIntegerX"/> but does not provide information if the conversion was successful (<c>lua_tointeger</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>The integer, or 0 if the value is not convertible to a number.</returns>
	public int ToInteger(int index) => LuauNative.lua_tointegerx(L, index, null);

	/// <summary>
	/// Converts value at the index to an integer number (truncating towards 0) (<c>lua_tointegerx</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>
	/// The integer, or <see langword="null"/> if the value at the index is not a number and not a string convertible to a number.
	/// </returns>
	public int? ToIntegerX(int index)
	{
		int isNumber;
		int result = LuauNative.lua_tointegerx(L, index, &isNumber);
		return isNumber != 0 ? result : null;
	}

	/// <summary>
	/// Same as <see cref="ToUnsignedX"/> but does not provide information if the conversion was successful (<c>lua_tounsigned</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>The unsigned integer, or 0 if the value is not convertible to a number.</returns>
	public uint ToUnsigned(int index) => LuauNative.lua_tounsignedx(L, index, null);

	/// <summary>
	/// Converts value at the index to an unsigned integer number (truncating towards 0) (<c>lua_tounsignedx</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>
	/// The unsigned integer, or <see langword="null"/> if the value at the index is not a number and not a string convertible to a number.
	/// </returns>
	public uint? ToUnsignedX(int index)
	{
		int isNumber;
		uint result = LuauNative.lua_tounsignedx(L, index, &isNumber);
		return isNumber != 0 ? result : null;
	}

	/// <summary>
	/// Places <c>nil</c> on top of the stack (<c>lua_pushnil</c>).
	/// </summary>
	public void PushNil() => Check(LuauNative.luauthingy_pushnil(L));

	/// <summary>
	/// Places boolean value on top of the stack (<c>lua_pushboolean</c>).
	/// </summary>
	/// <param name="b">Value to push.</param>
	public void PushBoolean(bool b) => Check(LuauNative.luauthingy_pushboolean(L, b ? 1 : 0));

	/// <summary>
	/// Places a number value on top of the stack (<c>lua_pushnumber</c>).
	/// </summary>
	/// <param name="n">Value to push.</param>
	public void PushNumber(double n) => Check(LuauNative.luauthingy_pushnumber(L, n));

	/// <summary>
	/// Places a number value on top of the stack, converting the 32-bit integer <paramref name="n"/> into a <see cref="double"/>
	/// (<c>lua_pushinteger</c>).
	/// </summary>
	/// <param name="n">Value to push.</param>
	public void PushInteger(int n) => Check(LuauNative.luauthingy_pushinteger(L, n));

	/// <summary>
	/// Places a number value on top of the stack, converting the 32-bit unsigned integer <paramref name="n"/> into a <see cref="double"/>
	/// (<c>lua_pushunsigned</c>).
	/// </summary>
	/// <param name="n">Value to push.</param>
	public void PushUnsigned(uint n) => Check(LuauNative.luauthingy_pushunsigned(L, n));

	/// <summary>
	/// Checks for a boolean argument, and throws an invalid argument type error otherwise (<c>luaL_checkboolean</c>).
	/// </summary>
	/// <remarks>
	/// Unlike <see cref="ToBoolean"/>, non-boolean 'truthy' values are not accepted as boolean value.
	/// </remarks>
	/// <param name="narg">Argument number.</param>
	/// <returns>The boolean value.</returns>
	public bool CheckBoolean(int narg)
	{
		CheckType(narg, LuaType.Boolean);
		return ToBoolean(narg);
	}

	/// <summary>
	/// Checks for an optional boolean argument (<c>luaL_optboolean</c>). If the argument is not provided or <c>nil</c>, returns the
	/// <paramref name="defaultValue"/>, otherwise calls <see cref="CheckBoolean"/>.
	/// </summary>
	/// <param name="narg">Argument number.</param>
	/// <param name="defaultValue">Value to use when the argument is missing.</param>
	/// <returns>The boolean value.</returns>
	public bool OptBoolean(int narg, bool defaultValue) => IsNoneOrNil(narg) ? defaultValue : CheckBoolean(narg);

	/// <summary>
	/// Checks for a number argument (or a string convertible to a number), and throws an invalid argument type error otherwise
	/// (<c>luaL_checknumber</c>).
	/// </summary>
	/// <param name="narg">Argument number.</param>
	/// <returns>The number value.</returns>
	public double CheckNumber(int narg)
	{
		double? result = ToNumberX(narg);

		if (result is null)
			TypeError(narg, "number");

		return result.GetValueOrDefault();
	}

	/// <summary>
	/// Checks for an optional number argument (or a string convertible to a number) (<c>luaL_optnumber</c>). If the argument is not provided
	/// or <c>nil</c>, returns the <paramref name="defaultValue"/>, otherwise calls <see cref="CheckNumber"/>.
	/// </summary>
	/// <param name="narg">Argument number.</param>
	/// <param name="defaultValue">Value to use when the argument is missing.</param>
	/// <returns>The number value.</returns>
	public double OptNumber(int narg, double defaultValue) => IsNoneOrNil(narg) ? defaultValue : CheckNumber(narg);

	/// <summary>
	/// Checks for a number argument (or a string convertible to a number), and throws an invalid argument type error otherwise
	/// (<c>luaL_checkinteger</c>).
	/// </summary>
	/// <param name="narg">Argument number.</param>
	/// <returns>The <see cref="int"/> number value (truncating towards 0).</returns>
	public int CheckInteger(int narg)
	{
		int? result = ToIntegerX(narg);

		if (result is null)
			TypeError(narg, "number");

		return result.GetValueOrDefault();
	}

	/// <summary>
	/// Checks for an optional number argument (or a string convertible to a number) (<c>luaL_optinteger</c>). If the argument is not provided
	/// or <c>nil</c>, returns the <paramref name="defaultValue"/>, otherwise calls <see cref="CheckInteger"/>.
	/// </summary>
	/// <param name="narg">Argument number.</param>
	/// <param name="defaultValue">Value to use when the argument is missing.</param>
	/// <returns>The <see cref="int"/> number value (truncating towards 0).</returns>
	public int OptInteger(int narg, int defaultValue) => IsNoneOrNil(narg) ? defaultValue : CheckInteger(narg);

	/// <summary>
	/// Checks for a number argument (or a string convertible to a number), and throws an invalid argument type error otherwise
	/// (<c>luaL_checkunsigned</c>).
	/// </summary>
	/// <param name="narg">Argument number.</param>
	/// <returns>The <see cref="uint"/> number value (truncating towards 0).</returns>
	public uint CheckUnsigned(int narg)
	{
		uint? result = ToUnsignedX(narg);

		if (result is null)
			TypeError(narg, "number");

		return result.GetValueOrDefault();
	}

	/// <summary>
	/// Checks for an optional number argument (or a string convertible to a number) (<c>luaL_optunsigned</c>). If the argument is not
	/// provided or <c>nil</c>, returns the <paramref name="defaultValue"/>, otherwise calls <see cref="CheckUnsigned"/>.
	/// </summary>
	/// <param name="narg">Argument number.</param>
	/// <param name="defaultValue">Value to use when the argument is missing.</param>
	/// <returns>The <see cref="uint"/> number value (truncating towards 0).</returns>
	public uint OptUnsigned(int narg, uint defaultValue) => IsNoneOrNil(narg) ? defaultValue : CheckUnsigned(narg);

	/// <summary>
	/// A wrapper for checking on optional arguments (<c>luaL_opt</c>).
	/// </summary>
	/// <remarks>
	/// When argument is provided and not <c>nil</c>, function <paramref name="check"/> is called with the argument number. Otherwise,
	/// <paramref name="defaultValue"/> is returned verbatim.
	/// <para>
	/// As an example, <see cref="OptVector"/> can be thought of as <c>Opt(CheckVector, narg, defaultValue)</c>.
	/// </para>
	/// </remarks>
	/// <typeparam name="T">Type of the argument.</typeparam>
	/// <param name="check">Function that checks the argument.</param>
	/// <param name="narg">Argument number.</param>
	/// <param name="defaultValue">Value to use when the argument is missing.</param>
	/// <returns>The result of <paramref name="check"/> or <paramref name="defaultValue"/>.</returns>
	public T Opt<T>(Func<int, T> check, int narg, T defaultValue) => IsNoneOrNil(narg) ? defaultValue : check(narg);
}
