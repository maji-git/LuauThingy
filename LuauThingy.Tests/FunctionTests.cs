using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Xunit;

namespace LuauThingy.Tests;

public sealed class FunctionTests
{
	[Fact]
	public void CallsManagedFunction()
	{
		using LuaState lua = new();
		lua.Register("add", static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			inner.PushNumber(inner.CheckNumber(1) + inner.CheckNumber(2));
			return 1;
		});
		lua.DoString("return add(2, '3')");
		Assert.Equal(5, lua.ToNumber(-1));
	}

	[Fact]
	public void UpvaluesStartAtOne()
	{
		using LuaState lua = new();
		lua.PushInteger(10);
		lua.PushString("up");
		lua.PushCClosure(static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			inner.PushInteger(inner.ToInteger(LuaState.UpvalueIndex(1)) + 1);
			inner.PushValue(-1);
			inner.Replace(LuaState.UpvalueIndex(1));
			inner.PushValue(LuaState.UpvalueIndex(2));
			return 2;
		}, "counter", 2);
		Assert.Equal(1, lua.GetTop());

		for (int i = 11; i <= 13; i++)
		{
			lua.PushValue(1);
			lua.Call(0, 2);
			Assert.Equal(i, lua.ToInteger(-2));
			Assert.Equal("up", lua.ToString(-1));
			lua.Pop(2);
		}

		Assert.Equal("", lua.GetUpvalue(1, 2));
		Assert.Equal("up", lua.ToString(-1));
	}

	[Fact]
	public void FunctionKinds()
	{
		using LuaState lua = new();
		LuaFunction function = static _ => 0;
		lua.PushCFunction(function);
		Assert.True(lua.IsFunction(1) && lua.IsCFunction(1) && !lua.IsLFunction(1));
		Assert.Same(function, lua.ToFunction(1));
		Assert.NotEqual(0, lua.ToCFunction(1));
		Assert.True(lua.LoadString("return 1"));
		Assert.True(lua.IsFunction(2) && !lua.IsCFunction(2) && lua.IsLFunction(2));
		Assert.Null(lua.ToFunction(2));
		lua.CloneFunction(2);
		Assert.False(lua.RawEqual(2, 3));
		lua.Call(0, 1);
		Assert.Equal(1, lua.ToInteger(-1));
		lua.PushObject("text");
		Assert.Null(lua.ToFunction(-1));
	}

	[Fact]
	public unsafe void RawFunctionPointers()
	{
		using LuaState lua = new();
		lua.PushCClosureK((nint)(delegate* unmanaged[Cdecl]<nint, int>)&RawFunction, "raw", 0, 0);
		lua.Call(0, 1);
		Assert.Equal(99, lua.ToInteger(-1));
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static int RawFunction(nint state)
	{
		LuaState.FromIntPtr(state).PushInteger(99);
		return 1;
	}

	[Fact]
	public void DelegatesAreReleasedByTheCollector()
	{
		using LuaState lua = new();
		WeakReference reference = PushCapturing(lua);
		GC.Collect();
		GC.WaitForPendingFinalizers();
		Assert.True(reference.IsAlive);
		lua.Pop();
		lua.GarbageCollector(LuaGC.Collect);
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		Assert.False(reference.IsAlive);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static WeakReference PushCapturing(LuaState lua)
	{
		object captured = new();
		lua.PushCFunction(_ => captured.GetHashCode() & 0);
		return new WeakReference(captured);
	}

	[Fact]
	public void ProtectedCalls()
	{
		using LuaState lua = new();
		Assert.True(lua.LoadString("error({ code = 5 })"));
		Assert.Equal(LuaStatus.ErrRun, lua.PCall(0, 0));
		Assert.Equal(1, lua.GetTop());
		lua.SetTop(0);

		lua.OpenLibs();
		Assert.True(lua.LoadString("error({ code = 5 })"));
		Assert.Equal(LuaStatus.ErrRun, lua.PCall(0, 0));
		lua.GetField(-1, "code");
		Assert.Equal(5, lua.ToInteger(-1));
		lua.SetTop(0);

		lua.PushCFunction(static state =>
		{
			LuaState.FromIntPtr(state).PushString("handled");
			return 1;
		});
		Assert.True(lua.LoadString("error('x')"));
		Assert.Equal(LuaStatus.ErrRun, lua.PCall(0, 0, 1));
		Assert.Equal("handled", lua.ToString(-1));
		lua.SetTop(0);

		nint received = 0;
		Assert.Equal(LuaStatus.OK, lua.CPCall(state =>
		{
			received = LuaState.FromIntPtr(state).ToLightUserData(1);
			return 0;
		}, 77));
		Assert.Equal(77, received);
		Assert.Equal(0, lua.GetTop());
	}

	[Fact]
	public void ArgumentChecks()
	{
		using LuaState lua = new();
		lua.Register("f", static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			Assert.True(inner.CheckBoolean(1));
			Assert.Equal(2, inner.CheckInteger(2));
			Assert.Equal(3u, inner.CheckUnsigned(3));
			Assert.Equal("s", inner.CheckString(4));
			Assert.Equal("s"u8.ToArray(), inner.CheckStringSpan(4).ToArray());
			inner.CheckType(5, LuaType.Table);
			inner.CheckAny(6);
			Assert.Equal(new Vector3(1, 1, 1), inner.OptVector(7, Vector3.One));
			Assert.Equal("d", inner.OptString(7, "d"));
			Assert.Equal(1, inner.OptInteger(7, 1));
			Assert.Equal(1u, inner.OptUnsigned(7, 1));
			Assert.Equal(1.5, inner.OptNumber(7, 1.5));
			Assert.True(inner.OptBoolean(7, true));
			Assert.Equal(8, inner.Opt(inner.CheckInteger, 7, 8));
			Assert.Equal(1, inner.CheckOption(4, null, "r", "s"));
			Assert.Equal(0, inner.CheckOption(7, "r", "r", "s"));
			return 0;
		});
		lua.DoString("f(true, 2, 3, 's', {}, nil)");
	}

	[Theory]
	[InlineData("f()", "missing argument #1 to 'f' (number expected)")]
	[InlineData("f('x')", "invalid argument #1 to 'f' (number expected, got string)")]
	public void ArgumentErrors(string source, string expected)
	{
		using LuaState lua = new();
		lua.Register("f", static state => LuaState.FromIntPtr(state).CheckInteger(1));
		LuaException exception = Assert.Throws<LuaException>(() => lua.DoString(source, "=chunk"));
		Assert.Equal($"chunk:1: {expected}", exception.Message);
	}

	[Fact]
	public void InvalidOption()
	{
		using LuaState lua = new();
		lua.Register("f", static state => LuaState.FromIntPtr(state).CheckOption(1, null, "a"));
		Assert.Contains("invalid option 'z'", Assert.Throws<LuaException>(() => lua.DoString("f('z')")).Message);
	}

	[Fact]
	public void RegisterLibrary()
	{
		using LuaState lua = new();
		lua.Register("my.lib", new LuaRegister("one", static state =>
		{
			LuaState.FromIntPtr(state).PushInteger(1);
			return 1;
		}), new LuaRegister("fail", static state => throw new InvalidOperationException("nope")));
		Assert.Equal(1, lua.GetTop());
		lua.DoString("return my.lib.one()");
		Assert.Equal(1, lua.ToInteger(-1));
		lua.NewTable();
		lua.Register(null, new LuaRegister("two", static _ => 0));
		lua.GetField(-1, "two");
		Assert.True(lua.IsCFunction(-1));
	}

	[Fact]
	public void DefaultOpenersWork()
	{
		using LuaState lua = new();
		lua.OpenBase();
		lua.OpenCoroutine();
		lua.OpenTable();
		lua.OpenOs();
		lua.OpenString();
		lua.OpenBit32();
		lua.OpenBuffer();
		lua.OpenUtf8();
		lua.OpenMath();
		lua.OpenDebug();
		lua.OpenVector();
		Assert.Equal(11, lua.GetTop());
		Assert.All(Enumerable.Range(1, 11), i => Assert.True(lua.IsTable(i)));
		lua.DoString("return string.format('%d', math.max(1, 2)) .. tostring(vector.create(1, 2, 3))");
		Assert.Equal("21, 2, 3", lua.ToString(-1));
	}
}
