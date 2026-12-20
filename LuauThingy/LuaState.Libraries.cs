using LuauThingy.Native;

namespace LuauThingy;

public sealed unsafe partial class LuaState
{
	private enum Library
	{
		Base,
		Coroutine,
		Table,
		Os,
		String,
		Bit32,
		Buffer,
		Utf8,
		Class,
		Math,
		Debug,
		Vector,
	}

	/// <summary>Name of the coroutine library.</summary>
	public const string LUA_COLIBNAME = "coroutine";

	/// <summary>Name of the table library.</summary>
	public const string LUA_TABLIBNAME = "table";

	/// <summary>Name of the os library.</summary>
	public const string LUA_OSLIBNAME = "os";

	/// <summary>Name of the string library.</summary>
	public const string LUA_STRLIBNAME = "string";

	/// <summary>Name of the bit32 library.</summary>
	public const string LUA_BITLIBNAME = "bit32";

	/// <summary>Name of the buffer library.</summary>
	public const string LUA_BUFFERLIBNAME = "buffer";

	/// <summary>Name of the utf8 library.</summary>
	public const string LUA_UTF8LIBNAME = "utf8";

	/// <summary>Name of the class library (experimental).</summary>
	public const string LUA_CLASSLIBNAME = "class";

	/// <summary>Name of the math library.</summary>
	public const string LUA_MATHLIBNAME = "math";

	/// <summary>Name of the debug library.</summary>
	public const string LUA_DBLIBNAME = "debug";

	/// <summary>Name of the vector library.</summary>
	public const string LUA_VECLIBNAME = "vector";

	/// <summary>
	/// Returns a high-precision clock value in seconds (relative to an unspecified origin point), similar to <c>os.clock</c> call inside Luau
	/// (<c>lua_clock</c>).
	/// </summary>
	/// <returns>Clock value in seconds.</returns>
	public static double Clock() => LuauNative.lua_clock();

	/// <summary>
	/// Helper for registration of global libraries (<c>luaL_register</c>).
	/// </summary>
	/// <remarks>
	/// When <paramref name="libraryName"/> is not <see langword="null"/>, the function locates or creates a table with that name.
	/// <para>
	/// Locating the table is made by:
	/// </para>
	/// <list type="bullet">
	/// <item><description>Fetching or creating a <c>_LOADED</c> table in the registry table</description></item>
	/// <item><description>
	/// Looking up <paramref name="libraryName"/> value in that table and reusing that value if it is already a table (preserving the existing
	/// keys)
	/// </description></item>
	/// <item><description>
	/// Otherwise, <paramref name="libraryName"/> table is located or created in the globals table. In this case,
	/// <paramref name="libraryName"/> can be a dot-separated path like <c>"a.b.c"</c>. If any component of the dot-separated path exists, but is
	/// not a table, <c>"name conflict for module '{libraryName}'"</c> error is thrown
	/// </description></item>
	/// <item><description>
	/// The resulting table is stored to <c>_LOADED</c> table under the <paramref name="libraryName"/> key
	/// </description></item>
	/// </list>
	/// <para>
	/// When <paramref name="libraryName"/> is <see langword="null"/>, target table for the assignment is expected to be on top of the stack.
	/// </para>
	/// <para>
	/// Names are used as function debug names. Function keeps the table it was assigning to on top of the stack.
	/// </para>
	/// </remarks>
	/// <param name="libraryName">Name of the library.</param>
	/// <param name="functions">Functions to register.</param>
	public void Register(string? libraryName, params ReadOnlySpan<LuaRegister> functions)
	{
		Check(LuauNative.luauthingy_findlibrary(L, libraryName));

		foreach (LuaRegister entry in functions)
		{
			PushCFunction(entry.Function, entry.Name);
			SetField(-2, entry.Name);
		}
	}

	/// <summary>
	/// Assigns a function to a global variable, combining <see cref="PushCFunction"/> and <see cref="SetGlobal"/>.
	/// </summary>
	/// <param name="name">Name of the global, also used as the function debug name.</param>
	/// <param name="function">Function to register.</param>
	public void Register(string name, LuaFunction function)
	{
		PushCFunction(function, name);
		SetGlobal(name);
	}

