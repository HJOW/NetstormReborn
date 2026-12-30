// 실제 설치 트리와 단일 목록의 교체를 실패 시 복구하며 entry는 평가하지 않는다.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include "platform/ModStore.h"
#include "platform/ModContract.h"
#include "platform/ErrorLog.h"
#include "platform/Utf8Path.h"
#include <algorithm>
#include <atomic>
#include <fstream>
#include <iterator>
#include <mutex>
#include <stdexcept>
#include <windows.h>

namespace netstorm::platform::modding { // 호스트 파일 작업이며 모드 실행 장치와 분리한다.
namespace { // 같은 사용자 루트 아래의 제한된 거래/검증 장치다.
constexpr std::size_t kMaxStoreBytes = kMaxInstalledMods * (2 * kMaxPackageBytes + 8192); // 정규화 JSON을 문자열로 한 번 더 담는 최악 이스케이프 한도다.
std::atomic<std::uint64_t> nextTransaction{}; // 게임 RNG와 무관한 프로세스별 임시 이름 번호다.
// OS 실패 위치와 Win32 코드를 함께 전달한다.
[[noreturn]] void Fail(std::string message, DWORD error = ::GetLastError()) { throw std::runtime_error(std::move(message) + " (Win32 " + std::to_string(error) + ")"); }
// 예외에서도 파일/디렉터리 잠금을 반납한다.
struct Handle {
    HANDLE value = INVALID_HANDLE_VALUE; // 소유한 단일 디스크 핸들이다.
    explicit Handle(HANDLE input) : value(input) {} // 유효 여부는 호출자가 검사한다.
    ~Handle() { if (value != INVALID_HANDLE_VALUE) ::CloseHandle(value); } // 자기 잠금만 닫는다.
    Handle(const Handle&) = delete; // 이중 반납을 막는다.
    Handle& operator=(const Handle&) = delete; // 핸들 소유권을 복제하지 않는다.
};
// 존재하지 않음과 실제 조회 실패를 구별한다.
DWORD Attributes(const std::filesystem::path& path) {
    const auto value = ::GetFileAttributesW(path.c_str()); if (value != INVALID_FILE_ATTRIBUTES) return value;
    const auto error = ::GetLastError(); if (error == ERROR_FILE_NOT_FOUND || error == ERROR_PATH_NOT_FOUND) return value;
    Fail("모드 경로 조회 실패: " + PathToUtf8(path), error);
}
// 최종 경로가 링크/다른 종류이면 첫 쓰기 전에 거절한다.
void Check(const std::filesystem::path& path, bool directory, bool missing = false) {
    const auto flags = Attributes(path); if (missing && flags == INVALID_FILE_ATTRIBUTES) return;
    if (flags == INVALID_FILE_ATTRIBUTES || (flags & FILE_ATTRIBUTE_REPARSE_POINT) || bool(flags & FILE_ATTRIBUTE_DIRECTORY) != directory) Fail("모드 저장 경로 종류/재분석 지점 오류: " + PathToUtf8(path), ERROR_ACCESS_DENIED);
}
// 검증한 부모의 직계 디렉터리만 만든다.
void EnsureChild(const std::filesystem::path& path) {
    if (!::CreateDirectoryW(path.c_str(), nullptr) && ::GetLastError() != ERROR_ALREADY_EXISTS) Fail("모드 폴더 생성 실패: " + PathToUtf8(path)); Check(path, true);
}
// 부모 디렉터리를 반납까지 고정하여 이름/링크 교체를 막는다.
std::unique_ptr<Handle> Pin(const std::filesystem::path& path) {
    Check(path, true); const auto value = ::CreateFileW(path.c_str(), FILE_READ_ATTRIBUTES | FILE_LIST_DIRECTORY, FILE_SHARE_READ | FILE_SHARE_WRITE, nullptr, OPEN_EXISTING, FILE_FLAG_BACKUP_SEMANTICS | FILE_FLAG_OPEN_REPARSE_POINT, nullptr);
    if (value == INVALID_HANDLE_VALUE) Fail("모드 부모 고정 실패: " + PathToUtf8(path));
    auto handle = std::make_unique<Handle>(value); FILE_ATTRIBUTE_TAG_INFO info{};
    if (!::GetFileInformationByHandleEx(value, FileAttributeTagInfo, &info, sizeof info) || (info.FileAttributes & FILE_ATTRIBUTE_REPARSE_POINT) || !(info.FileAttributes & FILE_ATTRIBUTE_DIRECTORY)) Fail("모드 부모 핸들 종류 오류", ERROR_ACCESS_DENIED);
    return handle;
}
// 같은 Root/Saves 잠금 파일을 다른 게임 창도 독점 사용한다.
struct LockedRoot {
    std::unique_ptr<Handle> lock; // 다른 실행 창의 쓰기를 동시에 허용하지 않는다.
    std::vector<std::unique_ptr<Handle>> pins; // 다른 창에 잠금을 내주기 전에 부모 고정을 먼저 반납한다.
    std::unique_ptr<Handle> modsPin; // 전체 초기화에서만 명시 반납하는 Mods 부모 고정이다.
    // 사용자 루트와 저장 폴더를 만들어 고정하고 mods.lock 파일로 모드 저장소를 잠근다.
    explicit LockedRoot(const UserDataRoot& user) {
        std::error_code error; std::filesystem::create_directories(user.Root(), error); if (error) throw std::runtime_error("모드 사용자 루트 생성 실패: " + error.message());
        pins.push_back(Pin(user.Root())); EnsureChild(user.Saves()); pins.push_back(Pin(user.Saves()));
        const auto path = user.Saves() / L"mods.lock"; Check(path, false, true);
        const auto value = ::CreateFileW(path.c_str(), GENERIC_READ | GENERIC_WRITE | DELETE, 0, nullptr, OPEN_ALWAYS, FILE_ATTRIBUTE_TEMPORARY | FILE_FLAG_DELETE_ON_CLOSE | FILE_FLAG_OPEN_REPARSE_POINT, nullptr);
        if (value == INVALID_HANDLE_VALUE) Fail("다른 창이 모드 저장소를 사용 중이거나 잠금을 열 수 없습니다"); lock = std::make_unique<Handle>(value);
        EnsureChild(ModRootPath(user)); modsPin = Pin(ModRootPath(user)); EnsureChild(user.Cache()); pins.push_back(Pin(user.Cache()));
    }
};
// 수정 중인 파일과 재분석 지점을 읽지 않으며 길이를 먼저 제한한다.
std::optional<std::string> ReadState(const UserDataRoot& user) {
    const auto path = ModStatePath(user); const auto flags = Attributes(path); if (flags == INVALID_FILE_ATTRIBUTES) return {};
    Check(path, false); Handle file(::CreateFileW(path.c_str(), GENERIC_READ, FILE_SHARE_READ, nullptr, OPEN_EXISTING, FILE_FLAG_OPEN_REPARSE_POINT, nullptr));
    if (file.value == INVALID_HANDLE_VALUE) Fail("모드 목록 읽기 실패"); FILE_ATTRIBUTE_TAG_INFO info{}; LARGE_INTEGER size{};
    if (!::GetFileInformationByHandleEx(file.value, FileAttributeTagInfo, &info, sizeof info) || (info.FileAttributes & (FILE_ATTRIBUTE_REPARSE_POINT | FILE_ATTRIBUTE_DIRECTORY)) || !::GetFileSizeEx(file.value, &size) || size.QuadPart < 0 || static_cast<std::uint64_t>(size.QuadPart) > kMaxStoreBytes) Fail("모드 목록 종류/크기 오류", ERROR_INVALID_DATA);
    std::string text(static_cast<std::size_t>(size.QuadPart), '\0'); std::size_t offset = 0;
    // 조회한 길이만 읽고 부분 읽기를 정상 결과로 쓰지 않는다.
    while (offset < text.size()) { DWORD count = 0; if (!::ReadFile(file.value, text.data() + offset, static_cast<DWORD>(std::min<std::size_t>(65536, text.size() - offset)), &count, nullptr) || !count) Fail("모드 목록 부분 읽기 실패"); offset += count; }
    return text;
}
// 독점 새 파일에 전체 원문을 기록하고 디스크 flush 성공을 확인한다.
void WriteNew(const std::filesystem::path& path, std::string_view text) {
    Handle file(::CreateFileW(path.c_str(), GENERIC_WRITE, 0, nullptr, CREATE_NEW, FILE_ATTRIBUTE_NORMAL, nullptr)); if (file.value == INVALID_HANDLE_VALUE) Fail("모드 준비 파일 생성 실패: " + PathToUtf8(path));
    std::size_t offset = 0;
    // 같은 파일 핸들에서 짧은 쓰기와 디스크 실패를 검사한다.
    while (offset < text.size()) { DWORD count = 0; if (!::WriteFile(file.value, text.data() + offset, static_cast<DWORD>(std::min<std::size_t>(65536, text.size() - offset)), &count, nullptr) || !count) Fail("모드 준비 파일 부분 쓰기 실패"); offset += count; }
    if (!::FlushFileBuffers(file.value)) Fail("모드 준비 파일 flush 실패");
}
// 게임 난수 대신 프로세스/원자 번호로 자기 거래 폴더만 독점 생성한다.
std::filesystem::path Transaction(const UserDataRoot& user) {
    // 오래된 복구 폴더를 덮지 않고 충돌 시 다음 번호를 사용한다.
    for (unsigned attempt = 0; attempt < 4096; ++attempt) {
        const auto path = user.Cache() / (L"mod-txn-" + std::to_wstring(::GetCurrentProcessId()) + L"-" + std::to_wstring(++nextTransaction));
        if (::CreateDirectoryW(path.c_str(), nullptr)) return path; if (::GetLastError() != ERROR_ALREADY_EXISTS) Fail("모드 거래 폴더 생성 실패");
    }
    Fail("모드 거래 이름 충돌 한도", ERROR_ALREADY_EXISTS);
}
// 삭제할 자기 거래 트리 전체에서 재분석 지점을 먼저 거절한다.
void CheckTree(const std::filesystem::path& root) {
    Check(root, true); std::vector<std::filesystem::path> pending{root};
    // 링크를 따라가지 않고 모든 자식의 실제 속성을 확인한다.
    while (!pending.empty()) { const auto path = pending.back(); pending.pop_back(); for (const auto& entry : std::filesystem::directory_iterator(path)) { const auto flags = Attributes(entry.path()); if (flags == INVALID_FILE_ATTRIBUTES || (flags & FILE_ATTRIBUTE_REPARSE_POINT)) Fail("모드 정리 트리의 링크/조회 오류", ERROR_ACCESS_DENIED); if (flags & FILE_ATTRIBUTE_DIRECTORY) pending.push_back(entry.path()); else Check(entry.path(), false); } }
}
// 성공 거래의 잔여만 지운다. 실패 거래는 호출자가 보존해 복구 근거로 남긴다.
void Collect(const std::filesystem::path& path, const UserDataRoot& user) noexcept {
    try { const auto target = std::filesystem::absolute(path).lexically_normal(), cache = std::filesystem::absolute(user.Cache()).lexically_normal(); if (target.parent_path() != cache || !target.filename().native().starts_with(L"mod-txn-")) throw std::runtime_error("모드 정리 대상이 명시 Cache 거래 폴더 밖입니다"); CheckTree(target); std::error_code error; std::filesystem::remove_all(target, error); if (error) throw std::runtime_error(error.message()); }
    catch (const std::exception& error) { ErrorLog::Record(LogLevel::kWarning, "Mods", "모드 거래 정리 보류: " + PathToUtf8(path) + ": " + error.what()); }
}
// 대상이 이미 생겼을 때 자동 덮어쓰지 않는다.
void Move(const std::filesystem::path& from, const std::filesystem::path& to) { if (!::MoveFileExW(from.c_str(), to.c_str(), MOVEFILE_WRITE_THROUGH)) Fail("모드 경로 교체 실패: " + PathToUtf8(from) + " -> " + PathToUtf8(to)); }
// 같은 볼륨에서 목록을 원자 교체하고 드문 실패의 이전 바이트도 복구한다.
void WriteIndex(const UserDataRoot& user, const std::filesystem::path& transaction, const std::string& raw) {
    const auto next = transaction / L"index-next.json", previous = transaction / L"index-previous.json", path = ModStatePath(user); WriteNew(next, raw);
    if (Attributes(path) == INVALID_FILE_ATTRIBUTES) { Move(next, path); return; }
    Check(path, false);
    if (::ReplaceFileW(path.c_str(), next.c_str(), previous.c_str(), 0, nullptr, nullptr)) return;
    const auto error = ::GetLastError(); if (Attributes(path) == INVALID_FILE_ATTRIBUTES && Attributes(previous) != INVALID_FILE_ATTRIBUTES) Move(previous, path);
    Fail("모드 목록 원자 교체 실패; 복구 폴더: " + PathToUtf8(transaction), error);
}
// 같은 원문/활성/오류를 단일 목록 파일로 직렬화한다.
std::string Encode(const std::vector<ModStoreEntry>& entries) {
    Json mods = Json::MakeArray();
    // id 순서인 캐시를 유지해 다른 창 원문 비교와 배포 해시의 입력을 안정시킨다.
    for (const auto& item : entries) mods.Push(Json::MakeObject().Set("package", item.package.normalized).Set("enabled", item.enabled).Set("lastError", item.lastError ? Json(*item.lastError) : Json{}));
    return Json::MakeObject().Set("version", 1).Set("mods", std::move(mods)).Dump();
}
// 저장소의2048 UTF-16 단위 한도를 UTF-8 문자 중간 절단 없이 지킨다.
std::string ErrorText(std::string_view input) {
    const int size = ::MultiByteToWideChar(CP_UTF8, MB_ERR_INVALID_CHARS, input.data(), static_cast<int>(input.size()), nullptr, 0); if (!size) return input.empty() ? std::string{} : std::string("모드 오류 문자열 변환 실패");
    std::wstring wide(size, L'\0'); ::MultiByteToWideChar(CP_UTF8, MB_ERR_INVALID_CHARS, input.data(), static_cast<int>(input.size()), wide.data(), size);
    if (wide.size() > 2048) { wide.resize(2048); if (wide.back() >= 0xd800 && wide.back() <= 0xdbff) wide.pop_back(); }
    const int count = ::WideCharToMultiByte(CP_UTF8, 0, wide.data(), static_cast<int>(wide.size()), nullptr, 0, nullptr, nullptr); std::string output(count, '\0'); ::WideCharToMultiByte(CP_UTF8, 0, wide.data(), static_cast<int>(wide.size()), output.data(), count, nullptr, nullptr); return output;
}
} // namespace

// 실제 사용자 모듈 트리다. 설치 원본 경로를 쓰지 않는다.
std::filesystem::path ModRootPath(const UserDataRoot& user) { return user.Root() / L"Mods"; }
// 설정/오류는 기존 Saves 정책을 따른다.
std::filesystem::path ModStatePath(const UserDataRoot& user) { return user.Saves() / L"mods.json"; }

// 한 Store의 현재 검증 사본과 원문 비교 토큰이다.
struct ModStore::State {
    UserDataRoot user; // 명시 사용자 루트다.
    ModPackageValidator validator; // AST 검사만 하며 guest entry는 실행하지 않는다.
    mutable std::recursive_mutex mutex; // Load/설치/오류 쓰기/반납을 직렬화한다.
    std::vector<ModStoreEntry> entries; // 마지막 정상 파일 교체 뒤의 사본이다.
    std::optional<std::string> raw; // 마지막 읽기/쓰기의 정확한 목록 원문이다.
    bool loaded = false; // 전체 검증 전에는 빈 목록으로 덮지 않는다.
    bool disposed = false; // Reset All/종료 뒤 쓰기를 막는다.
    State(UserDataRoot input, ModValidationSources sources) : user(std::move(input)), validator(std::move(sources)) {} // 생성 중 OS/JS 호출을 하지 않는다.
    // 반납/초기 읽기 실패를 정상 빈 저장소로 취급하지 않는다.
    void Ready() const { if (disposed) throw std::runtime_error("모드 저장소 수명이 끝났습니다"); if (!loaded) throw std::runtime_error("모드 저장소를 먼저 읽어야 합니다"); }
    // 다른 창이 바꾼 목록과 외부에서 바뀐 설치 원문을 덮지 않는다.
    void Unchanged() const {
        Ready(); if (ReadState(user) != raw) throw std::runtime_error("다른 창에서 모드 저장소가 바뀌었습니다. 다시 읽으십시오");
        // 전체 현재 설치가 캐시와 같아야 이 거래가 다른 항목까지 보존할 수 있다.
        for (const auto& item : entries) { const auto current = ReadModDirectory(user, item.package.package["manifest"]["id"].AsString(), validator); if (!current.succeeded || current.normalized != item.package.normalized) throw std::runtime_error("설치 모드 원문이 바뀌었습니다. 다시 읽기/명시 교체가 필요합니다"); }
    }
    // id는 캐시의 실제 선언에서만 찾는다.
    std::size_t Find(std::string_view id) const { for (std::size_t index = 0; index < entries.size(); ++index) if (entries[index].package.package["manifest"]["id"].AsString() == id) return index; throw std::runtime_error("설치되지 않은 모드 id"); }
    // 목록 파일이 확정된 뒤에만 현재 사본을 교체한다.
    void Save(std::vector<ModStoreEntry> next, const std::filesystem::path& transaction) {
        std::sort(next.begin(), next.end(), [](const auto& a, const auto& b) { return a.package.package["manifest"]["id"].AsString() < b.package.package["manifest"]["id"].AsString(); });
        std::optional<std::string> prepared(Encode(next));
        if (ReadState(user) != raw) throw std::runtime_error("모드 파일 준비 중 목록이 바뀌었습니다. 다시 읽으십시오"); // 긴 준비 뒤에도 원자 교체 직전의 원문을 재확인한다.
        WriteIndex(user, transaction, *prepared);
        entries.swap(next); raw.swap(prepared); // 디스크 확정 뒤에는 메모리 할당 없는 swap만 사용한다.
    }
};

// 파일/JS는 명시 Load/조작 시점에만 읽는다.
ModStore::ModStore(UserDataRoot user, ModValidationSources sources) : state_(std::make_unique<State>(std::move(user), std::move(sources))) {}
// 늦은 callback을 닫는다.
ModStore::~ModStore() { Dispose(); }
// 전체 검증을 마치기 전에는 기존 메모리/디스크 값을 바꾸지 않는다.
void ModStore::Load() {
    auto& s = *state_; std::lock_guard guard(s.mutex); if (s.disposed) throw std::runtime_error("모드 저장소 수명이 끝났습니다");
    if (Attributes(s.user.Root()) == INVALID_FILE_ATTRIBUTES) { s.entries.clear(); s.raw.reset(); s.loaded = true; return; }
    LockedRoot lock(s.user); const auto raw = ReadState(s.user); std::vector<ModStoreEntry> next;
    if (raw) {
        const auto json = Json::Parse(*raw); if (!json || !json->IsObject() || json->Members().size() != 2 || (*json)["version"].AsDouble(-1) != 1 || !(*json)["mods"].IsArray() || (*json)["mods"].Items().size() > kMaxInstalledMods) throw std::runtime_error("모드 목록 JSON/형식 손상");
        // 중복/손상/파일 불일치를 포함해 모두 정상이어야 새 목록을 채택한다.
        for (const auto& row : (*json)["mods"].Items()) {
            if (!row.IsObject() || row.Members().size() != 3 || !row["package"].IsString() || !row["enabled"].IsBool() || !(row["lastError"].IsNull() || row["lastError"].IsString())) throw std::runtime_error("모드 목록 항목 형식 오류");
            auto package = s.validator.Validate(row["package"].AsString()); if (!package.succeeded) throw std::runtime_error(package.message); const auto id = package.package["manifest"]["id"].AsString(); if (!ModDirectoryIdAllowed(id)) throw std::runtime_error("모드 디렉터리 id 오류");
            if (std::any_of(next.begin(), next.end(), [&](const auto& item) { return item.package.package["manifest"]["id"].AsString() == id; })) throw std::runtime_error("중복된 저장 모드 id");
            const auto actual = ReadModDirectory(s.user, id, s.validator); if (!actual.succeeded || actual.normalized != package.normalized) throw std::runtime_error("모드 설치 파일과 저장 원문 불일치");
            if (row["lastError"].IsString() && ErrorText(row["lastError"].AsString()) != row["lastError"].AsString()) throw std::runtime_error("모드 마지막 오류 길이/UTF-8 오류");
            next.push_back({std::move(package), row["enabled"].AsBool(), row["lastError"].IsNull() ? std::nullopt : std::optional(row["lastError"].AsString())});
        }
    }
    std::sort(next.begin(), next.end(), [](const auto& a, const auto& b) { return a.package.package["manifest"]["id"].AsString() < b.package.package["manifest"]["id"].AsString(); }); s.entries = std::move(next); s.raw = raw; s.loaded = true;
}
// 쓰기 가능 상태만 조회한다.
bool ModStore::Loaded() const { std::lock_guard guard(state_->mutex); return state_->loaded && !state_->disposed; }
// 호출자는 원문을 직접 변경할 수 없는 독립 사본을 받는다.
std::vector<ModStoreEntry> ModStore::List() const { std::lock_guard guard(state_->mutex); return state_->entries; }
// 현재 미션이 아닌 다음 미션의 실행 입력이다.
std::vector<ModPackageResult> ModStore::EnabledPackages() const { std::lock_guard guard(state_->mutex); state_->Ready(); std::vector<ModPackageResult> packages; for (const auto& item : state_->entries) if (item.enabled) packages.push_back(item.package); return packages; } // 켜진 검증 원문만 id 순서로 복사한다.

// 실제 파일은 모두 준비한 뒤 바꾸며 실패 시 이전 디렉터리와 목록을 유지한다.
void ModStore::Install(std::string_view text, std::optional<std::string> expectedReplacement) {
    auto& s = *state_; std::lock_guard guard(s.mutex); s.Ready(); auto package = s.validator.Validate(text); if (!package.succeeded) throw std::runtime_error(package.code + ": " + package.message);
    const auto id = package.package["manifest"]["id"].AsString(); if (!ModDirectoryIdAllowed(id)) throw std::runtime_error("Windows에 저장할 수 없는 모드 id");
    LockedRoot lock(s.user); s.Unchanged(); auto next = s.entries; const auto found = std::find_if(next.begin(), next.end(), [&](const auto& item) { return item.package.package["manifest"]["id"].AsString() == id; }); const bool replacing = found != next.end();
    if (replacing && (!expectedReplacement || *expectedReplacement != found->package.normalized)) throw std::runtime_error("같은 id가 있습니다. 현재 모드를 확인하고 명시적으로 교체하십시오");
    if (!replacing && expectedReplacement) throw std::runtime_error("교체를 확인한 모드가 삭제되었습니다. 다시 읽으십시오");
    if (!replacing && next.size() >= kMaxInstalledMods) throw std::runtime_error("모드 설치 개수 한도 초과");
    const auto target = ModRootPath(s.user) / PathFromUtf8(id); if (!replacing && Attributes(target) != INVALID_FILE_ATTRIBUTES) throw std::runtime_error("관리되지 않은 같은 이름의 모드 폴더가 있습니다. 자동 덮어쓰지 않습니다");
    if (replacing) *found = {package, false, {}}; else next.push_back({package, false, {}});
    const auto transaction = Transaction(s.user), stagedMods = transaction / L"Mods", staged = stagedMods / PathFromUtf8(id), previous = transaction / L"previous"; EnsureChild(stagedMods); EnsureChild(staged);
    WriteNew(staged / L"manifest.json", package.package["manifest"].Dump());
    // 검증된 ASCII 상대 모듈 경로만 실제 모듈 파일로 만든다.
    for (const auto& [name, source] : package.package["modules"].Members()) { const auto path = staged / PathFromUtf8(name); auto parent = staged; for (const auto& part : PathFromUtf8(name).parent_path()) { parent /= part; EnsureChild(parent); } WriteNew(path, source.AsString()); }
    const auto prepared = ReadModDirectory(UserDataRoot(transaction), id, s.validator); if (!prepared.succeeded || prepared.normalized != package.normalized) throw std::runtime_error("준비한 모드 파일이 원문과 다릅니다. Windows 경로 별칭을 확인하십시오");
    bool movedOld = false, movedNew = false;
    try { if (replacing) { CheckTree(target); Move(target, previous); movedOld = true; } Move(staged, target); movedNew = true; s.Save(std::move(next), transaction); }
    catch (...) { const auto error = std::current_exception(); try { if (movedNew) Move(target, staged); if (movedOld) Move(previous, target); } catch (const std::exception& recovery) { ErrorLog::Record(LogLevel::kError, "Mods", "모드 복구 폴더 보존: " + PathToUtf8(transaction) + ": " + recovery.what()); } std::rethrow_exception(error); }
    Collect(transaction, s.user);
}
// 활성 변경도 실제 파일/원문이 같고 저장이 성공해야 반영한다.
void ModStore::SetEnabled(std::string_view id, bool enabled) {
    auto& s = *state_; std::lock_guard guard(s.mutex); s.Ready(); LockedRoot lock(s.user); s.Unchanged(); auto next = s.entries; auto& item = next[s.Find(id)]; item.enabled = enabled; item.lastError.reset(); const auto transaction = Transaction(s.user); s.Save(std::move(next), transaction); Collect(transaction, s.user);
}
// 현재 미션의 패키지는 외부 실행기가 이미 사본으로 보유한다.
void ModStore::Remove(std::string_view id) {
    auto& s = *state_; std::lock_guard guard(s.mutex); s.Ready(); LockedRoot lock(s.user); s.Unchanged(); const auto index = s.Find(id); auto next = s.entries; next.erase(next.begin() + index); const auto target = ModRootPath(s.user) / PathFromUtf8(id); CheckTree(target); const auto transaction = Transaction(s.user), previous = transaction / L"previous"; Move(target, previous);
    try { s.Save(std::move(next), transaction); } catch (...) { const auto error = std::current_exception(); try { Move(previous, target); } catch (const std::exception& recovery) { ErrorLog::Record(LogLevel::kError, "Mods", "삭제 복구 폴더 보존: " + PathToUtf8(transaction) + ": " + recovery.what()); } std::rethrow_exception(error); } Collect(transaction, s.user);
}
// 이미 끝낸 옛 VM의 오류는 같은 정규화 패키지일 때만 저장한다.
bool ModStore::DisableIfPackage(std::string_view id, std::string_view expectedPackage, std::string_view error) {
    auto& s = *state_; std::lock_guard guard(s.mutex); if (s.disposed) return false; s.Ready(); const auto found = std::find_if(s.entries.begin(), s.entries.end(), [&](const auto& item) { return item.package.package["manifest"]["id"].AsString() == id; }); if (found == s.entries.end() || found->package.normalized != expectedPackage) return false;
    LockedRoot lock(s.user); s.Unchanged(); auto next = s.entries; auto& item = next[static_cast<std::size_t>(found - s.entries.begin())]; item.enabled = false; item.lastError = ErrorText(error); const auto transaction = Transaction(s.user); s.Save(std::move(next), transaction); Collect(transaction, s.user); return true;
}
// 반납 뒤 Load/활성/오류 호출은 기존 파일을 되살리지 않는다.
void ModStore::Dispose() { if (!state_) return; std::lock_guard guard(state_->mutex); state_->disposed = true; state_->loaded = false; state_->entries.clear(); state_->raw.reset(); }

// 손상 목록도 초기화하되 실패하면 폴더/목록을 이전 위치로 복구한다.
void ResetAllModData(const UserDataRoot& user) {
    if (Attributes(user.Root()) == INVALID_FILE_ATTRIBUTES) return; LockedRoot lock(user); CheckTree(ModRootPath(user)); const auto transaction = Transaction(user), previous = transaction / L"previous"; // 현재 Mods 부모 pin을 반납한 뒤 이름만 옮기며 Root/Saves/Cache는 계속 고정한다.
    lock.modsPin.reset(); Move(ModRootPath(user), previous);
    try { EnsureChild(ModRootPath(user)); WriteIndex(user, transaction, Encode({})); }
    catch (...) { const auto error = std::current_exception(); try { if (Attributes(ModRootPath(user)) != INVALID_FILE_ATTRIBUTES) { CheckTree(ModRootPath(user)); std::filesystem::remove(ModRootPath(user)); } Move(previous, ModRootPath(user)); } catch (const std::exception& recovery) { ErrorLog::Record(LogLevel::kError, "Mods", "초기화 복구 폴더 보존: " + PathToUtf8(transaction) + ": " + recovery.what()); } std::rethrow_exception(error); }
    Collect(transaction, user);
}
} // namespace netstorm::platform::modding
