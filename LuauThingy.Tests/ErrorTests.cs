using Xunit;

namespace LuauThingy.Tests;

public sealed class ErrorTests
{
	[Fact]
	public void ManagedExceptionsBecomeLuauErrors()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		lua.Register("fail", static _ => throw new InvalidOperationException("boom"));
		lua.DoString("return pcall(fail)");
		Assert.False(lua.ToBoolean(-2));
		Assert.EndsWith("boom", lua.ToString(-1));
		lua.SetTop(0);
		lua.DoString("return select(2, pcall(function() fail() end))", "=chunk");
		Assert.Equal("chunk:1: boom", lua.ToString(-1));
	}

	[Fact]
	public void ErrorObjectsSurviveManagedFrames()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		lua.Register("invoke", static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			inner.Call(0, 0);
			return 0;
		});
		lua.DoString("""
			local object = {}
			local ok, err = pcall(invoke, function() invoke(function() error(object) end) end)
			return not ok and err == object
			""");
		Assert.True(lua.ToBoolean(-1));
	}

	[Fact]
	public void SwallowedErrorIsNotReported()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		lua.Register("invoke", static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);

			try
			{
				inner.Call(0, 0);
			}
			catch (LuaException first)
			{
				Assert.Contains("first", first.Message);

				try
				{
					inner.Error("second");
				}
				catch (LuaException)
				{
				}

				throw;
			}

			return 0;
		});
		lua.DoString("return select(2, pcall(invoke, function() error('first', 0) end))");
		Assert.Equal("first", lua.ToString(-1));
	}

	[Fact]
	public void ErrorThrowsTheTopValue()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		lua.Register("raise", static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			inner.SetTop(1);
			return inner.Error();
		});
		lua.DoString("local t = {}; local ok, err = pcall(raise, t); return err == t");
		Assert.True(lua.ToBoolean(-1));
		lua.SetTop(0);
		lua.PushString("plain");
		LuaException exception = Assert.Throws<LuaException>(() => lua.Error());
		Assert.Equal("plain", exception.Message);
		Assert.Equal(0, lua.GetTop());
	}

	[Fact]
	public void ErrorFormatting()
	{
		using LuaState lua = new();
		lua.Register("raise", static state => LuaState.FromIntPtr(state).Error("100% %s {0}"));
		Assert.Equal("c:2: 100% %s {0}", Assert.Throws<LuaException>(() => lua.DoString("\nraise()", "=c")).Message);
		lua.Register("where", static state =>
		{
			LuaState.FromIntPtr(state).Where(1);
			return 1;
		});
		lua.DoString("return (where())", "=c");
		Assert.Equal("c:1: ", lua.ToString(-1));
	}

	[Fact]
	public void SyntaxErrors()
	{
		using LuaState lua = new();
		Assert.False(lua.LoadString("return +", "=bad"));
		Assert.StartsWith("bad:1:", lua.ToString(-1));
		LuaException exception = Assert.Throws<LuaException>(() => lua.DoString("x x", "=bad"));
		Assert.Equal(LuaStatus.ErrSyntax, exception.Status);
	}

	[Fact]
	public void RecursionThroughManagedFunctionsIsAnError()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		lua.Register("recurse", static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			inner.GetGlobal("recurse");
			inner.Call(0, 0);
			return 0;
		});
		Assert.Contains("stack overflow", Assert.Throws<LuaException>(() => lua.DoString("recurse()")).Message);
		Assert.Contains("stack overflow", Assert.Throws<LuaException>(() => lua.DoString("local function f() return f() + 1 end f()")).Message);
		lua.SetTop(0);
		lua.DoString("return 1");
		Assert.Equal(1, lua.ToInteger(-1));
	}

	[Fact]
	public void ErrorDuringMetamethod()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		lua.DoString("return setmetatable({}, { __index = function(_, k) error('no ' .. k, 0) end, __newindex = function() error('rw', 0) end })");
		Assert.Equal("no x", Assert.Throws<LuaException>(() => lua.GetField(1, "x")).Message);
		Assert.Equal(1, lua.GetTop());
		lua.PushNil();
		Assert.Equal("rw", Assert.Throws<LuaException>(() => lua.SetField(1, "x")).Message);
		Assert.Equal(1, lua.GetTop());
	}

	[Fact]
	public void NonStringErrorDescription()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		Assert.Equal("nil", Assert.Throws<LuaException>(() => lua.DoString("error(nil)")).Message);
		Assert.Equal("custom", Assert.Throws<LuaException>(
			() => lua.DoString("error(setmetatable({}, { __tostring = function() return 'custom' end }))")).Message);
		Assert.Contains("table", Assert.Throws<LuaException>(
			() => lua.DoString("error(setmetatable({}, { __tostring = function() error('x') end }))")).Message);
		Assert.Equal(0, lua.GetTop());
	}

	[Fact]
	public void OutOfMemoryIsReported()
	{
		long limit = long.MaxValue;
		long used = 0;

		unsafe nint Allocate(nint userData, nint pointer, nuint oldSize, nuint newSize)
		{
			if (newSize == 0)
			{
				System.Runtime.InteropServices.NativeMemory.Free((void*)pointer);
				used -= (long)oldSize;
				return 0;
			}

			if (newSize > oldSize && used + (long)newSize - (long)oldSize > limit)
				return 0;

			used += (long)newSize - (long)oldSize;
			return (nint)System.Runtime.InteropServices.NativeMemory.Realloc((void*)pointer, newSize);
		}

		using (LuaState lua = new(Allocate, 55))
		{
			lua.GetAllocator(out nint userData);
			Assert.Equal(55, userData);
			lua.OpenLibs();
			limit = used + 200_000;
			LuaException exception = Assert.Throws<LuaException>(
				() => lua.DoString("local t = {} for i = 1, 1e7 do t[i] = { i } end"));
			Assert.Equal(LuaStatus.ErrMem, exception.Status);
			limit = long.MaxValue;
			lua.DoString("return 3");
			Assert.Equal(3, lua.ToInteger(-1));
		}

		Assert.Equal(0, used);
	}
}
