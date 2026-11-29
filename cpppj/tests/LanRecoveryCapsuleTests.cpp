// 독립 Python 이진 벡터와 실제 신뢰 Acorn으로 복구 원문 자료만 검증한다.
#include "TestSupport.h"
#include "client/LanRecoveryCapsule.h"
#include "platform/ModContract.h"
#include <algorithm>
#include <filesystem>
#include <fstream>
#include <iterator>
#include <stdexcept>

namespace { // 게임/원본/현재 설치/사용자 파일을 열거나 실행하지 않는 고정 자료 검사다.
using namespace netstorm::client; // 별도 복구 자료의 값 경계다.
using namespace netstorm::platform; // 공통 JSON/신뢰 검증 자료다.
namespace api=netstorm::platform::modding; // 패키지 검증과 기존 LAN 해시를 사용한다.
// 명시 저장소 파일만 읽으며 생성/수정하지 않는다.
std::string CapsuleRead(const std::filesystem::path& path){std::ifstream file(path,std::ios::binary);if(!file)throw std::runtime_error("Missing capsule fixture");return {std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()};}
// 현재 소스 파일의 절대 경로로 저장소를 선택한다.
std::filesystem::path CapsuleRoot(){return std::filesystem::path(__FILE__).parent_path().parent_path().parent_path();}
// 기계 형식의 고정 벡터는 구문 오류를 성공 빈 값으로 바꾸지 않는다.
Json CapsuleJson(const std::filesystem::path& path){const auto parsed=Json::Parse(CapsuleRead(path));if(!parsed)throw std::runtime_error("Invalid capsule fixture JSON");return *parsed;}
// 두 독립 생성기의 결과를 선택한다.
Json CapsuleVectors(){return CapsuleJson(CapsuleRoot()/"cpppj/tests/fixtures/lan-recovery-capsule-v1.json");}
// 파일의 명시 hex를 입력 바이트로만 변환한다.
std::vector<std::uint8_t> CapsuleHex(std::string_view hex){
    const auto nibble=[](char value){if(value>='0'&&value<='9')return unsigned(value-'0');if(value>='a'&&value<='f')return unsigned(value-'a'+10);throw std::runtime_error("Invalid fixture hex");}; // 벡터 생성기의 소문자 출력만 허용한다.
    if(hex.size()%2)throw std::runtime_error("Odd fixture hex");std::vector<std::uint8_t> result;
    for(std::size_t index=0;index<hex.size();index+=2)result.push_back(static_cast<std::uint8_t>(nibble(hex[index])*16+nibble(hex[index+1]))); // 순서를 바꾸지 않는다.
    return result;
}
// 실제 EXE 배포 자료와 같은 신뢰 파일을 검사에만 명시 읽는다.
struct CapsuleSources {
    api::ModValidationSources validation; // guest를 평가하지 않는 API/패키지 규칙/Acorn이다.
    api::ModRuntimeSources runtime; // 구성 해시에 묶일 API/고정 JS 수학이다.
    CapsuleSources(){const auto root=CapsuleRoot();validation={CapsuleRead(root/"cpppj/assets/modding/v0/mod-api.js"),CapsuleRead(root/"cpppj/assets/modding/v0/mod-package.js"),CapsuleRead(root/"cpppj/third_party/acorn/acorn.mjs")};runtime={validation.api,CapsuleRead(root/"cpppj/assets/modding/v0/mod-math.js")};} // 사용자 capsule의 JS를 신뢰 파일 대신 사용하지 않는다.
};
// 독립 자료의 의미 값으로 생산 입력을 만들며 이진 출력은 별도로 대조한다.
LanRecoveryCapsule CapsuleCase(const Json& sample,const CapsuleSources& sources){
    LanRecoveryCapsule result;result.battleId=static_cast<std::uint32_t>(sample["battleId"].AsInt());result.seed=static_cast<std::uint32_t>(sample["seed"].AsInt());std::vector<std::pair<std::uint32_t,std::uint32_t>> routes;
    for(const auto& route:sample["routes"].Items())routes.emplace_back(static_cast<std::uint32_t>(route["subscriber"].AsInt()),static_cast<std::uint32_t>(route["port"].AsInt())); // 넓은 검증 입력 그대로 전달한다.
    result.routes=std::make_shared<const LanBattleRoutes>(routes);const auto configs=CapsuleJson(CapsuleRoot()/"shared/modding/lan-v1/conformance/config-vectors.json");std::vector<api::ModPackageResult> packages;api::ModPackageValidator validator(sources.validation);
    for(const auto& normalized:configs["cases"].Items().at(static_cast<std::size_t>(sample["configCase"].AsInt()))["normalizedPackages"].Items()){auto package=validator.Validate(normalized.AsString());CHECK(package.succeeded);packages.push_back(std::move(package));} // 현재 검증기에서 성공한 원문만 생산 인코더에 준다.
    result.frozen=netstorm::client::modding::FreezeModLanSnapshot(std::move(packages),sources.runtime);
    for(const auto& fault:sample["faultedIds"].Items())result.faultedIds.insert(fault.AsString()); // 공개 고정 목록을 줄이지 않는다.
    return result;
}
// 변조 본문의 해시도 다시 계산하여 digest 검사보다 깊은 필드 검증을 통과시킨다.
void CapsuleRehash(std::vector<std::uint8_t>& bytes){bytes.resize(bytes.size()-32);const auto hex=api::ModLanSha256({reinterpret_cast<const char*>(bytes.data()),bytes.size()});const auto digest=CapsuleHex(hex);bytes.insert(bytes.end(),digest.begin(),digest.end());}
// 명세의 특정 DWORD만 바꾸는 독립 손상 입력이다.
void CapsulePut(std::vector<std::uint8_t>& bytes,std::size_t at,std::uint32_t value){for(unsigned index=0;index<4;++index)bytes.at(at+index)=static_cast<std::uint8_t>(value>>(index*8));} // 이웃 필드를 수정하지 않는다.
// fixture의 DWORD는 제품 Reader를 호출하지 않고 조립한다.
std::uint32_t CapsuleGet(const std::vector<std::uint8_t>& bytes,std::size_t at){std::uint32_t result{};for(unsigned index=0;index<4;++index)result|=std::uint32_t(bytes.at(at+index))<<(index*8);return result;} // 독립 offset 계산에만 사용한다.
// 어떤 검사 실패도 손상 입력의 정상 복구로 취급하지 않는다.
template<class F> bool CapsuleFails(F action){try{action();return false;}catch(const std::exception&){return true;}}
} // namespace

