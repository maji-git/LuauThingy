using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LuauThingy.Native;

namespace LuauThingy;

public sealed unsafe partial class LuaState
{
	private sealed class CoverageContext(LuaCoverage callback)
	{
		public readonly LuaCoverage Callback = callback;
		public Exception? Exception;
	}

	private sealed class CounterContext(LuaCounterFunction functionVisit, LuaCounterValue counterVisit)
	{
		public readonly LuaCounterFunction FunctionVisit = functionVisit;
		public readonly LuaCounterValue CounterVisit = counterVisit;
		public Exception? Exception;
	}

	/// <summary>
	/// Returns the callbacks of the VM (<c>lua_callbacks</c>).
	/// </summary>
	public LuaCallbacks Callbacks => VirtualMachine.Get(L).Callbacks;

	/// <summary>
	/// Returns the active number of call frames of the executing thread (<c>lua_stackdepth</c>).
	/// </summary>
	/// <returns>The number of call frames.</returns>
	public int StackDepth() => LuauNative.lua_stackdepth(L);

	/// <summary>
	/// Gets information about the function using a level parameter (<c>lua_getinfo</c>).
	/// </summary>
	/// <remarks>
	/// When level is negative, it is used as a relative stack index (function value on the stack). When level is positive or zero, it is used
	/// to select the call stack frame (zero is the current frame, 1 is the caller, etc.).
	/// <para>
	/// Information is filled into <paramref name="info"/> according to a <paramref name="what"/> string containing symbols which correspond to
	/// data that is requested:
	/// </para>
	/// <list type="bullet">
	/// <item><description>
	/// <c>s</c> - provide source identifier (<see cref="LuaDebug.Source"/>) and its truncated form (<see cref="LuaDebug.ShortSource"/>), the
	/// kind of function it is (<see cref="LuaDebug.What"/>) and the line where it is defined (<see cref="LuaDebug.LineDefined"/>)
	/// </description></item>
	/// <item><description>
	/// <c>l</c> - currently executing source code line for call frames and the definition line for function values, -1 if it is not available
	/// (<see cref="LuaDebug.CurrentLine"/>)
	/// </description></item>
	/// <item><description><c>u</c> - number of upvalues (<see cref="LuaDebug.UpvalueCount"/>)</description></item>
	/// <item><description>
	/// <c>a</c> - arity of the function, number of parameters (<see cref="LuaDebug.ParameterCount"/>) and if it is variadic or not
	/// (<see cref="LuaDebug.IsVararg"/>)
	/// </description></item>
	/// <item><description>
	/// <c>n</c> - name of the function or <see langword="null"/> if not available (<see cref="LuaDebug.Name"/>)
	/// </description></item>
	/// <item><description><c>f</c> - the function value itself, placing it on top of the stack</description></item>
	/// <item><description>
	/// <c>p</c> - sets <see cref="LuaDebug.ProtoId"/> to the ID of the function prototype, unique per VM, as well as
	/// <see cref="LuaDebug.BytecodeId"/> to its index within its bytecode module (will be -1 for C functions)
	/// </description></item>
	/// </list>
	/// </remarks>
	/// <param name="level">Call frame level or a relative stack index.</param>
	/// <param name="what">Data to request.</param>
	/// <param name="info">Receives the requested data.</param>
	/// <returns>
	/// <see langword="true"/> if the function was found at the level and <see langword="false"/> otherwise.
	/// </returns>
	public bool GetInfo(int level, string what, out LuaDebug info)
	{
		NativeDebug native = default;
		int result;
		Check(LuauNative.luauthingy_getinfo(L, level, what, &native, &result));
		info = result != 0 ? new LuaDebug(&native) : default;
		return result != 0;
	}

	/// <summary>
	/// Gets the value of the nth argument of the function at the specified call frame (<c>lua_getargument</c>).
	/// </summary>
	/// <remarks>
	/// For a variadic function, <paramref name="n"/> values greater than the number of declared function parameters retrieve the variadic
	/// arguments.
	/// </remarks>
	/// <param name="level">Call frame level.</param>
	/// <param name="n">Argument number.</param>
	/// <returns>
	/// Fails and returns <see langword="false"/> if the level is out of bounds, if function is executing natively or if the function is a C
	/// function. Returns <see langword="true"/> on success with the argument value placed on top of the stack.
	/// </returns>
	public bool GetArgument(int level, int n)
	{
		int result;
		Check(LuauNative.luauthingy_getargument(L, level, n, &result));
		return result != 0;
	}

