using LuauThingy.Native;

namespace LuauThingy;

public sealed unsafe partial class LuaState
{
	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is a table (<c>lua_istable</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is a table.</returns>
	public bool IsTable(int index) => Type(index) == LuaType.Table;

	/// <summary>
	/// Creates a table with a reserved number of array and hash slots and places it on the stack (<c>lua_createtable</c>).
	/// </summary>
	/// <remarks>
	/// Note that the implementation might reserve a larger number of elements than requested.
	/// </remarks>
	/// <param name="arrayCount">Number of array elements. Cannot be negative.</param>
	/// <param name="recordCount">Number of hash elements (records). Cannot be negative.</param>
	public void CreateTable(int arrayCount, int recordCount)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(arrayCount);
		ArgumentOutOfRangeException.ThrowIfNegative(recordCount);
		Check(LuauNative.luauthingy_createtable(L, arrayCount, recordCount));
	}

	/// <summary>
	/// Creates an empty table and places it on the stack (<c>lua_newtable</c>).
	/// </summary>
	public void NewTable() => CreateTable(0, 0);

	/// <summary>
	/// Looks up data in a value at the index using the key on top of the stack (<c>lua_gettable</c>). Lookup key is removed from the stack and
	/// result is placed on top of the stack.
	/// </summary>
	/// <remarks>
	/// This method respects the <c>__index</c> metamethod and can be used on values of non-table types.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <returns>The type of the value (<see cref="LuaType.Nil"/> if it was not found).</returns>
	public LuaType GetTable(int index)
	{
		int type;
		Check(LuauNative.luauthingy_gettable(L, index, &type));
		return (LuaType)type;
	}

	/// <summary>
	/// Looks up data in a table at the index using the key on top of the stack (<c>lua_rawget</c>). Lookup key is removed from the stack and
	/// result is placed on top of the stack.
	/// </summary>
	/// <remarks>
	/// This method ignores the metatable and can only be used on table values.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <returns>The type of the value (<see cref="LuaType.Nil"/> if it was not found).</returns>
	public LuaType RawGet(int index) => (LuaType)LuauNative.lua_rawget(L, index);

	/// <summary>
	/// Looks up data in a value at the index using a string key (<c>lua_getfield</c>). Result is placed on top of the stack.
	/// </summary>
	/// <remarks>
	/// This method respects the <c>__index</c> metamethod and can be used on values of non-table types.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="key">String key.</param>
	/// <returns>The type of the value (<see cref="LuaType.Nil"/> if it was not found).</returns>
	public LuaType GetField(int index, string key)
	{
		int type;
		Check(LuauNative.luauthingy_getfield(L, index, key, &type));
		return (LuaType)type;
	}

	/// <summary>
	/// Looks up data in a table at the index using a string key (<c>lua_rawgetfield</c>). Result is placed on top of the stack.
	/// </summary>
	/// <remarks>
	/// This method ignores the metatable and can only be used on table values.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="key">String key.</param>
	/// <returns>The type of the value (<see cref="LuaType.Nil"/> if it was not found).</returns>
	public LuaType RawGetField(int index, string key)
	{
		int type;
		Check(LuauNative.luauthingy_rawgetfield(L, index, key, &type));
		return (LuaType)type;
	}

	/// <summary>
	/// Looks up data in a table at the index using a numeric index (<c>lua_rawgeti</c>). Result is placed on top of the stack.
	/// </summary>
	/// <remarks>
	/// This method ignores the metatable and can only be used on table values.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="n">Numeric index.</param>
	/// <returns>The type of the value (<see cref="LuaType.Nil"/> if it was not found).</returns>
	public LuaType RawGetInteger(int index, int n)
	{
		int type;
		Check(LuauNative.luauthingy_rawgeti(L, index, n, &type));
		return (LuaType)type;
	}

