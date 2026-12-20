using Xunit;

namespace LuauThingy.Analysis.Tests;

public sealed class AnalyzerTests
{
	private readonly Dictionary<string, string> _sources = [];
	private readonly List<string> _reads = [];

	private LuauAnalyzer Create(LuauMode mode = LuauMode.Strict, LuauLints lints = LuauLints.All) => new(new LuauAnalyzerOptions
	{
		ReadSource = module =>
		{
			_reads.Add(module);
			return _sources.GetValueOrDefault(module);
		},
		ResolveRequire = (_, path) => path.StartsWith("./", StringComparison.Ordinal) ? path[2..] : null,
		Mode = mode,
		Lints = lints,
	});

	[Fact]
	public void CleanScript()
	{
		_sources["main"] = "local function add(a: number, b: number): number\n\treturn a + b\nend\nprint(add(1, 2), string.upper('a'))\n";
		using LuauAnalyzer analyzer = Create();
		Assert.Empty(analyzer.Check("main"));
	}

	[Fact]
	public void TypeErrorHasPosition()
	{
		_sources["main"] = "print('ok')\nlocal value: number = 'text'\nprint(value)\n";
		using LuauAnalyzer analyzer = Create();
		LuauDiagnostic diagnostic = Assert.Single(analyzer.Check("main"));
		Assert.Equal("main", diagnostic.Module);
		Assert.Equal(LuauSeverity.Error, diagnostic.Severity);
		Assert.Equal("TypeMismatch", diagnostic.Code);
		Assert.Equal(new LuauPosition(2, 23), diagnostic.Start);
		Assert.Equal(new LuauPosition(2, 29), diagnostic.End);
		Assert.Contains("number", diagnostic.Message);
		Assert.Contains("string", diagnostic.Message);
		Assert.Equal($"main(2,23): TypeMismatch: {diagnostic.Message}", diagnostic.ToString());
	}

	[Fact]
	public void LintWarning()
	{
		_sources["main"] = "local unused = 1\n";
		using LuauAnalyzer analyzer = Create();
		LuauDiagnostic diagnostic = Assert.Single(analyzer.Check("main"));
		Assert.Equal(LuauSeverity.Warning, diagnostic.Severity);
		Assert.Equal(nameof(LuauLints.LocalUnused), diagnostic.Code);
		Assert.Equal(new LuauPosition(1, 7), diagnostic.Start);
		Assert.Equal(new LuauPosition(1, 13), diagnostic.End);
		Assert.Contains("unused", diagnostic.Message);
	}

	[Fact]
	public void LintsCanBeSelected()
	{
		_sources["main"] = "local unused = 1\nlocal a, a = 1, 2\nprint(a)\n";
		using LuauAnalyzer none = Create(lints: LuauLints.None);
		Assert.Empty(none.Check("main"));
		using LuauAnalyzer one = Create(lints: LuauLints.DuplicateLocal);
		Assert.Equal(nameof(LuauLints.DuplicateLocal), Assert.Single(one.Check("main")).Code);
	}

	[Fact]
	public void SyntaxError()
	{
		_sources["main"] = "local x =\n";
		using LuauAnalyzer analyzer = Create();

		for (int i = 0; i < 2; i++)
		{
			LuauDiagnostic diagnostic = analyzer.Check("main")[0];
			Assert.Equal("SyntaxError", diagnostic.Code);
			Assert.Equal(LuauSeverity.Error, diagnostic.Severity);
			Assert.Equal(2, diagnostic.Start.Line);
			Assert.Contains("Expected", diagnostic.Message);
		}
	}

	[Fact]
	public void RequireAcrossModules()
	{
		_sources["library"] = "return { double = function(x: number): number return x * 2 end }\n";
		_sources["main"] = "local library = require('./library')\nprint(library.double('text'))\n";
		using LuauAnalyzer analyzer = Create();
		LuauDiagnostic diagnostic = Assert.Single(analyzer.Check("main"));
		Assert.Equal("main", diagnostic.Module);
		Assert.Equal(2, diagnostic.Start.Line);
		Assert.Equal(["main", "library"], _reads);
	}

	[Fact]
	public void ErrorsOfRequiredModulesAreAlwaysReported()
	{
		_sources["library"] = "local value: number = 'text'\nreturn value\n";
		_sources["main"] = "print(require('./library'))\n";
		using LuauAnalyzer analyzer = Create();
		Assert.Equal("library", Assert.Single(analyzer.Check("library")).Module);
		Assert.Equal("library", Assert.Single(analyzer.Check("main")).Module);
		Assert.Equal("library", Assert.Single(analyzer.Check("main")).Module);
	}