	/// <summary>
	/// Gets the value of the nth active local of the function at the specified call frame (<c>lua_getlocal</c>).
	/// </summary>
	/// <remarks>
	/// Note: return value cannot be used to determine if the value was placed on the stack or not.
	/// </remarks>
	/// <param name="level">Call frame level.</param>
	/// <param name="n">Local number.</param>
	/// <returns>
	/// Fails and returns <see langword="null"/> if the level is out of bounds, if function is executing natively, if the function is a C
	/// function or if there is no nth local. Returns the name of the local (or <see langword="null"/> if not available) on success with the
	/// local value placed on top of the stack.
	/// </returns>
	public string? GetLocal(int level, int n)
	{
		byte* name;
		Check(LuauNative.luauthingy_getlocal(L, level, n, &name));
		return ToString(name);
	}

	/// <summary>
	/// Sets the value of the nth active local of the function at the specified call frame using the value at the top of the stack
	/// (<c>lua_setlocal</c>).
	/// </summary>
	/// <remarks>
	/// Note: return value cannot be used to determine if the value was removed from the stack or not.
	/// </remarks>
	/// <param name="level">Call frame level.</param>
	/// <param name="n">Local number.</param>
	/// <returns>
	/// Fails and returns <see langword="null"/> if the level is out of bounds or if function is executing natively, value is left on the stack.
	/// Fails and returns <see langword="null"/> if the function is a C function or if there is no nth local, value is removed from the stack.
	/// Returns the name of the local (or <see langword="null"/> if not available) on success with value assigned to it and value removed from
	/// the stack.
	/// </returns>
	public string? SetLocal(int level, int n) => ToString(LuauNative.lua_setlocal(L, level, n));

	/// <summary>
	/// Gets the value of the nth upvalue of the function at the specified index (not a level) and places it on top of the stack
	/// (<c>lua_getupvalue</c>).
	/// </summary>
	/// <remarks>
	/// Functions created from a <see cref="LuaFunction"/> have one additional upvalue at the end, which is used by the bindings.
	/// </remarks>
	/// <param name="functionIndex">Stack index of the function.</param>
	/// <param name="n">Upvalue number.</param>
	/// <returns>
	/// The name of the upvalue (or an empty string if not available) on success and <see langword="null"/> otherwise.
	/// </returns>
	public string? GetUpvalue(int functionIndex, int n)
	{
		byte* name;
		Check(LuauNative.luauthingy_getupvalue(L, functionIndex, n, &name));
		return ToString(name);
	}

	/// <summary>
	/// Sets the value of the nth upvalue of the function at the specified index (not a level) using the value at the top of the stack
	/// (<c>lua_setupvalue</c>). Removes the value from the stack on success.
	/// </summary>
	/// <remarks>
	/// If the value is changed while executing natively, the behaviour is undefined.
	/// <para>
	/// Functions created from a <see cref="LuaFunction"/> have one additional upvalue at the end, which is used by the bindings and must not be
	/// changed.
	/// </para>
	/// </remarks>
	/// <param name="functionIndex">Stack index of the function.</param>
	/// <param name="n">Upvalue number.</param>
	/// <returns>
	/// The name of the upvalue (or an empty string if not available) on success and <see langword="null"/> otherwise.
	/// </returns>
	public string? SetUpvalue(int functionIndex, int n) => ToString(LuauNative.lua_setupvalue(L, functionIndex, n));

	/// <summary>
	/// Switches execution to a single-step mode (<c>lua_singlestep</c>). In single-step mode, <see cref="LuaCallbacks.DebugStep"/> callback
	/// (when set) is called before executing each instruction.
	/// </summary>
	/// <param name="enabled">Whether the single-step mode is enabled.</param>
	public void SingleStep(bool enabled) => LuauNative.lua_singlestep(L, enabled ? 1 : 0);

