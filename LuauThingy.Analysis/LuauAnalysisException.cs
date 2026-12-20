namespace LuauThingy.Analysis;

/// <summary>
/// The analysis could not be performed.
/// </summary>
/// <remarks>
/// Problems found in the analyzed modules are not exceptions, they are returned by <see cref="LuauAnalyzer.Check"/>.
/// </remarks>
public sealed class LuauAnalysisException : Exception
{
	internal LuauAnalysisException(string message, IReadOnlyList<LuauDiagnostic>? diagnostics = null)
		: base(message)
	{
		Diagnostics = diagnostics ?? [];
	}

	/// <summary>The errors found in the definitions passed to <see cref="LuauAnalyzer.AddDefinitions"/>, otherwise empty.</summary>
	public IReadOnlyList<LuauDiagnostic> Diagnostics { get; }
}
