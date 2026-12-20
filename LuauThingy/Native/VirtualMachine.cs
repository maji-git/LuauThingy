using System.Collections.Concurrent;

namespace LuauThingy.Native;

internal readonly record struct DirectAccess(LuaUserDataDirectAccess? Get, LuaUserDataDirectAccess? Set, LuaUserDataDirectNameCall? NameCall);

internal sealed class VirtualMachine(nint mainThread)
{
	private static readonly ConcurrentDictionary<nint, VirtualMachine> _machines = new();

	public static readonly ConcurrentDictionary<nint, LuaDestructor> UserDataDestructors = new();

	public readonly LuaCallbacks Callbacks = new(mainThread);
	public readonly DirectAccess[] DirectAccess = new DirectAccess[LuaState.LUA_UTAG_LIMIT];
	public readonly LuaDestructor?[] TagDestructors = new LuaDestructor?[LuaState.LUA_UTAG_LIMIT];
	public readonly List<Delegate> PinnedDelegates = [];

	public static VirtualMachine Create(nint mainThread)
	{
		VirtualMachine machine = new(mainThread);
		_machines[mainThread] = machine;
		return machine;
	}

	public static VirtualMachine Get(nint state) =>
		_machines.GetOrAdd(LuauNative.lua_mainthread(state), static mainThread => new VirtualMachine(mainThread));

	public static VirtualMachine? Find(nint state) =>
		_machines.TryGetValue(LuauNative.lua_mainthread(state), out VirtualMachine? machine) ? machine : null;

	public static void Remove(nint mainThread, VirtualMachine machine) =>
		_machines.TryRemove(new KeyValuePair<nint, VirtualMachine>(mainThread, machine));
}