	/// <summary>
	/// Invokes a debug hook on a thread in a <see cref="LuaStatus.Break"/> or <see cref="LuaStatus.Yield"/> state (<c>lua_callhook</c>).
	/// </summary>
	/// <param name="hook">Hook to invoke.</param>
	/// <param name="userData">Value that is passed to the hook through <see cref="LuaDebug.UserData"/>.</param>
	/// <exception cref="InvalidOperationException">The thread is not executing a function.</exception>
	public void CallHook(LuaHook hook, IntPtr userData = 0)
	{
		ArgumentNullException.ThrowIfNull(hook);

		if (StackDepth() == 0)
			throw new InvalidOperationException("The thread is not executing a function.");

		GCHandle handle = GCHandle.Alloc(new HookCall(hook, userData));

		try
		{
			Check(LuauNative.luauthingy_callhook(L, GCHandle.ToIntPtr(handle)));
		}
		finally
		{
			handle.Free();
		}
	}

	/// <summary>
	/// Sets or removes a breakpoint for a function at index at the specified line (<c>lua_breakpoint</c>). If no instructions exist at the line,
	/// the breakpoint is moved forward to the line that has instructions (including instructions in nested functions).
	/// </summary>
	/// <remarks>
	/// Function at the index must be a Luau function.
	/// <para>
	/// When execution encounters a breakpoint, <see cref="LuaCallbacks.DebugBreak"/> callback is called.
	/// </para>
	/// </remarks>
	/// <param name="functionIndex">Stack index of the function.</param>
	/// <param name="line">Source code line.</param>
	/// <param name="enabled"><see langword="true"/> to set a breakpoint and <see langword="false"/> to remove it.</param>
	/// <returns>
	/// The line where the breakpoint was placed/removed or -1 if an appropriate instruction was not found.
	/// </returns>
	public int Breakpoint(int functionIndex, int line, bool enabled)
	{
		int result;
		Check(LuauNative.luauthingy_breakpoint(L, functionIndex, line, enabled ? 1 : 0, &result));
		return result;
	}

	/// <summary>
	/// Returns <see langword="true"/> if execution is currently at a breakpoint (<c>lua_atbreakpoint</c>). Should only be called from debug
	/// callbacks.
	/// </summary>
	/// <returns><see langword="true"/> if execution is at a breakpoint.</returns>
	public bool AtBreakpoint() => LuauNative.lua_atbreakpoint(L) != 0;

