cmake_minimum_required(VERSION 3.22)
project(luau LANGUAGES CXX)

option(BUILD_SHARED_LIBS "Build a shared library instead of a static library" ON)

set(LUAU_LIBRARY luau CACHE STRING "The library to build, luau or luau_analysis")
set(LUAU_DIR ${CMAKE_CURRENT_SOURCE_DIR}/../luau)

if(LUAU_LIBRARY STREQUAL "luau")
    set(LUAU_MODULES Common Ast Bytecode Compiler VM CodeGen)
    set(LUAU_SOURCES src/luauthingy.cpp)
    set(LUAU_EXPORT_MAP ${CMAKE_CURRENT_SOURCE_DIR}/src/exports.map)
    set(LUAU_EXPORT_PATTERN lua*)
elseif(LUAU_LIBRARY STREQUAL "luau_analysis" AND BUILD_SHARED_LIBS)
    set(LUAU_MODULES Common Ast Bytecode Compiler Config VM Analysis)
    set(LUAU_SOURCES src/analysis/luauanalysis.cpp)
    set(LUAU_EXPORT_MAP ${CMAKE_CURRENT_SOURCE_DIR}/src/analysis/exports.map)
    set(LUAU_EXPORT_PATTERN luauanalysis_*)
else()
    message(FATAL_ERROR "Unsupported library: ${LUAU_LIBRARY}, BUILD_SHARED_LIBS=${BUILD_SHARED_LIBS}")
endif()

foreach(module ${LUAU_MODULES})
    file(GLOB module_sources CONFIGURE_DEPENDS ${LUAU_DIR}/${module}/src/*.cpp)
    list(APPEND LUAU_SOURCES ${module_sources})
endforeach()

add_library(${LUAU_LIBRARY} ${LUAU_SOURCES})

target_compile_features(${LUAU_LIBRARY} PRIVATE cxx_std_17)
set_target_properties(${LUAU_LIBRARY} PROPERTIES
    POSITION_INDEPENDENT_CODE ON
    CXX_VISIBILITY_PRESET hidden
    VISIBILITY_INLINES_HIDDEN ON
)

target_include_directories(${LUAU_LIBRARY} PRIVATE
    ${LUAU_DIR}/Common/include
    ${LUAU_DIR}/Ast/include
    ${LUAU_DIR}/Bytecode/include
    ${LUAU_DIR}/Compiler/include
    ${LUAU_DIR}/VM/include
    ${LUAU_DIR}/VM/src
    ${LUAU_DIR}/CodeGen/include
    ${LUAU_DIR}/Config/include
    ${LUAU_DIR}/Analysis/include
)

if(NOT BUILD_SHARED_LIBS OR NOT LUAU_LIBRARY STREQUAL "luau")
    set(LUAU_EXPORT "extern \"C\"")
elseif(WIN32)
    set(LUAU_EXPORT "extern \"C\" __declspec(dllexport)")
else()
    set(LUAU_EXPORT "extern \"C\" __attribute__((visibility(\"default\")))")
endif()

target_compile_definitions(${LUAU_LIBRARY} PRIVATE
    $<$<STREQUAL:${LUAU_LIBRARY},luau>:LUA_USE_LONGJMP=1>
    "LUA_API=${LUAU_EXPORT}"
    "LUACODE_API=${LUAU_EXPORT}"
    "LUACODEGEN_API=${LUAU_EXPORT}"
    $<$<CONFIG:Debug>:LUAU_ENABLE_ASSERT>
)

if(MSVC)
    target_compile_definitions(${LUAU_LIBRARY} PRIVATE _CRT_SECURE_NO_WARNINGS NOMINMAX)
    target_compile_options(${LUAU_LIBRARY} PRIVATE /MP)
    set_property(TARGET ${LUAU_LIBRARY} PROPERTY MSVC_RUNTIME_LIBRARY "MultiThreaded")

    if(CMAKE_CXX_COMPILER_ID STREQUAL "MSVC" AND MSVC_VERSION GREATER_EQUAL 1924)
        set_source_files_properties(${LUAU_DIR}/VM/src/lvmexecute.cpp PROPERTIES COMPILE_OPTIONS /d2ssa-pre-)
    endif()
else()
    target_compile_options(${LUAU_LIBRARY} PRIVATE -fno-math-errno $<$<CONFIG:Release>:-g0>)

    if(APPLE)
        target_link_options(${LUAU_LIBRARY} PRIVATE "-Wl,-exported_symbol,_${LUAU_EXPORT_PATTERN}" $<$<CONFIG:Release>:-Wl,-x>)
    else()
        target_link_options(${LUAU_LIBRARY} PRIVATE
            -static-libstdc++
            -static-libgcc
            -Wl,--version-script=${LUAU_EXPORT_MAP}
            -Wl,--no-undefined
            -Wl,-z,max-page-size=16384
            $<$<CONFIG:Release>:-s>
        )
        target_link_libraries(${LUAU_LIBRARY} PRIVATE m)
    endif()
endif()

if(NOT LUAU_OUTPUT_DIRECTORY)
    set(LUAU_OUTPUT_DIRECTORY ${CMAKE_BINARY_DIR}/out)
endif()

foreach(kind ARCHIVE LIBRARY RUNTIME)
    set_target_properties(${LUAU_LIBRARY} PROPERTIES ${kind}_OUTPUT_DIRECTORY "$<1:${LUAU_OUTPUT_DIRECTORY}>")
endforeach()

if(BUILD_SHARED_LIBS)
    set_target_properties(${LUAU_LIBRARY} PROPERTIES ARCHIVE_OUTPUT_DIRECTORY "$<1:${CMAKE_BINARY_DIR}/implib>")
endif()

if(ANDROID AND NOT BUILD_SHARED_LIBS)
    add_custom_command(TARGET ${LUAU_LIBRARY} POST_BUILD
        COMMAND ${CMAKE_CXX_COMPILER} --target=${CMAKE_CXX_COMPILER_TARGET} --sysroot=${CMAKE_SYSROOT} -r -nostdlib -o luau.o
            -Wl,--whole-archive $<TARGET_FILE:${LUAU_LIBRARY}> -Wl,--no-whole-archive -lc++_static -lc++abi -l:libunwind.a
        COMMAND ${CMAKE_OBJCOPY} --wildcard --keep-global-symbol=lua* --remove-section=.group $<$<CONFIG:Release>:--strip-debug> luau.o
        COMMAND ${CMAKE_COMMAND} -E rm $<TARGET_FILE:${LUAU_LIBRARY}>
        COMMAND ${CMAKE_AR} qcs $<TARGET_FILE:${LUAU_LIBRARY}> luau.o
        VERBATIM
    )
endif()
