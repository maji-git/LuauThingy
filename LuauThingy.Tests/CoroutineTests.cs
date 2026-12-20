using Xunit;

namespace LuauThingy.Tests;

public sealed class CoroutineTests
{
	[Fact]
	public void YieldAndResume()
	{
		using LuaState lua = new();
		lua.Register("wait", static state => LuaState.FromIntPtr(state).Yield(1));
		LuaState thread = lua.NewThread();
		Assert.True(thread.LoadString("local a = wait(1) local b = wait(a + 1) return b * 2"));
		Assert.Equal(LuaStatus.Yield, thread.Resume(lua));
		Assert.Equal(1, thread.ToInteger(-1));
		Assert.Equal(LuaCoStatus.Suspended, lua.CoStatus(thread));
		thread.SetTop(0);
		thread.PushInteger(10);
		Assert.Equal(LuaStatus.Yield, thread.Resume(lua, 1));
		Assert.Equal(11, thread.ToInteger(-1));
		thread.SetTop(0);
		thread.PushInteger(4);
		Assert.Equal(LuaStatus.OK, thread.Resume(lua, 1));
		Assert.Equal(8, thread.ToInteger(-1));
		Assert.Equal(LuaStatus.OK, thread.Status());
	}

	[Fact]
	public void YieldOutsideCoroutineThrows()
	{
		using LuaState lua = new();
		lua.Register("wait", static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			Assert.False(inner.IsYieldable());
			return inner.Yield(0);
		});
		Assert.Contains("yield", Assert.Throws<LuaException>(() => lua.DoString("wait()")).Message);
	}

	[Fact]
	public void ResumeWithError()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		lua.Register("wait", static state => LuaState.FromIntPtr(state).Yield(0));
		LuaState thread = lua.NewThread();
		Assert.True(thread.LoadString("local ok, err = pcall(wait) return ok, err"));
		Assert.Equal(LuaStatus.Yield, thread.Resume());
		thread.PushString("late");
		Assert.Equal(LuaStatus.OK, thread.ResumeError());
		Assert.False(thread.ToBoolean(-2));
		Assert.Equal("late", thread.ToString(-1));
	}

	[Fact]
	public void ErrorKillsTheThreadUntilReset()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		LuaState thread = lua.NewThread();
		Assert.True(thread.LoadString("error('dead', 0)"));
		Assert.Equal(LuaStatus.ErrRun, thread.Resume(lua));
		Assert.Equal("dead", thread.ToString(-1));
		Assert.Equal(LuaCoStatus.FinishedWithError, lua.CoStatus(thread));
		Assert.False(thread.IsThreadReset());
		thread.ResetThread();
		Assert.True(thread.IsThreadReset());
		Assert.True(thread.LoadString("return 1"));
		Assert.Equal(LuaStatus.OK, thread.Resume(lua));
	}

	[Fact]
	public void YieldableCallContinues()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		lua.PushCClosureK(static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			inner.PushValue(1);
			return inner.CallYieldable(0, 1);
		}, "call", 0, static (state, status) =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			Assert.Equal(LuaStatus.OK, status);
			Assert.Equal(2, inner.GetTop());
			inner.PushInteger(inner.ToInteger(2) + 100);
			return 1;
		});
		lua.SetGlobal("call");

		LuaState thread = lua.NewThread();
		Assert.True(thread.LoadString("return call(function() return coroutine.yield(5) end)"));
		Assert.Equal(LuaStatus.Yield, thread.Resume(lua));
		Assert.Equal(5, thread.ToInteger(-1));
		thread.SetTop(0);
		thread.PushInteger(6);
		Assert.Equal(LuaStatus.OK, thread.Resume(lua, 1));
		Assert.Equal(106, thread.ToInteger(-1));

		lua.DoString("return call(function() return 1 end)");
		Assert.Equal(101, lua.ToInteger(-1));
	}

	[Fact]
	public void ProtectedYieldableCallReportsErrors()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		lua.PushCClosureK(static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			inner.PushValue(1);
			return inner.PCallYieldable(0, 1);
		}, "try", 0, static (state, status) =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			inner.PushInteger((int)status);
			inner.Insert(-2);
			return 2;
		});
		lua.SetGlobal("try");

		LuaState thread = lua.NewThread();
		Assert.True(thread.LoadString("return try(function() coroutine.yield() error('after', 0) end)"));
		Assert.Equal(LuaStatus.Yield, thread.Resume(lua));
		Assert.Equal(LuaStatus.OK, thread.Resume(lua));
		Assert.Equal((int)LuaStatus.ErrRun, thread.ToInteger(-2));
		Assert.Equal("after", thread.ToString(-1));

		lua.DoString("return try(function() error('now', 0) end)");
		Assert.Equal((int)LuaStatus.ErrRun, lua.ToInteger(-2));
		Assert.Equal("now", lua.ToString(-1));
	}

	[Fact]
	public void ContinuationErrorsPropagate()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		lua.PushCClosureK(
			static state => LuaState.FromIntPtr(state).CallYieldable(0, 0),
			"call",
			0,
			static (_, _) => throw new InvalidOperationException("in continuation"));
		lua.SetGlobal("call");
		lua.DoString("return select(2, pcall(call, function() end))");
		Assert.EndsWith("in continuation", lua.ToString(-1));

		LuaState thread = lua.NewThread();
		Assert.True(thread.LoadString("call(function() coroutine.yield() end)"));
		Assert.Equal(LuaStatus.Yield, thread.Resume(lua));
		Assert.Equal(LuaStatus.ErrRun, thread.Resume(lua));
		Assert.EndsWith("in continuation", thread.ToString(-1));
	}

	[Fact]
	public void YieldableCallRequiresContinuation()
	{
		using LuaState lua = new();
		Assert.Throws<InvalidOperationException>(() => lua.CallYieldable(0, 0));
		lua.Register("f", static state => LuaState.FromIntPtr(state).CallYieldable(0, 0));
		Assert.Contains("continuation", Assert.Throws<LuaException>(() => lua.DoString("f(function() end)")).Message);
	}

	[Fact]
	public void ThreadData()
	{
		using LuaState lua = new();
		LuaState thread = lua.NewThread();
		thread.SetThreadData(123);
		Assert.Equal(123, thread.GetThreadData());
		Assert.Equal(0, lua.GetThreadData());
	}
}
