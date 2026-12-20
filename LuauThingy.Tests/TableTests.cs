using Xunit;

namespace LuauThingy.Tests;

public sealed class TableTests
{
	[Fact]
	public void FieldAccess()
	{
		using LuaState lua = new();
		lua.CreateTable(2, 2);
		lua.PushInteger(1);
		lua.SetField(1, "a");
		lua.PushInteger(2);
		lua.RawSetField(1, "b");
		lua.PushInteger(3);
		lua.RawSetInteger(1, 1);
		lua.PushInteger(4);
		lua.RawSetPointerTagged(1, 0x10, 3);
		lua.PushInteger(5);
		lua.RawSetPointer(1, 0x10);
		lua.PushString("k");
		lua.PushInteger(6);
		lua.SetTable(1);
		lua.PushString("r");
		lua.PushInteger(7);
		lua.RawSet(1);
		Assert.Equal(1, lua.GetTop());

		Assert.Equal(LuaType.Number, lua.GetField(1, "a"));
		Assert.Equal(LuaType.Number, lua.RawGetField(1, "b"));
		Assert.Equal(LuaType.Number, lua.RawGetInteger(1, 1));
		Assert.Equal(LuaType.Number, lua.RawGetPointerTagged(1, 0x10, 3));
		Assert.Equal(LuaType.Number, lua.RawGetPointer(1, 0x10));
		lua.PushString("k");
		Assert.Equal(LuaType.Number, lua.GetTable(1));
		lua.PushString("r");
		Assert.Equal(LuaType.Number, lua.RawGet(1));
		Assert.Equal(LuaType.Nil, lua.GetField(1, "missing"));

		for (int i = 1; i <= 7; i++)
			Assert.Equal(i, lua.ToInteger(i + 1));
	}

	[Fact]
	public void Iteration()
	{
		using LuaState lua = new();
		lua.NewTable();

		for (int i = 1; i <= 3; i++)
		{
			lua.PushInteger(i * 10);
			lua.RawSetInteger(1, i);
		}

		int sum = 0;
		lua.PushNil();

		while (lua.Next(1))
		{
			sum += lua.ToInteger(-2) + lua.ToInteger(-1);
			lua.Pop();
		}

		Assert.Equal(66, sum);
		Assert.Equal(1, lua.GetTop());

		for (int iter = 0; (iter = lua.RawIter(1, iter)) != -1;)
		{
			sum -= lua.ToInteger(-2) + lua.ToInteger(-1);
			lua.Pop(2);
		}

		Assert.Equal(0, sum);
		Assert.Equal(1, lua.GetTop());
	}

	[Fact]
	public void ReadOnlyTableThrowsAndConsumesOperands()
	{
		using LuaState lua = new();
		lua.NewTable();
		lua.SetReadOnly(1, true);
		Assert.True(lua.GetReadOnly(1));
		lua.PushInteger(1);
		LuaException exception = Assert.Throws<LuaException>(() => lua.SetField(1, "x"));
		Assert.Contains("readonly", exception.Message);
		Assert.Equal(LuaStatus.ErrRun, exception.Status);
		Assert.Equal(1, lua.GetTop());
		lua.PushString("k");
		lua.PushInteger(1);
		Assert.Throws<LuaException>(() => lua.RawSet(1));
		Assert.Equal(1, lua.GetTop());
		lua.CloneTable(1);
		Assert.False(lua.GetReadOnly(2));
		lua.PushInteger(1);
		lua.SetField(2, "x");
		lua.ClearTable(2);
		Assert.Equal(LuaType.Nil, lua.GetField(2, "x"));
	}

	[Fact]
	public void MetaTables()
	{
		using LuaState lua = new();
		lua.NewTable();
		Assert.False(lua.GetMetaTable(1));
		lua.NewTable();
		lua.PushCFunction(static state =>
		{
			LuaState.FromIntPtr(state).PushString("custom");
			return 1;
		}, "tostring");
		lua.SetField(-2, "__tostring");
		lua.SetMetaTable(1);
		Assert.True(lua.GetMetaTable(1));
		lua.Pop();
		Assert.Equal("custom", lua.ToDisplayString(1));
		Assert.True(lua.GetMetaField(1, "__tostring"));
		Assert.False(lua.GetMetaField(1, "__len"));
		Assert.True(lua.CallMeta(1, "__tostring"));
		Assert.Equal("custom", lua.ToString(-1));
		Assert.False(lua.CallMeta(1, "__len"));
	}

	[Fact]
	public void GlobalsAndEnvironments()
	{
		using LuaState lua = new();
		lua.PushInteger(42);
		lua.SetGlobal("answer");
		Assert.Equal(LuaType.Number, lua.GetGlobal("answer"));
		Assert.Equal(42, lua.ToInteger(-1));
		lua.SetTop(0);

		Assert.True(lua.LoadString("return answer"));
		lua.GetFEnv(1);
		Assert.True(lua.IsTable(-1));
		lua.Pop();
		lua.NewTable();
		lua.PushInteger(7);
		lua.SetField(-2, "answer");
		Assert.True(lua.SetFEnv(1));
		lua.Call(0, 1);
		Assert.Equal(7, lua.ToInteger(-1));
	}

	[Fact]
	public void LoadWithEnvironment()
	{
		using LuaState lua = new();
		lua.NewTable();
		lua.PushInteger(9);
		lua.SetField(1, "v");
		Assert.True(lua.Load("=env", LuaState.Compile("return v"), 1));
		lua.Call(0, 1);
		Assert.Equal(9, lua.ToInteger(-1));
	}

	[Fact]
	public void FindTable()
	{
		using LuaState lua = new();
		lua.NewTable();
		Assert.Null(lua.FindTable(1, "a.b.c", 4));
		Assert.True(lua.IsTable(-1));
		lua.Pop();
		lua.GetField(1, "a");
		lua.PushInteger(1);
		lua.SetField(-2, "x");
		lua.Pop();
		Assert.StartsWith("x", lua.FindTable(1, "a.x.y"));
	}

	[Fact]
	public void References()
	{
		using LuaState lua = new();
		lua.PushString("value");
		int reference = lua.Ref(-1);
		Assert.Equal(1, lua.GetTop());
		lua.Pop();
		lua.GarbageCollector(LuaGC.Collect);
		Assert.Equal(LuaType.String, lua.GetRef(reference));
		Assert.Equal("value", lua.ToString(-1));
		lua.Unref(reference);
		lua.PushNil();
		Assert.Equal(LuaState.LUA_REFNIL, lua.Ref(-1));
		lua.Unref(LuaState.LUA_NOREF);
		lua.Unref(LuaState.LUA_REFNIL);
	}
}
