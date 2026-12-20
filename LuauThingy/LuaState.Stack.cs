using LuauThingy.Native;

namespace LuauThingy;

public sealed unsafe partial class LuaState
{
	/// <summary>
	/// Returns <see langword="true"/> if the index value is a pseudo index (<c>lua_ispseudo</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the index value is a pseudo index.</returns>
	public static bool IsPseudo(int index) => index <= LUA_REGISTRYINDEX;

	/// <summary>
	/// Returns the pseudo index to refer to a function upvalue (<c>lua_upvalueindex</c>).
	/// </summary>
	/// <param name="i">Upvalue number, starting from 1.</param>
	/// <returns>Pseudo index of the upvalue.</returns>
	public static int UpvalueIndex(int i) => LUA_GLOBALSINDEX - i;

	/// <summary>
	/// Converts a relative stack index (like -3) into an absolute stack index (<c>lua_absindex</c>). Absolute stack indices are useful to
	/// point to a specific stack slot while stack is being manipulated.
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>Absolute stack index.</returns>
	public int AbsIndex(int index) => LuauNative.lua_absindex(L, index);

	/// <summary>
	/// Returns the number of items on the stack (<c>lua_gettop</c>).
	/// </summary>
	/// <returns>The number of items on the stack.</returns>
	public int GetTop() => LuauNative.lua_gettop(L);

	/// <summary>
	/// Used to change the number of items on the stack (<c>lua_settop</c>). If the stack grows, new items are set to <c>nil</c>, if it
	/// shrinks, extra items are discarded.
	/// </summary>
	/// <param name="index">Stack index of the new top item, or 0 to clear the stack.</param>
	public void SetTop(int index) => Check(LuauNative.luauthingy_settop(L, index));

	/// <summary>
	/// Remove <paramref name="n"/> elements from the top of the stack (<c>lua_pop</c>).
	/// </summary>
	/// <param name="n">Number of elements to remove.</param>
	public void Pop(int n = 1) => SetTop(-n - 1);

	/// <summary>
	/// Copy the item at the index and place it on top of the stack (<c>lua_pushvalue</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	public void PushValue(int index) => Check(LuauNative.luauthingy_pushvalue(L, index));

	/// <summary>
	/// Remove the item at the index from the stack (<c>lua_remove</c>). This shifts down the items previously above that index.
	/// </summary>
	/// <param name="index">Stack index.</param>
	public void Remove(int index) => LuauNative.lua_remove(L, index);

	/// <summary>
	/// Take the item from the top of the stack and move it to the position at the given index (<c>lua_insert</c>). This shifts up the items
	/// previously at and above that index, preserving the total number of stack items.
	/// </summary>
	/// <param name="index">Stack index.</param>
	public void Insert(int index) => LuauNative.lua_insert(L, index);

	/// <summary>
	/// Pop the item from the top of the stack and replace the item at the index with it (<c>lua_replace</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	public void Replace(int index) => LuauNative.lua_replace(L, index);

	/// <summary>
	/// Move <paramref name="n"/> elements from the top of this thread to the top of <paramref name="to"/> thread, popping them from this
	/// thread (<c>lua_xmove</c>).
	/// </summary>
	/// <remarks>
	/// Threads have to belong to the same VM.
	/// </remarks>
	/// <param name="to">Thread to move the elements to.</param>
	/// <param name="n">Number of elements to move.</param>
	public void XMove(LuaState to, int n) => Check(LuauNative.luauthingy_xmove(L, to.L, n));

	/// <summary>
	/// Copy element at the index of this thread to the top of the <paramref name="to"/> thread, leaving this stack unchanged
	/// (<c>lua_xpush</c>).
	/// </summary>
	/// <remarks>
	/// Threads have to belong to the same VM.
	/// </remarks>
	/// <param name="to">Thread to copy the element to.</param>
	/// <param name="index">Stack index in this thread.</param>
	public void XPush(LuaState to, int index) => Check(LuauNative.luauthingy_xpush(L, to.L, index));

	/// <summary>
	/// Reserve space on the stack for <paramref name="size"/> items (<c>lua_checkstack</c>).
	/// </summary>
	/// <remarks>
	/// Stack limit for C functions is <see cref="LUAI_MAXCSTACK"/>. It is the maximum number of stack slots a single C function may use.
	/// </remarks>
	/// <param name="size">Number of items.</param>
	/// <returns>
	/// <see langword="true"/> on success, and <see langword="false"/> if stack limit for C functions is reached or no more memory for stack
	/// items can be allocated.
	/// </returns>
	public bool CheckStack(int size) => LuauNative.lua_checkstack(L, size) != 0;

	/// <summary>
	/// Reserve space on the stack for <paramref name="size"/> items, ignoring the stack limit for C functions (<c>lua_rawcheckstack</c>).
	/// Not recommended for general use as, unlike <see cref="CheckStack(int)"/>, it can still error on memory allocation failure.
	/// </summary>
	/// <param name="size">Number of items.</param>
	public void RawCheckStack(int size) => Check(LuauNative.luauthingy_rawcheckstack(L, size));

	/// <summary>
	/// Attempt to reserve space on the stack for <paramref name="size"/> items or throw a <c>"stack overflow ({message})"</c> error
	/// (<c>luaL_checkstack</c>).
	/// </summary>
	/// <param name="size">Number of items.</param>
	/// <param name="message">Message to include in the error.</param>
	public void CheckStack(int size, string message)
	{
		if (!CheckStack(size))
			Error($"stack overflow ({message})");
	}
}