	[Fact]
	public void CyclicRequire()
	{
		_sources["a"] = "local b = require('./b')\nreturn { b = b }\n";
		_sources["b"] = "local a = require('./a')\nreturn { a = a }\n";
		using LuauAnalyzer analyzer = Create();
		Assert.Contains(analyzer.Check("a"), diagnostic => diagnostic.Code == "ModuleHasCyclicDependency");
	}

	[Theory]
	[InlineData("./missing")]
	[InlineData("unresolved")]
	public void MissingRequiredModule(string path)
	{
		_sources["main"] = $"print(require('{path}'))\n";
		using LuauAnalyzer analyzer = Create();
		LuauDiagnostic diagnostic = Assert.Single(analyzer.Check("main"));
		Assert.Equal("UnknownRequire", diagnostic.Code);
		Assert.Equal(1, diagnostic.Start.Line);
	}

	[Fact]
	public void MissingModule()
	{
		using LuauAnalyzer analyzer = Create();
		Assert.Equal("main", Assert.Throws<FileNotFoundException>(() => analyzer.Check("main")).FileName);
		_sources["main"] = "print(1)\n";
		Assert.Empty(analyzer.Check("main"));
		_sources.Clear();
		analyzer.MarkDirty("main");
		Assert.Throws<FileNotFoundException>(() => analyzer.Check("main"));
	}

	[Fact]
	public void Definitions()
	{
		_sources["main"] = "local id: number = spawnEnemy('slime')\nprint(id)\n";
		using LuauAnalyzer analyzer = Create();
		Assert.Contains(analyzer.Check("main"), diagnostic => diagnostic.Code == "UnknownSymbol");
		analyzer.AddDefinitions("declare function spawnEnemy(name: string): number");
		Assert.Empty(analyzer.Check("main"));
		_sources["main"] = "print(spawnEnemy(5))\n";
		analyzer.MarkDirty("main");
		Assert.Equal("TypeMismatch", Assert.Single(analyzer.Check("main")).Code);
	}

	[Fact]
	public void DefinitionsOfTypes()
	{
		_sources["main"] = "local enemy: Enemy = createEnemy()\nenemy:Damage(5)\nprint(enemy.Health, target)\n";
		using LuauAnalyzer analyzer = Create();
		analyzer.AddDefinitions("declare extern type Enemy with\n\tHealth: number\n\tfunction Damage(self, amount: number): ()\nend\ndeclare function createEnemy(): Enemy\n", "enemy.d.luau");
		analyzer.AddDefinitions("declare target: Enemy\n", "target.d.luau");
		Assert.Empty(analyzer.Check("main"));
		_sources["main"] = "createEnemy():Damage('text')\n";
		analyzer.MarkDirty("main");
		Assert.Single(analyzer.Check("main"));
	}

	[Theory]
	[InlineData("declare function", "SyntaxError")]
	[InlineData("declare value: Missing", "UnknownSymbol")]
	public void InvalidDefinitions(string source, string code)
	{
		_sources["main"] = "print(1)\n";
		using LuauAnalyzer analyzer = Create();
		LuauDiagnostic diagnostic = Assert.Throws<LuauAnalysisException>(() => analyzer.AddDefinitions(source, "host.d.luau")).Diagnostics[0];
		Assert.Equal(code, diagnostic.Code);
		Assert.Equal("host.d.luau", diagnostic.Module);
		Assert.Empty(analyzer.Check("main"));
	}

	[Fact]
	public void RecheckAfterMarkingDirty()
	{
		_sources["library"] = "return 1\n";
		_sources["main"] = "local value: number = require('./library')\nprint(value)\n";
		using LuauAnalyzer analyzer = Create();
		Assert.Empty(analyzer.Check("main"));
		_sources["library"] = "return 'text'\n";
		Assert.Empty(analyzer.Check("main"));
		Assert.Equal(["main", "library"], _reads);
		analyzer.MarkDirty("library");
		Assert.Equal("main", Assert.Single(analyzer.Check("main")).Module);
		_sources["library"] = "return 2\n";
		analyzer.MarkDirty("library");
		Assert.Empty(analyzer.Check("main"));
		analyzer.MarkDirty("never checked");
	}

