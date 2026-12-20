using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using LuauThingy.Analysis.Native;

namespace LuauThingy.Analysis;

/// <summary>
/// Type checks and lints Luau modules.
/// </summary>
/// <remarks>
/// Checked modules are kept, so checking them again is fast. Call <see cref="MarkDirty"/> when the source of a module changes.
/// <para>An analyzer can only be used by one thread at a time. Different analyzers can be used at the same time.</para>
/// </remarks>
public sealed unsafe class LuauAnalyzer : IDisposable
{
	private readonly LuauAnalyzerOptions _options;
	private GCHandle _self;
	private nint _handle;
	private int _busy;
	private ExceptionDispatchInfo? _callbackException;

	/// <summary>
	/// Creates an analyzer that knows the built-in Luau globals.
	/// </summary>
	/// <param name="options">Settings of the analyzer.</param>
	/// <exception cref="LuauAnalysisException">The analyzer could not be created.</exception>
	public LuauAnalyzer(LuauAnalyzerOptions options)
	{
		ArgumentNullException.ThrowIfNull(options);
		ArgumentNullException.ThrowIfNull(options.ReadSource, nameof(options));

		if (!Enum.IsDefined(options.Mode))
			throw new ArgumentOutOfRangeException(nameof(options), options.Mode, "Unknown mode.");

		_options = options;
		_self = GCHandle.Alloc(this, GCHandleType.Weak);

		try
		{
			NativeOptions native = new()
			{
				ReadSource = &ReadSource,
				ResolveRequire = &ResolveRequire,
				Context = GCHandle.ToIntPtr(_self),
				Lints = (ulong)options.Lints,
				Mode = (int)options.Mode,
			};

			_handle = AnalysisNative.luauanalysis_create(&native);

			if (_handle == 0)
				throw new LuauAnalysisException("The analyzer could not be created.");
		}
		catch
		{
			_self.Free();
			throw;
		}
	}

	/// <summary>Frees the analyzer if it was not disposed.</summary>
	~LuauAnalyzer() => Free();

	private delegate AnalysisStatus Operation(nint analyzer, NativeReport* report);

	/// <summary>
	/// Checks a module and every module it requires.
	/// </summary>
	/// <param name="module">Name of the module, passed to <see cref="LuauAnalyzerOptions.ReadSource"/>.</param>
	/// <returns>
	/// The errors of the module and of the modules it requires, and the lint warnings of the module itself. Empty when there are no problems.
	/// </returns>
	/// <exception cref="FileNotFoundException">The module does not exist.</exception>
	/// <exception cref="LuauAnalysisException">Luau failed to analyze the module.</exception>
	/// <remarks>An exception thrown by a callback in <see cref="LuauAnalyzerOptions"/> is rethrown by this method.</remarks>
	public IReadOnlyList<LuauDiagnostic> Check(string module)
	{
		ArgumentNullException.ThrowIfNull(module);
		byte[] name = Encoding.UTF8.GetBytes(module);

		AnalysisStatus status = Run(
			(analyzer, report) =>
			{
				fixed (byte* nameData = name)
					return AnalysisNative.luauanalysis_check(analyzer, nameData, (nuint)name.Length, report);
			},
			out LuauDiagnostic[] diagnostics);

		return status == AnalysisStatus.ModuleNotFound
			? throw new FileNotFoundException($"The module '{module}' does not exist.", module)
			: diagnostics;
	}

	/// <summary>
	/// Adds the globals and types declared in a definition file, such as <c>declare function spawnEnemy(name: string): number</c>.
	/// </summary>
	/// <param name="source">Source of the definition file.</param>
	/// <param name="name">Name of the definition file, used as the module name of errors.</param>
	/// <exception cref="LuauAnalysisException">
	/// The definitions have errors, see <see cref="LuauAnalysisException.Diagnostics"/>. Nothing was added.
	/// </exception>
	/// <remarks>Every module is read and checked again the next time it is used.</remarks>
	public void AddDefinitions(string source, string name = "@definitions")
	{
		ArgumentNullException.ThrowIfNull(source);
		ArgumentNullException.ThrowIfNull(name);
		byte[] sourceBytes = Encoding.UTF8.GetBytes(source);
		byte[] nameBytes = Encoding.UTF8.GetBytes(name);

		AnalysisStatus status = Run(
			(analyzer, report) =>
			{
				fixed (byte* nameData = nameBytes, sourceData = sourceBytes)
				{
					return AnalysisNative.luauanalysis_adddefinitions(
						analyzer, nameData, (nuint)nameBytes.Length, sourceData, (nuint)sourceBytes.Length, report);
				}
			},
			out LuauDiagnostic[] diagnostics);

		if (status == AnalysisStatus.InvalidDefinitions)
		{
			throw new LuauAnalysisException(
				diagnostics.Length > 0 ? diagnostics[0].ToString() : $"The definitions in '{name}' are invalid.", diagnostics);
		}
	}

