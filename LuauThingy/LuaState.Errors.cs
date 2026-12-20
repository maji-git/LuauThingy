using System.Diagnostics.CodeAnalysis;
using LuauThingy.Native;

namespace LuauThingy;

public sealed unsafe partial class LuaState
{
	/// <summary>
	/// Throws an error using the object on top of the stack (<c>lua_error</c>).
	/// </summary>
	/// <remarks>
	/// This function never returns, it throws a <see cref="LuaException"/>. When the exception leaves a <see cref="LuaFunction"/>, next
	/// protected environment up the call stack catches the original error object.
	/// </remarks>
	/// <returns>Never returns. Declared to allow the <c>return lua.Error()</c> pattern.</returns>
	/// <exception cref="LuaException">Always thrown.</exception>
	[DoesNotReturn]
	public int Error()
	{
		Throw(L, LuaStatus.ErrRun);
		return 0;
	}

	/// <summary>
	/// Throws an error string <paramref name="message"/> (<c>luaL_error</c>). The message will have a prefix created by <see cref="Where"/>.
	/// </summary>
	/// <remarks>
	/// Can be called without a stack space reservation. Use string interpolation to format the message.
	/// </remarks>
	/// <param name="message">Error message.</param>
	/// <returns>Never returns. Declared to allow the <c>return lua.Error(...)</c> pattern.</returns>
	/// <exception cref="LuaException">Always thrown.</exception>
	[DoesNotReturn]
	public int Error(string message)
	{
		nint state = L;
		Throw(state, (LuaStatus)LuauNative.luauthingy_errorstring(state, message));
		return 0;
	}

	/// <summary>
	/// Throws an argument type mismatch error, including an error for missing arguments (<c>luaL_typeerror</c>).
	/// </summary>
	/// <remarks>
	/// For type mismatch, the format is <c>"invalid argument #{narg} to '{function}' ({typeName} expected, got {type})"</c>. For a missing
	/// argument, the format is <c>"missing argument #{narg} to '{function}' ({typeName} expected)"</c>.
	/// <para>
	/// If the function has no registered debug name, <c>to '{function}'</c> part is not added.
	/// </para>
	/// </remarks>
	/// <param name="narg">Argument number.</param>
	/// <param name="typeName">Name of the expected type.</param>
	/// <returns>Never returns. Declared to allow the <c>return lua.TypeError(...)</c> pattern.</returns>
	/// <exception cref="LuaException">Always thrown.</exception>
	[DoesNotReturn]
	public int TypeError(int narg, string typeName)
	{
		nint state = L;
		Throw(state, (LuaStatus)LuauNative.luauthingy_typeerror(state, narg, typeName));
		return 0;
	}

	/// <summary>
	/// Similar to <see cref="TypeError"/>, but only throw an error when <paramref name="condition"/> does not hold (<see langword="false"/>)
	/// (<c>luaL_argexpected</c>).
	/// </summary>
	/// <param name="condition">Condition to check.</param>
	/// <param name="narg">Argument number.</param>
	/// <param name="typeName">Name of the expected type.</param>
	public void ArgExpected([DoesNotReturnIf(false)] bool condition, int narg, string typeName)
	{
		if (!condition)
			TypeError(narg, typeName);
	}

	/// <summary>
	/// Throws an invalid argument error with an <paramref name="message"/> included (<c>luaL_argerror</c>).
	/// </summary>
	/// <remarks>
	/// The format is <c>"invalid argument #{narg} to '{function}' ({message})"</c>.
	/// <para>
	/// If the function has no registered debug name, <c>to '{function}'</c> part is not added.
	/// </para>
	/// </remarks>
	/// <param name="narg">Argument number.</param>
	/// <param name="message">Message to include.</param>
	/// <returns>Never returns. Declared to allow the <c>return lua.ArgError(...)</c> pattern.</returns>
	/// <exception cref="LuaException">Always thrown.</exception>
	[DoesNotReturn]
	public int ArgError(int narg, string message)
	{
		nint state = L;
		Throw(state, (LuaStatus)LuauNative.luauthingy_argerror(state, narg, message));
		return 0;
	}