	[Fact]
	public void Modes()
	{
		_sources["main"] = "local value: number = 'text'\nprint(value)\n";
		using LuauAnalyzer none = Create(LuauMode.NoCheck);
		Assert.Empty(none.Check("main"));
		using LuauAnalyzer strict = Create(LuauMode.Strict);
		Assert.Single(strict.Check("main"));
		_sources["main"] = "--!strict\n" + _sources["main"];
		none.MarkDirty("main");
		Assert.Single(none.Check("main"));
		_sources["main"] = "math.abs('text')\n";
		using LuauAnalyzer nonstrict = Create(LuauMode.Nonstrict);
		Assert.Single(nonstrict.Check("main"));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void CallbackExceptions(bool whenResolving)
	{
		InvalidOperationException expected = new("callback");
		bool fail = true;
		using LuauAnalyzer analyzer = new(new LuauAnalyzerOptions
		{
			ReadSource = module => fail && !whenResolving && module == "library"
				? throw expected
				: module == "main" ? "local value: number = require('library')\nprint(value)\n" : "return 1\n",
			ResolveRequire = (_, path) => fail && whenResolving ? throw expected : path,
			Mode = LuauMode.Strict,
		});

		Assert.Same(expected, Assert.Throws<InvalidOperationException>(() => analyzer.Check("main")));
		Assert.Same(expected, Assert.Throws<InvalidOperationException>(() => analyzer.Check("main")));
		fail = false;
		Assert.Empty(analyzer.Check("main"));
	}

	[Fact]
	public void UseInsideCallbackThrows()
	{
		LuauAnalyzer? analyzer = null;
		analyzer = new LuauAnalyzer(new LuauAnalyzerOptions
		{
			ReadSource = module =>
			{
				Assert.Throws<InvalidOperationException>(() => analyzer!.Check(module));
				Assert.Throws<InvalidOperationException>(() => analyzer!.Dispose());
				return "print(1)\n";
			},
		});
		Assert.Empty(analyzer.Check("main"));
		analyzer.Dispose();
		analyzer.Dispose();
		Assert.Throws<ObjectDisposedException>(() => analyzer.Check("main"));
	}

	[Fact]
	public void UserDefinedTypeFunctions()
	{
		_sources["main"] = "type function fail(t)\n\terror('from type function')\nend\nlocal value: fail<number> = 1\nprint(value)\n";
		using LuauAnalyzer analyzer = Create();
		Assert.Contains(analyzer.Check("main"), diagnostic => diagnostic.Message.Contains("from type function"));
	}

	[Fact]
	public void UnicodeText()
	{
		_sources["módulo"] = "local x: 'é日本' = 'a'\nprint(x)\n";
		using LuauAnalyzer analyzer = Create();
		LuauDiagnostic diagnostic = Assert.Single(analyzer.Check("módulo"));
		Assert.Equal("módulo", diagnostic.Module);
		Assert.Contains("é日本", diagnostic.Message);
	}

	[Fact]
	public void LimitsOfLuau()
	{
		_sources["groups"] = "print(" + new string('(', 5000) + "1" + new string(')', 5000) + ")\n";
		_sources["tables"] = "local x = " + string.Concat(Enumerable.Repeat("{a=", 500)) + "1" + new string('}', 500) + "\nprint(x)\n";
		_sources["main"] = "print(1)\n";
		using LuauAnalyzer analyzer = Create();
		Assert.Contains(analyzer.Check("groups"), diagnostic => diagnostic.Code == "SyntaxError");
		Assert.Contains("limit", Assert.Throws<LuauAnalysisException>(() => analyzer.Check("tables")).Message);
		Assert.Empty(analyzer.Check("main"));
	}

	[Fact]
	public void SeveralAnalyzersInParallel()
	{
		Parallel.For(0, 16, i =>
		{
			using LuauAnalyzer analyzer = new(new LuauAnalyzerOptions
			{
				ReadSource = module => $"local value: {(i % 2 == 0 ? "number" : "string")} = 1\nprint(value)\n",
				Mode = LuauMode.Strict,
			});
			Assert.Equal(i % 2, analyzer.Check("main").Count);
		});
	}

	[Fact]
	public void InvalidArguments()
	{
		Assert.Throws<ArgumentNullException>(() => new LuauAnalyzer(null!));
		Assert.Throws<ArgumentNullException>(() => new LuauAnalyzer(new LuauAnalyzerOptions { ReadSource = null! }));
		Assert.Throws<ArgumentOutOfRangeException>(() => Create((LuauMode)7));
	}
}