	/// <summary>
	/// Places a call stack traceback string on top of stack (<c>luaL_traceback</c>).
	/// </summary>
	/// <remarks>
	/// Format of each call frame entry and the number of entries included can change with the implementation.
	/// <para>
	/// The current format is that all call frames are included (without inlined function calls) and each entry is:
	/// <c>"{short_src}:{line} function {function}\n"</c>. If data for any of the parts is not available, the corresponding part is omitted.
	/// </para>
	/// <para>
	/// Today, only Luau functions appear in the stack, C functions are omitted.
	/// </para>
	/// </remarks>
	/// <param name="thread">The thread that is being inspected (can be this thread).</param>
	/// <param name="message">Optional custom message line to be used as the first line of the trace.</param>
	/// <param name="level">The call stack frame to start the trace from, 0 to start from the top.</param>
	public void Traceback(LuaState thread, string? message = null, int level = 0)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(level);
		Check(LuauNative.luauthingy_traceback(L, thread.L, message, level));
	}

	/// <summary>
	/// Returns a string containing the call stack traceback (similar to <see cref="Traceback"/>) (<c>lua_debugtrace</c>).
	/// </summary>
	/// <remarks>
	/// This function is not thread-safe since it stores the result in a shared global array across different VMs! Only use for debugging.
	/// </remarks>
	/// <returns>The call stack traceback.</returns>
	public string DebugTrace() => ToString(LuauNative.lua_debugtrace(L))!;

	/// <summary>
	/// Retrieves the coverage information collected for a function at the index and any nested functions it has (<c>lua_getcoverage</c>).
	/// </summary>
	/// <remarks>
	/// For coverage information to work, coverage has to be enabled in the compilation options (<see cref="LuaCompileOptions.CoverageLevel"/>
	/// option).
	/// <para>
	/// Function at the index must be a Luau function.
	/// </para>
	/// </remarks>
	/// <param name="functionIndex">Stack index of the function.</param>
	/// <param name="callback">Callback that is called for each visited function.</param>
	public void GetCoverage(int functionIndex, LuaCoverage callback)
	{
		ArgumentNullException.ThrowIfNull(callback);

		CoverageContext context = new(callback);
		GCHandle handle = GCHandle.Alloc(context);

		try
		{
			delegate* unmanaged[Cdecl]<nint, byte*, int, int, int*, nuint, void> visit = &VisitCoverage;
			Check(LuauNative.luauthingy_getcoverage(L, functionIndex, GCHandle.ToIntPtr(handle), (nint)visit));
		}
		finally
		{
			handle.Free();
		}

		Rethrow(context.Exception);
	}

	/// <summary>
	/// Retrieves the execution counter information collected for a function at the index and any nested functions it has
	/// (<c>lua_getcounters</c>).
	/// </summary>
	/// <remarks>
	/// Execution counters have to be enabled in native code generation options (<c>recordCounters</c> option) and only work for natively
	/// compiled functions. The option is not available through <see cref="CodeGenCompile"/>.
	/// <para>
	/// Function at the index must be a Luau function.
	/// </para>
	/// <para>
	/// <paramref name="functionVisit"/> is called for each visited function that has counters data recorded, starting at function at the index
	/// and all nested functions recursively. After each <paramref name="functionVisit"/>, zero or more <paramref name="counterVisit"/> calls are
	/// made for each available counter inside the function.
	/// </para>
	/// </remarks>
	/// <param name="functionIndex">Stack index of the function.</param>
	/// <param name="functionVisit">Callback that is called for each new function that is visited.</param>
	/// <param name="counterVisit">Callback that is called for each counter that is visited in a function.</param>
	public void GetCounters(int functionIndex, LuaCounterFunction functionVisit, LuaCounterValue counterVisit)
	{
		ArgumentNullException.ThrowIfNull(functionVisit);
		ArgumentNullException.ThrowIfNull(counterVisit);

		CounterContext context = new(functionVisit, counterVisit);
		GCHandle handle = GCHandle.Alloc(context);

		try
		{
			delegate* unmanaged[Cdecl]<nint, byte*, int, void> visitFunction = &VisitCounterFunction;
			delegate* unmanaged[Cdecl]<nint, int, int, ulong, void> visitCounter = &VisitCounterValue;
			LuauNative.lua_getcounters(L, functionIndex, GCHandle.ToIntPtr(handle), (nint)visitFunction, (nint)visitCounter);
		}
		finally
		{
			handle.Free();
		}

		Rethrow(context.Exception);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void VisitCoverage(nint handle, byte* function, int lineDefined, int depth, int* hits, nuint size)
	{
		CoverageContext context = Unsafe.As<CoverageContext>(GCHandle.FromIntPtr(handle).Target!);

		if (context.Exception is not null)
			return;

		try
		{
			context.Callback(ToString(function), lineDefined, depth, new ReadOnlySpan<int>(hits, (int)size));
		}
		catch (Exception exception)
		{
			context.Exception = exception;
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void VisitCounterFunction(nint handle, byte* function, int lineDefined)
	{
		CounterContext context = Unsafe.As<CounterContext>(GCHandle.FromIntPtr(handle).Target!);

		if (context.Exception is not null)
			return;

		try
		{
			context.FunctionVisit(ToString(function), lineDefined);
		}
		catch (Exception exception)
		{
			context.Exception = exception;
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void VisitCounterValue(nint handle, int kind, int line, ulong hits)
	{
		CounterContext context = Unsafe.As<CounterContext>(GCHandle.FromIntPtr(handle).Target!);

		if (context.Exception is not null)
			return;

		try
		{
			context.CounterVisit((LuaCounterKind)kind, line, hits);
		}
		catch (Exception exception)
		{
			context.Exception = exception;
		}
	}

	private static void Rethrow(Exception? exception)
	{
		if (exception is not null)
			System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(exception);
	}
}
