using System.Runtime.InteropServices;
using LuauThingy.Native;

namespace LuauThingy;

public sealed unsafe partial class LuaState
{
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate byte* NativeCategoryName(nint state, byte category);

	/// <summary>
	/// Creates a reference for the value at index (<c>lua_ref</c>).
	/// </summary>
	/// <remarks>
	/// Luau VM provides a registry table where objects can be pinned and associated with an integer index for later reference. These references
	/// prevent the objects from being garbage-collected until they are released with <see cref="Unref"/>.
	/// <para>
	/// Value remains on the stack.
	/// </para>
	/// </remarks>
	/// <param name="index">Stack index. Cannot be an index to the registry.</param>
	/// <returns>The reference or <see cref="LUA_REFNIL"/> if the value was <c>nil</c>.</returns>
	public int Ref(int index)
	{
		int result;
		Check(LuauNative.luauthingy_ref(L, index, &result));
		return result;
	}

	/// <summary>
	/// Removes the specified reference from the registry (<c>lua_unref</c>). <see cref="LUA_NOREF"/> and <see cref="LUA_REFNIL"/> are safe to
	/// use as they have no effect.
	/// </summary>
	/// <param name="reference">Reference created by <see cref="Ref"/>.</param>
	public void Unref(int reference) => _ = LuauNative.lua_unref(L, reference);

	/// <summary>
	/// Places the object referred by the reference on top of the stack (<c>lua_getref</c>).
	/// </summary>
	/// <param name="reference">Reference created by <see cref="Ref"/>.</param>
	/// <returns>
	/// The type of the value (<see cref="LuaType.Nil"/> if the reference is <see cref="LUA_REFNIL"/> or is invalid).
	/// </returns>
	public LuaType GetRef(int reference) => RawGetInteger(LUA_REGISTRYINDEX, reference);

	/// <summary>
	/// Performs an operation on the garbage collection (GC) system (<c>lua_gc</c>).
	/// </summary>
	/// <remarks>
	/// Operation is determined by the <paramref name="what"/> argument, changing the meaning of the <paramref name="data"/> argument and the
	/// return value. See <see cref="LuaGC"/> for the list of supported operations.
	/// </remarks>
	/// <param name="what">Operation to perform.</param>
	/// <param name="data">Argument of the operation.</param>
	/// <returns>Result of the operation. For unknown operations, function returns -1.</returns>
	public int GarbageCollector(LuaGC what, int data = 0) => LuauNative.lua_gc(L, (int)what, data);

	/// <summary>
	/// Associates the state with a memory category id (<c>lua_setmemcat</c>). Future allocations will count towards the selected memory
	/// category.
	/// </summary>
	/// <param name="category">
	/// Memory category, must be non-negative and less than <see cref="LUA_MEMORY_CATEGORIES"/>. The default category is 0.
	/// </param>
	public void SetMemCat(int category)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(category);
		ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(category, LUA_MEMORY_CATEGORIES);
		LuauNative.lua_setmemcat(L, category);
	}

	/// <summary>
	/// Gets the number of bytes associated with a memory category (<c>lua_totalbytes</c>).
	/// </summary>
	/// <param name="category">
	/// Memory category. When category is -1 (or any negative number), total amount of bytes in all categories is returned.
	/// </param>
	/// <returns>The number of bytes.</returns>
	public nuint TotalBytes(int category = -1)
	{
		ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(category, LUA_MEMORY_CATEGORIES);
		return LuauNative.lua_totalbytes(L, category);
	}

	/// <summary>
	/// Attempts to determine the allocation rate of the VM in bytes per second (<c>lua_allocationrate</c>).
	/// </summary>
	/// <returns>The allocation rate. Returns -1 if it cannot be determined.</returns>
	public long AllocationRate() => LuauNative.lua_allocationrate(L);

	/// <summary>
	/// Writes a Luau memory dump to a file in JSON format (<c>lua_memorydump</c>).
	/// </summary>
	/// <param name="path">Path of the file to write.</param>
	/// <param name="categoryName">
	/// Callback that, when provided, will be called to record a name associated with any active memory categories. Exceptions must not leave the
	/// callback.
	/// </param>
	/// <exception cref="IOException">The file could not be written.</exception>
	public void MemoryDump(string path, LuaCategoryName? categoryName = null)
	{
		using NativeArena arena = new();

		NativeCategoryName? callback = categoryName is null ? null : (state, category) => arena.String(categoryName(state, category));
		int error = LuauNative.luauthingy_memorydump(L, path, callback is null ? 0 : Marshal.GetFunctionPointerForDelegate(callback));
		GC.KeepAlive(callback);

		if (error != 0)
			throw new IOException($"Failed to write the memory dump to '{path}' (errno {error}).");
	}
}
