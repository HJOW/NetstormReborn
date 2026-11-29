// 공통 모드 패키지를 실제 구문 분석기로 검증한다. 검증 중 사용자 모듈은 실행하지 않는다.
#pragma once
#include "platform/Json.h"
#include <string>
#include <string_view>

namespace netstorm::platform::modding { // 선언/정적 모듈 검증과 게임 실행 수명을 분리한다.
// 배포 자료에서 확보한 검증기 원문이다. 사용자 패키지 안의 소스로 대신할 수 없다.
struct ModValidationSources {
    std::string api; // WB 공통 API 원문이다.
    std::string package; // WB 공통 패키지/AST 규칙 원문이다.
    std::string parser; // 고정 Acorn8.19.0 ES 모듈 원문이다.
};
// 검증된 공통 패키지와 오류 사본이다. 정상 원문을 자동 교정하거나 실행하지 않는다.
struct ModPackageResult {
    bool succeeded = false; // 모든 선언/경로/구문 검사에 통과했는지다.
    Json package; // 검증된 manifest/modules의 값 사본이다.
    std::string normalized; // WB와 같은 정규화 패키지 원문이다. 관리 경합/내용 해시에 사용한다.
    std::string code; // 실패 시 공통 오류 코드다.
    std::string message; // 실패 원인/구문 위치다.
};
// 신뢰 parser/API만 QuickJS에서 실행하며 guest entry/default/최상위 코드는 평가하지 않는다.
class ModPackageValidator {
public:
    explicit ModPackageValidator(ModValidationSources sources); // 신뢰 원문 사본을 보관하며 생성 때 JS를 실행하지 않는다.
    ModPackageResult Validate(std::string_view utf8) const; // UTF-8/선언/중복/모든 모듈 AST를 검사한다.
private:
    ModPackageResult ValidateOnWorker(std::string_view utf8) const; // 신뢰 Acorn 분석 전용 스택에서 수행한다.
    ModValidationSources sources_; // 호출마다 새 검증 runtime에 넣는 고정 신뢰 소스다.
};
} // namespace netstorm::platform::modding
