using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LuauThingy.Native;

internal sealed class ManagedFunction(LuaFunction function, LuaContinuation? continuation)
{
	public readonly LuaFunction Function = function;
	public readonly LuaContinuation? Continuation = continuation;
}

internal sealed class HookCall(LuaHook hook, nint userData)
{
	public readonly LuaHook Hook = hook;
	public readonly nint UserData = userData;
}

internal static unsafe class Trampoline
{
	private const int Error = int.MinValue;

	private const int HookBreak = 0;
	private const int HookStep = 1;
	private const int HookInterrupt = 2;

	private const int DirectGet = 0;
	private const int DirectSet = 1;

	public static ManagedCallbacks Callbacks => new()
	{
		Function = &InvokeFunction,
		Continuation = &InvokeContinuation,
		Interrupt = &InvokeInterrupt,
		Hook = &InvokeHook,
		ProtectedError = &InvokeProtectedError,
		DirectAccess = &InvokeDirectAccess,
		Release = &Release,
	};

	public static nint UserDataDestructor => (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&InvokeUserDataDestructor;

	private static int Fail(nint state, Exception exception, int level)
	{
		if (exception is LuaException error)
		{
			int found = 0;

			if (error.Id != 0 && (LuauNative.luauthingy_restoreerror(state, error.Id, &found) != 0 || found != 0))
				return Error;

			_ = LuaState.TryPushString(state, error.Message);
			return Error;
		}

		if (LuauNative.luauthingy_where(state, level) == 0 && LuaState.TryPushString(state, exception.Message) == 0)
			_ = LuauNative.luauthingy_concat(state, 2);

		return Error;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static int InvokeFunction(nint state, nint handle)
	{
		try
		{
			return Unsafe.As<ManagedFunction>(GCHandle.FromIntPtr(handle).Target!).Function(state);
		}
		catch (Exception exception)
		{
			return Fail(state, exception, 1);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static int InvokeContinuation(nint state, nint handle, int status)
	{
		try
		{
			return Unsafe.As<ManagedFunction>(GCHandle.FromIntPtr(handle).Target!).Continuation!(state, (LuaStatus)status);
		}
		catch (Exception exception)
		{
			return Fail(state, exception, 1);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static int InvokeInterrupt(nint state, int gc)
	{
		try
		{
			VirtualMachine.Find(state)?.Callbacks.Interrupt?.Invoke(state, gc);
			return 0;
		}
		catch (Exception exception)
		{
			return Fail(state, exception, 0);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static int InvokeHook(nint state, NativeDebug* info, int kind)
	{
		try
		{
			LuaHook? hook;
			nint userData = info->UserData;

			if (kind is HookBreak or HookStep or HookInterrupt)
			{
				LuaCallbacks? callbacks = VirtualMachine.Find(state)?.Callbacks;
				hook = kind switch
				{
					HookBreak => callbacks?.DebugBreak,
					HookStep => callbacks?.DebugStep,
					_ => callbacks?.DebugInterrupt,
				};
			}
			else
			{
				HookCall call = Unsafe.As<HookCall>(GCHandle.FromIntPtr(userData).Target!);
				hook = call.Hook;
				userData = call.UserData;
			}

			hook?.Invoke(state, new LuaDebug { CurrentLine = info->CurrentLine, UserData = userData });
			return 0;
		}
		catch (Exception exception)
		{
			return Fail(state, exception, 0);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static int InvokeProtectedError(nint state)
	{
		try
		{
			VirtualMachine.Find(state)?.Callbacks.DebugProtectedError?.Invoke(state);
			return 0;
		}
		catch (Exception exception)
		{
			return Fail(state, exception, 0);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static int InvokeDirectAccess(nint state, nint data, int atom, ushort* cachedSlot, int tag, int kind)
	{
		try
		{
			DirectAccess access = VirtualMachine.Find(state)!.DirectAccess[tag];

			switch (kind)
			{
				case DirectGet:
					access.Get!(state, data, atom, ref *cachedSlot, tag);
					return 0;
				case DirectSet:
					access.Set!(state, data, atom, ref *cachedSlot, tag);
					return 0;
				default:
					return access.NameCall!(state, data, atom, ref *cachedSlot, tag);
			}
		}
		catch (Exception exception)
		{
			return Fail(state, exception, 0);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void InvokeUserDataDestructor(nint state, nint userData)
	{
		if (VirtualMachine.UserDataDestructors.TryRemove(userData, out LuaDestructor? destructor))
			destructor(state, userData);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void Release(nint handle) => GCHandle.FromIntPtr(handle).Free();
}
