using System.Runtime.InteropServices;
using Xunit;

namespace LuauThingy.Tests;

public sealed class UserDataTests
{
	[Fact]
	public void TaggedUserData()
	{
		using LuaState lua = new();
		nint data = lua.NewUserDataTagged(16, 4);
		Marshal.WriteInt64(data, 1234);
		Assert.Equal(data, lua.ToUserData(1));
		Assert.Equal(data, lua.ToUserDataTagged(1, 4));
		Assert.Equal(0, lua.ToUserDataTagged(1, 5));
		Assert.Equal(4, lua.UserDataTag(1));
		Assert.Equal(16, lua.ObjLen(1));
		Assert.True(lua.IsUserData(1));
		lua.SetUserDataTag(1, 6);
		Assert.Equal(data, lua.CheckUserDataTagged(1, 6));
		Assert.Throws<LuaException>(() => lua.CheckUserDataTagged(1, 4));
		Assert.Throws<ArgumentOutOfRangeException>(() => lua.NewUserDataTagged(1, 128));
		Assert.NotEqual(0, lua.NewUserData(8));
	}

	[Fact]
	public void NamedMetaTables()
	{
		using LuaState lua = new();
		Assert.True(lua.NewMetaTable("Thing"));
		Assert.False(lua.NewMetaTable("Thing"));
		lua.SetTop(0);
		nint data = lua.NewUserData(8);
		Assert.Throws<LuaException>(() => lua.CheckUserData(1, "Thing"));
		Assert.Equal(LuaType.Table, lua.GetMetaTable("Thing"));
		lua.SetMetaTable(1);
		Assert.Equal(data, lua.CheckUserData(1, "Thing"));
	}

	[Fact]
	public void Destructors()
	{
		List<int> destroyed = [];

		using (LuaState lua = new())
		{
			Marshal.WriteInt32(lua.NewUserDataDtor(4, (_, data) => destroyed.Add(Marshal.ReadInt32(data))), 1);
			lua.SetUserDataDtor(3, (_, data) => destroyed.Add(Marshal.ReadInt32(data)));
			Assert.NotNull(lua.GetUserDataDtor(3));
			Assert.Null(lua.GetUserDataDtor(4));
			Marshal.WriteInt32(lua.NewUserDataTagged(4, 3), 2);
			lua.Pop(2);
			GC.Collect();
			lua.GarbageCollector(LuaGC.Collect);
			Assert.Equal([1, 2], destroyed.Order());
			Marshal.WriteInt32(lua.NewUserDataDtor(4, (_, data) => destroyed.Add(Marshal.ReadInt32(data))), 3);
		}

		Assert.Equal([1, 2, 3], destroyed.Order());
	}

	[Fact]
	public void TagMetaTables()
	{
		using LuaState lua = new();
		lua.GetUserDataMetaTable(2);
		Assert.True(lua.IsNil(-1));
		Assert.Equal("userdata", lua.GetUserDataName(2));
		lua.NewTable();
		lua.PushString("Point");
		lua.SetField(-2, "__type");
		lua.SetUserDataMetaTable(2);
		Assert.Equal("Point", lua.GetUserDataName(2));
		lua.NewUserDataTaggedWithMetaTable(4, 2);
		Assert.Equal("Point", lua.TypeName(-1));
	}

	[Fact]
	public void LightUserDataNames()
	{
		using LuaState lua = new();
		Assert.Null(lua.GetLightUserDataName(1));
		lua.SetLightUserDataName(1, "Handle");
		Assert.Equal("Handle", lua.GetLightUserDataName(1));
		Assert.Throws<InvalidOperationException>(() => lua.SetLightUserDataName(1, "Other"));
		lua.PushLightUserDataTagged(1, 1);
		Assert.Equal("Handle", lua.TypeName(-1));
	}

	[Fact]
	public void ManagedObjects()
	{
		using LuaState lua = new();
		List<int> value = [1];
		lua.PushObject(value);
		Assert.Same(value, lua.ToObject<List<int>>(1));
		Assert.Same(value, lua.ToObject<IEnumerable<int>>(1));
		Assert.Null(lua.ToObject<string>(1));
		lua.PushObject(5);
		Assert.Equal(5, lua.ToObject<int>(2));
		lua.PushObject<object>(null);
		Assert.True(lua.IsNil(3));
		lua.NewUserData(8);
		Assert.Null(lua.ToObject<object>(4));
		lua.NewUserDataDtor(8, static (_, _) => { });
		Assert.Null(lua.ToObject<object>(5));
	}

