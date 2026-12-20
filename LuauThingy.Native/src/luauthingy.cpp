#include "lua.h"
#include "lualib.h"

#include "lapi.h"
#include "ldo.h"
#include "lfunc.h"
#include "lobject.h"
#include "lstate.h"
#include "ludata.h"

#include <errno.h>
#include <limits.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#ifdef _WIN32
#include <windows.h>
#endif

#define LT_API LUA_API

static constexpr int kError = INT_MIN;

struct ManagedCallbacks
{
    int (*function)(lua_State* L, void* handle);
    int (*continuation)(lua_State* L, void* handle, int status);
    int (*interrupt)(lua_State* L, int gc);
    int (*hook)(lua_State* L, lua_Debug* ar, int kind);
    int (*protectederror)(lua_State* L);
    int (*directaccess)(lua_State* L, void* data, int atom, uint16_t* cachedslot, int utag, int kind);
    void (*release)(void* handle);
};

struct NativeTrampolines
{
    void (*interrupt)(lua_State* L, int gc);
    lua_Hook debugbreak;
    lua_Hook debugstep;
    lua_Hook debuginterrupt;
    void (*debugprotectederror)(lua_State* L);
    lua_UserdataDirectAccess directget;
    lua_UserdataDirectAccess directset;
    lua_UserdataDirectNamecall directnamecall;
};

enum HookKind
{
    HookBreak,
    HookStep,
    HookInterrupt,
    HookCall,
};

enum DirectKind
{
    DirectGet,
    DirectSet,
    DirectNamecall,
};

static ManagedCallbacks managed;

// Runs f and catches any Luau error it raises, so that longjmp never skips over managed frames.
// On error, the call state is restored, the top `consumed` values are popped and the error object is pushed.
// Returns LUA_OK or the error status.
template<typename F>
static int protect(lua_State* L, int consumed, F&& f)
{
    struct Context
    {
        F& f;

        static void run(lua_State* L, void* ud)
        {
            static_cast<Context*>(ud)->f();
        }
    } context = {f};

    unsigned short oldnCcalls = L->nCcalls;
    unsigned short oldbaseCcalls = L->baseCcalls;
    ptrdiff_t oldci = saveci(L, L->ci);
    ptrdiff_t oldtop = savestack(L, L->top - consumed);
    bool oldactive = L->isactive;

    int status = luaD_rawrunprotected(L, &Context::run, &context);

    if (status != LUA_OK)
    {
        if (!oldactive)
            L->isactive = false;

        L->nCcalls = oldnCcalls;
        L->baseCcalls = oldbaseCcalls;

        StkId top = restorestack(L, oldtop);
        luaF_close(L, top);
        luaD_seterrorobj(L, status, top);
        L->ci = restoreci(L, oldci);
        L->base = L->ci->base;

        if (L->size_ci > LUAI_MAXCALLS && cast_int(L->ci - L->base_ci) + 1 < LUAI_MAXCALLS)
            luaD_reallocCI(L, LUAI_MAXCALLS);
    }

    return status;
}

template<typename F>
static int grow(lua_State* L, int count, F&& f)
{
    if (L->ci->top - L->top >= count)
    {
        f();
        return LUA_OK;
    }

    return protect(L, 0, f);
}

static int finish(lua_State* L, int result)
{
    if (result == kError)
        lua_error(L);

    return result;
}

static void releasebox(lua_State* L, void* userdata)
{
    if (void* handle = *static_cast<void**>(userdata))
        managed.release(handle);
}

static void* functionhandle(Closure* cl)
{
    return *reinterpret_cast<void**>(uvalue(&cl->c.upvals[cl->nupvalues - 1])->data);
}

static int functiontrampoline(lua_State* L)
{
    return finish(L, managed.function(L, functionhandle(curr_func(L))));
}

static int continuationtrampoline(lua_State* L, int status)
{
    return finish(L, managed.continuation(L, functionhandle(curr_func(L)), status));
}

static void interrupttrampoline(lua_State* L, int gc)
{
    finish(L, managed.interrupt(L, gc));
}

template<int kind>
static void hooktrampoline(lua_State* L, lua_Debug* ar)
{
    finish(L, managed.hook(L, ar, kind));
}

static void protectederrortrampoline(lua_State* L)
{
    finish(L, managed.protectederror(L));
}