// 빈/유니코드/역순 입력 둘/최대8개의 정확 바이트를 Python struct/hashlib 결과와 대조한다.
TEST_CASE(LanRecoveryCapsule_IndependentFourVectorsAndFullDeclarations){
    const CapsuleSources sources;const auto vectors=CapsuleVectors();std::size_t checked{};
    for(const auto& sample:vectors["cases"].Items()){ // 각 독립 wire/의미 값을 새 입력으로 대조한다.
        const auto capsule=CapsuleCase(sample,sources);const auto expected=CapsuleHex(sample["wireHex"].AsString());const auto encoded=EncodeLanRecoveryCapsule(capsule);CHECK(encoded==expected);CHECK(api::ModLanSha256({reinterpret_cast<const char*>(encoded.data()),encoded.size()})==sample["sha256"].AsString());
        const auto restored=DecodeLanRecoveryCapsule(expected,sources.validation,sources.runtime);CHECK(EncodeLanRecoveryCapsule(restored)==expected && restored.battleId==capsule.battleId && restored.seed==capsule.seed && restored.faultedIds==capsule.faultedIds);CHECK(restored.frozen->config.sha256==capsule.frozen->config.sha256 && restored.frozen->packages.size()==capsule.frozen->packages.size());
        CHECK(restored.routes->Entries().size()==capsule.routes->Entries().size());for(const auto& route:capsule.routes->Entries())CHECK(restored.routes->Find(route.subscriber)==route.port); // 자기/다른 참가자의 포트를 모두 보존한다.
        ++checked;
    }
    CHECK(checked==4);
}

