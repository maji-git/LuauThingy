using System.Runtime.InteropServices;

namespace LuauThingy.Native;

internal static unsafe partial class LuauNative
{
	private const string LibraryName = "luau";

	public static readonly NativeTrampolines Trampolines = Initialize();

	static LuauNative()
	{
	}

	private static NativeTrampolines Initialize()
	{
		ManagedCallbacks callbacks = Trampoline.Callbacks;
		NativeTrampolines trampolines;
		luauthingy_initialize(&callbacks, &trampolines);
		return trampolines;
	}

	[LibraryImport(LibraryName)]
	public static partial nint lua_newstate(nint allocator, nint ud);

	[LibraryImport(LibraryName)]
	public static partial nint luaL_newstate();

	[LibraryImport(LibraryName)]
	public static partial void lua_close(nint L);

	[LibraryImport(LibraryName)]
	public static partial nint lua_getallocf(nint L, nint* ud);

	[LibraryImport(LibraryName)]
	public static partial nint lua_mainthread(nint L);

	[LibraryImport(LibraryName)]
	public static partial int lua_status(nint L);

	[LibraryImport(LibraryName)]
	public static partial void lua_resetthread(nint L);

	[LibraryImport(LibraryName)]
	public static partial int lua_isthreadreset(nint L);

	[LibraryImport(LibraryName)]
	public static partial void lua_setthreaddata(nint L, nint data);

	[LibraryImport(LibraryName)]
	public static partial nint lua_getthreaddata(nint L);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luau_load(nint L, string chunkname, byte* data, nuint size, int env);

