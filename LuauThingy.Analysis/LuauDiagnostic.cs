using LuauThingy.Analysis.Native;

namespace LuauThingy.Analysis;

/// <summary>
/// How serious a <see cref="LuauDiagnostic"/> is.
/// </summary>
public enum LuauSeverity
{
	/// <summary>A lint warning.</summary>
	Warning,

	/// <summary>A syntax or type error.</summary>
	Error,
}

/// <summary>
/// A position in the source of a module.
/// </summary>
/// <param name="Line">The line, starting at 1.</param>
/// <param name="Column">The column, starting at 1 and counted in UTF-8 bytes.</param>
public readonly record struct LuauPosition(int Line, int Column)
{
	/// <summary>Returns the position as <c>line,column</c>.</summary>
	public override string ToString() => $"{Line},{Column}";
}

/// <summary>
/// An error or warning found by a <see cref="LuauAnalyzer"/>.
/// </summary>
/// <param name="Module">Name of the module the diagnostic is about.</param>
/// <param name="Start">Where the reported code starts.</param>
/// <param name="End">Where the reported code ends, exclusive.</param>
/// <param name="Severity">How serious the diagnostic is.</param>
/// <param name="Code">
/// Name of the kind of diagnostic: <c>SyntaxError</c>, the name Luau gives to a type error such as <c>TypeMismatch</c>, or the name of a
/// lint from <see cref="LuauLints"/>. The names of type errors can change between versions of Luau.
/// </param>
/// <param name="Message">Description of the problem.</param>
public sealed record LuauDiagnostic(string Module, LuauPosition Start, LuauPosition End, LuauSeverity Severity, string Code, string Message)
{
	internal LuauDiagnostic(in NativeDiagnostic diagnostic)
		: this(
			diagnostic.Module.ToString(),
			new LuauPosition(diagnostic.BeginLine, diagnostic.BeginColumn),
			new LuauPosition(diagnostic.EndLine, diagnostic.EndColumn),
			diagnostic.IsError != 0 ? LuauSeverity.Error : LuauSeverity.Warning,
			diagnostic.Code.ToString(),
			diagnostic.Message.ToString())
	{
	}

	/// <summary>Returns the diagnostic as <c>module(line,column): code: message</c>.</summary>
	public override string ToString() => $"{Module}({Start}): {Code}: {Message}";
}
