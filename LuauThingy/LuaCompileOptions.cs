using System.Runtime.InteropServices;
using LuauThingy.Native;

namespace LuauThingy;

/// <summary>
/// Returns a type identifier for a global library member, represented in the C API as <c>lua_LibraryMemberTypeCallback</c>. Exceptions must
/// not leave the callback.
/// </summary>
/// <param name="library">Library name.</param>
/// <param name="member">Member name.</param>
/// <returns>A type identifier, values are defined by <c>enum LuauBytecodeType</c> in <c>Bytecode.h</c>.</returns>
public delegate int LuaLibraryMemberType(string library, string member);

/// <summary>
/// Sets up a value of a constant for a global library member, represented in the C API as <c>lua_LibraryMemberConstantCallback</c>.
/// Exceptions must not leave the callback.
/// </summary>
/// <param name="library">Library name.</param>
/// <param name="member">Member name.</param>
/// <param name="constant">Receiver of the constant value.</param>
public delegate void LuaLibraryMemberConstant(string library, string member, LuaCompileConstant constant);

/// <summary>
/// Receiver of a constant value inside of a <see cref="LuaLibraryMemberConstant"/> callback, represented in the C API as
/// <c>lua_CompileConstant</c>.
/// </summary>
public readonly unsafe ref struct LuaCompileConstant
{
	private readonly nint _constant;
	private readonly NativeArena _arena;

	internal LuaCompileConstant(nint constant, NativeArena arena)
	{
		_constant = constant;
		_arena = arena;
	}

	/// <summary>Sets the constant to <c>nil</c> (<c>luau_set_compile_constant_nil</c>).</summary>
	public void SetNil() => LuauNative.luau_set_compile_constant_nil(_constant);

	/// <summary>Sets the constant to a boolean (<c>luau_set_compile_constant_boolean</c>).</summary>
	/// <param name="b">Constant value.</param>
	public void SetBoolean(bool b) => LuauNative.luau_set_compile_constant_boolean(_constant, b ? 1 : 0);

	/// <summary>Sets the constant to a number (<c>luau_set_compile_constant_number</c>).</summary>
	/// <param name="n">Constant value.</param>
	public void SetNumber(double n) => LuauNative.luau_set_compile_constant_number(_constant, n);

	/// <summary>
	/// Sets the constant to a vector (<c>luau_set_compile_constant_vector</c>).
	/// </summary>
	/// <param name="x">The x component.</param>
	/// <param name="y">The y component.</param>
	/// <param name="z">The z component.</param>
	/// <param name="w">The w component, not visible to the VM runtime but can affect constant folding during compilation.</param>
	public void SetVector(float x, float y, float z, float w = 0) => LuauNative.luau_set_compile_constant_vector(_constant, x, y, z, w);

	/// <summary>
	/// Sets the constant to a vector with 64-bit components (<c>luau_set_compile_constant_vectord</c>).
	/// </summary>
	/// <param name="x">The x component.</param>
	/// <param name="y">The y component.</param>
	/// <param name="z">The z component.</param>
	/// <param name="w">The w component, not visible to the VM runtime but can affect constant folding during compilation.</param>
	public void SetVectorD(double x, double y, double z, double w = 0) => LuauNative.luau_set_compile_constant_vectord(_constant, x, y, z, w);

	/// <summary>Sets the constant to a string (<c>luau_set_compile_constant_string</c>).</summary>
	/// <param name="s">Constant value.</param>
	public void SetString(string s)
	{
		byte* data = _arena.String(s, out nuint length);
		LuauNative.luau_set_compile_constant_string(_constant, data, length);
	}
}

/// <summary>
/// Options for <see cref="LuaState.Compile(string, LuaCompileOptions?)"/>, represented in the C API as <c>lua_CompileOptions</c>.
/// </summary>
public sealed unsafe class LuaCompileOptions
{
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate int NativeLibraryMemberType(byte* library, byte* member);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate void NativeLibraryMemberConstant(byte* library, byte* member, nint constant);

	/// <summary>
	/// 0 - no optimization; 1 - baseline optimization level that doesn't prevent debuggability; 2 - includes optimizations that harm
	/// debuggability such as inlining. Default is 1.
	/// </summary>
	public int OptimizationLevel { get; set; } = 1;

	/// <summary>
	/// 0 - no debugging support; 1 - line info and function names only, sufficient for backtraces; 2 - full debug info with local and
	/// upvalue names, necessary for debugger. Default is 1.
	/// </summary>
	public int DebugLevel { get; set; } = 1;

