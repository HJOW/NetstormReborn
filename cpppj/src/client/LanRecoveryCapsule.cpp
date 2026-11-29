// 제한된 이진 자료의 무결성/정규 순서와 신뢰 자료 일치를 먼저 확인한다.
#include "client/LanRecoveryCapsule.h"
#include "platform/ModContract.h"
#include <algorithm>
#include <array>
#include <memory>
#include <stdexcept>

namespace netstorm::client { // Native 파일/소켓/현재 설치/게임 RNG는 읽거나 변경하지 않는다.
namespace { // 길이 검사와 정규 BYTE 순서만 담당한다.
namespace api=platform::modding; // 기존 공통 검증/해시 정의를 그대로 재사용한다.
constexpr std::string_view kMagic="NSLCAP01"; // 게임 TCP 입장 magic과 다른 사용자 복구 자료의 표식이다.
// 손상/비정규 자료의 원인을 같은 복구 오류 경계로 전달한다.
[[noreturn]] void Invalid(const char* message){throw std::invalid_argument(message);}
// 이진 문자열은 UTF-8로 해석하지 않고 정확 바이트를 해시한다.
std::string Digest(std::span<const std::uint8_t> bytes){return api::ModLanSha256({reinterpret_cast<const char*>(bytes.data()),bytes.size()});}
// 해시 함수의 소문자 hex를 파일의 정확32BYTE로 바꾼다.
std::array<std::uint8_t,32> DigestBytes(std::span<const std::uint8_t> bytes){
    const auto hex=Digest(bytes);std::array<std::uint8_t,32> result{}; // 공통 SHA256의 정상64자리 결과다.
    const auto nibble=[](char value){return static_cast<unsigned>(value<='9'?value-'0':value-'a'+10);}; // 공통 해시 출력만 입력으로 받는다.
    for(std::size_t index=0;index<result.size();++index)result[index]=static_cast<std::uint8_t>(nibble(hex[index*2])*16+nibble(hex[index*2+1])); // 모든 바이트를 순서대로 보존한다.
    return result;
}
// 전체 상한을 넘기는 할당 전에 실패하며 암묵적 부호/호스트 정렬을 사용하지 않는다.
struct Writer {
    std::vector<std::uint8_t> bytes; // 아직 SHA256을 붙이지 않은 정규 본문이다.
    void Put(std::span<const std::uint8_t> value){if(value.size()>kLanRecoveryCapsuleMaxBytes-32-bytes.size())Invalid("Oversized LAN recovery capsule");bytes.insert(bytes.end(),value.begin(),value.end());} // 마지막 digest32BYTE의 공간을 남긴다.
    void Number(std::uint32_t value){std::array<std::uint8_t,4> part{};for(unsigned index=0;index<4;++index)part[index]=static_cast<std::uint8_t>(value>>(index*8));Put(part);} // 정확한 little endian DWORD다.
    void Text(std::string_view value,std::size_t limit){if(value.size()>limit)Invalid("Oversized LAN recovery text");Number(static_cast<std::uint32_t>(value.size()));Put({reinterpret_cast<const std::uint8_t*>(value.data()),value.size()});} // NUL/문자 수가 아닌 UTF-8 BYTE 길이다.
};
// digest를 제외한 검증 입력을 빌리며 길이를 확인하기 전에는 할당하지 않는다.
struct Reader {
    std::span<const std::uint8_t> bytes; // 호출자가 소유한 상한 이내 본문이다.
    std::size_t at=0; // 마지막 검증 바이트 다음 위치다.
    std::span<const std::uint8_t> Take(std::size_t count){if(count>bytes.size()-at)Invalid("Truncated LAN recovery capsule");const auto result=bytes.subspan(at,count);at+=count;return result;} // 남은 범위 안의 값만 반환한다.
    std::uint32_t Number(){const auto part=Take(4);std::uint32_t value{};for(unsigned index=0;index<4;++index)value|=std::uint32_t(part[index])<<(index*8);return value;} // 부호/정렬과 독립적으로 조립한다.
    std::uint32_t Count(std::size_t limit){const auto value=Number();if(value>limit)Invalid("Oversized LAN recovery count");return value;} // 외부 길이/개수 상한을 먼저 확인한다.
    std::string Text(std::size_t limit){const auto part=Take(Count(limit));return {part.begin(),part.end()};} // 최대 길이를 검사한 뒤에만 문자열을 만든다.
};
// 로컬 오류 중지는 선언을 줄이지 않으며 고정 구성 안의 ID만 허용한다.
void CheckFaults(const api::ModLanConfig& config,const std::set<std::string>& faults){
    if(faults.size()>config.packages.size())Invalid("Too many LAN recovery fault IDs");
    for(const auto& id:faults)if(std::none_of(config.packages.begin(),config.packages.end(),[&](const auto& package){return package.id==id;}))Invalid("Unknown LAN recovery fault ID"); // 없는 설치/이전 전투의 ID를 섞지 않는다.
}
} // namespace

// 신뢰 검증 사본의 패키지 순서만 정렬하고 원문/현재 설정을 수정하지 않는다.
std::vector<std::uint8_t> EncodeLanRecoveryCapsule(const LanRecoveryCapsule& capsule){
    if(!capsule.routes||capsule.routes->Entries().empty()||!capsule.frozen||!capsule.battleId)Invalid("Missing LAN recovery identity/routes");
    const auto& frozen=*capsule.frozen;const auto config=api::MakeModLanConfig(frozen.packages,frozen.sources);const auto wire=api::EncodeModLanConfig(config);
    if(wire!=api::EncodeModLanConfig(frozen.config))Invalid("Changed LAN recovery frozen configuration");
    if(frozen.packages.empty()&&capsule.seed)Invalid("Empty LAN recovery has a MOD seed");CheckFaults(config,capsule.faultedIds);
    Writer out;out.Put({reinterpret_cast<const std::uint8_t*>(kMagic.data()),kMagic.size()});out.Number(1);out.Number(capsule.battleId);out.Number(frozen.packages.empty()?0:1);out.Number(capsule.seed);out.Number(static_cast<std::uint32_t>(capsule.routes->Entries().size()));
    for(const auto& route:capsule.routes->Entries()){out.Number(route.subscriber);out.Number(route.port);} // 이미 검증된 ID 오름차순이며 같은 포트는 허용한다.
    out.Number(static_cast<std::uint32_t>(wire.size()));out.Put(wire);
    std::vector<const api::ModPackageResult*> packages;for(const auto& package:frozen.packages)packages.push_back(&package); // 원문 사본 자체를 복제/수정하지 않는 정렬 뷰다.
    std::sort(packages.begin(),packages.end(),[](const auto* left,const auto* right){return left->package["manifest"]["id"].AsString()<right->package["manifest"]["id"].AsString();}); // 입장 선언과 같은 ASCII id 순서다.
    out.Number(static_cast<std::uint32_t>(packages.size()));for(const auto* package:packages)out.Text(package->normalized,api::kMaxPackageBytes); // WB의 정규화 바이트를 재직렬화하지 않는다.
    out.Number(static_cast<std::uint32_t>(capsule.faultedIds.size()));for(const auto& id:capsule.faultedIds)out.Text(id,64); // 고정 구성의 정렬 부분집합이다.
    const auto digest=DigestBytes(out.bytes);out.bytes.insert(out.bytes.end(),digest.begin(),digest.end());return std::move(out.bytes);
}

// 파일에서 온 신뢰 JS는 없으며 패키지는 오직 현재 신뢰 parser/API로 정적 검증한다.
LanRecoveryCapsule DecodeLanRecoveryCapsule(std::span<const std::uint8_t> bytes,const api::ModValidationSources& validation,const api::ModRuntimeSources& trusted){
    if(bytes.size()<32||bytes.size()>kLanRecoveryCapsuleMaxBytes)Invalid("Invalid LAN recovery capsule size");const auto body=bytes.first(bytes.size()-32);const auto digest=DigestBytes(body);
    if(!std::equal(digest.begin(),digest.end(),bytes.last(32).begin()))Invalid("LAN recovery capsule digest mismatch");Reader input{body};const auto magic=input.Take(kMagic.size());
    if(!std::equal(magic.begin(),magic.end(),kMagic.begin())||input.Number()!=1)Invalid("Unsupported LAN recovery capsule");LanRecoveryCapsule result;result.battleId=input.Number();if(!result.battleId)Invalid("Missing LAN recovery battle ID");const auto hasMods=input.Count(1);result.seed=input.Number();
    const auto routeCount=input.Count(8);if(!routeCount)Invalid("Missing LAN recovery routes");std::vector<std::pair<std::uint32_t,std::uint32_t>> routes;std::uint32_t previousRoute=0; // 정렬/중복은 축소 변환 전에 검사한다.
    for(std::uint32_t index=0;index<routeCount;++index){const auto subscriber=input.Number(),port=input.Number();if(!subscriber||subscriber<=previousRoute)Invalid("Noncanonical LAN recovery routes");routes.emplace_back(subscriber,port);previousRoute=subscriber;} // 실제 advertised 포트 범위는 불변 목록 생성자가 검사한다.
    result.routes=std::make_shared<const LanBattleRoutes>(routes);const auto wire=input.Take(input.Count(api::kModLanMaxConfigBytes));const auto declared=api::DecodeModLanConfig(wire);const auto count=input.Count(api::kMaxInstalledMods);
    if(count!=declared.packages.size()||hasMods!=(count!=0)||(!hasMods&&result.seed))Invalid("Conflicting LAN recovery MOD declaration");
    std::unique_ptr<api::ModPackageValidator> validator; // 빈 구성은 신뢰 자산도 검증기/JS runtime도 만들지 않는다.
    if(hasMods){if(validation.api.empty()||validation.package.empty()||validation.parser.empty()||validation.api!=trusted.api||trusted.math.empty())Invalid("Missing/conflicting trusted recovery sources");validator=std::make_unique<api::ModPackageValidator>(validation);}
    std::vector<api::ModPackageResult> packages; // 전체 성공 뒤에만 공개할 정적 재검증 원문이다.
    for(std::uint32_t index=0;index<count;++index){const auto normalized=input.Text(api::kMaxPackageBytes);auto package=validator->Validate(normalized);if(!package.succeeded||package.normalized!=normalized||package.package["manifest"]["id"].AsString()!=declared.packages[index].id)Invalid("Invalid/noncanonical recovery guest package");packages.push_back(std::move(package));} // entry/default/최상위 guest 코드는 평가하지 않는다.
    const auto faultCount=input.Count(api::kMaxInstalledMods);std::string previousFault; // 중복을 set에 넣어 숨기기 전에 정규 순서를 확인한다.
    for(std::uint32_t index=0;index<faultCount;++index){auto id=input.Text(64);if(id.empty()||(!previousFault.empty()&&id<=previousFault))Invalid("Noncanonical LAN recovery fault IDs");previousFault=id;result.faultedIds.insert(std::move(id));} // 파일의 로컬 오류 중지를 그대로 보존한다.
    if(input.at!=body.size())Invalid("Trailing LAN recovery capsule data");CheckFaults(declared,result.faultedIds);result.frozen=modding::FreezeModLanSnapshot(std::move(packages),hasMods?trusted:api::ModRuntimeSources{});
    if(api::EncodeModLanConfig(result.frozen->config)!=std::vector<std::uint8_t>(wire.begin(),wire.end()))Invalid("LAN recovery package/runtime configuration mismatch");return result;
}
} // namespace netstorm::client
