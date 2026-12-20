#include "Luau/BuiltinDefinitions.h"
#include "Luau/Config.h"
#include "Luau/ConfigResolver.h"
#include "Luau/Error.h"
#include "Luau/FileResolver.h"
#include "Luau/Frontend.h"
#include "Luau/LinterConfig.h"

#include <cstddef>
#include <cstdint>
#include <exception>
#include <memory>
#include <optional>
#include <string>
#include <string_view>
#include <utility>
#include <vector>

#if defined(_WIN32)
#define LT_API extern "C" __declspec(dllexport)
#else
#define LT_API extern "C" __attribute__((visibility("default")))
#endif

static_assert(int(Luau::LintWarning::Code__Count) == 30, "LuauLints has to be updated");
static_assert(int(Luau::Mode::NoCheck) == 0 && int(Luau::Mode::Nonstrict) == 1 && int(Luau::Mode::Strict) == 2, "LuauMode has to be updated");

enum Status
{
    StatusOk,
    StatusFailed,
    StatusModuleNotFound,
    StatusCallbackFailed,
    StatusInvalidDefinitions,
};

enum CallbackResult
{
    CallbackNone,
    CallbackFound,
    CallbackFailed,
};

struct Text
{
    const char* data;
    size_t size;
};

struct Diagnostic
{
    Text module;
    Text code;
    Text message;
    int32_t beginLine;
    int32_t beginColumn;
    int32_t endLine;
    int32_t endColumn;
    int32_t isError;
};

struct Report
{
    const Diagnostic* diagnostics;
    size_t count;
    Text message;
};

struct Callbacks
{
    int (*readSource)(void* context, const char* name, size_t nameSize, std::string* result);
    int (*resolveRequire)(void* context, const char* from, size_t fromSize, const char* path, size_t pathSize, std::string* result);
};

struct Options
{
    Callbacks callbacks;
    void* context;
    uint64_t lints;
    int32_t mode;
};

namespace
{

struct CallbackResolver : Luau::FileResolver
{
    Callbacks callbacks;
    void* context;
    bool failed = false;

    CallbackResolver(const Callbacks& callbacks, void* context)
        : callbacks(callbacks)
        , context(context)
    {
    }

    std::optional<Luau::SourceCode> readSource(const Luau::ModuleName& name) override
    {
        if (failed)
            return std::nullopt;

        std::string source;

        if (!accept(callbacks.readSource(context, name.data(), name.size(), &source)))
            return std::nullopt;

        return Luau::SourceCode{std::move(source), Luau::SourceCode::Module};
    }

    std::optional<Luau::ModuleInfo> resolveModule(const Luau::ModuleInfo* from, Luau::AstExpr* node, const Luau::TypeCheckLimits&) override
    {
        Luau::AstExprConstantString* path = node->as<Luau::AstExprConstantString>();

        if (failed || !path)
            return std::nullopt;

        std::string name;

        if (!accept(callbacks.resolveRequire(context, from->name.data(), from->name.size(), path->value.data, path->value.size, &name)))
            return std::nullopt;

        return Luau::ModuleInfo{std::move(name)};
    }

    bool accept(int result)
    {
        failed = failed || result == CallbackFailed;
        return result == CallbackFound;
    }
};

struct Message
{
    std::string module;
    std::string code;
    std::string text;
    Luau::Location location;
    bool isError;
};

template<typename T>
std::string_view signature()
{
#if defined(_MSC_VER) && !defined(__clang__)
    return __FUNCSIG__;
#else
    return __PRETTY_FUNCTION__;
#endif
}

template<typename T>
std::string typeName()
{
    constexpr std::string_view prefix = "Luau::";
    constexpr std::string_view letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_";

    std::string_view name = signature<T>();
    name.remove_prefix(name.rfind(prefix) + prefix.size());
    return std::string(name.substr(0, name.find_first_not_of(letters)));
}

std::string describe(const std::exception& exception)
{
    if (const auto* error = dynamic_cast<const Luau::InternalCompilerError*>(&exception))
    {
        std::string result = "Internal error: " + error->message;

        if (error->moduleName)
            result += " in " + *error->moduleName;

        if (error->location)
            result += ":" + std::to_string(error->location->begin.line + 1);

        return result;
    }

    return exception.what();
}

Text view(std::string_view text)
{
    return {text.data(), text.size()};
}

} // namespace

struct Analyzer
{
    CallbackResolver files;
    Luau::NullConfigResolver config;
    std::unique_ptr<Luau::Frontend> frontend;
    std::vector<Luau::LoadDefinitionFileResult> definitions;

    std::vector<Message> messages;
    std::vector<Diagnostic> diagnostics;
    std::string failure;

    explicit Analyzer(const Options& options)
        : files(options.callbacks, options.context)
    {
        config.defaultConfig.mode = Luau::Mode(options.mode);
        config.defaultConfig.enabledLint.warningMask = options.lints;

        Luau::FrontendOptions frontendOptions;
        frontendOptions.runLintChecks = true;

        frontend = std::make_unique<Luau::Frontend>(Luau::SolverMode::New, &files, &config, frontendOptions);
        Luau::registerBuiltinGlobals(*frontend, frontend->globals);
        Luau::freeze(frontend->globals.globalTypes);
    }