	/// <summary>
	/// Type information is used to guide native code generation decisions. Information includes testable types for function arguments,
	/// locals, upvalues and some temporaries. 0 - generate for native modules; 1 - generate for all modules. Default is 0.
	/// </summary>
	public int TypeInfoLevel { get; set; }

	/// <summary>
	/// 0 - no code coverage support; 1 - statement coverage; 2 - statement and expression coverage (verbose). Default is 0.
	/// </summary>
	public int CoverageLevel { get; set; }

	/// <summary>
	/// Library of the alternative global builtin to construct vectors, in addition to default builtin <c>vector.create</c>.
	/// </summary>
	public string? VectorLib { get; set; }

	/// <summary>
	/// Name of the alternative global builtin to construct vectors, in addition to default builtin <c>vector.create</c>.
	/// </summary>
	public string? VectorCtor { get; set; }

	/// <summary>
	/// Alternative vector type name for type tables, in addition to default type <c>vector</c>.
	/// </summary>
	public string? VectorType { get; set; }

	/// <summary>
	/// Globals that are mutable; disables the import optimization for fields accessed through these.
	/// </summary>
	public IReadOnlyCollection<string>? MutableGlobals { get; set; }

	/// <summary>
	/// Userdata types that will be included in the type information.
	/// </summary>
	public IReadOnlyCollection<string>? UserDataTypes { get; set; }

	/// <summary>
	/// Globals which act as libraries and have members with known type and/or constant value. When an import of one of these libraries is
	/// accessed, <see cref="LibraryMemberType"/> and <see cref="LibraryMemberConstant"/> will be called to receive that information.
	/// </summary>
	public IReadOnlyCollection<string>? LibrariesWithKnownMembers { get; set; }

	/// <summary>
	/// Callback providing the type of a member of <see cref="LibrariesWithKnownMembers"/>.
	/// </summary>
	public LuaLibraryMemberType? LibraryMemberType { get; set; }

	/// <summary>
	/// Callback providing the constant value of a member of <see cref="LibrariesWithKnownMembers"/>.
	/// </summary>
	public LuaLibraryMemberConstant? LibraryMemberConstant { get; set; }

	/// <summary>
	/// Library functions that should not be compiled into a built-in fastcall (<c>"name"</c>, <c>"lib.name"</c>).
	/// </summary>
	public IReadOnlyCollection<string>? DisabledBuiltins { get; set; }

	internal byte[] Compile(ReadOnlySpan<byte> source)
	{
		using NativeArena arena = new();

		NativeLibraryMemberType? memberType = null;
		NativeLibraryMemberConstant? memberConstant = null;

		if (LibraryMemberType is { } getType)
			memberType = (library, member) => getType(ToString(library), ToString(member));

		if (LibraryMemberConstant is { } getConstant)
			memberConstant = (library, member, constant) => getConstant(ToString(library), ToString(member), new LuaCompileConstant(constant, arena));

		NativeCompileOptions options = new()
		{
			OptimizationLevel = OptimizationLevel,
			DebugLevel = DebugLevel,
			TypeInfoLevel = TypeInfoLevel,
			CoverageLevel = CoverageLevel,
			VectorLib = arena.String(VectorLib),
			VectorCtor = arena.String(VectorCtor),
			VectorType = arena.String(VectorType),
			MutableGlobals = arena.StringArray(MutableGlobals),
			UserDataTypes = arena.StringArray(UserDataTypes),
			LibrariesWithKnownMembers = arena.StringArray(LibrariesWithKnownMembers),
			LibraryMemberType = memberType is null ? 0 : Marshal.GetFunctionPointerForDelegate(memberType),
			LibraryMemberConstant = memberConstant is null ? 0 : Marshal.GetFunctionPointerForDelegate(memberConstant),
			DisabledBuiltins = arena.StringArray(DisabledBuiltins),
		};

		nuint size;
		byte* bytecode;

		fixed (byte* data = source)
			bytecode = LuauNative.luau_compile(data, (nuint)source.Length, &options, &size);

		GC.KeepAlive(memberType);
		GC.KeepAlive(memberConstant);

		if (bytecode is null)
			throw new OutOfMemoryException("Luau failed to allocate memory for the bytecode.");

		try
		{
			return new ReadOnlySpan<byte>(bytecode, checked((int)size)).ToArray();
		}
		finally
		{
			LuauNative.luauthingy_free((nint)bytecode);
		}
	}

	private static string ToString(byte* value) => Marshal.PtrToStringUTF8((nint)value)!;
}
