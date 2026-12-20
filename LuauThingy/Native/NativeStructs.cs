using System.Runtime.InteropServices;

namespace LuauThingy.Native;

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct NativeDebug
{
	public byte* Name;
	public byte* What;
	public byte* Source;
	public byte* ShortSource;
	public int LineDefined;
	public int CurrentLine;
	public int ProtoId;
	public int BytecodeId;
	public byte UpvalueCount;
	public byte ParameterCount;
	public byte IsVararg;
	public nint UserData;
	public fixed byte Buffer[LuaState.LUA_IDSIZE];
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeCallbacks
{
	public nint UserData;
	public nint Interrupt;
	public nint Panic;
	public nint UserThread;
	public nint UserAtom;
	public nint UserFinalizer;
	public nint DebugBreak;
	public nint DebugStep;
	public nint DebugInterrupt;
	public nint DebugProtectedError;
	public nint OnAllocate;
	public nint PreResume;
	public nint PostResume;
	public nint OnFree;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct NativeStringBuffer
{
	public byte* Position;
	public byte* End;
	public nint State;
	public nint Storage;
	public fixed byte Buffer[LuaState.LUA_BUFFERSIZE];
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct NativeCompileOptions
{
	public int OptimizationLevel;
	public int DebugLevel;
	public int TypeInfoLevel;
	public int CoverageLevel;
	public byte* VectorLib;
	public byte* VectorCtor;
	public byte* VectorType;
	public int VectorPrecision;
	public byte** MutableGlobals;
	public byte** UserDataTypes;
	public byte** LibrariesWithKnownMembers;
	public nint LibraryMemberType;
	public nint LibraryMemberConstant;
	public byte** DisabledBuiltins;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct ManagedCallbacks
{
	public delegate* unmanaged[Cdecl]<nint, nint, int> Function;
	public delegate* unmanaged[Cdecl]<nint, nint, int, int> Continuation;
	public delegate* unmanaged[Cdecl]<nint, int, int> Interrupt;
	public delegate* unmanaged[Cdecl]<nint, NativeDebug*, int, int> Hook;
	public delegate* unmanaged[Cdecl]<nint, int> ProtectedError;
	public delegate* unmanaged[Cdecl]<nint, nint, int, ushort*, int, int, int> DirectAccess;
	public delegate* unmanaged[Cdecl]<nint, void> Release;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeTrampolines
{
	public nint Interrupt;
	public nint DebugBreak;
	public nint DebugStep;
	public nint DebugInterrupt;
	public nint DebugProtectedError;
	public nint DirectGet;
	public nint DirectSet;
	public nint DirectNameCall;
}