template<int kind>
static void directaccesstrampoline(lua_State* L, void* data, int atom, uint16_t* cachedslot, int utag)
{
    finish(L, managed.directaccess(L, data, atom, cachedslot, utag, kind));
}

static int directnamecalltrampoline(lua_State* L, void* data, int atom, uint16_t* cachedslot, int utag)
{
    return finish(L, managed.directaccess(L, data, atom, cachedslot, utag, DirectNamecall));
}

LT_API void luauthingy_initialize(const ManagedCallbacks* callbacks, NativeTrampolines* trampolines)
{
    managed = *callbacks;

    trampolines->interrupt = interrupttrampoline;
    trampolines->debugbreak = hooktrampoline<HookBreak>;
    trampolines->debugstep = hooktrampoline<HookStep>;
    trampolines->debuginterrupt = hooktrampoline<HookInterrupt>;
    trampolines->debugprotectederror = protectederrortrampoline;
    trampolines->directget = directaccesstrampoline<DirectGet>;
    trampolines->directset = directaccesstrampoline<DirectSet>;
    trampolines->directnamecall = directnamecalltrampoline;
}

LT_API void luauthingy_free(void* ptr)
{
    free(ptr);
}

static char errorkey;

LT_API int luauthingy_storeerror(lua_State* L, double id)
{
    return protect(L, 1, [&] {
        lua_pushnumber(L, id);
        lua_rawsetptagged(L, LUA_REGISTRYINDEX, &errorkey, 1);
        lua_rawsetptagged(L, LUA_REGISTRYINDEX, &errorkey, 0);
    });
}

LT_API int luauthingy_restoreerror(lua_State* L, double id, int* found)
{
    return grow(L, 1, [&] {
        lua_rawgetptagged(L, LUA_REGISTRYINDEX, &errorkey, 1);
        *found = lua_tonumber(L, -1) == id;
        lua_pop(L, 1);

        if (*found)
            lua_rawgetptagged(L, LUA_REGISTRYINDEX, &errorkey, 0);
    });
}

LT_API int luauthingy_pushfunction(lua_State* L, void* handle, const char* debugname, int nup, int continuation)
{
    return protect(L, nup, [&] {
        void** box = static_cast<void**>(lua_newuserdatadtor(L, sizeof(void*), releasebox));
        *box = nullptr;
        lua_pushcclosurek(L, functiontrampoline, debugname, nup + 1, continuation ? continuationtrampoline : nullptr);
        *box = handle;
    });
}

LT_API void* luauthingy_tofunction(lua_State* L, int idx)
{
    return lua_tocfunction(L, idx) == functiontrampoline ? functionhandle(clvalue(luaA_toobject(L, idx))) : nullptr;
}

LT_API int luauthingy_pushobject(lua_State* L, void* handle)
{
    return protect(L, 0, [&] {
        *static_cast<void**>(lua_newuserdatadtor(L, sizeof(void*), releasebox)) = handle;
    });
}

LT_API void* luauthingy_toobject(lua_State* L, int idx)
{
    if (lua_type(L, idx) != LUA_TUSERDATA)
        return nullptr;

    Udata* u = uvalue(luaA_toobject(L, idx));
    lua_Destructor dtor;

    if (u->tag != UTAG_IDTOR || u->len != int(sizeof(void*) + sizeof(dtor)))
        return nullptr;

    memcpy(&dtor, reinterpret_cast<char*>(u->data) + sizeof(void*), sizeof(dtor));
    return dtor == releasebox ? *reinterpret_cast<void**>(u->data) : nullptr;
}

LT_API int luauthingy_newthread(lua_State* L, lua_State** result)
{
    return protect(L, 0, [&] { *result = lua_newthread(L); });
}

LT_API int luauthingy_loadlazy(lua_State* L, const char* chunkname, const char* data, size_t size, int env)
{
    char* owner = static_cast<char*>(malloc(size ? size : 1));

    if (!owner)
    {
        lua_pushstring(L, "not enough memory");
        return 1;
    }

    memcpy(owner, data, size);
    return luau_loadlazy(L, chunkname, owner, size, env, owner, free);
}