    void add(const Luau::TypeError& error, const std::string& defaultModule)
    {
        const std::string& module = error.moduleName.empty() ? defaultModule : error.moduleName;
        std::string code = Luau::visit([](const auto& data) { return typeName<std::decay_t<decltype(data)>>(); }, error.data);

        const Luau::SyntaxError* syntax = Luau::get<Luau::SyntaxError>(error);
        std::string text = syntax ? syntax->message : Luau::toString(error, Luau::TypeErrorToStringOptions{&files});
        messages.push_back({module, std::move(code), std::move(text), error.location, true});
    }

    void add(const Luau::LintWarning& warning, const std::string& module, bool isError)
    {
        messages.push_back({module, Luau::LintWarning::getName(warning.code), warning.text, warning.location, isError});
    }

    void publish(Report& report)
    {
        diagnostics.reserve(messages.size());

        for (const Message& message : messages)
            diagnostics.push_back({
                view(message.module),
                view(message.code),
                view(message.text),
                int32_t(message.location.begin.line) + 1,
                int32_t(message.location.begin.column) + 1,
                int32_t(message.location.end.line) + 1,
                int32_t(message.location.end.column) + 1,
                message.isError,
            });

        report.diagnostics = diagnostics.data();
        report.count = diagnostics.size();
    }

    template<typename F>
    int run(Report& report, F&& action)
    {
        report = {};

        try
        {
            files.failed = false;
            diagnostics.clear();
            messages.clear();

            int status = action();

            if (files.failed)
            {
                frontend->clear();
                return StatusCallbackFailed;
            }

            publish(report);
            return status;
        }
        catch (const std::exception& exception)
        {
            return fail(report, &exception);
        }
        catch (...)
        {
            return fail(report, nullptr);
        }
    }

    int fail(Report& report, const std::exception* exception)
    {
        report = {};

        try
        {
            frontend->clear();
            failure = exception ? describe(*exception) : "Unknown error";
            report.message = view(failure);
        }
        catch (...)
        {
        }

        return files.failed ? StatusCallbackFailed : StatusFailed;
    }

    int check(const std::string& name)
    {
        frontend->check(name);

        if (files.failed)
            return StatusCallbackFailed;

        std::optional<Luau::CheckResult> result = frontend->getCheckResult(name, true);

        if (!result || !frontend->getSourceModule(name))
            return StatusModuleNotFound;

        for (const Luau::TypeError& error : result->errors)
            add(error, name);

        for (const Luau::LintWarning& error : result->lintResult.errors)
            add(error, name, true);

        for (const Luau::LintWarning& warning : result->lintResult.warnings)
            add(warning, name, false);

        return StatusOk;
    }

    int addDefinitions(const std::string& name, std::string_view source)
    {
        Luau::unfreeze(frontend->globals.globalTypes);
        Luau::LoadDefinitionFileResult result =
            frontend->loadDefinitionFile(frontend->globals, frontend->globals.globalScope, source, name, false);
        Luau::freeze(frontend->globals.globalTypes);

        if (!result.success)
        {
            for (const Luau::ParseError& error : result.parseResult.errors)
                messages.push_back({name, "SyntaxError", error.getMessage(), error.getLocation(), true});

            if (result.module)
                for (const Luau::TypeError& error : result.module->errors)
                    add(error, name);

            return StatusInvalidDefinitions;
        }

        definitions.push_back(std::move(result));
        frontend->clear();
        return StatusOk;
    }
};

LT_API Analyzer* luauanalysis_create(const Options* options)
{
    try
    {
        return new Analyzer(*options);
    }
    catch (...)
    {
        return nullptr;
    }
}

LT_API void luauanalysis_destroy(Analyzer* analyzer)
{
    delete analyzer;
}

LT_API int luauanalysis_check(Analyzer* analyzer, const char* name, size_t nameSize, Report* report)
{
    return analyzer->run(*report, [&] { return analyzer->check(std::string(name, nameSize)); });
}

LT_API int luauanalysis_adddefinitions(
    Analyzer* analyzer,
    const char* name,
    size_t nameSize,
    const char* source,
    size_t sourceSize,
    Report* report
)
{
    return analyzer->run(*report, [&] { return analyzer->addDefinitions(std::string(name, nameSize), std::string_view(source, sourceSize)); });
}

LT_API int luauanalysis_markdirty(Analyzer* analyzer, const char* name, size_t nameSize, Report* report)
{
    return analyzer->run(*report, [&] {
        analyzer->frontend->markDirty(std::string(name, nameSize));
        return int(StatusOk);
    });
}

LT_API int luauanalysis_setresult(std::string* result, const char* data, size_t size)
{
    try
    {
        result->assign(data, size);
        return CallbackFound;
    }
    catch (...)
    {
        return CallbackFailed;
    }
}
