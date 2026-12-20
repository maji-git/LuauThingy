using System.Runtime.InteropServices;

namespace LuauThingy;

/// <summary>
/// A function that can be called by Luau, represented in the C API as <c>lua_CFunction</c>.
/// </summary>
/// <remarks>
/// Arguments are available on the stack of the thread starting from index 1. Results have to be pushed to the stack in order. Use
/// <see cref="LuaState.FromIntPtr"/> to work with the thread.
/// <para>
/// An exception leaving the function is raised as an error in Luau.
/// </para>
/// </remarks>
/// <param name="state">Pointer to the thread that is calling the function.</param>
/// <returns>
/// The number of results on top of the stack, or the result of <see cref="LuaState.Yield"/>, <see cref="LuaState.Break"/>,
/// <see cref="LuaState.CallYieldable"/> or <see cref="LuaState.PCallYieldable"/>.
/// </returns>
public delegate int LuaFunction(IntPtr state);

/// <summary>
/// Continuation of a yieldable <see cref="LuaFunction"/>, represented in the C API as <c>lua_Continuation</c>.
/// </summary>
/// <remarks>
/// Original function arguments and values placed on the stack are preserved in the continuation. Continuation is allowed to repeatedly
/// yield, but the state has to be tracked manually. State can be safely placed on the stack.
/// </remarks>
/// <param name="state">Pointer to the thread that is calling the function.</param>
/// <param name="status">
/// <see cref="LuaStatus.OK"/>, or the error status of the call made by <see cref="LuaState.PCallYieldable"/>.
/// </param>
/// <returns>Same as for <see cref="LuaFunction"/>.</returns>
public delegate int LuaContinuation(IntPtr state, LuaStatus status);

/// <summary>
/// Allocation function type, represented in the C API as <c>lua_Alloc</c>.
/// </summary>
/// <remarks>
/// If the allocation fails, it should return <see cref="IntPtr.Zero"/>. Exceptions must not leave the function.
/// </remarks>
/// <param name="userData">The data pointer passed to <see cref="LuaState(LuaAllocator, IntPtr)"/> at VM creation time.</param>
/// <param name="pointer">Pointer to reallocate or free when <paramref name="oldSize"/> is not zero.</param>
/// <param name="oldSize">Old size of the object, 0 when new object is allocated.</param>
/// <param name="newSize">New size of the object, 0 when object is to be freed.</param>
/// <returns>Pointer to the allocated memory.</returns>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate IntPtr LuaAllocator(IntPtr userData, IntPtr pointer, nuint oldSize, nuint newSize);

/// <summary>
/// The signature of the userdata destructor callback, represented in the C API as <c>lua_Destructor</c>.
/// </summary>
/// <remarks>
/// Interactions with Luau VM from a destructor must be limited as callbacks are called from the garbage-collection stage. Our
/// recommendation is to only look up <see cref="LuaState.GetThreadData"/> for associated host data and postpone any additional cleanup to
/// a later Luau VM resume point. Exceptions must not leave the callback.
/// </remarks>
/// <param name="state">Pointer to a thread of the VM.</param>
/// <param name="userData">Pointer to the userdata data.</param>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate void LuaDestructor(IntPtr state, IntPtr userData);

/// <summary>
/// Callback for direct userdata <c>__index</c> and <c>__newindex</c> access, represented in the C API as
/// <c>lua_UserdataDirectAccess</c> (experimental).
/// </summary>
/// <remarks>
/// The function is called with the same arguments as an <c>__index</c> or <c>__newindex</c> metamethod - VM APIs can be used freely.
/// A get function must push the result on top of the stack, only one return value is taken, other values are ignored.
/// </remarks>
/// <param name="state">Pointer to the thread that is making the access.</param>
/// <param name="data">Userdata data pointer.</param>
/// <param name="atom">Atom value associated with the accessed member name.</param>
/// <param name="cachedSlot">Custom 16 bits of data associated with a specific access instruction.</param>
/// <param name="tag">Userdata tag.</param>
public delegate void LuaUserDataDirectAccess(IntPtr state, IntPtr data, int atom, ref ushort cachedSlot, int tag);

/// <summary>
/// Callback for direct userdata <c>__namecall</c> method invocation, represented in the C API as <c>lua_UserdataDirectNamecall</c>
/// (experimental).
/// </summary>
/// <remarks>
/// The function is called with the same arguments as a <c>__namecall</c> metamethod - VM APIs can be used freely.
/// </remarks>
/// <param name="state">Pointer to the thread that is making the call.</param>
/// <param name="data">Userdata data pointer.</param>
/// <param name="atom">Atom value associated with the accessed member name.</param>
/// <param name="cachedSlot">Custom 16 bits of data associated with a specific access instruction.</param>
/// <param name="tag">Userdata tag.</param>
/// <returns>The number of results from a method or a thread yield marker when <see cref="LuaState.Yield"/> result is returned.</returns>
public delegate int LuaUserDataDirectNameCall(IntPtr state, IntPtr data, int atom, ref ushort cachedSlot, int tag);

/// <summary>
/// Callback for direct userdata field reads, represented in the C API as <c>lua_UserdataDirectFieldGet</c> (experimental).
/// </summary>
/// <remarks>
/// The environment of the function is restricted: it can only return the results through <paramref name="result"/> without any other VM
/// interaction. Exceptions must not leave the callback.
/// </remarks>
/// <param name="userData">Userdata data pointer.</param>
/// <param name="result">Receiver of the return value.</param>
public delegate void LuaUserDataDirectFieldGet(IntPtr userData, LuaDirectFieldResult result);