// 빈 구성은 실행/검증 자산 없이 복원하고 잘못 공급된 신뢰 원문도 사용하지 않는다.
TEST_CASE(LanRecoveryCapsule_EmptyProfileDoesNotRequireOrRetainTrustedJs){
    const auto wire=CapsuleHex(CapsuleVectors()["cases"].Items()[0]["wireHex"].AsString());const auto restored=DecodeLanRecoveryCapsule(wire);CHECK(restored.seed==0&&restored.frozen->packages.empty()&&restored.faultedIds.empty()&&restored.frozen->sources.api.empty()&&restored.frozen->sources.math.empty());
    CHECK(EncodeLanRecoveryCapsule(DecodeLanRecoveryCapsule(wire,{"throw 1","throw 2","throw 3"},{"different","throw 4"}))==wire);
}

// 모든 잘린 접두어/단일 바이트 변경은 신뢰 검증기를 시작하지 않고 무결성에서 거부된다.
TEST_CASE(LanRecoveryCapsule_TruncatedPrefixesAndDigestMutation){
    const auto wire=CapsuleHex(CapsuleVectors()["cases"].Items()[1]["wireHex"].AsString());
    for(std::size_t length=0;length<wire.size();++length)CHECK(CapsuleFails([&]{static_cast<void>(DecodeLanRecoveryCapsule(std::span(wire).first(length)));})); // 전체1155바이트의 모든 불완전 접두어다.
    for(const std::size_t at:{std::size_t(0),std::size_t(12),wire.size()/2,wire.size()-1}){auto changed=wire;changed[at]^=1;CHECK(CapsuleFails([&]{static_cast<void>(DecodeLanRecoveryCapsule(changed));}));} // header/seed/guest/digest를 구별한다.
}

// 본문 해시를 유효하게 다시 만들어도 버전/ID/포트/개수/정렬 위반은 거부된다.
TEST_CASE(LanRecoveryCapsule_RehashedMalformedFieldsAndTrailingBytes){
    const auto wire=CapsuleHex(CapsuleVectors()["cases"].Items()[0]["wireHex"].AsString());const auto packageCountAt=48U+CapsuleGet(wire,44); // 명세의 두 route 뒤 LP config 위치를 독립 계산한다.
    const std::array<std::pair<std::size_t,std::uint32_t>,17> changes{{{8,2},{12,0},{16,2},{16,1},{20,1},{24,0},{24,9},{24,0xffffffffU},{28,0},{36,0x610001},{36,1},{32,0},{32,65536},{44,0},{44,4097},{44,0xffffffffU},{packageCountAt,1}}}; // 모두 digest 이후의 실제 필드 오류다.
    for(const auto& [at,value]:changes){auto changed=wire;CapsulePut(changed,at,value);CapsuleRehash(changed);CHECK(CapsuleFails([&]{static_cast<void>(DecodeLanRecoveryCapsule(changed));}));} // 성공 빈 값/절삭 포트를 허용하지 않는다.
    auto trailing=wire;trailing.insert(trailing.end()-32,0x42);CapsuleRehash(trailing);CHECK(CapsuleFails([&]{static_cast<void>(DecodeLanRecoveryCapsule(trailing));}));
    auto unknownFault=wire;CapsulePut(unknownFault,packageCountAt+4,1);const std::array<std::uint8_t,5> id{{1,0,0,0,'x'}};unknownFault.insert(unknownFault.end()-32,id.begin(),id.end());CapsuleRehash(unknownFault);CHECK(CapsuleFails([&]{static_cast<void>(DecodeLanRecoveryCapsule(unknownFault));}));
}

// 실제 EXE 자료의 API/수학이 고정 구성과 다르면 원문을 정상 복원하지 않는다.
TEST_CASE(LanRecoveryCapsule_TrustedRuntimeAndValidatorMismatch){
    const CapsuleSources sources;const auto wire=CapsuleHex(CapsuleVectors()["cases"].Items()[1]["wireHex"].AsString());CHECK(CapsuleFails([&]{static_cast<void>(DecodeLanRecoveryCapsule(wire));}));
    auto runtime=sources.runtime;runtime.math+="\n// 다른 신뢰 자료";CHECK(CapsuleFails([&]{static_cast<void>(DecodeLanRecoveryCapsule(wire,sources.validation,runtime));}));
    auto validation=sources.validation;validation.api+="\n// 다른 API";CHECK(CapsuleFails([&]{static_cast<void>(DecodeLanRecoveryCapsule(wire,validation,sources.runtime));}));
    validation=sources.validation;validation.parser="throw 7;";CHECK(CapsuleFails([&]{static_cast<void>(DecodeLanRecoveryCapsule(wire,validation,sources.runtime));}));
}