	[LibraryImport(LibraryName)]
	public static partial int lua_absindex(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int lua_gettop(nint L);

	[LibraryImport(LibraryName)]
	public static partial void lua_remove(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial void lua_insert(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial void lua_replace(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int lua_checkstack(nint L, int sz);

	[LibraryImport(LibraryName)]
	public static partial int lua_type(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial byte* lua_typename(nint L, int tp);

	[LibraryImport(LibraryName)]
	public static partial byte* luaL_typename(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial nint lua_topointer(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int lua_objlen(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int lua_isnumber(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int lua_isstring(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int lua_iscfunction(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int lua_isLfunction(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int lua_isuserdata(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int lua_toboolean(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial double lua_tonumberx(nint L, int idx, int* isnum);

	[LibraryImport(LibraryName)]
	public static partial int lua_tointegerx(nint L, int idx, int* isnum);

	[LibraryImport(LibraryName)]
	public static partial uint lua_tounsignedx(nint L, int idx, int* isnum);

	[LibraryImport(LibraryName)]
	public static partial float* lua_tovector(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial byte* lua_tolstringatom(nint L, int idx, nuint* len, int* atom);

	[LibraryImport(LibraryName)]
	public static partial byte* lua_namecallatom(nint L, int* atom);

	[LibraryImport(LibraryName)]
	public static partial nint lua_tobuffer(nint L, int idx, nuint* len);

	[LibraryImport(LibraryName)]
	public static partial nint lua_tocfunction(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int lua_hascustomexecution(nint L, int level);

	[LibraryImport(LibraryName)]
	public static partial int lua_incustomexecution(nint L, int level);

	[LibraryImport(LibraryName)]
	public static partial int lua_rawget(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial void lua_setreadonly(nint L, int idx, int enabled);

	[LibraryImport(LibraryName)]
	public static partial int lua_getreadonly(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial void lua_setsafeenv(nint L, int idx, int enabled);

	[LibraryImport(LibraryName)]
	public static partial nint lua_tolightuserdata(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial nint lua_tolightuserdatatagged(nint L, int idx, int tag);

	[LibraryImport(LibraryName)]
	public static partial int lua_lightuserdatatag(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial byte* lua_getlightuserdataname(nint L, int tag);

	[LibraryImport(LibraryName)]
	public static partial nint lua_touserdata(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial nint lua_touserdatatagged(nint L, int idx, int tag);

	[LibraryImport(LibraryName)]
	public static partial int lua_userdatatag(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial void lua_setuserdatatag(nint L, int idx, int tag);

	[LibraryImport(LibraryName)]
	public static partial void lua_setuserdatadtor(nint L, int tag, nint dtor);

	[LibraryImport(LibraryName)]
	public static partial nint lua_getuserdatadtor(nint L, int tag);

	[LibraryImport(LibraryName)]
	public static partial void lua_setuserdatametatable(nint L, int tag);

	[LibraryImport(LibraryName)]
	public static partial byte* lua_getuserdataname(nint L, int tag);

	[LibraryImport(LibraryName)]
	public static partial int lua_registeruserdatadirectaccess(nint L, int tag, nint get, nint set, nint namecall);

	[LibraryImport(LibraryName)]
	public static partial void lua_userdatadirectfield_setnumber(nint result, double n);

	[LibraryImport(LibraryName)]
	public static partial void lua_userdatadirectfield_setvector(nint result, float x, float y, float z);

	[LibraryImport(LibraryName)]
	public static partial void lua_userdatadirectfield_setboolean(nint result, int b);

	[LibraryImport(LibraryName)]
	public static partial void lua_userdatadirectfield_setnil(nint result);

	[LibraryImport(LibraryName)]
	public static partial int lua_rawequal(nint L, int idx1, int idx2);

	[LibraryImport(LibraryName)]
	public static partial int lua_setfenv(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial nint lua_tothread(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int lua_resume(nint L, nint from, int narg);

	[LibraryImport(LibraryName)]
	public static partial int lua_resumeerror(nint L, nint from);

	[LibraryImport(LibraryName)]
	public static partial int lua_isyieldable(nint L);

	[LibraryImport(LibraryName)]
	public static partial int lua_costatus(nint L, nint co);

	[LibraryImport(LibraryName)]
	public static partial int lua_unref(nint L, int reference);

	[LibraryImport(LibraryName)]
	public static partial int lua_gc(nint L, int what, int data);

	[LibraryImport(LibraryName)]
	public static partial void lua_setmemcat(nint L, int category);

	[LibraryImport(LibraryName)]
	public static partial nuint lua_totalbytes(nint L, int category);

	[LibraryImport(LibraryName)]
	public static partial long lua_allocationrate(nint L);

	[LibraryImport(LibraryName)]
	public static partial nuint lua_encodepointer(nint L, nuint p);

	[LibraryImport(LibraryName)]
	public static partial void lua_setpointerencodekey(nint L, ulong a, ulong b, ulong c, ulong d);

	[LibraryImport(LibraryName)]
	public static partial int lua_stackdepth(nint L);

	[LibraryImport(LibraryName)]
	public static partial byte* lua_setlocal(nint L, int level, int n);

	[LibraryImport(LibraryName)]
	public static partial byte* lua_setupvalue(nint L, int funcindex, int n);

	[LibraryImport(LibraryName)]
	public static partial void lua_singlestep(nint L, int enabled);

	[LibraryImport(LibraryName)]
	public static partial int lua_atbreakpoint(nint L);

	[LibraryImport(LibraryName)]
	public static partial byte* lua_debugtrace(nint L);

	[LibraryImport(LibraryName)]
	public static partial NativeCallbacks* lua_callbacks(nint L);

	[LibraryImport(LibraryName)]
	public static partial void lua_getcounters(nint L, int funcindex, nint context, nint functionvisit, nint countervisit);

	[LibraryImport(LibraryName)]
	public static partial void luaL_buffinit(nint L, NativeStringBuffer* B);

	[LibraryImport(LibraryName)]
	public static partial double lua_clock();

	[LibraryImport(LibraryName)]
	public static partial byte* luau_compile(byte* source, nuint size, NativeCompileOptions* options, nuint* outsize);

	[LibraryImport(LibraryName)]
	public static partial void luau_set_compile_constant_nil(nint constant);

	[LibraryImport(LibraryName)]
	public static partial void luau_set_compile_constant_boolean(nint constant, int b);

	[LibraryImport(LibraryName)]
	public static partial void luau_set_compile_constant_number(nint constant, double n);

	[LibraryImport(LibraryName)]
	public static partial void luau_set_compile_constant_vector(nint constant, float x, float y, float z, float w);

	[LibraryImport(LibraryName)]
	public static partial void luau_set_compile_constant_vectord(nint constant, double x, double y, double z, double w);

	[LibraryImport(LibraryName)]
	public static partial void luau_set_compile_constant_string(nint constant, byte* s, nuint l);

	[LibraryImport(LibraryName)]
	public static partial int luau_codegen_supported();

	[LibraryImport(LibraryName)]
	public static partial void luau_codegen_create(nint L);

	[LibraryImport(LibraryName)]
	public static partial void luau_codegen_compile(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial void luauthingy_initialize(ManagedCallbacks* callbacks, NativeTrampolines* trampolines);

	[LibraryImport(LibraryName)]
	public static partial void luauthingy_free(nint ptr);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_storeerror(nint L, double id);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_restoreerror(nint L, double id, int* found);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_pushfunction(nint L, nint handle, string? debugname, int nup, int continuation);

	[LibraryImport(LibraryName)]
	public static partial nint luauthingy_tofunction(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pushobject(nint L, nint handle);

	[LibraryImport(LibraryName)]
	public static partial nint luauthingy_toobject(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_newthread(nint L, nint* result);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_loadlazy(nint L, string chunkname, byte* data, nuint size, int env);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_settop(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_rawcheckstack(nint L, int sz);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_xmove(nint from, nint to, int n);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_xpush(nint from, nint to, int idx);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pushvalue(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pushnil(nint L);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pushboolean(nint L, int b);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pushnumber(nint L, double n);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pushinteger(nint L, int n);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pushunsigned(nint L, uint n);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pushvector(nint L, float x, float y, float z);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pushlightuserdatatagged(nint L, nint p, int tag);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pushthread(nint L, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pushlstring(nint L, byte* s, nuint len);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_tolstring(nint L, int idx, nuint* len, byte** result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_auxtolstring(nint L, int idx, nuint* len, byte** result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_concat(nint L, int n);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_newbuffer(nint L, nuint sz, nint* result);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_pushcclosurek(nint L, nint fn, string? debugname, int nup, nint cont);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_clonefunction(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_createtable(nint L, int narr, int nrec);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_gettable(nint L, int idx, int* result);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_getfield(nint L, int idx, string k, int* result);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_rawgetfield(nint L, int idx, string k, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_rawgeti(nint L, int idx, int n, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_rawgetptagged(nint L, int idx, nint p, int tag, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_settable(nint L, int idx);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_setfield(nint L, int idx, string k);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_rawsetfield(nint L, int idx, string k);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_rawset(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_rawseti(nint L, int idx, int n);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_rawsetptagged(nint L, int idx, nint p, int tag);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_getmetatable(nint L, int idx, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_setmetatable(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_cleartable(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_clonetable(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_next(nint L, int idx, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_rawiter(nint L, int idx, int iter, int* result);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_getmetafield(nint L, int idx, string e, int* result);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_callmeta(nint L, int idx, string e, int* result);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_setlightuserdataname(nint L, int tag, string name);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_newuserdatatagged(nint L, nuint sz, int tag, nint* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_newuserdatataggedwithmetatable(nint L, nuint sz, int tag, nint* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_newuserdatadtor(nint L, nuint sz, nint dtor, nint* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_getuserdatametatable(nint L, int tag);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_newmetatable(nint L, string tname, int* result);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_checkudata(nint L, int idx, string tname, nint* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_checkudatatagged(nint L, int idx, int tag, nint* result);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_registeruserdatadirectfieldget(nint L, int tag, string field, nint fn);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_call(nint L, int nargs, int nresults);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pcall(nint L, int nargs, int nresults, int errfunc);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_callyieldable(nint L, int nargs, int nresults, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pcallyieldable(nint L, int nargs, int nresults, int errfunc, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_equal(nint L, int idx1, int idx2, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_lessthan(nint L, int idx1, int idx2, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_getfenv(nint L, int idx);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_yield(nint L, int nresults, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_break(nint L, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_ref(nint L, int idx, int* result);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_memorydump(nint L, string path, nint categoryname);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_errorstring(nint L, string message);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_typeerror(nint L, int narg, string tname);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_argerror(nint L, int narg, string extramsg);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_where(nint L, int level);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_traceback(nint L, nint L1, string? msg, int level);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_sandbox(nint L);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_sandboxthread(nint L);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_getinfo(nint L, int level, string what, NativeDebug* ar, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_getargument(nint L, int level, int n, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_getlocal(nint L, int level, int n, byte** result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_getupvalue(nint L, int funcindex, int n, byte** result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_callhook(nint L, nint userdata);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_breakpoint(nint L, int funcindex, int line, int enabled, int* result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_getcoverage(nint L, int funcindex, nint context, nint callback);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_prepbuffsize(NativeStringBuffer* B, nuint size, byte** result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_addlstring(NativeStringBuffer* B, byte* s, nuint len);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_addvalue(NativeStringBuffer* B);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_addvalueany(NativeStringBuffer* B, int idx);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_pushresultsize(NativeStringBuffer* B, nuint size);

	[LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
	public static partial int luauthingy_findlibrary(nint L, string? libname);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_findtable(nint L, int idx, byte* fname, int szhint, byte** result);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_hascontinuation(nint L);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_openlibs(nint L);

	[LibraryImport(LibraryName)]
	public static partial int luauthingy_openlib(nint L, int library);
}
