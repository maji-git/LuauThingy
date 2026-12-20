namespace LuauThingy.Analysis;

/// <summary>
/// How strictly a module is type checked.
/// </summary>
/// <remarks>
/// A module can choose its own mode by starting with <c>--!nocheck</c>, <c>--!nonstrict</c> or <c>--!strict</c>.
/// </remarks>
public enum LuauMode
{
	/// <summary>The module is not type checked. Syntax errors and lint warnings are still reported.</summary>
	NoCheck,

	/// <summary>Only reports code that is likely to fail at runtime.</summary>
	Nonstrict,

	/// <summary>Types are inferred everywhere and every type error is reported.</summary>
	Strict,
}

/// <summary>
/// Reads the source of a module.
/// </summary>
/// <param name="module">Name of the module.</param>
/// <returns>The source, or <see langword="null"/> if the module does not exist.</returns>
public delegate string? LuauReadSource(string module);

/// <summary>
/// Finds the module that a call to <c>require</c> refers to.
/// </summary>
/// <param name="fromModule">Name of the module that contains the call.</param>
/// <param name="path">The string passed to <c>require</c>.</param>
/// <returns>
/// Name of the required module, which is then passed to <see cref="LuauAnalyzerOptions.ReadSource"/>, or <see langword="null"/> if there is
/// no such module.
/// </returns>
public delegate string? LuauResolveRequire(string fromModule, string path);

/// <summary>
/// Settings of a <see cref="LuauAnalyzer"/>.
/// </summary>
public sealed class LuauAnalyzerOptions
{
	/// <summary>
	/// Reads the source of a module. The source is not read again until the module is passed to <see cref="LuauAnalyzer.MarkDirty"/>.
	/// </summary>
	public required LuauReadSource ReadSource { get; init; }

	/// <summary>
	/// Finds the module that a call to <c>require</c> refers to. When <see langword="null"/>, every <c>require</c> is an error.
	/// </summary>
	/// <remarks>Only called when the argument of <c>require</c> is a string, modules given in any other way are unknown.</remarks>
	public LuauResolveRequire? ResolveRequire { get; init; }

	/// <summary>
	/// How strictly modules are checked when they do not choose a mode themselves. The default is <see cref="LuauMode.Nonstrict"/>.
	/// </summary>
	public LuauMode Mode { get; init; } = LuauMode.Nonstrict;

	/// <summary>The enabled lints. The default is <see cref="LuauLints.All"/>.</summary>
	public LuauLints Lints { get; init; } = LuauLints.All;
}
