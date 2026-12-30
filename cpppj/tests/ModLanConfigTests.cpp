// Python 독립 벡터와 실제 CNG로 공통 LAN 구성 바이트/해시·거부 경계를 검사한다.
#include "TestSupport.h"
#include "platform/ModLanConfig.h"
#include "platform/ModContract.h"
#include <algorithm>
#include <filesystem>
#include <fstream>
#include <iterator>
#include <stdexcept>

namespace { // 신뢰 자산/공통 벡터를 읽을 뿐 게임/네트워크/사용자 저장을 열지 않는다.
using namespace netstorm::platform; // 실제 UTF-8 JSON 값이다.
using namespace netstorm::platform::modding; // 제품 구성 검증 장치다.
// 저장소의 명시한 고정 파일을 바이너리로 읽는다.
std::string Read(std::string_view path) { std::ifstream file(std::filesystem::path(NETSTORM_MOD_LAN_ROOT)/std::string(path),std::ios::binary);if(!file)throw std::runtime_error("LAN 구성 검사 자산 부재");return {std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()}; }
// 독립 Python 생성 벡터이며 제품 encoder 출력으로 기대값을 만들지 않는다.
Json Vectors() { const auto value=Json::Parse(Read("shared/modding/lan-v1/conformance/config-vectors.json"));if(!value)throw std::runtime_error("LAN 구성 벡터 JSON 오류");return *value; }
// 실제 미션에도 쓰는 고정 API/수학 바이트다.
ModRuntimeSources Sources() { return {Read("cpppj/assets/modding/v0/mod-api.js"),Read("cpppj/assets/modding/v0/mod-math.js")}; }
// 이미 WB가 검증/정규화한 원문을 Native 값 사본과 함께 전달한다.
std::vector<ModPackageResult> Packages(const Json& item) { std::vector<ModPackageResult> result;for(const auto& value:item["normalizedPackages"].Items()){ModPackageResult package;package.normalized=value.AsString();const auto parsed=Json::Parse(package.normalized);if(!parsed)throw std::runtime_error("정규화 검사 원문 오류");package.package=*parsed;package.succeeded=true;result.push_back(std::move(package));}return result; } // 입력 순서도 벡터 그대로 유지한다.
// JSON에 담은 wire hex를 실제 수신 바이트로 바꾼다.
std::vector<std::uint8_t> Bytes(std::string_view hex) { std::vector<std::uint8_t> result;for(std::size_t at=0;at<hex.size();at+=2)result.push_back(static_cast<std::uint8_t>(std::stoul(std::string(hex.substr(at,2)),nullptr,16)));return result; } // 벡터는 생성기가 보장한 짝수 hex다.
// 실제 수신/송신 거부만 기대하며 CNG/자산 장애는 검사 실패로 전달한다.
template<class F> bool Rejected(F operation) { try{operation();return false;}catch(const std::invalid_argument&){return true;}catch(const std::length_error&){return true;} }
// 유효 원문의 변경 사례를 만든다. 여기서는 AST를 실행하지 않는 호스트 사본 검사만 한다.
ModPackageResult Changed(ModPackageResult value,std::string_view field,std::string text) { auto manifest=value.package["manifest"];manifest.Set(std::string(field),std::move(text));value.package.Set("manifest",manifest);value.normalized=value.package.Dump();return value; }
} // namespace

