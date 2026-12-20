using System.Runtime.InteropServices;
using LuauThingy.Native;

namespace LuauThingy;

public sealed unsafe partial class LuaState
{
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate void NativeDirectFieldGet(nint userData, nint result);

	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is a lightuserdata (<c>lua_islightuserdata</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is a lightuserdata.</returns>
	public bool IsLightUserData(int index) => Type(index) == LuaType.LightUserData;

	/// <summary>
	/// Converts the lightuserdata at the index to a lightuserdata pointer (<c>lua_tolightuserdatatagged</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <param name="tag">Expected tag.</param>
	/// <returns>
	/// The pointer, or <see cref="IntPtr.Zero"/> if the value is not a lightuserdata or if the lightuserdata tag is not equal to
	/// <paramref name="tag"/>.
	/// </returns>
	public IntPtr ToLightUserDataTagged(int index, int tag) => LuauNative.lua_tolightuserdatatagged(L, index, tag);

	/// <summary>
	/// Converts the lightuserdata at the index to a lightuserdata pointer (<c>lua_tolightuserdata</c>). Tag value of the lightuserdata is
	/// ignored.
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>The pointer, or <see cref="IntPtr.Zero"/> if the value is not a lightuserdata.</returns>
	public IntPtr ToLightUserData(int index) => LuauNative.lua_tolightuserdata(L, index);

	/// <summary>
	/// Place a lightuserdata value <paramref name="pointer"/> with tag <paramref name="tag"/> on top of the stack
	/// (<c>lua_pushlightuserdatatagged</c>).
	/// </summary>
	/// <remarks>
	/// lightuserdata values are used for external pointers that have no special meaning to Luau VM.
	/// </remarks>
	/// <param name="pointer">Pointer to push.</param>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_LUTAG_LIMIT"/>.</param>
	public void PushLightUserDataTagged(IntPtr pointer, int tag)
	{
		CheckTag(tag, LUA_LUTAG_LIMIT);
		Check(LuauNative.luauthingy_pushlightuserdatatagged(L, pointer, tag));
	}

	/// <summary>
	/// Same as <see cref="PushLightUserDataTagged"/> with a default tag of 0 (<c>lua_pushlightuserdata</c>).
	/// </summary>
	/// <param name="pointer">Pointer to push.</param>
	public void PushLightUserData(IntPtr pointer) => PushLightUserDataTagged(pointer, 0);

	/// <summary>
	/// Returns the tag associated with a lightuserdata value at the index (<c>lua_lightuserdatatag</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>The tag. If the value at the index is not a lightuserdata, returns -1.</returns>
	public int LightUserDataTag(int index) => LuauNative.lua_lightuserdatatag(L, index);

	/// <summary>
	/// Associate lightuserdata tag with a name (<c>lua_setlightuserdataname</c>). Name cannot be reassigned.
	/// </summary>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_LUTAG_LIMIT"/>.</param>
	/// <param name="name">Name which will be returned by <c>typeof</c>.</param>
	/// <exception cref="InvalidOperationException">The tag already has a name.</exception>
	public void SetLightUserDataName(int tag, string name)
	{
		if (GetLightUserDataName(tag) is not null)
			throw new InvalidOperationException($"Lightuserdata tag {tag} already has a name.");

		Check(LuauNative.luauthingy_setlightuserdataname(L, tag, name));
	}

	/// <summary>
	/// Get the name associated with the lightuserdata tag (<c>lua_getlightuserdataname</c>).
	/// </summary>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_LUTAG_LIMIT"/>.</param>
	/// <returns>The name. If a name was not associated, returns <see langword="null"/>.</returns>
	public string? GetLightUserDataName(int tag)
	{
		CheckTag(tag, LUA_LUTAG_LIMIT);
		return ToString(LuauNative.lua_getlightuserdataname(L, tag));
	}

	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is a userdata or lightuserdata (<c>lua_isuserdata</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is a userdata or lightuserdata.</returns>
	public bool IsUserData(int index) => LuauNative.lua_isuserdata(L, index) != 0;

	/// <summary>
	/// Converts the userdata at the index to a userdata data pointer (<c>lua_touserdatatagged</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <param name="tag">Expected tag.</param>
	/// <returns>
	/// The pointer, or <see cref="IntPtr.Zero"/> if the value is not a userdata or if the userdata tag is not equal to <paramref name="tag"/>.
	/// </returns>
	public IntPtr ToUserDataTagged(int index, int tag) => LuauNative.lua_touserdatatagged(L, index, tag);

	/// <summary>
	/// Converts the userdata or lightuserdata at the index to a pointer (<c>lua_touserdata</c>). Tag value of the corresponding object is
	/// ignored.
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>The pointer, or <see cref="IntPtr.Zero"/> if the value is not a userdata or lightuserdata.</returns>
	public IntPtr ToUserData(int index) => LuauNative.lua_touserdata(L, index);

	/// <summary>
	/// Retrieves the tag value associated with the userdata at the index (<c>lua_userdatatag</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>The tag. Returns -1 if the value is not a userdata.</returns>
	public int UserDataTag(int index) => LuauNative.lua_userdatatag(L, index);

	/// <summary>
	/// Places a new userdata object with the data size <paramref name="size"/> and the specified tag on top of the stack
	/// (<c>lua_newuserdatatagged</c>).
	/// </summary>
	/// <remarks>
	/// Userdata values are used to hold host data with their lifetime managed by Luau. Userdata can have a metatable to enable custom behaviors
	/// of the value in Luau code.
	/// </remarks>
	/// <param name="size">Size of the data in bytes.</param>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_UTAG_LIMIT"/>.</param>
	/// <returns>The pointer to the start of the data, which is not initialized.</returns>
	public IntPtr NewUserDataTagged(nuint size, int tag)
	{
		CheckTag(tag, LUA_UTAG_LIMIT);
		nint data;
		Check(LuauNative.luauthingy_newuserdatatagged(L, size, tag, &data));
		return data;
	}

	/// <summary>
	/// Same as <see cref="NewUserDataTagged"/> with a tag of 0 (<c>lua_newuserdata</c>).
	/// </summary>
	/// <param name="size">Size of the data in bytes.</param>
	/// <returns>The pointer to the start of the data, which is not initialized.</returns>
	public IntPtr NewUserData(nuint size) => NewUserDataTagged(size, 0);

	/// <summary>
	/// Places a new userdata object with the data size <paramref name="size"/> and the specified tag on top of the stack
	/// (<c>lua_newuserdatataggedwithmetatable</c>). userdata value is assigned a metatable previously set by
	/// <see cref="SetUserDataMetaTable"/>.
	/// </summary>
	/// <remarks>
	/// This function cannot be used if the metatable was not associated with the tag.
	/// </remarks>
	/// <param name="size">Size of the data in bytes.</param>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_UTAG_LIMIT"/>.</param>
	/// <returns>The pointer to the start of the data, which is not initialized.</returns>
	public IntPtr NewUserDataTaggedWithMetaTable(nuint size, int tag)
	{
		CheckTag(tag, LUA_UTAG_LIMIT);
		nint data;
		Check(LuauNative.luauthingy_newuserdatataggedwithmetatable(L, size, tag, &data));
		return data;
	}

	/// <summary>
	/// Places a new userdata object with the data size <paramref name="size"/> on top of the stack (<c>lua_newuserdatadtor</c>). A custom
	/// destructor function is assigned to the value.
	/// </summary>
	/// <param name="size">Size of the data in bytes.</param>
	/// <param name="destructor">Destructor that is called when the object is garbage-collected.</param>
	/// <returns>The pointer to the start of the data, which is not initialized.</returns>
	public IntPtr NewUserDataDtor(nuint size, LuaDestructor destructor)
	{
		ArgumentNullException.ThrowIfNull(destructor);
		nint data;
		Check(LuauNative.luauthingy_newuserdatadtor(L, size, Trampoline.UserDataDestructor, &data));
		VirtualMachine.UserDataDestructors[data] = destructor;
		return data;
	}

	/// <summary>
	/// Assigns the new tag value to a userdata at the index (<c>lua_setuserdatatag</c>).
	/// </summary>
	/// <remarks>
	/// This function should not be used on userdata created with <see cref="NewUserDataDtor"/> or <see cref="PushObject{T}"/>.
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_UTAG_LIMIT"/>.</param>
	public void SetUserDataTag(int index, int tag)
	{
		CheckTag(tag, LUA_UTAG_LIMIT);
		LuauNative.lua_setuserdatatag(L, index, tag);
	}

	/// <summary>
	/// Sets the destructor function to use when userdata with the specified tag is garbage-collected (<c>lua_setuserdatadtor</c>). Destructor of
	/// the value can be reassigned or set to <see langword="null"/>.
	/// </summary>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_UTAG_LIMIT"/>.</param>
	/// <param name="destructor">Destructor shared between all userdata values of the tag.</param>
	public void SetUserDataDtor(int tag, LuaDestructor? destructor)
	{
		CheckTag(tag, LUA_UTAG_LIMIT);
		nint state = L;
		LuauNative.lua_setuserdatadtor(state, tag, destructor is null ? 0 : Marshal.GetFunctionPointerForDelegate(destructor));
		VirtualMachine.Get(state).TagDestructors[tag] = destructor;
	}

	/// <summary>
	/// Gets the destructor function associated with userdata values with the specified tag (<c>lua_getuserdatadtor</c>).
	/// </summary>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_UTAG_LIMIT"/>.</param>
	/// <returns>The destructor. If the destructor was not set, returns <see langword="null"/>.</returns>
	public LuaDestructor? GetUserDataDtor(int tag)
	{
		CheckTag(tag, LUA_UTAG_LIMIT);
		nint destructor = LuauNative.lua_getuserdatadtor(L, tag);
		return destructor == 0 ? null : Marshal.GetDelegateForFunctionPointer<LuaDestructor>(destructor);
	}

	/// <summary>
	/// Takes a table from the top of the stack and sets it as a metatable to be used by <see cref="NewUserDataTaggedWithMetaTable"/>
	/// (<c>lua_setuserdatametatable</c>). Table is popped from the stack.
	/// </summary>
	/// <remarks>
	/// Metatable for each tag can only be set once.
	/// </remarks>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_UTAG_LIMIT"/>.</param>
	public void SetUserDataMetaTable(int tag)
	{
		CheckTag(tag, LUA_UTAG_LIMIT);
		LuauNative.lua_setuserdatametatable(L, tag);
	}

	/// <summary>
	/// Retrieves the metatable associated with the userdata tag and places it on top of the stack (<c>lua_getuserdatametatable</c>). If a table
	/// was not associated, <c>nil</c> is placed instead.
	/// </summary>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_UTAG_LIMIT"/>.</param>
	public void GetUserDataMetaTable(int tag)
	{
		CheckTag(tag, LUA_UTAG_LIMIT);
		Check(LuauNative.luauthingy_getuserdatametatable(L, tag));
	}

	/// <summary>
	/// Retrieves the type name associated with a userdata tag through its <c>__type</c> metafield (<c>lua_getuserdataname</c>).
	/// </summary>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_UTAG_LIMIT"/>.</param>
	/// <returns>The type name. Returns <c>"userdata"</c> if one is not found.</returns>
	public string GetUserDataName(int tag)
	{
		CheckTag(tag, LUA_UTAG_LIMIT);
		return ToString(LuauNative.lua_getuserdataname(L, tag))!;
	}

	/// <summary>
	/// Creates a new metatable and registers it under <paramref name="name"/> in the registry table (<c>luaL_newmetatable</c>).
	/// </summary>
	/// <param name="name">Name of the metatable.</param>
	/// <returns>
	/// If the metatable was already registered, previously created metatable is placed on top of the stack and return value is
	/// <see langword="false"/>. Otherwise, new metatable is placed on top of the stack and return value is <see langword="true"/>.
	/// </returns>
	public bool NewMetaTable(string name)
	{
		int result;
		Check(LuauNative.luauthingy_newmetatable(L, name, &result));
		return result != 0;
	}

	/// <summary>
	/// Checks that the value at the index is a userdata with a metatable registered under <paramref name="name"/> in the registry table
	/// (<c>luaL_checkudata</c>). Throws a type mismatch error on failure.
	/// </summary>
	/// <param name="narg">Argument number.</param>
	/// <param name="name">Name of the metatable.</param>
	/// <returns>The pointer to userdata data.</returns>
	public IntPtr CheckUserData(int narg, string name)
	{
		nint data;
		Check(LuauNative.luauthingy_checkudata(L, narg, name, &data));
		return data;
	}

	/// <summary>
	/// Similar to <see cref="CheckUserData"/>, except it checks the tag (<c>luaL_checkudatatagged</c>).
	/// </summary>
	/// <param name="narg">Argument number.</param>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_UTAG_LIMIT"/>.</param>
	/// <returns>The pointer to userdata data.</returns>
	public IntPtr CheckUserDataTagged(int narg, int tag)
	{
		CheckTag(tag, LUA_UTAG_LIMIT);
		nint data;
		Check(LuauNative.luauthingy_checkudatatagged(L, narg, tag, &data));
		return data;
	}

	/// <summary>
	/// Same as <see cref="GetField"/> when called on the registry table value (<see cref="LUA_REGISTRYINDEX"/>) (<c>luaL_getmetatable</c>).
	/// </summary>
	/// <param name="name">Name of the metatable.</param>
	/// <returns>The type of the value (<see cref="LuaType.Nil"/> if it was not found).</returns>
	public LuaType GetMetaTable(string name) => GetField(LUA_REGISTRYINDEX, name);

	/// <summary>
	/// Associates optional callbacks that can be used by Luau VM when a userdata access through <c>__index</c>, <c>__newindex</c> and
	/// <c>__namecall</c> metamethods is detected (<c>lua_registeruserdatadirectaccess</c>, experimental). This improves performance of these
	/// interactions.
	/// </summary>
	/// <remarks>
	/// Callback will only be registered if the userdata metatable contains the corresponding metamethod (<c>__index</c> for
	/// <paramref name="get"/>, etc.).
	/// <para>
	/// For a member access to be detected, the member name string has to be associated with an atom value.
	/// </para>
	/// <para>
	/// Each VM instruction making the access contains 16 bits of storage for a user value. It is important to note that the storage is
	/// associated with an instruction and not a specific userdata value or tag encountered at the instruction. As different userdata values can
	/// be encountered at the same location of the program, a value stored for userdata of one tag can be retrieved for another.
	/// </para>
	/// </remarks>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_UTAG_LIMIT"/>.</param>
	/// <param name="get">Callback for the <c>__index</c> operation.</param>
	/// <param name="set">Callback for the <c>__newindex</c> operation.</param>
	/// <param name="nameCall">Callback for the <c>__namecall</c> operation.</param>
	/// <returns>
	/// <see langword="true"/> if the specified userdata tag is associated with a metatable using <see cref="SetUserDataMetaTable"/> and
	/// <see langword="false"/> otherwise (skipping the callback registration).
	/// </returns>
	public bool RegisterUserDataDirectAccess(int tag, LuaUserDataDirectAccess? get, LuaUserDataDirectAccess? set, LuaUserDataDirectNameCall? nameCall)
	{
		CheckTag(tag, LUA_UTAG_LIMIT);
		nint state = L;
		ref readonly NativeTrampolines trampolines = ref LuauNative.Trampolines;

		bool registered = LuauNative.lua_registeruserdatadirectaccess(
			state,
			tag,
			get is null ? 0 : trampolines.DirectGet,
			set is null ? 0 : trampolines.DirectSet,
			nameCall is null ? 0 : trampolines.DirectNameCall) != 0;

		if (registered)
			VirtualMachine.Get(state).DirectAccess[tag] = new DirectAccess(get, set, nameCall);

		return registered;
	}

	/// <summary>
	/// Associates a callback that can be used by Luau VM when a userdata field read access is detected
	/// (<c>lua_registeruserdatadirectfieldget</c>, experimental). This improves performance of reading userdata fields which are retrieved
	/// through <c>__index</c> metamethod.
	/// </summary>
	/// <remarks>
	/// Unlike <see cref="RegisterUserDataDirectAccess"/>, the field string does not have to be associated with an atom value and the environment
	/// of the function is restricted: it can only return the results through <see cref="LuaDirectFieldResult"/> without any other VM
	/// interaction.
	/// <para>
	/// While the function does not require the userdata to have an <c>__index</c> metamethod, it is strongly recommended to have it and return
	/// consistent results with the direct callback.
	/// </para>
	/// </remarks>
	/// <param name="tag">Tag, has to be non-negative and lower than <see cref="LUA_UTAG_LIMIT"/>.</param>
	/// <param name="field">Field name.</param>
	/// <param name="getter">Callback that provides the value of the field.</param>
	public void RegisterUserDataDirectFieldGet(int tag, string field, LuaUserDataDirectFieldGet getter)
	{
		CheckTag(tag, LUA_UTAG_LIMIT);
		ArgumentNullException.ThrowIfNull(field);
		ArgumentNullException.ThrowIfNull(getter);

		nint state = L;
		NativeDirectFieldGet callback = (userData, result) => getter(userData, new LuaDirectFieldResult(result));
		VirtualMachine.Get(state).PinnedDelegates.Add(callback);
		Check(LuauNative.luauthingy_registeruserdatadirectfieldget(state, tag, field, Marshal.GetFunctionPointerForDelegate(callback)));
	}

	/// <summary>
	/// Places a new userdata object that refers to a managed object on top of the stack. If <paramref name="value"/> is
	/// <see langword="null"/>, <c>nil</c> value is placed instead.
	/// </summary>
	/// <remarks>
	/// The managed object is kept alive until the userdata is garbage-collected by Luau. Use <see cref="ToObject{T}"/> to retrieve it.
	/// </remarks>
	/// <typeparam name="T">Type of the object.</typeparam>
	/// <param name="value">Object to push.</param>
	public void PushObject<T>(T? value)
	{
		if (value is null)
		{
			PushNil();
			return;
		}

		nint state = L;
		GCHandle handle = GCHandle.Alloc(value);
		int status = LuauNative.luauthingy_pushobject(state, GCHandle.ToIntPtr(handle));

		if (status != 0)
			handle.Free();

		Check(status);
	}

	/// <summary>
	/// Returns the managed object that the userdata at the index refers to.
	/// </summary>
	/// <typeparam name="T">Type of the object.</typeparam>
	/// <param name="index">Stack index.</param>
	/// <returns>
	/// The object, or the default value if the value was not created by <see cref="PushObject{T}"/> or the object is of a different type.
	/// </returns>
	public T? ToObject<T>(int index)
	{
		nint handle = LuauNative.luauthingy_toobject(L, index);
		return handle != 0 && GCHandle.FromIntPtr(handle).Target is T value ? value : default;
	}

	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is a class (<c>lua_isclass</c>, experimental).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is a class.</returns>
	public bool IsClass(int index) => Type(index) == LuaType.Class;

	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is an object (<c>lua_isobject</c>, experimental).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is an object.</returns>
	public bool IsObject(int index) => Type(index) == LuaType.Object;

	private static void CheckTag(int tag, int limit)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(tag);
		ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(tag, limit);
	}
}