	/// <summary>
	/// Tells the analyzer that the source of a module has changed, so the module and the modules that require it are checked again the next
	/// time they are used.
	/// </summary>
	/// <param name="module">Name of the module. Nothing happens if it was never checked.</param>
	/// <remarks>
	/// When a missing module is created, mark the modules that require it, because they were checked without it.
	/// </remarks>
	public void MarkDirty(string module)
	{
		ArgumentNullException.ThrowIfNull(module);
		byte[] name = Encoding.UTF8.GetBytes(module);

		Run(
			(analyzer, report) =>
			{
				fixed (byte* nameData = name)
					return AnalysisNative.luauanalysis_markdirty(analyzer, nameData, (nuint)name.Length, report);
			},
			out _);
	}

	/// <summary>Frees the analyzer.</summary>
	/// <exception cref="InvalidOperationException">The analyzer is being used.</exception>
	public void Dispose()
	{
		Enter();
		Free();
		GC.SuppressFinalize(this);
		Volatile.Write(ref _busy, 0);
	}

	private void Enter()
	{
		if (Interlocked.Exchange(ref _busy, 1) != 0)
			throw new InvalidOperationException("The analyzer is already being used by another thread or by the callback that is running.");
	}

	private void Free()
	{
		if (_handle != 0)
		{
			AnalysisNative.luauanalysis_destroy(_handle);
			_handle = 0;
			_self.Free();
		}
	}

	private AnalysisStatus Run(Operation operation, out LuauDiagnostic[] diagnostics)
	{
		Enter();

		try
		{
			ObjectDisposedException.ThrowIf(_handle == 0, this);

			NativeReport report = default;
			AnalysisStatus status = operation(_handle, &report);

			if (status == AnalysisStatus.CallbackFailed)
				_callbackException?.Throw();

			if (status is AnalysisStatus.CallbackFailed or AnalysisStatus.Failed)
				throw new LuauAnalysisException(report.Message.Size > 0 ? report.Message.ToString() : "The analysis failed.");

			diagnostics = new LuauDiagnostic[(int)report.Count];

			for (int i = 0; i < diagnostics.Length; i++)
				diagnostics[i] = new LuauDiagnostic(report.Diagnostics[i]);

			return status;
		}
		finally
		{
			_callbackException = null;
			Volatile.Write(ref _busy, 0);
			GC.KeepAlive(this);
		}
	}

	private static CallbackResult Return(string? value, nint result)
	{
		if (value is null)
			return CallbackResult.None;

		byte[] bytes = Encoding.UTF8.GetBytes(value);

		fixed (byte* data = bytes)
			return AnalysisNative.luauanalysis_setresult(result, data, (nuint)bytes.Length);
	}

	[UnmanagedCallersOnly]
	private static int ReadSource(nint context, byte* name, nuint nameSize, nint result)
	{
		LuauAnalyzer analyzer = (LuauAnalyzer)GCHandle.FromIntPtr(context).Target!;

		try
		{
			return (int)Return(analyzer._options.ReadSource(Encoding.UTF8.GetString(name, (int)nameSize)), result);
		}
		catch (Exception exception)
		{
			analyzer._callbackException = ExceptionDispatchInfo.Capture(exception);
			return (int)CallbackResult.Failed;
		}
	}

	[UnmanagedCallersOnly]
	private static int ResolveRequire(nint context, byte* from, nuint fromSize, byte* path, nuint pathSize, nint result)
	{
		LuauAnalyzer analyzer = (LuauAnalyzer)GCHandle.FromIntPtr(context).Target!;

		try
		{
			string? module = analyzer._options.ResolveRequire?.Invoke(
				Encoding.UTF8.GetString(from, (int)fromSize), Encoding.UTF8.GetString(path, (int)pathSize));

			return (int)Return(module, result);
		}
		catch (Exception exception)
		{
			analyzer._callbackException = ExceptionDispatchInfo.Capture(exception);
			return (int)CallbackResult.Failed;
		}
	}
}