	/// <summary>
	/// Retrieves a (possibly nested) table inside the table at the index using a dot-separated path (<c>luaL_findtable</c>).
	/// </summary>
	/// <remarks>
	/// If at any point the key for the component of the path is missing, a new empty table is created and assigned to that key. If a new table is
	/// created, for tables before the last path segment 1 item is reserved, otherwise <paramref name="sizeHint"/> items are reserved.
	/// <para>
	/// Note that the key lookups are performed with rawget, the assignment of new tables is performed as usual with support for
	/// <c>__newindex</c> metamethod.
	/// </para>
	/// <para>
	/// Function might throw an error on attempt to assign a new table to a read-only table.
	/// </para>
	/// </remarks>
	/// <param name="index">Stack index.</param>
	/// <param name="path">Dot-separated path.</param>
	/// <param name="sizeHint">Number of items to reserve in the last table of the path.</param>
	/// <returns>
	/// If the component of the path is not a table, the part of the path where this has occurred is returned with stack unmodified. On success,
	/// return value is <see langword="null"/> and the stack contains the table for the last component of the path.
	/// </returns>
	public string? FindTable(int index, string path, int sizeHint = 0)
	{
		using NativeArena arena = new();
		byte* result;
		Check(LuauNative.luauthingy_findtable(L, index, arena.String(path), sizeHint, &result));
		return ToString(result);
	}

	/// <summary>
	/// Initializes all the libraries (<c>luaL_openlibs</c>).
	/// </summary>
	public void OpenLibs() => Check(LuauNative.luauthingy_openlibs(L));

	/// <summary>
	/// Initializes the set of global functions (<c>luaopen_base</c>) and places the table with them on top of the stack.
	/// </summary>
	public void OpenBase() => OpenLibrary(Library.Base);

	/// <summary>
	/// Initializes the coroutine library (<c>luaopen_coroutine</c>) and places the table with the library functions on top of the stack.
	/// </summary>
	public void OpenCoroutine() => OpenLibrary(Library.Coroutine);

	/// <summary>
	/// Initializes the table library (<c>luaopen_table</c>) and places the table with the library functions on top of the stack.
	/// </summary>
	public void OpenTable() => OpenLibrary(Library.Table);

	/// <summary>
	/// Initializes the os library (<c>luaopen_os</c>) and places the table with the library functions on top of the stack.
	/// </summary>
	public void OpenOs() => OpenLibrary(Library.Os);

	/// <summary>
	/// Initializes the string library (<c>luaopen_string</c>) and places the table with the library functions on top of the stack.
	/// </summary>
	public void OpenString() => OpenLibrary(Library.String);

	/// <summary>
	/// Initializes the bit32 library (<c>luaopen_bit32</c>) and places the table with the library functions on top of the stack.
	/// </summary>
	public void OpenBit32() => OpenLibrary(Library.Bit32);

	/// <summary>
	/// Initializes the buffer library (<c>luaopen_buffer</c>) and places the table with the library functions on top of the stack.
	/// </summary>
	public void OpenBuffer() => OpenLibrary(Library.Buffer);

	/// <summary>
	/// Initializes the utf8 library (<c>luaopen_utf8</c>) and places the table with the library functions on top of the stack.
	/// </summary>
	public void OpenUtf8() => OpenLibrary(Library.Utf8);

	/// <summary>
	/// Initializes the class library (<c>luaopen_class</c>, experimental) and places the table with the library functions on top of the stack.
	/// </summary>
	public void OpenClass() => OpenLibrary(Library.Class);

	/// <summary>
	/// Initializes the math library (<c>luaopen_math</c>) and places the table with the library functions on top of the stack.
	/// </summary>
	public void OpenMath() => OpenLibrary(Library.Math);

	/// <summary>
	/// Initializes the debug library (<c>luaopen_debug</c>) and places the table with the library functions on top of the stack.
	/// </summary>
	public void OpenDebug() => OpenLibrary(Library.Debug);

	/// <summary>
	/// Initializes the vector library (<c>luaopen_vector</c>) and places the table with the library functions on top of the stack.
	/// </summary>
	public void OpenVector() => OpenLibrary(Library.Vector);

	private void OpenLibrary(Library library) => Check(LuauNative.luauthingy_openlib(L, (int)library));
}
