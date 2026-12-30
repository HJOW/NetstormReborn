// 공통 LAN 구성의 바이트 규칙이며 소켓/파일/게임 상태를 소유하지 않는다.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <bcrypt.h>
#include "platform/ModLanConfig.h"
#include "platform/ModContract.h"
#include <algorithm>
#include <array>
#include <stdexcept>

namespace netstorm::platform::modding { // 플랫폼 간 같은 원문에서 같은 입장 검사 값을 만든다.
namespace { // CNG 수명과 길이가 제한된 이진 자료의 보조 함수다.
constexpr std::size_t kTrustedLimit = 4U * 1024U * 1024U; // 배포 신뢰 파일 하나의 기존 읽기 상한이다.
// 실패/예외에서도 CNG 핸들을 한 번씩 반납한다.
struct HashHandles {
    BCRYPT_ALG_HANDLE algorithm = nullptr; // SHA-256 공급자 핸들이다.
    BCRYPT_HASH_HANDLE hash = nullptr; // 현재 한 해시 작업의 핸들이다.
    ~HashHandles() { if (hash) ::BCryptDestroyHash(hash); if (algorithm) ::BCryptCloseAlgorithmProvider(algorithm, 0); } // 부분 생성도 정상 반납한다.
};
// CNG의 실제 실패를 빈/가짜 해시로 대체하지 않는다.
void Cng(NTSTATUS status) { if (status < 0) throw std::runtime_error("Mod LAN SHA-256 provider failed"); }
// 정확한 소문자64자리 해시만 허용한다.
bool HexHash(std::string_view text) { return text.size() == 64 && std::all_of(text.begin(), text.end(), [](char c) { return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'); }); }
// 공통 v0 id 어휘다. 실제 파일 설치의 Windows 예약 이름 검사는 Store가 맡는다.
bool Id(std::string_view text) {
    if (text.empty() || text.size() > 64 || text.front() < 'a' || text.front() > 'z') return false;
    bool separator = false; // 연속/마지막 구분자를 거부한다.
    // ASCII 문자만 허용하여 로케일/대소문자 정렬 차이를 없앤다.
    for (const auto c : text) { const bool alnum = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'); if (!alnum && ((c != '.' && c != '-') || separator)) return false; separator = !alnum; }
    return !separator;
}
// 0 또는 선행0 없는 십진수 세 부분을 정확히 비교한다. 정수 변환으로 큰 버전을 자르지 않는다.
bool Version(std::string_view text) {
    if (text.empty() || text.size() > 32) return false; std::size_t start = 0;
    // 각 부분의 끝과 두 구분자가 정확히 있는지 확인한다.
    for (int part = 0; part < 3; ++part) { const auto dot = text.find('.', start); if ((part < 2) != (dot != text.npos)) return false; const auto value = text.substr(start, dot == text.npos ? text.size() - start : dot - start); if (value.empty() || (value.size() > 1 && value.front() == '0') || !std::all_of(value.begin(), value.end(), [](char c) { return c >= '0' && c <= '9'; })) return false; start = dot == text.npos ? text.size() : dot + 1; }
    return true;
}
// little endian 정수 네 바이트를 동일 순서로 추가한다.
void U32(std::vector<std::uint8_t>& bytes, std::uint32_t value) { for (unsigned shift = 0; shift < 32; shift += 8) bytes.push_back(static_cast<std::uint8_t>(value >> shift)); }
// UTF-8 바이트 수를 접두어로 써 NUL/구분자 모호성을 없앤다.
void Text(std::vector<std::uint8_t>& bytes, std::string_view value) { U32(bytes, static_cast<std::uint32_t>(value.size())); bytes.insert(bytes.end(), value.begin(), value.end()); }
// 검증된 소문자 해시를32바이트로 되돌린다.
void Hash(std::vector<std::uint8_t>& bytes, std::string_view value) {
    if (!HexHash(value)) throw std::invalid_argument("Invalid Mod LAN SHA-256");
    const auto digit = [](char c) { return c <= '9' ? c - '0' : c - 'a' + 10; }; // 앞선 검증을 통과한 한 자리의 값이다.
    for (std::size_t at = 0; at < value.size(); at += 2) bytes.push_back(static_cast<std::uint8_t>((digit(value[at]) << 4) | digit(value[at + 1]))); // 정확히32쌍만 변환한다.
}
// raw 해시/정규 본문의 실제 바이트를 소문자 hex로 표시한다.
std::string Hex(std::span<const std::uint8_t> bytes) {
    constexpr char digits[] = "0123456789abcdef"; std::string result; result.reserve(bytes.size() * 2); // 공통 hex 알파벳과 결과 버퍼다.
    for (const auto value : bytes) { result += digits[value >> 4]; result += digits[value & 15]; } // 각 바이트를 두 자리로 보존한다.
    return result;
}
// digest 필드를 제외한 정규 구성 본문을 만든다.
std::vector<std::uint8_t> Body(const ModLanConfig& config) {
    if (config.packages.size() > kMaxInstalledMods || !HexHash(config.runtimeSha256) || (config.packages.empty() && config.runtimeSha256 != std::string(64, '0'))) throw std::invalid_argument("Invalid Mod LAN configuration");
    std::vector<std::uint8_t> bytes{'N', 'S', 'M', 'L'}; U32(bytes, kModLanVersion); Text(bytes, kApiVersion); Text(bytes, kModLanMathProfile); Text(bytes, kModLanExecution); Hash(bytes, config.runtimeSha256); U32(bytes, static_cast<std::uint32_t>(config.packages.size()));
    std::string previous; // 이미 쓴 id보다 반드시 커야 한다.
    // 정렬된 활성 모드만 같은 바이트 순서로 쓴다.
    for (const auto& package : config.packages) { if (!Id(package.id) || !Version(package.version) || (!previous.empty() && previous >= package.id)) throw std::invalid_argument("Invalid Mod LAN package identity/order"); Text(bytes, package.id); Text(bytes, package.version); Hash(bytes, package.sha256); previous = package.id; }
    return bytes;
}
// 바이너리 본문을 해시 함수의 읽기 전용 문자열 범위로 빌린다.
std::string Digest(std::span<const std::uint8_t> bytes) { return ModLanSha256({reinterpret_cast<const char*>(bytes.data()), bytes.size()}); }
// 수신 크기 안에서만 읽으며 문자열 길이를 사용하기 전에 확인한다.
class Reader {
public:
    explicit Reader(std::span<const std::uint8_t> bytes) : bytes_(bytes) {} // 호출자가 소유한 제한 버퍼를 빌린다.
    std::span<const std::uint8_t> Take(std::size_t count) { if (count > bytes_.size() - position_) throw std::invalid_argument("Truncated Mod LAN configuration"); const auto result = bytes_.subspan(position_, count); position_ += count; return result; } // 범위를 넘으면 효과 전에 실패한다.
    std::uint32_t Number() { const auto bytes = Take(4); std::uint32_t result = 0; for (unsigned at = 0; at < 4; ++at) result |= static_cast<std::uint32_t>(bytes[at]) << (at * 8); return result; } // 네 바이트 정수만 조립한다.
    std::string String(std::size_t limit) { const auto count = Number(); if (count > limit) throw std::invalid_argument("Oversized Mod LAN field"); const auto bytes = Take(count); return {bytes.begin(), bytes.end()}; } // 할당 전에 상한을 확인한다.
    std::size_t Position() const { return position_; } // 뒤따르는 잡문자/본문 해시 범위를 확인한다.
private:
    std::span<const std::uint8_t> bytes_; // 소켓/네트워크 소유권을 갖지 않는 입력이다.
    std::size_t position_ = 0; // 검증한 마지막 바이트 다음 위치다.
};
} // namespace

// 입력 바이트의 SHA-256 해시를 16진수 문자열로 돌려준다. 크기 상한을 넘으면 거부한다.
std::string ModLanSha256(std::string_view bytes) {
    if (bytes.size() > kMaxInstalledMods * kMaxPackageBytes + 2 * kTrustedLimit) throw std::invalid_argument("Oversized Mod LAN hash input");
    HashHandles handles; Cng(::BCryptOpenAlgorithmProvider(&handles.algorithm, BCRYPT_SHA256_ALGORITHM, nullptr, 0)); Cng(::BCryptCreateHash(handles.algorithm, &handles.hash, nullptr, 0, nullptr, 0, 0));
    if (!bytes.empty()) Cng(::BCryptHashData(handles.hash, reinterpret_cast<PUCHAR>(const_cast<char*>(bytes.data())), static_cast<ULONG>(bytes.size()), 0)); // 빈 입력은 null 포인터를 공급자에 넘기지 않고 바로 마감한다.
    std::array<std::uint8_t, 32> digest{}; Cng(::BCryptFinishHash(handles.hash, digest.data(), static_cast<ULONG>(digest.size()), 0)); return Hex(digest);
}
// 활성 모드 패키지를 검증하고 ID 순으로 정렬해 LAN 비교용 구성과 해시를 만든다.
ModLanConfig MakeModLanConfig(std::span<const ModPackageResult> enabled, const ModRuntimeSources& trusted) {
    if (enabled.size() > kMaxInstalledMods) throw std::invalid_argument("Too many active LAN mods"); ModLanConfig config; config.runtimeSha256.assign(64, '0');
    // 정규화 값과 원문이 일치하는 검증 사본만 구성에 포함한다. entry를 평가하지 않는다.
    for (const auto& package : enabled) { if (!package.succeeded || package.normalized.size() > kMaxPackageBytes) throw std::invalid_argument("Unvalidated Mod LAN package"); const auto normalized = Json::Parse(package.normalized); if (!normalized || normalized->Dump() != package.package.Dump() || package.package["manifest"]["apiVersion"].AsString() != kApiVersion) throw std::invalid_argument("Changed Mod LAN package"); const auto& manifest = package.package["manifest"]; config.packages.push_back({manifest["id"].AsString(), manifest["version"].AsString(), ModLanSha256(package.normalized)}); }
    std::sort(config.packages.begin(), config.packages.end(), [](const auto& left, const auto& right) { return left.id < right.id; }); // 호출자의 순서나 원문을 바꾸지 않는다.
    if (!enabled.empty()) {
        if (trusted.api.empty() || trusted.math.empty() || trusted.api.size() > kTrustedLimit || trusted.math.size() > kTrustedLimit) throw std::invalid_argument("Missing/oversized trusted Mod LAN assets");
        std::vector<std::uint8_t> material; Text(material, "NetStorm MOD runtime 1"); Text(material, trusted.api); Text(material, trusted.math); config.runtimeSha256 = Digest(material);
    }
    config.sha256 = Digest(Body(config)); return config;
}
// LAN 모드 구성을 해시를 덧붙인 바이트열로 직렬화한다. 해시가 맞지 않거나 상한을 넘으면 거부한다.
std::vector<std::uint8_t> EncodeModLanConfig(const ModLanConfig& config) { auto bytes = Body(config); if (Digest(bytes) != config.sha256) throw std::invalid_argument("Changed Mod LAN configuration digest"); Hash(bytes, config.sha256); if (bytes.size() > kModLanMaxConfigBytes) throw std::length_error("Mod LAN configuration limit"); return bytes; }
// 수신한 바이트열을 검증하며 LAN 모드 구성으로 해석한다. 형식이나 해시가 어긋나면 예외를 던진다.
ModLanConfig DecodeModLanConfig(std::span<const std::uint8_t> bytes) {
    if (bytes.size() > kModLanMaxConfigBytes) throw std::invalid_argument("Oversized Mod LAN configuration"); Reader reader(bytes); const auto magic = reader.Take(4); if (!std::equal(magic.begin(), magic.end(), "NSML") || reader.Number() != kModLanVersion || reader.String(16) != kApiVersion || reader.String(64) != kModLanMathProfile || reader.String(64) != kModLanExecution) throw std::invalid_argument("Unsupported Mod LAN profile");
    ModLanConfig config; config.runtimeSha256 = Hex(reader.Take(32)); const auto count = reader.Number(); if (count > kMaxInstalledMods) throw std::invalid_argument("Too many Mod LAN identities");
    for (std::uint32_t index = 0; index < count; ++index) config.packages.push_back({reader.String(64), reader.String(32), Hex(reader.Take(32))}); // 상한을 확인한8개 이하의 선언만 읽는다.
    const auto bodySize = reader.Position(); config.sha256 = Hex(reader.Take(32)); if (reader.Position() != bytes.size() || Digest(bytes.first(bodySize)) != config.sha256 || Body(config) != std::vector<std::uint8_t>(bytes.begin(), bytes.begin() + bodySize)) throw std::invalid_argument("Invalid Mod LAN configuration digest/order"); return config;
}
// 두 LAN 모드 구성을 비교해 목록 차이 또는 내용 차이를 알려 준다.
ModLanMismatch CompareModLanConfig(const ModLanConfig& expected, const ModLanConfig& actual) {
    static_cast<void>(EncodeModLanConfig(expected)); static_cast<void>(EncodeModLanConfig(actual));
    const auto count = std::max(expected.packages.size(), actual.packages.size());
    // 목록 차이를 먼저 확정하여 다른 ID의 내용 차이로 잘못 보고하지 않는다.
    for (std::size_t index = 0; index < count; ++index) { if (index >= expected.packages.size()) return {"modListMismatch", actual.packages[index].id}; if (index >= actual.packages.size() || expected.packages[index].id != actual.packages[index].id) return {"modListMismatch", expected.packages[index].id}; }
    // 같은 ID끼리 정확한 버전을 비교한다.
    for (std::size_t index = 0; index < count; ++index) if (expected.packages[index].version != actual.packages[index].version) return {"modVersionMismatch", expected.packages[index].id};
    // 버전이 같아도 원문의 단 한 바이트 차이를 거부한다.
    for (std::size_t index = 0; index < count; ++index) if (expected.packages[index].sha256 != actual.packages[index].sha256) return {"modContentMismatch", expected.packages[index].id};
    if (expected.runtimeSha256 != actual.runtimeSha256) return {"modRuntimeMismatch", ""}; return {};
}
} // namespace netstorm::platform::modding