LT_API int luauthingy_settop(lua_State* L, int idx)
{
    int extra = idx - lua_gettop(L);

    if (idx < 0 || extra <= 0)
    {
        lua_settop(L, idx);
        return LUA_OK;
    }

    return protect(L, 0, [&] {
        luaL_checkstack(L, extra, "too many values");
        lua_settop(L, idx);
    });
}

LT_API int luauthingy_rawcheckstack(lua_State* L, int sz)
{
    return protect(L, 0, [&] { lua_rawcheckstack(L, sz); });
}

LT_API int luauthingy_xmove(lua_State* from, lua_State* to, int n)
{
    return protect(from, 0, [&] { lua_xmove(from, to, n); });
}

LT_API int luauthingy_xpush(lua_State* from, lua_State* to, int idx)
{
    return protect(from, 0, [&] { lua_xpush(from, to, idx); });
}

LT_API int luauthingy_pushvalue(lua_State* L, int idx)
{
    return grow(L, 1, [&] { lua_pushvalue(L, idx); });
}

LT_API int luauthingy_pushnil(lua_State* L)
{
    return grow(L, 1, [&] { lua_pushnil(L); });
}

LT_API int luauthingy_pushboolean(lua_State* L, int b)
{
    return grow(L, 1, [&] { lua_pushboolean(L, b); });
}

LT_API int luauthingy_pushnumber(lua_State* L, double n)
{
    return grow(L, 1, [&] { lua_pushnumber(L, n); });
}

LT_API int luauthingy_pushinteger(lua_State* L, int n)
{
    return grow(L, 1, [&] { lua_pushinteger(L, n); });
}

LT_API int luauthingy_pushunsigned(lua_State* L, unsigned n)
{
    return grow(L, 1, [&] { lua_pushunsigned(L, n); });
}

LT_API int luauthingy_pushvector(lua_State* L, float x, float y, float z)
{
    return grow(L, 1, [&] { lua_pushvector(L, x, y, z); });
}

LT_API int luauthingy_pushlightuserdatatagged(lua_State* L, void* p, int tag)
{
    return grow(L, 1, [&] { lua_pushlightuserdatatagged(L, p, tag); });
}

LT_API int luauthingy_pushthread(lua_State* L, int* result)
{
    return grow(L, 1, [&] { *result = lua_pushthread(L); });
}

LT_API int luauthingy_pushlstring(lua_State* L, const char* s, size_t len)
{
    return protect(L, 0, [&] { lua_pushlstring(L, s, len); });
}

LT_API int luauthingy_tolstring(lua_State* L, int idx, size_t* len, const char** result)
{
    if (lua_type(L, idx) != LUA_TNUMBER)
    {
        *result = lua_tolstring(L, idx, len);
        return LUA_OK;
    }

    return protect(L, 0, [&] { *result = lua_tolstring(L, idx, len); });
}

LT_API int luauthingy_auxtolstring(lua_State* L, int idx, size_t* len, const char** result)
{
    return protect(L, 0, [&] { *result = luaL_tolstring(L, idx, len); });
}

LT_API int luauthingy_concat(lua_State* L, int n)
{
    return protect(L, n, [&] { lua_concat(L, n); });
}

LT_API int luauthingy_newbuffer(lua_State* L, size_t sz, void** result)
{
    return protect(L, 0, [&] { *result = lua_newbuffer(L, sz); });
}

LT_API int luauthingy_pushcclosurek(lua_State* L, lua_CFunction fn, const char* debugname, int nup, lua_Continuation cont)
{
    return protect(L, nup, [&] { lua_pushcclosurek(L, fn, debugname, nup, cont); });
}

LT_API int luauthingy_clonefunction(lua_State* L, int idx)
{
    return protect(L, 0, [&] { lua_clonefunction(L, idx); });
}

LT_API int luauthingy_createtable(lua_State* L, int narr, int nrec)
{
    return protect(L, 0, [&] { lua_createtable(L, narr, nrec); });
}

LT_API int luauthingy_gettable(lua_State* L, int idx, int* result)
{
    return protect(L, 1, [&] { *result = lua_gettable(L, idx); });
}

LT_API int luauthingy_getfield(lua_State* L, int idx, const char* k, int* result)
{
    return protect(L, 0, [&] { *result = lua_getfield(L, idx, k); });
}

LT_API int luauthingy_rawgetfield(lua_State* L, int idx, const char* k, int* result)
{
    return protect(L, 0, [&] { *result = lua_rawgetfield(L, idx, k); });
}