// 정확히 재해시된 선언이라도 guest AST/정규화가 실패하면 거부하며 최상위 guest는 실행하지 않는다.
TEST_CASE(LanRecoveryCapsule_RevalidatesAstAndNormalizationWithoutExecutingGuest){
    const CapsuleSources sources;const auto sample=CapsuleVectors()["cases"].Items()[1];auto capsule=CapsuleCase(sample,sources);capsule.faultedIds.clear();
    auto package=capsule.frozen->packages.front();auto modules=package.package["modules"];const auto entry=package.package["manifest"]["entry"].AsString();modules.Set(entry,"throw 7; export default ns=>{};");package.package.Set("modules",modules);package.normalized=package.package.Dump();api::ModPackageValidator validator(sources.validation);package=validator.Validate(package.normalized);CHECK(package.succeeded);capsule.frozen=netstorm::client::modding::FreezeModLanSnapshot({package},sources.runtime);const auto wire=EncodeLanRecoveryCapsule(capsule);CHECK(DecodeLanRecoveryCapsule(wire,sources.validation,sources.runtime).frozen->packages.front().normalized==package.normalized);
    for(int kind=0;kind<2;++kind){ // 손상 파일이 정상 해시/선언을 함께 만든 경우도 정적 재검증해야 한다.
        auto forged=package;if(!kind){auto bad=forged.package["modules"];bad.Set(entry,"export default ns=>{eval('1');};");forged.package.Set("modules",std::move(bad));forged.normalized=forged.package.Dump();}else forged.normalized=" "+forged.normalized;
        capsule.frozen=netstorm::client::modding::FreezeModLanSnapshot({forged},sources.runtime);const auto hostile=EncodeLanRecoveryCapsule(capsule);CHECK(CapsuleFails([&]{static_cast<void>(DecodeLanRecoveryCapsule(hostile,sources.validation,sources.runtime));}));
    }
}

// 생산 입력도 고정 선언과 로컬 오류 부분집합을 확인하며 기본 생성 빈 값은 게시하지 않는다.
TEST_CASE(LanRecoveryCapsule_EncodeIdentityFaultAndSnapshotGuards){
    const CapsuleSources sources;const auto samples=CapsuleVectors()["cases"];auto capsule=CapsuleCase(samples.Items()[1],sources);const auto original=capsule;
    capsule.routes.reset();CHECK(CapsuleFails([&]{EncodeLanRecoveryCapsule(capsule);}));capsule=original;capsule.frozen.reset();CHECK(CapsuleFails([&]{EncodeLanRecoveryCapsule(capsule);}));capsule=original;capsule.battleId=0;CHECK(CapsuleFails([&]{EncodeLanRecoveryCapsule(capsule);}));
    capsule=original;capsule.faultedIds.insert("missing.mod");CHECK(CapsuleFails([&]{EncodeLanRecoveryCapsule(capsule);}));capsule=original;auto changed=std::make_shared<netstorm::client::modding::ModLanSnapshot>(*capsule.frozen);changed->config.sha256.assign(64,'0');capsule.frozen=changed;CHECK(CapsuleFails([&]{EncodeLanRecoveryCapsule(capsule);}));
    capsule=CapsuleCase(samples.Items()[0],sources);capsule.seed=1;CHECK(CapsuleFails([&]{EncodeLanRecoveryCapsule(capsule);}));capsule.seed=0;capsule.faultedIds.insert("missing.mod");CHECK(CapsuleFails([&]{EncodeLanRecoveryCapsule(capsule);}));
}

// 할당된 전체 입력은 제한 크기를 넘으면 해시/검증 전에 거절한다.
TEST_CASE(LanRecoveryCapsule_OversizedInputIsRejected){
    const std::vector<std::uint8_t> oversized(kLanRecoveryCapsuleMaxBytes+1,0);CHECK(CapsuleFails([&]{static_cast<void>(DecodeLanRecoveryCapsule(oversized));}));
}
