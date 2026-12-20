namespace LuauThingy;

/// <summary>
/// Garbage collection operations for <see cref="LuaState.GarbageCollector"/>, represented in the C API as <c>lua_GCOp</c>.
/// </summary>
public enum LuaGC
{
	/// <summary>Stop incremental GC (<c>LUA_GCSTOP</c>).</summary>
	Stop = 0,
	/// <summary>Resume incremental GC (<c>LUA_GCRESTART</c>).</summary>
	Restart = 1,
	/// <summary>Run a full GC cycle, not recommended for latency sensitive applications (<c>LUA_GCCOLLECT</c>).</summary>
	Collect = 2,
	/// <summary>Returns the heap size in KiB (<c>LUA_GCCOUNT</c>).</summary>
	Count = 3,
	/// <summary>
	/// Returns the heap size remainder in bytes (total bytes % 1024) for use together with <see cref="Count"/> to reconstruct the
	/// precise amount (<c>LUA_GCCOUNTB</c>).
	/// </summary>
	CountB = 4,
	/// <summary>Returns 1 if GC is active (not stopped) (<c>LUA_GCISRUNNING</c>).</summary>
	IsRunning = 5,
	/// <summary>
	/// Perform an explicit GC step, with the step size specified in KiB (<c>LUA_GCSTEP</c>). Returns 1 if the GC cycle has completed.
	/// </summary>
	/// <remarks>
	/// GC is handled by 'assists' that perform some amount of GC work matching pace of allocation. Explicit GC steps allow performing
	/// some amount of work at custom points to offset the need for GC assists. Note that GC might also be paused for some duration
	/// (until bytes allocated meet the threshold). If an explicit step is performed during this pause, it will trigger the start of the
	/// next collection cycle.
	/// </remarks>
	Step = 6,
	/// <summary>
	/// Tune the GC goal G, specified in percentages (<c>LUA_GCSETGOAL</c>). Returns the previous value.
	/// </summary>
	/// <remarks>
	/// GC is incremental and tries to maintain the heap size to balance memory and performance overhead. This overhead is determined by
	/// G, which is the ratio between total heap size and the amount of live data in it. By default G=200%, which means that the heap is
	/// allowed to grow to ~2x the size of live data.
	/// </remarks>
	SetGoal = 7,
	/// <summary>
	/// Tune the GC step multiplier S, specified in percentages (<c>LUA_GCSETSTEPMUL</c>). Returns the previous value.
	/// </summary>
	/// <remarks>
	/// Collector tries to collect S% of allocated bytes by interrupting the application after step size bytes were allocated. When S is
	/// too small, collector may not be able to catch up and the effective goal that can be reached will be larger. By default S=200%,
	/// which means that collector will run at ~2x the pace of allocations.
	/// <para>
	/// It is recommended to set S in the interval [100 / (G - 100), 100 + 100 / (G - 100)] with a minimum value of 150%; for example:
	/// for G=200%, S should be in the interval [150%, 200%]; for G=150%, S should be in the interval [200%, 300%]; for G=125%, S should
	/// be in the interval [400%, 500%].
	/// </para>
	/// </remarks>
	SetStepMul = 8,
	/// <summary>
	/// Tune the GC step size, usually best left at the default value (<c>LUA_GCSETSTEPSIZE</c>). Returns the previous value in KiB.
	/// </summary>
	SetStepSize = 9,
	/// <summary>Returns 1 if GC is running, but in a paused state (<c>LUA_GCISPAUSED</c>).</summary>
	IsPaused = 10,
}
