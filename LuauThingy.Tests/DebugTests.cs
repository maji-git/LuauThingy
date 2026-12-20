using Xunit;

namespace LuauThingy.Tests;

public sealed class DebugTests
{
	private static readonly LuaCompileOptions _options = new() { OptimizationLevel = 0, DebugLevel = 2, CoverageLevel = 2 };

	[Fact]
	public void FunctionInfo()
	{
		using LuaState lua = new();
		Assert.True(lua.LoadString("\nreturn function(a, b, ...) return a end", "=source"));
		Assert.True(lua.GetInfo(-1, "sluanp", out LuaDebug main));
		Assert.Equal("source", main.ShortSource);
		Assert.Equal("=source", main.Source);
		Assert.Equal("Lua", main.What);
		lua.Call(0, 1);
		Assert.True(lua.GetInfo(-1, "slaf", out LuaDebug info));
		Assert.Equal("Lua", info.What);
		Assert.Equal(2, info.LineDefined);
		Assert.Equal(2, info.ParameterCount);
		Assert.True(info.IsVararg);
		Assert.Equal(2, lua.GetTop());
		Assert.False(lua.GetInfo(50, "s", out _));
	}

	[Fact]
	public void LocalsArgumentsAndUpvalues()
	{
		using LuaState lua = new();
		lua.Register("inspect", static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			Assert.Equal(3, inner.StackDepth());
			Assert.True(inner.GetArgument(1, 1));
			Assert.Equal(10, inner.ToInteger(-1));
			Assert.Equal("a", inner.GetLocal(1, 1));
			Assert.Equal("b", inner.GetLocal(1, 2));
			Assert.Equal(20, inner.ToInteger(-1));
			Assert.Null(inner.GetLocal(1, 9));
			inner.PushInteger(30);
			Assert.Equal("b", inner.SetLocal(1, 2));
			Assert.True(inner.GetInfo(1, "nl", out LuaDebug info));
			Assert.Equal("f", info.Name);
			Assert.Equal(2, info.CurrentLine);
			return 0;
		});
		Assert.True(lua.LoadString("""
			local up = 1 local function f(a) local b = 20
			inspect() return b + up end
			local result = f(10) return result, f
			""", "=c", _options));
		lua.Call(0, 2);
		Assert.Equal(31, lua.ToInteger(-2));
		Assert.Equal("up", lua.GetUpvalue(-1, 1));
		lua.Pop();
		lua.PushInteger(5);
		Assert.Equal("up", lua.SetUpvalue(-2, 1));
		Assert.Equal("up", lua.GetUpvalue(-1, 1));
		Assert.Equal(5, lua.ToInteger(-1));
	}

	[Fact]
	public void BreakpointStopsAndResumes()
	{
		using LuaState lua = new();
		LuaState thread = lua.NewThread();
		Assert.True(thread.LoadString("local a = 1\na = a + 1\nreturn a", "=c", _options));
		Assert.Equal(2, thread.Breakpoint(-1, 2, true));
		int line = 0;
		lua.Callbacks.DebugBreak = (state, info) =>
		{
			LuaState inner = LuaState.FromIntPtr(state);

			if (line != 0)
				return;

			line = info.CurrentLine;
			inner.Break();
		};
		Assert.Equal(LuaStatus.Break, thread.Resume(lua));
		Assert.True(thread.AtBreakpoint());
		Assert.Equal(2, line);

		int hookLine = 0;
		thread.CallHook((_, info) =>
		{
			hookLine = info.CurrentLine;
			Assert.Equal(44, info.UserData);
		}, 44);
		Assert.Equal(2, hookLine);
		Assert.Throws<InvalidOperationException>(() => lua.CallHook(static (_, _) => { }));

		Assert.Equal(LuaStatus.OK, thread.Resume(lua));
		Assert.Equal(2, thread.ToInteger(-1));
	}

	[Fact]
	public void SingleStepping()
	{
		using LuaState lua = new();
		int steps = 0;
		lua.Callbacks.DebugStep = (_, _) => steps++;
		lua.SingleStep(true);
		lua.DoString("local a = 1 a += 1 return a");
		lua.SingleStep(false);
		int counted = steps;
		Assert.True(counted > 0);
		lua.DoString("return 1");
		Assert.Equal(counted, steps);
	}

	[Fact]
	public void InterruptStopsInfiniteLoop()
	{
		using LuaState lua = new();
		int count = 0;
		lua.Callbacks.Interrupt = (_, gc) =>
		{
			if (gc < 0 && ++count > 100)
				throw new TimeoutException("too slow");
		};
		Assert.EndsWith("too slow", Assert.Throws<LuaException>(() => lua.DoString("while true do end")).Message);
		lua.Callbacks.Interrupt = null;
		Assert.Null(lua.Callbacks.Interrupt);
		lua.DoString("for i = 1, 1000 do end");
		Assert.Equal(101, count);
	}

	[Fact]
	public void InterruptCanYield()
	{
		using LuaState lua = new();
		LuaState thread = lua.NewThread();
		bool yielded = false;
		lua.Callbacks.Interrupt = (state, gc) =>
		{
			if (gc >= 0 || yielded)
				return;

			yielded = true;
			LuaState.FromIntPtr(state).Yield(0);
		};
		Assert.True(thread.LoadString("local n = 0 for i = 1, 10 do n += 1 end return n"));
		Assert.Equal(LuaStatus.Yield, thread.Resume(lua));
		Assert.Equal(LuaStatus.OK, thread.Resume(lua));
		Assert.Equal(10, thread.ToInteger(-1));
	}

	[Fact]
	public void ProtectedErrorAndThreadCallbacks()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		int errors = 0;
		List<bool> threads = [];
		lua.Callbacks.DebugProtectedError = _ => errors++;
		lua.Callbacks.UserThread = (parent, _) => threads.Add(parent != 0);
		LuaState thread = lua.NewThread();
		Assert.Equal([true], threads);
		Assert.True(thread.LoadString("pcall(error, 'x') pcall(error, 'y')"));
		Assert.Equal(LuaStatus.OK, thread.Resume(lua));
		Assert.Equal(2, errors);
		lua.SetTop(0);
		lua.GarbageCollector(LuaGC.Collect);
		Assert.Equal([true, false], threads);
		lua.Callbacks.UserData = 88;
		Assert.Equal(88, lua.Callbacks.UserData);
		lua.Callbacks.UserThread = null;
	}

	[Fact]
	public void AllocationCallbacks()
	{
		using LuaState lua = new();
		int allocated = 0, freed = 0;
		lua.Callbacks.OnAllocate = (_, _, _, _, _, _, _) => allocated++;
		lua.Callbacks.OnFree = (_, _) => freed++;
		lua.NewTable();
		Assert.True(allocated > 0);
		lua.Pop();
		lua.GarbageCollector(LuaGC.Collect);
		Assert.True(freed > 0);
	}

	[Fact]
	public void Coverage()
	{
		using LuaState lua = new();
		Assert.True(lua.LoadString("local function f()\nreturn 1\nend\nf()\nf()", "=c", _options));
		lua.PushValue(1);
		lua.Call(0, 0);
		Dictionary<string, int[]> hits = [];
		lua.GetCoverage(1, (function, _, _, lines) => hits[function ?? "main"] = lines.ToArray());
		Assert.Equal(2, hits["f"][2]);
		Assert.Equal(1, hits["main"][4]);
		Assert.Throws<InvalidOperationException>(() => lua.GetCoverage(1, static (_, _, _, _) => throw new InvalidOperationException()));
		lua.GetCounters(1, static (_, _) => { }, static (_, _, _) => { });
	}

	[Fact]
	public void Tracebacks()
	{
		using LuaState lua = new();
		lua.Register("trace", static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			inner.Traceback(inner, "message");
			Assert.Contains("c:1 function f", inner.DebugTrace());
			return 1;
		});
		lua.DoString("local function f() return (trace()) end return (f())", "=c", _options);
		Assert.StartsWith("message\n", lua.ToString(-1));
		Assert.Contains("c:1 function f", lua.ToString(-1));
	}
}
