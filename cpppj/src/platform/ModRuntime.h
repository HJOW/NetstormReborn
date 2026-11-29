// 모드 한 개/미션 한 번의 QuickJS 실행 수명이다. CP-MOD-3 패키지 검증과 CP-MOD-4 실제 Session은 별도 계층이다.
#pragma once
#include "platform/Json.h"
#include "platform/ModPackage.h"
#include "platform/ScriptEngine.h"
#include <memory>
#include <string>
#include <vector>

namespace netstorm::platform::modding { // 파일/게임 참조 대신 검증된 소스와 JSON 사본만 받는 모드 경계다.
// 등록 또는 사건 실행의 결과다. 실패한 사건의 명령/로그를 출력에 남기지 않는다.
struct ModExecution {
    bool succeeded = false; // 예외/자원 초과 없이 출력 검증까지 마쳤는지다.
    Json output; // 성공 시 공통 {eventSequence,commands,logs} 값 사본이다.
    std::string code; // 실패 시 공통 오류 코드다.
    std::string message; // 오류 문맥/가능한 JS 스택이다.
};

// 배포에서 읽은 신뢰 API/고정 수학 원문이다. 사용자 모듈을 이 자료로 대신하지 않는다.
struct ModRuntimeSources {
    std::string api; // WB와 같은 공개 API/독립 RNG 구현이다.
    std::string math; // stdlib-fdlibm-js-v0의 단일 ES 모듈이다.
};

// 같은 WB 순수 API를 독립 runtime/context에서 실행한다. 한 미션마다 새 객체를 만든다.
// API 원문은 신뢰 배포 자산에서, modules/entry는 검증된 패키지에서 전달해야 한다.
class ModRuntime {
public:
    // 생성은 실행하지 않는다. 파일/게임/난수 소유자 대신 최초 미션 seed의 사본을 받는다.
    ModRuntime(std::string id, std::uint32_t sessionSeed, ModRuntimeSources trustedSources, std::vector<ScriptModuleSource> modules, std::string entry);
    ~ModRuntime(); // 남은 구독/JS 전역/난수와 엔진을 함께 반납한다.
    ModRuntime(const ModRuntime&) = delete; // 런타임의 단독 소유권을 복제하지 않는다.
    ModRuntime& operator=(const ModRuntime&) = delete; // 활성 실행 상태를 다른 모드로 대입하지 않는다.
    ModExecution Register(); // 모듈 평가와 default 등록을 합쳐 계약의 한 시간 예산 안에서 실행한다.
    ModExecution Dispatch(const Json& event, const Json& snapshot); // 같은 경계의 JSON 사본을 동기로 공급한다.
    void Dispose(); // 종료/교체/오류에서 즉시 반납한다. 여러 번 호출해도 안전하다.
    bool Disabled() const; // 반납되거나 실패해 더는 실행할 수 없는지다.
    std::size_t MemoryUsedBytes() const; // 활성 JS 힙의 실제 예산 사용량이다. 반납 후에는0이다.
    const ModExecution& LastFailure() const; // 마지막 실패만 읽는다. 성공 출력을 장기로 보관하지 않는다.
private:
    ModExecution Finish(ScriptEvaluation result); // 엔진 결과를 검증하고 실패 시 이 모드만 반납한다.
    ModExecution Fail(std::string code, std::string message); // 오류 기록 뒤 JS 참조/구독을 전부 놓는다.
    std::string id_; // 원본 게임 ID와 무관한 공개 모드 식별자다.
    std::uint32_t seed_; // 게임 난수를 소비하지 않는 최초 미션 seed 사본이다.
    ModRuntimeSources trustedSources_; // 호스트가 확보한 WB 공개 API와 고정 JS 수학이다.
    std::vector<ScriptModuleSource> modules_; // 한 미션에서 고정한 패키지 원문 사본이다.
    std::string entry_; // 패키지 엔트리의 정규화된 상대 이름이다.
    std::unique_ptr<ScriptEngine> engine_; // 이 모드만의 runtime/context다.
    bool registered_ = false; // 모듈을 다시 로드하거나 중복 등록하지 않게 한다.
    bool disabled_ = false; // 실패/종료/명시 반납이 현재 실행을 먼저 끈다.
    ModExecution lastFailure_; // UI/저장 계층에 전달할 진단 사본이다.
};
// 비실행 검증을 통과한 정규화 패키지만 실제 메모리 모듈 실행기로 연결한다. 아직 entry를 실행하지 않는다.
std::unique_ptr<ModRuntime> CreateValidatedModRuntime(const ModPackageResult& package, std::uint32_t sessionSeed, ModRuntimeSources trustedSources);
} // namespace netstorm::platform::modding