	[Fact]
	public void DirectAccess()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		lua.Callbacks.UserAtom = static (_, name) => (short)(name.SequenceEqual("x"u8) ? 1 : name.SequenceEqual("get"u8) ? 2 : -1);

		Assert.False(lua.RegisterUserDataDirectAccess(1, null, null, null));

		lua.NewTable();

		foreach (string name in new[] { "__index", "__newindex", "__namecall" })
		{
			lua.PushCFunction(static state => LuaState.FromIntPtr(state).Error("slow path"), name);
			lua.SetField(-2, name);
		}

		lua.SetUserDataMetaTable(1);

		int calls = 0;
		Assert.True(lua.RegisterUserDataDirectAccess(
			1,
			(nint state, nint data, int atom, ref ushort _, int tag) =>
			{
				Assert.Equal(1, atom);
				Assert.Equal(1, tag);
				calls++;
				LuaState.FromIntPtr(state).PushInteger(Marshal.ReadInt32(data));
			},
			(nint state, nint data, int atom, ref ushort _, int _) =>
			{
				calls++;
				Marshal.WriteInt32(data, LuaState.FromIntPtr(state).CheckInteger(3));
			},
			(nint state, nint data, int atom, ref ushort _, int _) =>
			{
				calls++;

				if (atom != 2)
					throw new InvalidOperationException("unknown method");

				LuaState.FromIntPtr(state).PushInteger(Marshal.ReadInt32(data) * 2);
				return 1;
			}));

		Marshal.WriteInt32(lua.NewUserDataTaggedWithMetaTable(4, 1), 5);
		lua.SetGlobal("u");
		lua.DoString("local u = u; u.x = u.x + 1; return u.x, u:get(), select(2, pcall(function() u:other() end))");
		Assert.Equal(6, lua.ToInteger(-3));
		Assert.Equal(12, lua.ToInteger(-2));
		Assert.Contains("slow path", lua.ToString(-1));
		Assert.Equal(4, calls);
	}

	[Fact]
	public void DirectFieldGet()
	{
		using LuaState lua = new();
		lua.NewTable();
		lua.SetUserDataMetaTable(1);
		lua.RegisterUserDataDirectFieldGet(1, "value", static (data, result) => result.SetNumber(Marshal.ReadInt32(data)));
		lua.RegisterUserDataDirectFieldGet(1, "position", static (_, result) => result.SetVector(1, 2, 3));
		lua.RegisterUserDataDirectFieldGet(1, "flag", static (_, result) => result.SetBoolean(true));
		lua.RegisterUserDataDirectFieldGet(1, "none", static (_, result) => result.SetNil());
		Marshal.WriteInt32(lua.NewUserDataTaggedWithMetaTable(4, 1), 8);
		lua.SetGlobal("u");
		GC.Collect();
		lua.DoString("local u = u return u.value, u.position, u.flag, u.none");
		Assert.Equal(8, lua.ToInteger(1));
		Assert.Equal(new System.Numerics.Vector3(1, 2, 3), lua.ToVector(2));
		Assert.True(lua.IsBoolean(3) && lua.ToBoolean(3));
		Assert.True(lua.IsNil(4));
	}

	[Fact]
	public void NameCall()
	{
		using LuaState lua = new();
		lua.Callbacks.UserAtom = static (_, name) => (short)name.Length;
		lua.NewUserData(1);
		lua.NewTable();
		lua.PushCFunction(static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			inner.PushString(inner.NameCallAtom(out int atom));
			inner.PushInteger(atom);
			return 2;
		}, "namecall");
		lua.SetField(-2, "__namecall");
		lua.SetMetaTable(-2);
		lua.SetGlobal("u");
		lua.DoString("return u:method()");
		Assert.Equal("method", lua.ToStringAtom(-2, out int atom));
		Assert.Equal(6, atom);
		Assert.Equal(6, lua.ToInteger(-1));
		Assert.Null(lua.ToStringAtom(-1, out _));
	}
}
