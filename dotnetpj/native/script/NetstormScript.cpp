// cpppj ScriptEngine(QuickJS-ng)을 C#이 부를 수 있는 작은 C 함수 묶음으로 감싼다.
// 사용법: create → load/invoke/evaluate(상태 반환) → result로 직전 결과 읽기 → destroy. 핸들 하나는 한 번에 한 스레드에서만 쓴다.
// JSValue와 엔진 포인터는 밖으로 내보내지 않으며, 모든 C++ 예외는 이 파일 안에서 끝낸다. C#으로 되부르는 콜백은 없다.
// 2026-12-25 MOD-2a(2.454)에서 추가했다.
#include "platform/ScriptEngine.h"
#include <algorithm>
#include <cstdint>
#include <cstring>
#include <exception>
#include <memory>
#include <string>
#include <vector>

// 내보내는 함수의 이름 꾸밈과 호출 규약을 고정한다.
#if defined(_WIN32)
#define NETSTORM_SCRIPT_API extern "C" __declspec(dllexport)
#else
#define NETSTORM_SCRIPT_API extern "C" __attribute__((visibility("default")))
#endif

namespace { // C 경계 안에서만 쓰는 상태다.
using netstorm::platform::ScriptEngine; // cpppj와 같은 엔진 소유자다.
using netstorm::platform::ScriptEngineLimits; // 메모리·스택·시간·JSON 한도다.
using netstorm::platform::ScriptEvaluation; // 직전 실행 결과다.
using netstorm::platform::ScriptModuleSource; // 메모리 안 모듈 원문이다.

// C# 핸들 하나가 소유하는 엔진과 직전 결과다. 결과 문자열은 다음 호출이나 destroy까지 유효하다.
struct ScriptHandle {
    std::unique_ptr<ScriptEngine> engine; // 모드 하나 또는 검증 한 번의 런타임이다.
    ScriptEvaluation last; // result가 빌려 주는 직전 결과다.
};

// 널 종단을 요구하지 않는 UTF-8 구간이다. C#의 같은 배치 구조체와 맞춘다.
struct ScriptText {
    const char* bytes; // 첫 바이트 주소다. 길이가 0이면 널이어도 된다.
    std::int32_t length; // 바이트 수다.
};

// 직전 결과를 값으로 옮기는 고정 배치다. 문자열은 핸들이 소유한 메모리를 가리킨다.
struct ScriptResultView {
    std::int32_t succeeded; // 1이면 성공이다.
    std::int32_t memoryLimitReached; // 1이면 메모리 한도로 할당을 거절했다.
    std::int32_t timeLimitReached; // 1이면 시간 한도로 실행을 끊었다.
    std::int32_t textLength; // text의 바이트 수다.
    const char* text; // 결과 또는 오류 설명이다.
    std::int32_t codeLength; // code의 바이트 수다.
    std::int32_t reserved; // 8바이트 정렬을 맞추는 0이다.
    const char* code; // 공통 오류 코드다. 없으면 길이 0이다.
};

// 구간을 문자열 사본으로 바꾼다.
std::string Copy(const ScriptText& text) {
    return text.length > 0 && text.bytes ? std::string(text.bytes, static_cast<std::size_t>(text.length)) : std::string();
}

// 호출 하나를 실행하고 C++ 예외도 같은 결과 형식의 실패로 남긴다. 성공하면 1이다.
template<class Call> std::int32_t Run(ScriptHandle* handle, Call&& call) noexcept {
    if (!handle || !handle->engine) return 0;
    try {
        handle->last = {};
        handle->last = call(*handle->engine);
        return handle->last.succeeded ? 1 : 0;
    } catch (const std::exception& error) {
        try { handle->last = {}; handle->last.errorCode = "scriptError"; handle->last.text = error.what(); } catch (...) {}
    } catch (...) {
        try { handle->last = {}; handle->last.errorCode = "scriptError"; handle->last.text = "native script failure"; } catch (...) {}
    }
    return 0;
}
} // namespace