	/// <summary>
	/// Looks up data in a table at the index using a lightuserdata pointer and a tag (<c>lua_rawgetptagged</c>). Result is placed on top of
	/// the stack.
	/// </summary>
	/// <remarks>
	/// This method ignores the metatable and can only be used on table values.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="pointer">Lightuserdata pointer.</param>
	/// <param name="tag">Lightuserdata tag.</param>
	/// <returns>The type of the value (<see cref="LuaType.Nil"/> if it was not found).</returns>
	public LuaType RawGetPointerTagged(int index, IntPtr pointer, int tag)
	{
		int type;
		Check(LuauNative.luauthingy_rawgetptagged(L, index, pointer, tag, &type));
		return (LuaType)type;
	}

	/// <summary>
	/// Same as <see cref="RawGetPointerTagged"/>, but with a default tag value of 0 (<c>lua_rawgetp</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <param name="pointer">Lightuserdata pointer.</param>
	/// <returns>The type of the value (<see cref="LuaType.Nil"/> if it was not found).</returns>
	public LuaType RawGetPointer(int index, IntPtr pointer) => RawGetPointerTagged(index, pointer, 0);

	/// <summary>
	/// Takes two items, the key and data from the top of the stack (data at the top) and assigns the data to the key in the value at the index
	/// (<c>lua_settable</c>). Key and data are removed from the stack.
	/// </summary>
	/// <remarks>
	/// This method respects the <c>__newindex</c> metamethod and can be used on values of non-table types. This method throws an error if used
	/// on a read-only table and the assignment is not handled by <c>__newindex</c>.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	public void SetTable(int index) => Check(LuauNative.luauthingy_settable(L, index));

	/// <summary>
	/// Takes two items, the key and data from the top of the stack (data at the top) and assigns the data to the key in the value at the index
	/// (<c>lua_rawset</c>). Key and data are removed from the stack.
	/// </summary>
	/// <remarks>
	/// This method ignores the metatable and can only be used on table values. This method throws an error if used on a read-only table.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	public void RawSet(int index) => Check(LuauNative.luauthingy_rawset(L, index));

	/// <summary>
	/// Assigns the data on top of the stack to the string key in the value at the index (<c>lua_setfield</c>). Data is removed from the stack.
	/// </summary>
	/// <remarks>
	/// This method respects the <c>__newindex</c> metamethod and can be used on values of non-table types. This method throws an error if used
	/// on a read-only table and the assignment is not handled by <c>__newindex</c>.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="key">String key.</param>
	public void SetField(int index, string key) => Check(LuauNative.luauthingy_setfield(L, index, key));

	/// <summary>
	/// Assigns the data on top of the stack to the string key in the value at the index (<c>lua_rawsetfield</c>). Data is removed from the
	/// stack.
	/// </summary>
	/// <remarks>
	/// This method ignores the metatable and can only be used on table values. This method throws an error if used on a read-only table.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="key">String key.</param>
	public void RawSetField(int index, string key) => Check(LuauNative.luauthingy_rawsetfield(L, index, key));

	/// <summary>
	/// Assigns the data on top of the stack to the numeric index key in the value at the index (<c>lua_rawseti</c>). Data is removed from the
	/// stack.
	/// </summary>
	/// <remarks>
	/// This method ignores the metatable and can only be used on table values. This method throws an error if used on a read-only table.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="n">Numeric index.</param>
	public void RawSetInteger(int index, int n) => Check(LuauNative.luauthingy_rawseti(L, index, n));

	/// <summary>
	/// Assigns the data on top of the stack to the lightuserdata and tag key in the value at the index (<c>lua_rawsetptagged</c>). Data is
	/// removed from the stack.
	/// </summary>
	/// <remarks>
	/// This method ignores the metatable and can only be used on table values. This method throws an error if used on a read-only table.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="pointer">Lightuserdata pointer.</param>
	/// <param name="tag">Lightuserdata tag.</param>
	public void RawSetPointerTagged(int index, IntPtr pointer, int tag) =>
		Check(LuauNative.luauthingy_rawsetptagged(L, index, pointer, tag));

	/// <summary>
	/// Same as <see cref="RawSetPointerTagged"/>, but with a default tag value of 0 (<c>lua_rawsetp</c>). This method throws an error if used
	/// on a read-only table.
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <param name="pointer">Lightuserdata pointer.</param>
	public void RawSetPointer(int index, IntPtr pointer) => RawSetPointerTagged(index, pointer, 0);