LT_API int luauthingy_rawgeti(lua_State* L, int idx, int n, int* result)
{
    return grow(L, 1, [&] { *result = lua_rawgeti(L, idx, n); });
}

LT_API int luauthingy_rawgetptagged(lua_State* L, int idx, void* p, int tag, int* result)
{
    return grow(L, 1, [&] { *result = lua_rawgetptagged(L, idx, p, tag); });
}

LT_API int luauthingy_settable(lua_State* L, int idx)
{
    return protect(L, 2, [&] { lua_settable(L, idx); });
}

LT_API int luauthingy_setfield(lua_State* L, int idx, const char* k)
{
    return protect(L, 1, [&] { lua_setfield(L, idx, k); });
}

LT_API int luauthingy_rawsetfield(lua_State* L, int idx, const char* k)
{
    return protect(L, 1, [&] { lua_rawsetfield(L, idx, k); });
}

LT_API int luauthingy_rawset(lua_State* L, int idx)
{
    return protect(L, 2, [&] { lua_rawset(L, idx); });
}

LT_API int luauthingy_rawseti(lua_State* L, int idx, int n)
{
    return protect(L, 1, [&] { lua_rawseti(L, idx, n); });
}

LT_API int luauthingy_rawsetptagged(lua_State* L, int idx, void* p, int tag)
{
    return protect(L, 1, [&] { lua_rawsetptagged(L, idx, p, tag); });
}

LT_API int luauthingy_getmetatable(lua_State* L, int idx, int* result)
{
    return grow(L, 1, [&] { *result = lua_getmetatable(L, idx); });
}

LT_API int luauthingy_setmetatable(lua_State* L, int idx)
{
    return protect(L, 1, [&] { lua_setmetatable(L, idx); });
}

LT_API int luauthingy_cleartable(lua_State* L, int idx)
{
    return protect(L, 0, [&] { lua_cleartable(L, idx); });
}

LT_API int luauthingy_clonetable(lua_State* L, int idx)
{
    return protect(L, 0, [&] { lua_clonetable(L, idx); });
}

LT_API int luauthingy_next(lua_State* L, int idx, int* result)
{
    return protect(L, 1, [&] { *result = lua_next(L, idx); });
}

LT_API int luauthingy_rawiter(lua_State* L, int idx, int iter, int* result)
{
    return grow(L, 2, [&] { *result = lua_rawiter(L, idx, iter); });
}

LT_API int luauthingy_getmetafield(lua_State* L, int idx, const char* e, int* result)
{
    return protect(L, 0, [&] { *result = luaL_getmetafield(L, idx, e); });
}

LT_API int luauthingy_callmeta(lua_State* L, int idx, const char* e, int* result)
{
    return protect(L, 0, [&] { *result = luaL_callmeta(L, idx, e); });
}

LT_API int luauthingy_setlightuserdataname(lua_State* L, int tag, const char* name)
{
    return protect(L, 0, [&] { lua_setlightuserdataname(L, tag, name); });
}

LT_API int luauthingy_newuserdatatagged(lua_State* L, size_t sz, int tag, void** result)
{
    return protect(L, 0, [&] { *result = lua_newuserdatatagged(L, sz, tag); });
}

LT_API int luauthingy_newuserdatataggedwithmetatable(lua_State* L, size_t sz, int tag, void** result)
{
    return protect(L, 0, [&] { *result = lua_newuserdatataggedwithmetatable(L, sz, tag); });
}

LT_API int luauthingy_newuserdatadtor(lua_State* L, size_t sz, lua_Destructor dtor, void** result)
{
    return protect(L, 0, [&] { *result = lua_newuserdatadtor(L, sz, dtor); });
}

LT_API int luauthingy_getuserdatametatable(lua_State* L, int tag)
{
    return grow(L, 1, [&] { lua_getuserdatametatable(L, tag); });
}

LT_API int luauthingy_newmetatable(lua_State* L, const char* tname, int* result)
{
    return protect(L, 0, [&] { *result = luaL_newmetatable(L, tname); });
}

LT_API int luauthingy_checkudata(lua_State* L, int idx, const char* tname, void** result)
{
    return protect(L, 0, [&] { *result = luaL_checkudata(L, idx, tname); });
}