// 엔진을 만든다. 실패하면 널이며 이유를 errorBuffer에 널 종단 UTF-8로 쓴다.
NETSTORM_SCRIPT_API ScriptHandle* ns_script_create(std::uint64_t memoryBytes, std::uint64_t stackBytes, std::uint32_t timeLimitMilliseconds, std::uint64_t jsonBytes, char* errorBuffer, std::int32_t errorCapacity) {
    // 널이 아닌 버퍼에만 잘라 쓴다.
    const auto report = [&](const char* text) {
        if (!errorBuffer || errorCapacity <= 0) return;
        const auto length = std::min<std::size_t>(std::strlen(text), static_cast<std::size_t>(errorCapacity) - 1);
        std::memcpy(errorBuffer, text, length); errorBuffer[length] = '\0';
    };
    report("");
    try {
        auto handle = std::make_unique<ScriptHandle>();
        ScriptEngineLimits limits;
        limits.memoryBytes = static_cast<std::size_t>(memoryBytes); limits.stackBytes = static_cast<std::size_t>(stackBytes);
        limits.timeLimitMilliseconds = timeLimitMilliseconds; limits.synchronousJsonBytes = static_cast<std::size_t>(jsonBytes);
        handle->engine = std::make_unique<ScriptEngine>(limits);
        return handle.release();
    } catch (const std::exception& error) { report(error.what()); }
    catch (...) { report("native script failure"); }
    return nullptr;
}

// 엔진과 직전 결과를 반납한다. 널은 아무 일도 하지 않는다.
NETSTORM_SCRIPT_API void ns_script_destroy(ScriptHandle* handle) { delete handle; }

// 짧은 전역 코드를 평가한다. 시작 자체 검사만 사용하며 모드 원문은 load로만 실행한다.
NETSTORM_SCRIPT_API std::int32_t ns_script_evaluate(ScriptHandle* handle, ScriptText source, ScriptText fileName) {
    return Run(handle, [&](ScriptEngine& engine) { return engine.Evaluate(Copy(source), Copy(fileName)); });
}

// 메모리 모듈 묶음을 한 번 적재하고 entry의 default 함수를 보관한다. input이 있으면 같은 시간 예산에서 첫 호출까지 한다.
NETSTORM_SCRIPT_API std::int32_t ns_script_load(ScriptHandle* handle, const ScriptText* names, const ScriptText* sources, std::int32_t count, ScriptText entry, ScriptText input) {
    return Run(handle, [&](ScriptEngine& engine) {
        std::vector<ScriptModuleSource> modules;
        // 호출자의 고정 메모리는 이 호출 동안만 유효하므로 이름과 원문을 모두 복사한다.
        for (std::int32_t index = 0; index < count; ++index) modules.push_back({Copy(names[index]), Copy(sources[index])});
        return engine.LoadSynchronousModules(modules, Copy(entry), Copy(input));
    });
}

// 보관한 default 함수에 JSON 하나를 넘기고 JSON 결과를 받는다.
NETSTORM_SCRIPT_API std::int32_t ns_script_invoke(ScriptHandle* handle, ScriptText input) {
    return Run(handle, [&](ScriptEngine& engine) { return engine.InvokeSynchronousJson(Copy(input)); });
}

// 직전 결과를 빌려 준다. 다음 실행이나 destroy 전에 복사해야 한다.
NETSTORM_SCRIPT_API void ns_script_result(const ScriptHandle* handle, ScriptResultView* view) {
    if (!view) return;
    *view = {};
    if (!handle) return;
    const auto& last = handle->last;
    view->succeeded = last.succeeded; view->memoryLimitReached = last.memoryLimitReached; view->timeLimitReached = last.timeLimitReached;
    view->textLength = static_cast<std::int32_t>(last.text.size()); view->text = last.text.data();
    view->codeLength = static_cast<std::int32_t>(last.errorCode.size()); view->code = last.errorCode.data();
}

// 엔진 할당자가 센 현재 힙 사용량이다.
NETSTORM_SCRIPT_API std::uint64_t ns_script_memory_used(const ScriptHandle* handle) { return handle && handle->engine ? handle->engine->MemoryUsedBytes() : 0; }

// "QuickJS-ng 0.18.0" 같은 엔진 이름을 버퍼에 널 종단으로 쓰고 전체 길이를 돌려준다.
NETSTORM_SCRIPT_API std::int32_t ns_script_version(char* buffer, std::int32_t capacity) {
    try {
        const auto text = ScriptEngine::EngineVersion();
        if (buffer && capacity > 0) {
            const auto length = std::min<std::size_t>(text.size(), static_cast<std::size_t>(capacity) - 1);
            std::memcpy(buffer, text.data(), length); buffer[length] = '\0';
        }
        return static_cast<std::int32_t>(text.size());
    } catch (...) { return 0; }
}