	/// <summary>
	/// Looks up a metatable assigned to a value and if found, places it on top of the stack (<c>lua_getmetatable</c>).
	/// </summary>
	/// <remarks>
	/// Tables and userdata values can have individual metatables assigned. For values of other types, a global metatable for the values of that
	/// type is returned.
	/// <para>
	/// This method bypasses the locked metatables (<c>__metatable</c> set) and returns them regardless of that field.
	/// </para>
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> on success and <see langword="false"/> on failure.</returns>
	public bool GetMetaTable(int index)
	{
		int result;
		Check(LuauNative.luauthingy_getmetatable(L, index, &result));
		return result != 0;
	}

	/// <summary>
	/// Takes a table or <c>nil</c> value on top of the stack and assigns it as the metatable of the value at the index
	/// (<c>lua_setmetatable</c>). Value is removed from the stack.
	/// </summary>
	/// <remarks>
	/// Tables and userdata values have individual metatables. For values of other types, a global metatable is set for all values of that type.
	/// <para>
	/// This method throws an error if used on a read-only table.
	/// </para>
	/// </remarks>
	/// <param name="index">Stack index.</param>
	public void SetMetaTable(int index) => Check(LuauNative.luauthingy_setmetatable(L, index));

	/// <summary>
	/// Marks the table at the index as read-only if <paramref name="enabled"/> is <see langword="true"/> and as read-write otherwise
	/// (<c>lua_setreadonly</c>). When set to read-only, future modifications of the table will throw an error.
	/// </summary>
	/// <remarks>
	/// This method cannot be used on the registry table.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="enabled">Whether the table is read-only.</param>
	public void SetReadOnly(int index, bool enabled) => LuauNative.lua_setreadonly(L, index, enabled ? 1 : 0);

	/// <summary>
	/// Returns <see langword="true"/> if the table at the index is read-only (<c>lua_getreadonly</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the table is read-only.</returns>
	public bool GetReadOnly(int index) => LuauNative.lua_getreadonly(L, index) != 0;

	/// <summary>
	/// Removes all keys and values from the table at the index (<c>lua_cleartable</c>). Metatable value is preserved.
	/// </summary>
	/// <remarks>
	/// This method throws an error if used on a read-only table.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	public void ClearTable(int index) => Check(LuauNative.luauthingy_cleartable(L, index));

	/// <summary>
	/// Creates a copy of the table at the index and places it at the top of the stack (<c>lua_clonetable</c>).
	/// </summary>
	/// <remarks>
	/// Array elements and hash key/values are copied over without a deep clone. Metatable is copied without a deep clone. If the original was
	/// read-only, the copy becomes read-write again. If the original was used as an environment table and marked as a safe environment table,
	/// the copy loses that property.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	public void CloneTable(int index) => Check(LuauNative.luauthingy_clonetable(L, index));

	/// <summary>
	/// Finds a key that comes after the key on top of the stack and looks up the corresponding value (<c>lua_next</c>). Key is removed from the
	/// top of the stack.
	/// </summary>
	/// <remarks>
	/// Function ignores the <c>__iter</c> metamethod.
	/// <para>
	/// To begin an iteration of table elements, use the <c>nil</c> as the starting key.
	/// </para>
	/// <code>
	/// lua.PushNil();
	///
	/// while (lua.Next(-2))
	/// {
	///     // value at stack index -2 is now the key
	///     // value at stack index -1 is now the value
	///
	///     lua.Pop(1); // remove the value, but keep the key
	/// }
	///
	/// // the table we started with is at -1 index again
	/// </code>
	/// <para>
	/// If the key is not <c>nil</c> and does not exist in the table, an error will be thrown.
	/// </para>
	/// <para>
	/// Note: if the key is a numerical index, you might not get an error thrown if it is missing. This behavior should not be relied upon.
	/// </para>
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <returns>
	/// If the next key exists, pushes the next key, followed by the associated value to the stack and returns <see langword="true"/>. If there
	/// is no next key, return value is <see langword="false"/>.
	/// </returns>
	public bool Next(int index)
	{
		int result;
		Check(LuauNative.luauthingy_next(L, index, &result));
		return result != 0;
	}