LT_API int luauthingy_checkudatatagged(lua_State* L, int idx, int tag, void** result)
{
    return protect(L, 0, [&] { *result = luaL_checkudatatagged(L, idx, tag); });
}

LT_API int luauthingy_registeruserdatadirectfieldget(lua_State* L, int tag, const char* field, lua_UserdataDirectFieldGet fn)
{
    return protect(L, 0, [&] { lua_registeruserdatadirectfieldget(L, tag, field, fn); });
}

LT_API int luauthingy_call(lua_State* L, int nargs, int nresults)
{
    return protect(L, nargs + 1, [&] { lua_call(L, nargs, nresults); });
}

LT_API int luauthingy_pcall(lua_State* L, int nargs, int nresults, int errfunc)
{
    int result = LUA_OK;
    int status = protect(L, nargs + 1, [&] { result = lua_pcall(L, nargs, nresults, errfunc); });
    return status != LUA_OK ? status : result;
}

LT_API int luauthingy_hascontinuation(lua_State* L)
{
    return L->ci != L->base_ci && iscfunction(L->ci->func) && clvalue(L->ci->func)->c.cont != nullptr;
}

LT_API int luauthingy_callyieldable(lua_State* L, int nargs, int nresults, int* result)
{
    return protect(L, nargs + 1, [&] { *result = lua_callyieldable(L, nargs, nresults); });
}

LT_API int luauthingy_pcallyieldable(lua_State* L, int nargs, int nresults, int errfunc, int* result)
{
    return protect(L, nargs + 1, [&] { *result = lua_pcallyieldable(L, nargs, nresults, errfunc); });
}

LT_API int luauthingy_equal(lua_State* L, int idx1, int idx2, int* result)
{
    return protect(L, 0, [&] { *result = lua_equal(L, idx1, idx2); });
}

LT_API int luauthingy_lessthan(lua_State* L, int idx1, int idx2, int* result)
{
    return protect(L, 0, [&] { *result = lua_lessthan(L, idx1, idx2); });
}

LT_API int luauthingy_getfenv(lua_State* L, int idx)
{
    return grow(L, 1, [&] { lua_getfenv(L, idx); });
}

LT_API int luauthingy_yield(lua_State* L, int nresults, int* result)
{
    return protect(L, 0, [&] { *result = lua_yield(L, nresults); });
}

LT_API int luauthingy_break(lua_State* L, int* result)
{
    return protect(L, 0, [&] { *result = lua_break(L); });
}

LT_API int luauthingy_ref(lua_State* L, int idx, int* result)
{
    return protect(L, 0, [&] { *result = lua_ref(L, idx); });
}

LT_API int luauthingy_memorydump(lua_State* L, const char* path, lua_CategoryName categoryname)
{
#ifdef _WIN32
    wchar_t* widepath = nullptr;
    int length = MultiByteToWideChar(CP_UTF8, 0, path, -1, nullptr, 0);

    if (length == 0 || !(widepath = static_cast<wchar_t*>(malloc(length * sizeof(wchar_t)))))
        return EINVAL;

    MultiByteToWideChar(CP_UTF8, 0, path, -1, widepath, length);
    FILE* file = _wfopen(widepath, L"wb");
    free(widepath);
#else
    FILE* file = fopen(path, "wb");
#endif

    if (!file)
        return errno;

    lua_memorydump(L, file, categoryname);

    bool failed = ferror(file) != 0;
    return fclose(file) != 0 || failed ? EIO : 0;
}

LT_API int luauthingy_errorstring(lua_State* L, const char* message)
{
    return protect(L, 0, [&] { luaL_errorL(L, "%s", message); });
}

LT_API int luauthingy_typeerror(lua_State* L, int narg, const char* tname)
{
    return protect(L, 0, [&] { luaL_typeerrorL(L, narg, tname); });
}

LT_API int luauthingy_argerror(lua_State* L, int narg, const char* extramsg)
{
    return protect(L, 0, [&] { luaL_argerrorL(L, narg, extramsg); });
}

LT_API int luauthingy_where(lua_State* L, int level)
{
    return protect(L, 0, [&] { luaL_where(L, level); });
}

LT_API int luauthingy_traceback(lua_State* L, lua_State* L1, const char* msg, int level)
{
    return protect(L, 0, [&] { luaL_traceback(L, L1, msg, level); });
}

