using System.Text;
using LuauThingy.Native;

namespace LuauThingy;

public sealed unsafe partial class LuaState
{
	private static readonly LuaCompileOptions _defaultCompileOptions = new();

	/// <summary>
	/// Returns <see langword="true"/> if Luau code generator is supported (<c>luau_codegen_supported</c>).
	/// </summary>
	public static bool IsCodeGenSupported => LuauNative.luau_codegen_supported() != 0;

	/// <summary>
	/// Compile source to bytecode (<c>luau_compile</c>).
	/// </summary>
	/// <remarks>
	/// When source compilation fails, the resulting bytecode contains the encoded error, which is reported by <see cref="Load"/>.
	/// </remarks>
	/// <param name="source">Luau source code.</param>
	/// <param name="options">Compilation options, defaults are used when <see langword="null"/>.</param>
	/// <returns>Luau bytecode.</returns>
	public static byte[] Compile(string source, LuaCompileOptions? options = null) => Compile(Encoding.UTF8.GetBytes(source), options);

	/// <inheritdoc cref="Compile(string, LuaCompileOptions?)"/>
	/// <param name="source">Luau source code in UTF-8.</param>
	/// <param name="options">Compilation options, defaults are used when <see langword="null"/>.</param>
	public static byte[] Compile(ReadOnlySpan<byte> source, LuaCompileOptions? options = null) =>
		(options ?? _defaultCompileOptions).Compile(source);

	/// <summary>
	/// Load bytecode into the VM (<c>luau_load</c>).
	/// </summary>
	/// <remarks>
	/// When <paramref name="env"/> is 0, the current thread's global table is used. When <paramref name="env"/> is not 0, it must be a stack
	/// index to a table object to use as the global table.
	/// <para>
	/// See the documentation for <see cref="Call"/>/<see cref="PCall"/> on how to run the resulting closure.
	/// </para>
	/// </remarks>
	/// <param name="chunkName">
	/// A name to associate with the bytecode functions being loaded. Use a <c>=</c> prefix for a name that should be displayed verbatim.
	/// </param>
	/// <param name="bytecode">The bytecode. Must come from a trusted source, as Luau does not validate it.</param>
	/// <param name="env">Environment table to associate with loaded functions and to use when resolving imports.</param>
	/// <returns>
	/// On success, returns <see langword="true"/> and places the top closure of the bytecode on the stack. On failure, returns
	/// <see langword="false"/> and places a string with an error message on the stack.
	/// </returns>
	public bool Load(string chunkName, ReadOnlySpan<byte> bytecode, int env = 0)
	{
		fixed (byte* data = bytecode)
			return LuauNative.luau_load(L, chunkName, data, (nuint)bytecode.Length, env) == 0;
	}

	/// <summary>
	/// Returns the same result as <see cref="Load"/>, but every function other than the main one is built on its first access
	/// (<c>luau_loadlazy</c>). Thus, memory is saved on functions that never run.
	/// </summary>
	/// <remarks>
	/// The bindings keep a copy of the bytecode until no unbuilt function of the chunk is left.
	/// </remarks>
	/// <inheritdoc cref="Load"/>
	public bool LoadLazy(string chunkName, ReadOnlySpan<byte> bytecode, int env = 0)
	{
		fixed (byte* data = bytecode)
			return LuauNative.luauthingy_loadlazy(L, chunkName, data, (nuint)bytecode.Length, env) == 0;
	}

	/// <summary>
	/// Compiles and loads source code, combining <see cref="Compile(string, LuaCompileOptions?)"/> and <see cref="Load"/>.
	/// </summary>
	/// <param name="source">Luau source code.</param>
	/// <param name="chunkName">A name to associate with the functions being loaded.</param>
	/// <param name="options">Compilation options, defaults are used when <see langword="null"/>.</param>
	/// <returns>Same as for <see cref="Load"/>.</returns>
	public bool LoadString(string source, string chunkName = "=(load)", LuaCompileOptions? options = null) =>
		Load(chunkName, Compile(source, options));

	/// <summary>
	/// Compiles, loads and calls source code, placing all results on the stack.
	/// </summary>
	/// <param name="source">Luau source code.</param>
	/// <param name="chunkName">A name to associate with the functions being loaded.</param>
	/// <param name="options">Compilation options, defaults are used when <see langword="null"/>.</param>
	/// <exception cref="LuaException">The source code failed to compile or has thrown an error.</exception>
	public void DoString(string source, string chunkName = "=(load)", LuaCompileOptions? options = null)
	{
		if (!LoadString(source, chunkName, options))
			Throw(_state, LuaStatus.ErrSyntax);

		Call(0, LUA_MULTRET);
	}

	/// <summary>
	/// Create an instance of Luau code generator for the VM (<c>luau_codegen_create</c>).
	/// </summary>
	/// <remarks>
	/// You must check that this feature is supported using <see cref="IsCodeGenSupported"/>.
	/// </remarks>
	public void CodeGenCreate() => LuauNative.luau_codegen_create(L);

	/// <summary>
	/// Build target function and all inner functions into native code (<c>luau_codegen_compile</c>).
	/// </summary>
	/// <param name="index">Stack index of a Luau function.</param>
	public void CodeGenCompile(int index) => LuauNative.luau_codegen_compile(L, index);
}