	/// <summary>
	/// Similar to <see cref="ArgError"/>, but only throw an error when <paramref name="condition"/> does not hold (<see langword="false"/>)
	/// (<c>luaL_argcheck</c>).
	/// </summary>
	/// <param name="condition">Condition to check.</param>
	/// <param name="narg">Argument number.</param>
	/// <param name="message">Message to include.</param>
	public void ArgCheck([DoesNotReturnIf(false)] bool condition, int narg, string message)
	{
		if (!condition)
			ArgError(narg, message);
	}

	/// <summary>
	/// Places a string with source and line information about the selected call frame level <paramref name="level"/> in a format
	/// <c>"{short_src}:{line}: "</c> (with a trailing space) on top of the stack (<c>luaL_where</c>). If there is no associated line number for
	/// the selected call frame level (for example, it is a C function call frame), empty string is placed instead.
	/// </summary>
	/// <remarks>
	/// Can be called without a stack space reservation.
	/// </remarks>
	/// <param name="level">Call frame level.</param>
	public void Where(int level) => Check(LuauNative.luauthingy_where(L, level));

	/// <summary>
	/// Marks the table at the index as a 'safe' environment table (<c>lua_setsafeenv</c>).
	/// </summary>
	/// <remarks>
	/// When executing a function which has a 'safe' environment, VM makes assumptions about the environment which make execution faster:
	/// <list type="bullet">
	/// <item><description>
	/// Globals that were not marked as mutable during compilation are read using the 'import' resolve system which caches the values of
	/// expressions like <c>x</c>, <c>x.y</c> and <c>x.y.z</c>
	/// </description></item>
	/// <item><description>
	/// Built-in functions like <c>math.cos</c> are recognized and can execute a fastcall, without worry that they were changed to mean
	/// something else
	/// </description></item>
	/// <item><description>Native code generation will often fall back to the VM when environment is not 'safe'</description></item>
	/// </list>
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="enabled">Whether the environment is safe.</param>
	public void SetSafeEnv(int index, bool enabled) => LuauNative.lua_setsafeenv(L, index, enabled ? 1 : 0);

	/// <summary>
	/// Encodes the integer value of the specified pointer into an opaque value suitable for printouts and display (<c>lua_encodepointer</c>).
	/// This is used to make it harder to guess the layout of heap-allocated objects in memory while providing users with a stable identity of
	/// pointers they can compare for equality.
	/// </summary>
	/// <param name="pointer">Pointer to encode.</param>
	/// <returns>Encoded value.</returns>
	public nuint EncodePointer(nuint pointer) => LuauNative.lua_encodepointer(L, pointer);

	/// <summary>
	/// Setup keys for <see cref="EncodePointer"/>, for which both 1, 0, 0, 0 and 0, 1, 0, 0 are guaranteed to produce an identity
	/// transformation (<c>lua_setpointerencodekey</c>).
	/// </summary>
	/// <param name="a">First key.</param>
	/// <param name="b">Second key.</param>
	/// <param name="c">Third key.</param>
	/// <param name="d">Fourth key.</param>
	public void SetPointerEncodeKey(ulong a, ulong b, ulong c, ulong d) => LuauNative.lua_setpointerencodekey(L, a, b, c, d);

	/// <summary>
	/// Marks all global libraries and all built-in metatables read-only (<c>luaL_sandbox</c>). Additionally marks the globals table as
	/// read-only and working as a safe environment table (see <see cref="SetSafeEnv"/>).
	/// </summary>
	public void Sandbox() => Check(LuauNative.luauthingy_sandbox(L));

	/// <summary>
	/// Creates a new global table which proxies the reads to the original global table (<c>luaL_sandboxthread</c>). This new global table is
	/// marked as working as a safe environment table (see <see cref="SetSafeEnv"/>).
	/// </summary>
	/// <remarks>
	/// Writes to the global table are allowed, but update only the new global table, leaving original intact.
	/// </remarks>
	public void SandboxThread() => Check(LuauNative.luauthingy_sandboxthread(L));
}
