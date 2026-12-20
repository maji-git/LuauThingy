using System.Runtime.InteropServices;
using LuauThingy.Native;

namespace LuauThingy;

/// <summary>
/// Function activation record filled by <see cref="LuaState.GetInfo"/>, represented in the C API as <c>lua_Debug</c>.
/// </summary>
/// <remarks>
/// Only the members selected by the <c>what</c> argument of <see cref="LuaState.GetInfo"/> are filled, other members have default values.
/// </remarks>
public readonly struct LuaDebug
{
	internal unsafe LuaDebug(NativeDebug* info)
	{
		Name = Marshal.PtrToStringUTF8((nint)info->Name);
		What = Marshal.PtrToStringUTF8((nint)info->What);
		Source = Marshal.PtrToStringUTF8((nint)info->Source);
		ShortSource = Marshal.PtrToStringUTF8((nint)info->ShortSource);
		LineDefined = info->LineDefined;
		CurrentLine = info->CurrentLine;
		ProtoId = info->ProtoId;
		BytecodeId = info->BytecodeId;
		UpvalueCount = info->UpvalueCount;
		ParameterCount = info->ParameterCount;
		IsVararg = info->IsVararg != 0;
	}

	/// <summary>Name of the function or <see langword="null"/> if not available (<c>n</c>).</summary>
	public string? Name { get; init; }

	/// <summary>The kind of function it is, <c>"C"</c> or <c>"Lua"</c> (<c>s</c>).</summary>
	public string? What { get; init; }

	/// <summary>Source identifier (<c>s</c>).</summary>
	public string? Source { get; init; }

	/// <summary>
	/// Truncated form of <see cref="Source"/>, up to <see cref="LuaState.LUA_IDSIZE"/> characters (<c>s</c>).
	/// </summary>
	public string? ShortSource { get; init; }

	/// <summary>The line where the function is defined (<c>s</c>).</summary>
	public int LineDefined { get; init; }

	/// <summary>
	/// Currently executing source code line for call frames and the definition line for function values, -1 if it is not available
	/// (<c>l</c>).
	/// </summary>
	public int CurrentLine { get; init; }

	/// <summary>ID of the function prototype, unique per VM. 0 for C functions (<c>p</c>).</summary>
	public int ProtoId { get; init; }

	/// <summary>Index of the function prototype within its bytecode module. -1 for C functions (<c>p</c>).</summary>
	public int BytecodeId { get; init; }

	/// <summary>Number of upvalues (<c>u</c>).</summary>
	public int UpvalueCount { get; init; }

	/// <summary>Number of parameters (<c>a</c>).</summary>
	public int ParameterCount { get; init; }

	/// <summary>Whether the function is variadic or not (<c>a</c>).</summary>
	public bool IsVararg { get; init; }

	/// <summary>
	/// User data passed to a hook. Only valid inside of a <see cref="LuaHook"/>: the value given to <see cref="LuaState.CallHook"/>, or
	/// the pointer of the interrupted thread for <see cref="LuaCallbacks.DebugInterrupt"/>.
	/// </summary>
	public IntPtr UserData { get; init; }
}
