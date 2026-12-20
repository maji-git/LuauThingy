using LuauThingy.Native;

namespace LuauThingy;

public sealed unsafe partial class LuaState
{
	/// <summary>
	/// Performs a call to a function (<c>lua_call</c>).
	/// </summary>
	/// <remarks>
	/// The function or a callable value has to be placed on the stack, followed by <paramref name="argumentCount"/> argument values. Both the
	/// function and arguments are removed from the top of the stack. The specified number of return values <paramref name="resultCount"/> is
	/// placed on top of the stack.
	/// <para>
	/// If call returns fewer than <paramref name="resultCount"/> values, additional <c>nil</c> values will be used to fill in missing returns.
	/// If call returns more than <paramref name="resultCount"/> values, extra results will be removed from the stack.
	/// </para>
	/// <para>
	/// <paramref name="resultCount"/> can be a <see cref="LUA_MULTRET"/> value, specifying a variable number of returns. In this case, stack
	/// will contain the number of values returned from the call without adjustment.
	/// </para>
	/// <para>
	/// If the call throws an error, it will propagate out of the function as a <see cref="LuaException"/>.
	/// </para>
	/// </remarks>
	/// <param name="argumentCount">Number of arguments.</param>
	/// <param name="resultCount">Number of results.</param>
	/// <exception cref="LuaException">The call has thrown an error.</exception>
	public void Call(int argumentCount, int resultCount) => Check(LuauNative.luauthingy_call(L, argumentCount, resultCount));

	/// <summary>
	/// Similar to <see cref="Call"/>, but performs a call in a new protected environment, similar to Luau's <c>pcall</c>/<c>xpcall</c> functions
	/// (<c>lua_pcall</c>).
	/// </summary>
	/// <remarks>
	/// <paramref name="errorFunction"/> is an optional stack index of an error handling callback function. When it is not 0, if an error occurs,
	/// the error handling function will be called, similar to Luau's <c>xpcall</c> function. When it is 0, the error value passes through
	/// unchanged. Pseudo indices are not allowed.
	/// <para>
	/// If an error occurred, the error object will be placed on the stack.
	/// </para>
	/// <para>
	/// We do not recommend using an <paramref name="errorFunction"/> index pointing at any of the arguments of the call being performed.
	/// </para>
	/// </remarks>
	/// <param name="argumentCount">Number of arguments.</param>
	/// <param name="resultCount">Number of results.</param>
	/// <param name="errorFunction">Stack index of an error handling function.</param>
	/// <returns>The status of the call, see the description of <see cref="Status"/>.</returns>
	public LuaStatus PCall(int argumentCount, int resultCount, int errorFunction = 0) =>
		(LuaStatus)LuauNative.luauthingy_pcall(L, argumentCount, resultCount, errorFunction);

	/// <summary>
	/// Performs a <see cref="LuaFunction"/> call in a new protected environment (<c>lua_cpcall</c>). Function receives the specified
	/// <paramref name="userData"/> pointer as its first argument (a lightuserdata).
	/// </summary>
	/// <remarks>
	/// If the call succeeds, the return values placed on the stack are discarded. If the call errors, the error object is placed on top of the
	/// stack (same as <see cref="PCall"/>).
	/// </remarks>
	/// <param name="function">Function to call.</param>
	/// <param name="userData">Pointer to pass to the function.</param>
	/// <returns>The status of the call, see the description of <see cref="Status"/>.</returns>
	public LuaStatus CPCall(LuaFunction function, IntPtr userData = 0)
	{
		PushCFunction(function);
		PushLightUserData(userData);
		return PCall(1, 0);
	}

	/// <summary>
	/// Similar to <see cref="Call"/>, but intended to perform the call from inside a yieldable function (<c>lua_callyieldable</c>).
	/// </summary>
	/// <remarks>
	/// If the callee yields, returns a thread yield marker that has to be passed back to the VM.
	/// <para>
	/// The function is best used as a split between function start and the first potentially yielding call:
	/// </para>
	/// <code>
	/// static int Example(IntPtr state)
	/// {
	///     LuaState lua = LuaState.FromIntPtr(state);
	///     ...
	///     return lua.CallYieldable(argumentCount, resultCount);
	/// }
	///
	/// static int ExampleContinuation(IntPtr state, LuaStatus status)
	/// {
	///     ...
	/// }
	/// </code>
	/// <para>
	/// Original example arguments and values placed on the stack are preserved in the continuation. If the called function did not yield,
	/// continuation is called immediately after.
	/// </para>
	/// <para>
	/// Continuation is allowed to repeatedly yield, but the state has to be tracked manually. State can be safely placed on the stack.
	/// </para>
	/// <para>
	/// Status is always <see cref="LuaStatus.OK"/>, on error, the continuation is not called.
	/// </para>
	/// </remarks>
	/// <param name="argumentCount">Number of arguments.</param>
	/// <param name="resultCount">Number of results.</param>
	/// <returns>Value to return from the function.</returns>
	/// <exception cref="InvalidOperationException">The function was not called from inside a yieldable function.</exception>
	public int CallYieldable(int argumentCount, int resultCount)
	{
		CheckContinuation();
		int result;
		Check(LuauNative.luauthingy_callyieldable(L, argumentCount, resultCount, &result));
		return result;
	}