LT_API int luauthingy_sandbox(lua_State* L)
{
    return protect(L, 0, [&] { luaL_sandbox(L); });
}

LT_API int luauthingy_sandboxthread(lua_State* L)
{
    return protect(L, 0, [&] { luaL_sandboxthread(L); });
}

LT_API int luauthingy_getinfo(lua_State* L, int level, const char* what, lua_Debug* ar, int* result)
{
    return grow(L, 1, [&] { *result = lua_getinfo(L, level, what, ar); });
}

LT_API int luauthingy_getargument(lua_State* L, int level, int n, int* result)
{
    return grow(L, 1, [&] { *result = lua_getargument(L, level, n); });
}

LT_API int luauthingy_getlocal(lua_State* L, int level, int n, const char** result)
{
    return grow(L, 1, [&] { *result = lua_getlocal(L, level, n); });
}

LT_API int luauthingy_getupvalue(lua_State* L, int funcindex, int n, const char** result)
{
    return grow(L, 1, [&] { *result = lua_getupvalue(L, funcindex, n); });
}

LT_API int luauthingy_callhook(lua_State* L, void* userdata)
{
    return protect(L, 0, [&] { lua_callhook(L, hooktrampoline<HookCall>, userdata); });
}

LT_API int luauthingy_breakpoint(lua_State* L, int funcindex, int line, int enabled, int* result)
{
    return protect(L, 0, [&] { *result = lua_breakpoint(L, funcindex, line, enabled); });
}

LT_API int luauthingy_getcoverage(lua_State* L, int funcindex, void* context, lua_Coverage callback)
{
    return protect(L, 0, [&] { lua_getcoverage(L, funcindex, context, callback); });
}

LT_API int luauthingy_prepbuffsize(luaL_Strbuf* B, size_t size, char** result)
{
    return protect(B->L, 0, [&] { *result = luaL_prepbuffsize(B, size); });
}

LT_API int luauthingy_addlstring(luaL_Strbuf* B, const char* s, size_t len)
{
    return protect(B->L, 0, [&] { luaL_addlstring(B, s, len); });
}

LT_API int luauthingy_addvalue(luaL_Strbuf* B)
{
    return protect(B->L, 0, [&] { luaL_addvalue(B); });
}

LT_API int luauthingy_addvalueany(luaL_Strbuf* B, int idx)
{
    return protect(B->L, 0, [&] { luaL_addvalueany(B, idx); });
}

LT_API int luauthingy_pushresultsize(luaL_Strbuf* B, size_t size)
{
    return protect(B->L, 0, [&] { luaL_pushresultsize(B, size); });
}

LT_API int luauthingy_findlibrary(lua_State* L, const char* libname)
{
    return protect(L, 0, [&] {
        const luaL_Reg empty[] = {{nullptr, nullptr}};
        luaL_register(L, libname, empty);
    });
}

LT_API int luauthingy_findtable(lua_State* L, int idx, const char* fname, int szhint, const char** result)
{
    return protect(L, 0, [&] { *result = luaL_findtable(L, idx, fname, szhint); });
}

LT_API int luauthingy_openlibs(lua_State* L)
{
    return protect(L, 0, [&] { luaL_openlibs(L); });
}

LT_API int luauthingy_openlib(lua_State* L, int library)
{
    static const struct
    {
        const char* name;
        lua_CFunction func;
    } libraries[] = {
        {"", luaopen_base},
        {LUA_COLIBNAME, luaopen_coroutine},
        {LUA_TABLIBNAME, luaopen_table},
        {LUA_OSLIBNAME, luaopen_os},
        {LUA_STRLIBNAME, luaopen_string},
        {LUA_BITLIBNAME, luaopen_bit32},
        {LUA_BUFFERLIBNAME, luaopen_buffer},
        {LUA_UTF8LIBNAME, luaopen_utf8},
        {LUA_CLASSLIBNAME, luaopen_class},
        {LUA_MATHLIBNAME, luaopen_math},
        {LUA_DBLIBNAME, luaopen_debug},
        {LUA_VECLIBNAME, luaopen_vector},
    };

    return protect(L, 0, [&] {
        lua_pushcfunction(L, libraries[library].func, nullptr);
        lua_pushstring(L, libraries[library].name);
        lua_call(L, 1, 1);
    });
}