/// <summary>
/// Function to be called by the debugger in specific events, represented in the C API as <c>lua_Hook</c>.
/// </summary>
/// <param name="state">Pointer to the thread that has triggered the event.</param>
/// <param name="info">
/// Event data. Only <see cref="LuaDebug.CurrentLine"/> and <see cref="LuaDebug.UserData"/> are filled, use
/// <see cref="LuaState.GetInfo"/> with level 0 to get the rest.
/// </param>
public delegate void LuaHook(IntPtr state, LuaDebug info);

/// <summary>
/// Callback called at safepoints (loop back edges, call/ret, gc), see <see cref="LuaCallbacks.Interrupt"/>.
/// </summary>
/// <remarks>
/// An exception leaving the callback is raised as an error in the interrupted code. This is only allowed when <paramref name="gc"/> is
/// negative.
/// </remarks>
/// <param name="state">Pointer to the thread that is interrupted.</param>
/// <param name="gc">GC state value, -1 when not called from GC.</param>
public delegate void LuaInterrupt(IntPtr state, int gc);

/// <summary>
/// Callback called when an unprotected error is raised, see <see cref="LuaCallbacks.Panic"/>. Exceptions must not leave the callback.
/// </summary>
/// <param name="state">Pointer to the thread that has raised the error.</param>
/// <param name="status">Error status.</param>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate void LuaPanic(IntPtr state, LuaStatus status);

/// <summary>
/// Callback called when a thread is created or destroyed, see <see cref="LuaCallbacks.UserThread"/>. Exceptions must not leave the
/// callback.
/// </summary>
/// <param name="parent">Pointer to the parent thread on creation, <see cref="IntPtr.Zero"/> on destruction.</param>
/// <param name="state">Pointer to the thread that is created or destroyed.</param>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate void LuaUserThread(IntPtr parent, IntPtr state);

/// <summary>
/// Callback called when a string is created to assign an atom id, see <see cref="LuaCallbacks.UserAtom"/>. Exceptions must not leave the
/// callback.
/// </summary>
/// <param name="state">Pointer to the thread that is creating the string.</param>
/// <param name="value">UTF-8 string data.</param>
/// <returns>Atom id of the string.</returns>
public delegate short LuaUserAtom(IntPtr state, ReadOnlySpan<byte> value);

/// <summary>
/// Callback called when an error happens inside a protected call, see <see cref="LuaCallbacks.DebugProtectedError"/>.
/// </summary>
/// <param name="state">Pointer to the thread that has raised the error.</param>
public delegate void LuaProtectedError(IntPtr state);

/// <summary>
/// Callback called when memory is allocated, see <see cref="LuaCallbacks.OnAllocate"/>. Exceptions must not leave the callback.
/// </summary>
/// <param name="state">Pointer to a thread of the VM.</param>
/// <param name="block">Pointer to the allocated heap object or array.</param>
/// <param name="oldSize">Previous allocation size, 0 for fresh allocations.</param>
/// <param name="newSize">New allocation size.</param>
/// <param name="memoryCategory">Memory category the allocation is attributed to, see <see cref="LuaState.SetMemCat"/>.</param>
/// <param name="type">Internal type tag of the allocated object.</param>
/// <param name="tag">Userdata tag of the allocated object.</param>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate void LuaOnAllocate(IntPtr state, IntPtr block, nuint oldSize, nuint newSize, byte memoryCategory, int type, int tag);

/// <summary>
/// Callback called before a heap object or array is freed, see <see cref="LuaCallbacks.OnFree"/>. Exceptions must not leave the callback.
/// </summary>
/// <param name="state">Pointer to a thread of the VM.</param>
/// <param name="block">Pointer to the heap object or array.</param>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate void LuaOnFree(IntPtr state, IntPtr block);

/// <summary>
/// Callback providing a name of a memory category, represented in the C API as <c>lua_CategoryName</c>.
/// </summary>
/// <param name="state">Pointer to a thread of the VM.</param>
/// <param name="memoryCategory">Memory category.</param>
/// <returns>Name to associate with the category, or <see langword="null"/>.</returns>
public delegate string? LuaCategoryName(IntPtr state, byte memoryCategory);

/// <summary>
/// Callback called for each function visited by <see cref="LuaState.GetCoverage"/>, represented in the C API as <c>lua_Coverage</c>.
/// </summary>
/// <param name="function">Function name.</param>
/// <param name="lineDefined">Function definition line.</param>
/// <param name="depth">Nesting depth of a function, starting with 0 for the function at index.</param>
/// <param name="hits">
/// The number of hits for every line. Index i corresponds to the source line number i (1-based). Lines that have no coverage data have -1
/// as the hit count.
/// </param>
public delegate void LuaCoverage(string? function, int lineDefined, int depth, ReadOnlySpan<int> hits);

/// <summary>
/// Callback called for each new function that is visited by <see cref="LuaState.GetCounters"/>, represented in the C API as
/// <c>lua_CounterFunction</c>.
/// </summary>
/// <param name="function">Function name.</param>
/// <param name="lineDefined">Function definition line.</param>
public delegate void LuaCounterFunction(string? function, int lineDefined);

/// <summary>
/// Callback called for each counter that is visited in a function by <see cref="LuaState.GetCounters"/>, represented in the C API as
/// <c>lua_CounterValue</c>.
/// </summary>
/// <param name="kind">The kind of the counter.</param>
/// <param name="line">Line number in the file.</param>
/// <param name="hits">Number of hits recorded.</param>
public delegate void LuaCounterValue(LuaCounterKind kind, int line, ulong hits);