	/// <summary>
	/// Similar to <see cref="PCall"/>, but intended to perform the call from inside a yieldable function (<c>lua_pcallyieldable</c>).
	/// </summary>
	/// <remarks>
	/// Behavior is similar to <see cref="CallYieldable"/>, but failures can now be captured.
	/// <para>
	/// Status of the continuation will signal error conditions, see <see cref="Status"/> for the description of the values.
	/// </para>
	/// </remarks>
	/// <param name="argumentCount">Number of arguments.</param>
	/// <param name="resultCount">Number of results.</param>
	/// <param name="errorFunction">Stack index of an error handling function. Has to be a positive index or 0.</param>
	/// <returns>Value to return from the function.</returns>
	/// <exception cref="InvalidOperationException">The function was not called from inside a yieldable function.</exception>
	public int PCallYieldable(int argumentCount, int resultCount, int errorFunction = 0)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(errorFunction);
		CheckContinuation();
		int result;
		Check(LuauNative.luauthingy_pcallyieldable(L, argumentCount, resultCount, errorFunction, &result));
		return result;
	}

	/// <summary>
	/// Compares two values at the specified indices for equality (as if <c>==</c> was used in Luau) (<c>lua_equal</c>).
	/// </summary>
	/// <param name="index1">Stack index of the first value.</param>
	/// <param name="index2">Stack index of the second value.</param>
	/// <returns><see langword="true"/> if equal and <see langword="false"/> otherwise.</returns>
	public bool Equal(int index1, int index2)
	{
		int result;
		Check(LuauNative.luauthingy_equal(L, index1, index2, &result));
		return result != 0;
	}

	/// <summary>
	/// Compares two values at the specified indices for raw equality (as if <c>rawequal</c> was used in Luau) (<c>lua_rawequal</c>).
	/// </summary>
	/// <remarks>
	/// Raw equality means that metamethods are ignored.
	/// </remarks>
	/// <param name="index1">Stack index of the first value.</param>
	/// <param name="index2">Stack index of the second value.</param>
	/// <returns><see langword="true"/> if equal and <see langword="false"/> otherwise.</returns>
	public bool RawEqual(int index1, int index2) => LuauNative.lua_rawequal(L, index1, index2) != 0;

	/// <summary>
	/// Compares two values at the specified indices for the first one being less than the other (as if <c>&lt;</c> was used in Luau)
	/// (<c>lua_lessthan</c>).
	/// </summary>
	/// <param name="index1">Stack index of the first value.</param>
	/// <param name="index2">Stack index of the second value.</param>
	/// <returns>
	/// <see langword="true"/> if first value is less than the second and <see langword="false"/> otherwise.
	/// </returns>
	public bool LessThan(int index1, int index2)
	{
		int result;
		Check(LuauNative.luauthingy_lessthan(L, index1, index2, &result));
		return result != 0;
	}

	/// <summary>
	/// Returns <see langword="true"/> if the value at the index is a thread (<c>lua_isthread</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns><see langword="true"/> if the value is a thread.</returns>
	public bool IsThread(int index) => Type(index) == LuaType.Thread;

	/// <summary>
	/// Returns the thread at the index (<c>lua_tothread</c>).
	/// </summary>
	/// <param name="index">Stack index.</param>
	/// <returns>The thread, or <see langword="null"/> if the value is not a thread.</returns>
	public LuaState? ToThread(int index)
	{
		nint thread = LuauNative.lua_tothread(L, index);
		return thread == 0 ? null : thread == _state ? this : new LuaState(thread);
	}

	/// <summary>
	/// Pushes the current thread on top of its own stack (<c>lua_pushthread</c>).
	/// </summary>
	/// <remarks>
	/// Use this function to obtain a thread value of the currently executing thread.
	/// </remarks>
	/// <returns>
	/// <see langword="true"/> if the thread is the main thread of the VM and <see langword="false"/> otherwise.
	/// </returns>
	public bool PushThread()
	{
		int result;
		Check(LuauNative.luauthingy_pushthread(L, &result));
		return result != 0;
	}

	/// <summary>
	/// Resumes the execution of a thread (<c>lua_resume</c>).
	/// </summary>
	/// <remarks>
	/// If the thread has not been executing code, execution starts by calling the function followed by <paramref name="argumentCount"/> arguments
	/// on top of the stack. The function and arguments are removed from the stack. If the thread was yielded, resumes the execution of the top
	/// function with <paramref name="argumentCount"/> values returned to the yielded function. If the thread was stopped on a breakpoint,
	/// <paramref name="argumentCount"/> should be 0, as the values will be discarded.
	/// </remarks>
	/// <param name="from">
	/// Optional value of a thread which performed the resume of the thread, used only to determine the depth of the C call stack in the resume
	/// chain.
	/// </param>
	/// <param name="argumentCount">Number of arguments.</param>
	/// <returns>The status of the thread, see the description of <see cref="Status"/>.</returns>
	public LuaStatus Resume(LuaState? from = null, int argumentCount = 0) =>
		(LuaStatus)LuauNative.lua_resume(L, from?.L ?? 0, argumentCount);

	/// <summary>
	/// Resumes the execution of a thread with an error (<c>lua_resumeerror</c>).
	/// </summary>
	/// <remarks>
	/// Used for cases where resuming a yielded thread needs to report an error from the call that has yielded before. Error object is taken from
	/// the top of the stack.
	/// </remarks>
	/// <param name="from">
	/// Optional value of a thread which performed the resume of the thread, used only to determine the depth of the C call stack in the resume
	/// chain.
	/// </param>
	/// <returns>The status of the thread, see the description of <see cref="Status"/>.</returns>
	public LuaStatus ResumeError(LuaState? from = null) => (LuaStatus)LuauNative.lua_resumeerror(L, from?.L ?? 0);

	/// <summary>
	/// Returns <see langword="true"/> if the thread can yield and <see langword="false"/> otherwise (<c>lua_isyieldable</c>).
	/// </summary>
	/// <remarks>
	/// Yielding might not be possible if there are non-yieldable C functions or metamethods on the call stack.
	/// </remarks>
	/// <returns><see langword="true"/> if the thread can yield.</returns>
	public bool IsYieldable() => LuauNative.lua_isyieldable(L) != 0;

	/// <summary>
	/// Marks the thread as yielded with <paramref name="resultCount"/> values from the top of the stack (<c>lua_yield</c>).
	/// </summary>
	/// <remarks>
	/// Throws an error if <see cref="IsYieldable"/> is <see langword="false"/>.
	/// <para>
	/// The yield itself does not happen when function is called, the value it returns has to be used as the result of a
	/// <see cref="LuaFunction"/> that was called by Luau:
	/// </para>
	/// <code>
	/// static int Foo(IntPtr state)
	/// {
	///     LuaState lua = LuaState.FromIntPtr(state);
	///     ...
	///
	///     return lua.Yield(resultCount);
	/// }
	/// </code>
	/// </remarks>
	/// <param name="resultCount">Number of values to yield.</param>
	/// <returns>An internal value representing thread yield flag.</returns>
	public int Yield(int resultCount)
	{
		int result;
		Check(LuauNative.luauthingy_yield(L, resultCount, &result));
		return result;
	}

	/// <summary>
	/// Marks the thread as stopped on a debug break (<c>lua_break</c>).
	/// </summary>
	/// <remarks>
	/// Function is intended to be used from debug callbacks to make the VM interrupt the execution.
	/// <para>
	/// In Luau, such debug breaks are only supported in yieldable contexts. The function throws an error if <see cref="IsYieldable"/> is
	/// <see langword="false"/>.
	/// </para>
	/// <para>
	/// After a debug break, VM can still be used to resume other threads (and explore the state of stopped threads).
	/// </para>
	/// <para>
	/// Debuggers can still choose to not use this function and treat debug callbacks as hooks used to explore the state of the VM without
	/// returning.
	/// </para>
	/// </remarks>
	/// <returns>An internal value representing thread yield flag.</returns>
	public int Break()
	{
		int result;
		Check(LuauNative.luauthingy_break(L, &result));
		return result;
	}

	/// <summary>
	/// Returns the 'coroutine' status of the thread <paramref name="coroutine"/> (<c>lua_costatus</c>). The status is reported with respect to
	/// the currently executing thread.
	/// </summary>
	/// <remarks>
	/// Note: threads that have yielded on a debug break are considered to be <see cref="LuaCoStatus.Normal"/>.
	/// </remarks>
	/// <param name="coroutine">Thread to inspect.</param>
	/// <returns>The 'coroutine' status.</returns>
	public LuaCoStatus CoStatus(LuaState coroutine) => (LuaCoStatus)LuauNative.lua_costatus(L, coroutine.L);

	private void CheckContinuation()
	{
		if (LuauNative.luauthingy_hascontinuation(L) == 0)
			throw new InvalidOperationException("Yieldable calls can only be made from a function that has a continuation.");
	}
}
