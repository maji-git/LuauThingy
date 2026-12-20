using System.Numerics;
using System.Text;
using Xunit;

namespace LuauThingy.Tests;

public sealed class StackTests
{
	[Fact]
	public void PrimitivesRoundTrip()
	{
		using LuaState lua = new();
		lua.PushNil();
		lua.PushBoolean(true);
		lua.PushNumber(1.5);
		lua.PushInteger(-7);
		lua.PushUnsigned(uint.MaxValue);
		lua.PushVector(1, 2, 3);
		lua.PushLightUserDataTagged(0x1234, 5);

		Assert.Equal(7, lua.GetTop());
		Assert.True(lua.IsNil(1));
		Assert.True(lua.IsBoolean(2) && lua.ToBoolean(2));
		Assert.Equal(1.5, lua.ToNumber(3));
		Assert.Equal(-7, lua.ToInteger(4));
		Assert.Equal(uint.MaxValue, lua.ToUnsigned(5));
		Assert.Equal(new Vector3(1, 2, 3), lua.ToVector(6));
		Assert.Equal(0x1234, lua.ToLightUserDataTagged(7, 5));
		Assert.Equal(0, lua.ToLightUserDataTagged(7, 6));
		Assert.Equal(0x1234, lua.ToLightUserData(7));
		Assert.Equal(5, lua.LightUserDataTag(7));
		Assert.True(lua.IsNone(8) && lua.IsNoneOrNil(8) && !lua.IsNone(1) && lua.IsNoneOrNil(1));
		Assert.Null(lua.ToNumberX(2));
		Assert.Null(lua.ToIntegerX(2));
		Assert.Null(lua.ToUnsignedX(2));
		Assert.Null(lua.ToVector(2));
		Assert.Equal(LuaType.LightUserData, lua.Type(7));
		Assert.Equal("vector", lua.TypeName(LuaType.Vector));
		Assert.Equal("no value", lua.TypeName(9));
	}

	[Theory]
	[InlineData("")]
	[InlineData("hello")]
	[InlineData("embedded\0zero")]
	[InlineData("ünïcödé 🎉")]
	public void StringsRoundTrip(string value)
	{
		using LuaState lua = new();
		lua.PushString(value);
		Assert.Equal(value, lua.ToString(-1));
		Assert.Equal(Encoding.UTF8.GetBytes(value), lua.ToStringSpan(-1).ToArray());
		Assert.Equal(Encoding.UTF8.GetByteCount(value), lua.ObjLen(-1));
		lua.PushString(Encoding.UTF8.GetBytes(value));
		Assert.True(lua.RawEqual(-1, -2));
	}

	[Fact]
	public void LongAndNullStrings()
	{
		using LuaState lua = new();
		string value = new('é', 100_000);
		lua.PushString(value);
		Assert.Equal(value, lua.ToString(-1));
		lua.PushString((string?)null);
		Assert.True(lua.IsNil(-1));
		Assert.Null(lua.ToString(-1));
	}

	[Fact]
	public void StackManipulation()
	{
		using LuaState lua = new();

		for (int i = 1; i <= 4; i++)
			lua.PushInteger(i);

		lua.Insert(1);
		Assert.Equal([4, 1, 2, 3], Integers(lua));
		lua.Remove(2);
		Assert.Equal([4, 2, 3], Integers(lua));
		lua.Replace(1);
		Assert.Equal([3, 2], Integers(lua));
		lua.PushValue(1);
		Assert.Equal([3, 2, 3], Integers(lua));
		Assert.Equal(3, lua.AbsIndex(-1));
		lua.SetTop(5);
		Assert.True(lua.IsNil(5));
		lua.Pop(3);
		Assert.Equal([3, 2], Integers(lua));
		lua.SetTop(0);
		Assert.Equal(0, lua.GetTop());
	}

	[Fact]
	public void StackGrowsWithoutCheckStack()
	{
		using LuaState lua = new();

		for (int i = 1; i <= 2000; i++)
			lua.PushInteger(i);

		Assert.Equal(2000, lua.GetTop());
		Assert.Equal(1, lua.ToInteger(1));
		Assert.Equal(2000, lua.ToInteger(-1));
		Assert.False(lua.CheckStack(100_000_000));
		Assert.Contains("stack overflow (big)", Assert.Throws<LuaException>(() => lua.CheckStack(100_000_000, "big")).Message);
	}

	[Fact]
	public void MoveBetweenThreads()
	{
		using LuaState lua = new();
		LuaState thread = lua.NewThread();
		lua.PushInteger(1);
		lua.PushInteger(2);
		lua.XMove(thread, 2);
		lua.XPush(thread, 1);
		Assert.Equal(1, lua.GetTop());
		Assert.Equal(3, thread.GetTop());
		Assert.Equal(2, thread.ToInteger(2));
		Assert.Equal(thread.State, thread.ToThread(3)!.State);
		Assert.Same(lua, lua.MainThread());
		Assert.Equal(lua.State, thread.MainThread().State);
		Assert.True(lua.PushThread());
		Assert.False(thread.PushThread());
	}

	[Fact]
	public void ConcatEqualAndCompare()
	{
		using LuaState lua = new();
		lua.PushString("a");
		lua.PushInteger(5);
		lua.PushString("b");
		lua.Concat(3);
		Assert.Equal("a5b", lua.ToString(-1));
		lua.PushString("a5b");
		Assert.True(lua.Equal(-1, -2));
		lua.PushInteger(1);
		lua.PushInteger(2);
		Assert.True(lua.LessThan(-2, -1));
		Assert.False(lua.LessThan(-1, -2));
		lua.PushNil();
		Assert.Throws<LuaException>(() => lua.LessThan(-1, -2));
		lua.Concat(0);
		Assert.Equal("", lua.ToString(-1));
	}

	[Fact]
	public void Buffers()
	{
		using LuaState lua = new();
		lua.NewBuffer(4)[2] = 9;
		Assert.True(lua.IsBuffer(-1));
		Assert.Equal([0, 0, 9, 0], lua.ToBuffer(-1).ToArray());
		Assert.Equal(4, lua.CheckBuffer(1).Length);
		lua.PushBuffer([1, 2]);
		Assert.Equal([1, 2], lua.ToBuffer(-1).ToArray());
		lua.NewBuffer(0);
		Assert.True(lua.ToBuffer(-1).IsEmpty);
	}

	[Fact]
	public void DisplayString()
	{
		using LuaState lua = new();
		lua.PushBoolean(true);
		Assert.Equal("true", lua.ToDisplayString(-1));
		Assert.Equal(2, lua.GetTop());
	}

	[Fact]
	public void DisposedStateThrows()
	{
		LuaState lua = new();
		lua.Dispose();
		lua.Dispose();
		Assert.Throws<ObjectDisposedException>(() => lua.PushNil());
		Assert.Equal(0, lua.State);
	}

	private static int[] Integers(LuaState lua) => [.. Enumerable.Range(1, lua.GetTop()).Select(lua.ToInteger)];
}
