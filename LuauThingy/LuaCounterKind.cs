namespace LuauThingy;

/// <summary>
/// Kinds of execution counters provided by native code generation, see <see cref="LuaState.GetCounters"/>.
/// </summary>
public enum LuaCounterKind
{
	/// <summary>Native block was executed (<c>CodeGenCounter::RegularBlockExecuted</c>).</summary>
	RegularBlockExecuted = 1,
	/// <summary>Fallback block was executed (<c>CodeGenCounter::FallbackBlockExecuted</c>).</summary>
	FallbackBlockExecuted = 2,
	/// <summary>VM exit was taken (<c>CodeGenCounter::VmExitTaken</c>).</summary>
	VmExitTaken = 3,
}
