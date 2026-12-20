using System.Text;
using Xunit;

namespace LuauThingy.Tests;

public sealed class MiscellaneousTests
{
	[Fact]
	public void StringBuffer()
	{
		using LuaState lua = new();
		using LuaStringBuffer buffer = new(lua);
		buffer.AddChar((byte)'<');
		buffer.AddString("text é");
		buffer.AddString("bytes"u8);
		lua.PushInteger(12);
		buffer.AddValue();
		lua.PushBoolean(true);
		buffer.AddValueAny(-1);
		lua.Pop();
		"abc"u8.CopyTo(buffer.PrepareSize(10));
		buffer.PushResultSize(3);
		Assert.Equal("<text ébytes12trueabc", lua.ToString(-1));
		Assert.Equal(1, lua.GetTop());
		Assert.Throws<ObjectDisposedException>(() => buffer.AddChar(0));
	}

	[Fact]
	public void LargeStringBuffer()
	{
		using LuaState lua = new();
		using LuaStringBuffer buffer = new(lua, 2000);
		StringBuilder expected = new();

		for (int i = 0; i < 5000; i++)
		{
			buffer.AddString("part");
			buffer.AddChar((byte)('a' + i % 26));
			expected.Append("part").Append((char)('a' + i % 26));
		}

		Assert.Throws<ArgumentOutOfRangeException>(() => buffer.PushResultSize(int.MaxValue));
		buffer.PushResult();
		Assert.Equal(expected.ToString(), lua.ToString(-1));
		Assert.Equal(1, lua.GetTop());
	}

	[Fact]
	public void LazyLoading()
	{
		using LuaState lua = new();
		byte[] bytecode = LuaState.Compile("local function a() return 1 end local function b() return a() + 1 end return b()");
		Assert.True(lua.LoadLazy("=lazy", bytecode));
		Array.Clear(bytecode);
		lua.Call(0, 1);
		Assert.Equal(2, lua.ToInteger(-1));
		Assert.False(lua.LoadLazy("=lazy", LuaState.Compile("+")));
		Assert.StartsWith("lazy:1:", lua.ToString(-1));
	}

	[Fact]
	public void CompileOptions()
	{
		using LuaState lua = new();
		LuaCompileOptions options = new()
		{
			OptimizationLevel = 2,
			LibrariesWithKnownMembers = ["host"],
			LibraryMemberConstant = static (library, member, constant) =>
			{
				Assert.Equal("host", library);

				if (member == "name")
					constant.SetString("folded");
				else if (member == "count")
					constant.SetNumber(3);
			},
			MutableGlobals = ["mutable"],
			DisabledBuiltins = ["math.max"],
		};
		lua.DoString("return host.name, host.count", options: options);
		Assert.Equal("folded", lua.ToString(-2));
		Assert.Equal(3, lua.ToInteger(-1));
	}

	[Fact]
	public void NativeCodeGeneration()
	{
		if (!LuaState.IsCodeGenSupported)
			return;

		using LuaState lua = new();
		lua.CodeGenCreate();
		lua.Register("native", static state =>
		{
			LuaState inner = LuaState.FromIntPtr(state);
			inner.PushBoolean(inner.HasCustomExecution(1));
			inner.PushBoolean(inner.InCustomExecution(1));
			return 2;
		});
		lua.SetSafeEnv(LuaState.LUA_GLOBALSINDEX, true);
		Assert.True(lua.LoadString("local n = 0 for i = 1, 100 do n += i end return n, native()"));
		lua.CodeGenCompile(-1);
		lua.Call(0, 3);
		Assert.Equal(5050, lua.ToInteger(-3));
		Assert.True(lua.ToBoolean(-2));
		Assert.True(lua.ToBoolean(-1));
	}

	[Fact]
	public void Memory()
	{
		using LuaState lua = new();
		lua.SetMemCat(5);
		Assert.Equal(0u, lua.TotalBytes(5));
		lua.NewBuffer(10_000);
		Assert.True(lua.TotalBytes(5) >= 10_000);
		Assert.True(lua.TotalBytes() > lua.TotalBytes(5));
		Assert.True(lua.GarbageCollector(LuaGC.Count) > 0);
		lua.AllocationRate();
		string path = Path.Combine(Path.GetTempPath(), $"luauthingy-{Guid.NewGuid():N}-é.json");

		try
		{
			lua.MemoryDump(path, static (_, category) => category == 5 ? "five" : null);
			Assert.Contains("five", File.ReadAllText(path));
		}
		finally
		{
			File.Delete(path);
		}

		Assert.Throws<IOException>(() => lua.MemoryDump(Path.Combine(path, "missing", "file")));
	}

	[Fact]
	public void Sandboxing()
	{
		using LuaState lua = new();
		lua.OpenLibs();
		lua.Sandbox();
		LuaState thread = lua.NewThread();
		thread.SandboxThread();
		thread.DoString("value = 1 return value");
		Assert.Equal(1, thread.ToInteger(-1));
		Assert.Equal(LuaType.Nil, lua.GetGlobal("value"));
		Assert.Throws<LuaException>(() => thread.DoString("string.x = 1"));
		thread.SetSafeEnv(LuaState.LUA_GLOBALSINDEX, false);
	}

	[Fact]
	public void PointersAndClock()
	{
		using LuaState lua = new();
		lua.NewTable();
		Assert.NotEqual(0, lua.ToPointer(-1));
		lua.SetPointerEncodeKey(1, 0, 0, 0);
		Assert.Equal((nuint)1234, lua.EncodePointer(1234));
		double start = LuaState.Clock();
		Assert.True(LuaState.Clock() >= start);
		Assert.True(LuaState.IsPseudo(LuaState.UpvalueIndex(1)));
		Assert.False(LuaState.IsPseudo(-1));
	}

	[Fact]
	public void IndependentMachinesRunInParallel()
	{
		Parallel.For(0, 32, i =>
		{
			using LuaState lua = new();
			lua.OpenLibs();
			lua.Register("id", state =>
			{
				LuaState.FromIntPtr(state).PushInteger(i);
				return 1;
			});
			lua.DoString("local n = 0 for _ = 1, 200 do n += id() pcall(error, id()) end return n");
			Assert.Equal(i * 200, lua.ToInteger(-1));
		});
	}
}