	/// <summary>
	/// Helper to perform 'raw' iteration of elements of a table at the index (<c>lua_rawiter</c>).
	/// </summary>
	/// <remarks>
	/// Function ignores the <c>__iter</c> metamethod.
	/// <para>
	/// To start, call the function with an <paramref name="iter"/> value of 0. <paramref name="iter"/> cannot be a negative number.
	/// </para>
	/// <code>
	/// for (int iter = 0; (iter = lua.RawIter(-1, iter)) != -1;)
	/// {
	///     // value at stack index -2 is now the key
	///     // value at stack index -1 is now the value
	///
	///     lua.Pop(2); // remove both key and value
	/// }
	///
	/// // the table we started with is at -1 index again
	/// </code>
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="iter">Iteration index.</param>
	/// <returns>
	/// If there is an element at the specified iteration index, key and then the associated value will be placed on top of the stack and the
	/// function returns the next iteration index. If there are no more elements, stack is left unmodified and the function returns -1.
	/// </returns>
	public int RawIter(int index, int iter)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(iter);
		int result;
		Check(LuauNative.luauthingy_rawiter(L, index, iter, &result));
		return result;
	}

	/// <summary>
	/// Retrieves the metatable key (<paramref name="name"/>) value from the metatable of an object at the index and places it on top of the
	/// stack (<c>luaL_getmetafield</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <param name="name">Metatable key.</param>
	/// <returns><see langword="true"/> if the metatable exists and has the value for the key and <see langword="false"/> otherwise.</returns>
	public bool GetMetaField(int index, string name)
	{
		int result;
		Check(LuauNative.luauthingy_getmetafield(L, index, name, &result));
		return result != 0;
	}

	/// <summary>
	/// Calls the metamethod (<paramref name="name"/>) stored in the metatable of an object at the index and places the result on top of the
	/// stack (<c>luaL_callmeta</c>).
	/// </summary>
	/// <remarks>
	/// The object at the index is used as a single and only argument to the metamethod. Metamethods expecting other arguments like
	/// <c>__index</c> or <c>__add</c> are not suitable for use with this function.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="name">Metatable key.</param>
	/// <returns><see langword="true"/> on successful call and <see langword="false"/> otherwise.</returns>
	public bool CallMeta(int index, string name)
	{
		int result;
		Check(LuauNative.luauthingy_callmeta(L, index, name, &result));
		return result != 0;
	}

	/// <summary>
	/// Same as <see cref="SetField"/> when called on the global table value (<see cref="LUA_GLOBALSINDEX"/>) (<c>lua_setglobal</c>).
	/// </summary>
	/// <param name="name">Name of the global.</param>
	public void SetGlobal(string name) => SetField(LUA_GLOBALSINDEX, name);

	/// <summary>
	/// Same as <see cref="GetField"/> when called on the global table value (<see cref="LUA_GLOBALSINDEX"/>) (<c>lua_getglobal</c>).
	/// </summary>
	/// <param name="name">Name of the global.</param>
	/// <returns>The type of the value (<see cref="LuaType.Nil"/> if it was not found).</returns>
	public LuaType GetGlobal(string name) => GetField(LUA_GLOBALSINDEX, name);

	/// <summary>
	/// Gets the environment table of the value at index and places it on top of the stack (<c>lua_getfenv</c>).
	/// </summary>
	/// <remarks>
	/// Environment tables can be associated with functions and threads. For values of other types, result is <c>nil</c>.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	public void GetFEnv(int index) => Check(LuauNative.luauthingy_getfenv(L, index));

	/// <summary>
	/// Sets the environment table for the value at index using the table on top of the stack (<c>lua_setfenv</c>). Table is popped from the
	/// stack.
	/// </summary>
	/// <remarks>
	/// Environment tables can be associated with functions and threads.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the assignment was successful and <see langword="false"/> otherwise.</returns>
	public bool SetFEnv(int index) => LuauNative.lua_setfenv(L, index) != 0;
}
