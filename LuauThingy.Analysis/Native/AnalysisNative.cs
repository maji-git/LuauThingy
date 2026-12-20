using System.Runtime.InteropServices;
using System.Text;

namespace LuauThingy.Analysis.Native;

internal enum AnalysisStatus
{
	Ok,
	Failed,
	ModuleNotFound,
	CallbackFailed,
	InvalidDefinitions,
}

internal enum CallbackResult
{
	None,
	Found,
	Failed,
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct NativeText
{
	public byte* Data;
	public nuint Size;

	public override readonly string ToString() => Encoding.UTF8.GetString(Data, (int)Size);
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeDiagnostic
{
	public NativeText Module;
	public NativeText Code;
	public NativeText Message;
	public int BeginLine;
	public int BeginColumn;
	public int EndLine;
	public int EndColumn;
	public int IsError;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct NativeReport
{
	public NativeDiagnostic* Diagnostics;
	public nuint Count;
	public NativeText Message;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct NativeOptions
{
	public delegate* unmanaged<nint, byte*, nuint, nint, int> ReadSource;
	public delegate* unmanaged<nint, byte*, nuint, byte*, nuint, nint, int> ResolveRequire;
	public nint Context;
	public ulong Lints;
	public int Mode;
}

internal static unsafe partial class AnalysisNative
{
	private const string LibraryName = "luau_analysis";

	[LibraryImport(LibraryName)]
	public static partial nint luauanalysis_create(NativeOptions* options);

	[LibraryImport(LibraryName)]
	public static partial void luauanalysis_destroy(nint analyzer);

	[LibraryImport(LibraryName)]
	public static partial AnalysisStatus luauanalysis_check(nint analyzer, byte* name, nuint nameSize, NativeReport* report);

	[LibraryImport(LibraryName)]
	public static partial AnalysisStatus luauanalysis_adddefinitions(nint analyzer, byte* name, nuint nameSize, byte* source, nuint sourceSize, NativeReport* report);

	[LibraryImport(LibraryName)]
	public static partial AnalysisStatus luauanalysis_markdirty(nint analyzer, byte* name, nuint nameSize, NativeReport* report);

	[LibraryImport(LibraryName)]
	public static partial CallbackResult luauanalysis_setresult(nint result, byte* data, nuint size);
}