// NUL과 UTF-8을 포함한 SHA-256 결과가 독립 벡터와 같은지 검사한다.
TEST_CASE(ModLanConfig_CngMatchesIndependentHashVectorsIncludingNulAndUtf8) {
    const auto vectors=Vectors();for(const auto& item:vectors["hashVectors"].Items())CHECK(ModLanSha256(item["text"].AsString())==item["sha256"].AsString()); // NUL 이후 바이트와 한글도 포함한다.
    CHECK(ModLanSha256("")=="e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855");
    CHECK(ModLanSha256(std::string_view{})==ModLanSha256(""));
}
// 기계 판독 계약 파일이 네이티브 프로필 상수와 일치하는지 검사한다.
TEST_CASE(ModLanConfig_MachineContractMatchesNativeProfileConstants) {
    const auto contract=Json::Parse(Read("shared/modding/lan-v1/contract.json"));CHECK(contract.has_value());if(!contract)return;
    CHECK((*contract)["version"].AsInt()==kModLanVersion);CHECK((*contract)["apiVersion"].AsString()==kApiVersion);CHECK((*contract)["mathProfile"].AsString()==kModLanMathProfile);CHECK((*contract)["execution"].AsString()==kModLanExecution);CHECK((*contract)["maxConfigBytes"].AsInt()==kModLanMaxConfigBytes);CHECK((*contract)["maxActiveMods"].AsInt()==kMaxInstalledMods);CHECK((*contract)["magicHex"].AsString()=="4e534d4c");CHECK((*contract)["emptyRuntimeSha256"].AsString()==std::string(64,'0'));
}
// 독립적으로 만든 네 wire 벡터와 구성 직렬화·해시를 대조한다.
TEST_CASE(ModLanConfig_FourIndependentCanonicalWireVectors) {
    const auto vectors=Vectors();const auto sources=Sources();CHECK(ModLanSha256(sources.api)==vectors["provenance"]["apiSha256"].AsString());CHECK(ModLanSha256(sources.math)==vectors["provenance"]["mathSha256"].AsString());
    // 빈 목록/한글 메타데이터/역순 입력2개/최대8개의 전체 wire를 대조한다.
    for(const auto& item:vectors["cases"].Items()){const auto packages=Packages(item);const auto config=MakeModLanConfig(packages,sources);CHECK(config.sha256==item["sha256"].AsString());CHECK(config.runtimeSha256==item["runtimeSha256"].AsString());const auto expected=Bytes(item["wireHex"].AsString());CHECK(EncodeModLanConfig(config)==expected);const auto decoded=DecodeModLanConfig(expected);CHECK(EncodeModLanConfig(decoded)==expected);CHECK(CompareModLanConfig(config,decoded).code.empty());CHECK(decoded.packages.size()==item["identities"].Items().size());}
}
// 정상 wire의 모든 잘린 접두어와 뒤에 붙은 바이트가 거부되는지 검사한다.
TEST_CASE(ModLanConfig_AllTruncatedPrefixesAndTrailingBytesAreRejected) {
    const auto vectors=Vectors();
    // 네 정상 wire의 모든 잘린 접두어를 수신기에서 확인한다.
    for(const auto& item:vectors["cases"].Items()){auto bytes=Bytes(item["wireHex"].AsString());for(std::size_t count=0;count<bytes.size();++count)CHECK(Rejected([&]{DecodeModLanConfig(std::span<const std::uint8_t>(bytes).first(count));}));bytes.push_back(0);CHECK(Rejected([&]{DecodeModLanConfig(bytes);}));}
}
// digest가 맞아도 신원·순서·프로필이 잘못된 구성은 거부되는지 검사한다.
TEST_CASE(ModLanConfig_ValidDigestDoesNotPermitBadIdentityOrderOrProfile) {
    const auto vectors=Vectors();for(const auto& item:vectors["invalid"].Items()){const auto bytes=Bytes(item["wireHex"].AsString());CHECK(Rejected([&]{DecodeModLanConfig(bytes);}));} // digest를 다시 계산한 독립 악성 선언17개다.
}
// 해시·길이·버전이 손상된 입력과 너무 큰 입력이 거부되는지 검사한다.
TEST_CASE(ModLanConfig_BoundedDecodeRejectsHashLengthAndVersionCorruption) {
    const auto vectors=Vectors();const auto original=Bytes(vectors["cases"].Items()[1]["wireHex"].AsString());auto bytes=original;bytes.back()^=1;CHECK(Rejected([&]{DecodeModLanConfig(bytes);}));bytes=original;bytes[4]=2;CHECK(Rejected([&]{DecodeModLanConfig(bytes);}));bytes=original;
    for(std::size_t at=8;at<12;++at)bytes[at]=255; // API 문자열 길이가 UINT32_MAX인 경우도 할당 전에 거부한다.
    CHECK(Rejected([&]{DecodeModLanConfig(bytes);}));bytes.assign(kModLanMaxConfigBytes+1,0);CHECK(Rejected([&]{DecodeModLanConfig(bytes);}));
}
// 모드 구성 비교가 목록·버전·내용·런타임의 차이를 서로 다른 코드로 알리는지 검사한다.
TEST_CASE(ModLanConfig_CompareReportsListVersionContentAndRuntimeSeparately) {
    const auto vectors=Vectors();auto packages=Packages(vectors["cases"].Items()[1]);const auto sources=Sources();const auto expected=MakeModLanConfig(packages,sources);const auto empty=MakeModLanConfig({},{});CHECK(CompareModLanConfig(expected,empty).code=="modListMismatch");
    auto changed=packages;changed[0]=Changed(changed[0],"version","2.0.0");CHECK(CompareModLanConfig(expected,MakeModLanConfig(changed,sources)).code=="modVersionMismatch");changed=packages;changed[0]=Changed(changed[0],"description","한 바이트도 별도 구성");const auto content=CompareModLanConfig(expected,MakeModLanConfig(changed,sources));CHECK(content.code=="modContentMismatch"&&content.id==expected.packages[0].id);auto other=sources;other.api+='\n';CHECK(CompareModLanConfig(expected,MakeModLanConfig(packages,other)).code=="modRuntimeMismatch");
}
// 해시나 순서를 바꾼 구성과 중복 ID는 직렬화에서 거부되는지 검사한다.
TEST_CASE(ModLanConfig_EncodingRejectsChangedHashOrderAndDuplicateIds) {
    const auto vectors=Vectors();auto packages=Packages(vectors["cases"].Items()[2]);const auto sources=Sources();auto config=MakeModLanConfig(packages,sources);config.sha256[0]=config.sha256[0]=='0'?'1':'0';CHECK(Rejected([&]{EncodeModLanConfig(config);}));config=MakeModLanConfig(packages,sources);std::reverse(config.packages.begin(),config.packages.end());CHECK(Rejected([&]{EncodeModLanConfig(config);}));packages[1]=packages[0];CHECK(Rejected([&]{MakeModLanConfig(packages,sources);}));config=MakeModLanConfig(Packages(vectors["cases"].Items()[1]),sources);config.packages[0].sha256.assign(64,'A');CHECK(Rejected([&]{EncodeModLanConfig(config);}));
}
// 빈 모드 목록은 자산에 의존하지 않고, 활성 목록은 길이 접두로 구별되는지 검사한다.
TEST_CASE(ModLanConfig_EmptyDoesNotUseAssetsAndActiveUsesLengthPrefixes) {
    const auto vectors=Vectors();const auto packages=Packages(vectors["cases"].Items()[1]);const auto empty=MakeModLanConfig({},{});CHECK(MakeModLanConfig({}, {std::string(4*1024*1024+1,'x'),""}).sha256==empty.sha256);CHECK(Rejected([&]{MakeModLanConfig(packages,{});}));
    const auto first=MakeModLanConfig(packages,{"ab","c"}),second=MakeModLanConfig(packages,{"a","bc"});CHECK(first.runtimeSha256!=second.runtimeSha256);CHECK(first.sha256!=second.sha256);
}
// 바뀌었거나 검증되지 않은 패키지, 크기·개수 초과가 거부되는지 검사한다.
TEST_CASE(ModLanConfig_ChangedUnvalidatedOversizedAndTooManyPackagesAreRejected) {
    const auto vectors=Vectors();auto packages=Packages(vectors["cases"].Items()[1]);const auto sources=Sources();auto changed=packages;changed[0].succeeded=false;CHECK(Rejected([&]{MakeModLanConfig(changed,sources);}));changed=packages;changed[0].normalized="{}";CHECK(Rejected([&]{MakeModLanConfig(changed,sources);}));changed=packages;changed[0].normalized.assign(1048577,' ');CHECK(Rejected([&]{MakeModLanConfig(changed,sources);}));changed.assign(9,packages.front());CHECK(Rejected([&]{MakeModLanConfig(changed,sources);}));changed=packages;changed[0]=Changed(changed[0],"apiVersion","0.1.1");CHECK(Rejected([&]{MakeModLanConfig(changed,sources);}));
}
// 직렬화가 입력 순서와 원본 바이트를 바꾸지 않는지 검사한다.
TEST_CASE(ModLanConfig_DoesNotMutateOriginalInputOrderOrSourceBytes) {
    const auto vectors=Vectors();const auto packages=Packages(vectors["cases"].Items()[2]);const auto sources=Sources();const auto before=packages[0].normalized+packages[1].normalized+sources.api+sources.math;const auto config=MakeModLanConfig(packages,sources);CHECK(before==packages[0].normalized+packages[1].normalized+sources.api+sources.math);CHECK(config.packages[0].id<config.packages[1].id);CHECK(ModLanSha256(packages[0].normalized)!=ModLanSha256(packages[0].package.Dump())); // WB 필드 순서와 Native map 재직렬화는 다른 바이트다.
}
