// 실제 Windows 파일 교체/잠금/복구와 비실행 모드 저장 정책을 검사한다.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include "TestSupport.h"
#include "platform/ModStore.h"
#include "platform/ModRuntime.h"
#include <chrono>
#include <cstring>
#include <fstream>
#include <iterator>
#include <windows.h>
#include <winioctl.h>

namespace { // 새 임시 사용자 경로만 생성하며 기존 원본을 수정/삭제하지 않는다.
using namespace netstorm::platform; // 실제 UTF-8 JSON/사용자 경계다.
using namespace netstorm::platform::modding; // 제품 AST/파일/저장/실행 장치다.
// 고정 자산이나 명시 검사 파일을 바이너리로 읽는다.
std::string Read(const std::filesystem::path& path) { std::ifstream file(path, std::ios::binary); CHECK(file.good()); return {std::istreambuf_iterator<char>(file), std::istreambuf_iterator<char>()}; }
// 검사에서 새로 만든 경로만 쓴다.
void Write(const std::filesystem::path& path, std::string_view text) { std::filesystem::create_directories(path.parent_path()); std::ofstream file(path, std::ios::binary); file << text; CHECK(file.good()); }
// 실제 한글 사용자 경로를 매 검사마다 새로 만든다.
UserDataRoot Scratch(std::string_view label) { return UserDataRoot(std::filesystem::path(NETSTORM_MOD_STORE_ROOT) / "cpppj/build/test-data" / ("mod-store-" + std::string(label) + '-' + std::to_string(std::chrono::steady_clock::now().time_since_epoch().count())) / L"한글 사용자"); }
// WB와 같은 신뢰 원문이며 사용자 코드는 검증용 값으로만 전달한다.
ModValidationSources Sources() { const auto root = std::filesystem::path(NETSTORM_MOD_STORE_ROOT); return {Read(root / "cpppj/assets/modding/v0/mod-api.js"), Read(root / "cpppj/assets/modding/v0/mod-package.js"), Read(root / "cpppj/third_party/acorn/acorn.mjs")}; }
// 설치/교체의 작은 정상 패키지다.
std::string Package(std::string id = "test.mod", std::string code = "export default ns => ns.log('info','old');", std::string version = "1.0.0") { return Json::MakeObject().Set("format", "netstorm-mod-package").Set("formatVersion", 1).Set("manifest", Json::MakeObject().Set("id", std::move(id)).Set("name", "저장 검사").Set("version", std::move(version)).Set("apiVersion", "0.1.0").Set("entry", "main.js")).Set("modules", Json::MakeObject().Set("main.js", std::move(code))).Dump(); }
// 공개 호출의 실패를 검사하며 정상 반환을 성공으로 꾸미지 않는다.
template<class F> bool Fails(F&& callback) { try { callback(); } catch (const std::exception&) { return true; } return false; }
// 실제 파일의 삭제/교체 공유를 막아 OS 저장 실패를 재현한다.
struct FileLock {
    HANDLE handle; // 범위 끝까지 유지할 실제 파일 핸들이다.
    // 파일을 읽기 공유로만 열어 범위 동안 잠근다.
    explicit FileLock(const std::filesystem::path& path) : handle(::CreateFileW(path.c_str(), GENERIC_READ, FILE_SHARE_READ, nullptr, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, nullptr)) { CHECK(handle != INVALID_HANDLE_VALUE); }
    ~FileLock() { if (handle != INVALID_HANDLE_VALUE) ::CloseHandle(handle); } // 자기 핸들만 반납한다.
};
// 관리자 권한 없이 새 검사 경로에 실제 NTFS junction을 만든다.
bool Junction(const std::filesystem::path& link, const std::filesystem::path& target) {
    std::filesystem::create_directories(link); const auto substitute = L"\\??\\" + std::filesystem::absolute(target).native(), printable = std::filesystem::absolute(target).native(); const auto substituteBytes = substitute.size() * sizeof(wchar_t), printBytes = printable.size() * sizeof(wchar_t);
    std::vector<std::uint8_t> buffer(16 + substituteBytes + sizeof(wchar_t) + printBytes + sizeof(wchar_t)); const DWORD tag = IO_REPARSE_TAG_MOUNT_POINT; const WORD length = static_cast<WORD>(buffer.size() - 8), offset = 0, subLength = static_cast<WORD>(substituteBytes), printOffset = static_cast<WORD>(substituteBytes + sizeof(wchar_t)), printLength = static_cast<WORD>(printBytes);
    std::memcpy(buffer.data(), &tag, 4); std::memcpy(buffer.data() + 4, &length, 2); std::memcpy(buffer.data() + 8, &offset, 2); std::memcpy(buffer.data() + 10, &subLength, 2); std::memcpy(buffer.data() + 12, &printOffset, 2); std::memcpy(buffer.data() + 14, &printLength, 2); std::memcpy(buffer.data() + 16, substitute.data(), substituteBytes); std::memcpy(buffer.data() + 16 + printOffset, printable.data(), printBytes);
    const auto handle = ::CreateFileW(link.c_str(), GENERIC_WRITE, 0, nullptr, OPEN_EXISTING, FILE_FLAG_BACKUP_SEMANTICS | FILE_FLAG_OPEN_REPARSE_POINT, nullptr); if (handle == INVALID_HANDLE_VALUE) return false; DWORD returned = 0; const bool result = ::DeviceIoControl(handle, FSCTL_SET_REPARSE_POINT, buffer.data(), static_cast<DWORD>(buffer.size()), nullptr, 0, &returned, nullptr) != FALSE; ::CloseHandle(handle); return result;
}
} // namespace

// 생성/설치/재읽기는 entry와 최상위 코드를 실행하지 않는다.
TEST_CASE(ModStore_NonExecutingInstallIsOffAndUsesActualDirectory) {
    const auto user = Scratch("install"); ModStore store(user, Sources()); CHECK(!store.Loaded() && !std::filesystem::exists(user.Root())); store.Load(); CHECK(store.Loaded() && store.List().empty()); CHECK(!std::filesystem::exists(ModStatePath(user)));
    store.Install(Package("test.mod", "throw new Error('must not execute'); export default () => {};")); const auto entries = store.List(); CHECK(entries.size() == 1 && !entries[0].enabled && !entries[0].lastError); CHECK(store.EnabledPackages().empty());
    const auto actual = ReadModDirectory(user, "test.mod", ModPackageValidator(Sources())); CHECK(actual.succeeded && actual.normalized == entries[0].package.normalized);
    ModStore again(user, Sources()); again.Load(); CHECK(again.List()[0].package.normalized == entries[0].package.normalized && !again.List()[0].enabled);
}
// 명시 교체 원문은 현재 설치와 같아야 하며 현재 실행 사본은 유지한다.
TEST_CASE(ModStore_ReplacementNeedsSameOldTextAndStartsDisabled) {
    const auto user = Scratch("replace"); ModStore store(user, Sources()); store.Load(); store.Install(Package()); store.SetEnabled("test.mod", true); const auto old = store.EnabledPackages().front(); const auto raw = Read(ModStatePath(user));
    const auto next = Package("test.mod", "export default ns => ns.log('info','next');", "1.0.1"); CHECK(Fails([&] { store.Install(next); })); CHECK(Fails([&] { store.Install(next, "different"); })); CHECK(Read(ModStatePath(user)) == raw);
    store.Install(next, old.normalized); CHECK(!store.List()[0].enabled && !store.List()[0].lastError && store.List()[0].package.normalized != old.normalized);
    const auto assets = std::filesystem::path(NETSTORM_MOD_STORE_ROOT) / "cpppj/assets/modding/v0"; auto runtime = CreateValidatedModRuntime(old, 1, {Read(assets / "mod-api.js"), Read(assets / "mod-math.js")}); const auto result = runtime->Register(); CHECK(result.succeeded && result.output["logs"].Items().front()["text"].AsString() == "old");
}
// 이미 교체/삭제/반납한 항목은 옛 VM 오류로 바꾸거나 되살리지 않는다.
TEST_CASE(ModStore_LateFaultCannotOverwriteReplacementDeletionOrDispose) {
    const auto user = Scratch("late"); ModStore store(user, Sources()); store.Load(); store.Install(Package()); const auto old = store.List()[0].package.normalized; store.Install(Package("test.mod", "export default () => {};", "1.0.1"), old); store.SetEnabled("test.mod", true);
    const auto replacement = Read(ModStatePath(user)); CHECK(!store.DisableIfPackage("test.mod", old, "late")); CHECK(Read(ModStatePath(user)) == replacement && store.List()[0].enabled);
    const auto current = store.List()[0].package.normalized; store.Remove("test.mod"); const auto removed = Read(ModStatePath(user)); CHECK(!store.DisableIfPackage("test.mod", current, "late")); CHECK(Read(ModStatePath(user)) == removed);
    store.Dispose(); CHECK(!store.DisableIfPackage("test.mod", current, "late") && !store.Loaded()); CHECK(Fails([&] { store.Load(); })); CHECK(Fails([&] { store.Install(Package()); })); CHECK(Read(ModStatePath(user)) == removed);
}
// 마지막 오류는 UTF-8을 손상시키지 않는2048 UTF-16 단위로 저장한다.
TEST_CASE(ModStore_FaultDisablePersistsUnicodeErrorAndEnableClearsIt) {
    const auto user = Scratch("fault"); ModStore store(user, Sources()); store.Load(); store.Install(Package()); store.SetEnabled("test.mod", true); std::string error;
    // 보조 평면 한 글자는 UTF-16 두 단위다.
    for (unsigned index = 0; index < 1100; ++index) error += "\xf0\x9f\x98\x80";
    CHECK(store.DisableIfPackage("test.mod", store.List()[0].package.normalized, error)); CHECK(!store.List()[0].enabled && store.List()[0].lastError->size() == 4096);
    ModStore again(user, Sources()); again.Load(); CHECK(again.List()[0].lastError == store.List()[0].lastError); again.SetEnabled("test.mod", true); CHECK(!again.List()[0].lastError && again.List()[0].enabled);
}
// 다른 실행 창의 원문을 묵인하고 이전 캐시로 덮지 않는다.
TEST_CASE(ModStore_TwoInstancesRequireRefreshBeforeWrite) {
    const auto user = Scratch("windows"); ModStore first(user, Sources()), second(user, Sources()); first.Load(); second.Load(); first.Install(Package()); const auto raw = Read(ModStatePath(user));
    CHECK(Fails([&] { second.Install(Package("other.mod")); })); CHECK(second.List().empty() && Read(ModStatePath(user)) == raw); second.Load(); second.SetEnabled("test.mod", true); const auto enabled = Read(ModStatePath(user));
    CHECK(Fails([&] { first.Remove("test.mod"); })); CHECK(!first.List()[0].enabled && Read(ModStatePath(user)) == enabled); first.Load(); CHECK(first.List()[0].enabled);
}
// 실제 ReplaceFile 공유 오류에서 설치/삭제/활성의 원문과 캐시를 복구한다.
TEST_CASE(ModStore_LockedIndexRestoresOldFilesAndMemory) {
    const auto user = Scratch("rollback"); ModStore store(user, Sources()); store.Load(); store.Install(Package()); store.SetEnabled("test.mod", true); const auto old = store.List()[0].package.normalized, raw = Read(ModStatePath(user)), source = Read(ModRootPath(user) / "test.mod/main.js");
    {
        FileLock lock(ModStatePath(user)); CHECK(Fails([&] { store.Install(Package("test.mod", "export default () => {};", "1.0.1"), old); })); CHECK(Read(ModStatePath(user)) == raw && Read(ModRootPath(user) / "test.mod/main.js") == source && store.List()[0].enabled);
        CHECK(Fails([&] { store.Remove("test.mod"); })); CHECK(Read(ModStatePath(user)) == raw && Read(ModRootPath(user) / "test.mod/main.js") == source);
        CHECK(Fails([&] { store.SetEnabled("test.mod", false); })); CHECK(Read(ModStatePath(user)) == raw && store.List()[0].enabled);
        CHECK(Fails([&] { ResetAllModData(user); })); CHECK(Read(ModStatePath(user)) == raw && Read(ModRootPath(user) / "test.mod/main.js") == source); // 전체 초기화의 실패도 같은 정상 원문을 되돌린다.
    }
    ModStore again(user, Sources()); again.Load(); CHECK(again.List()[0].package.normalized == old && again.List()[0].enabled);
}
// 손상 목록/변경된 모듈 때문에 재읽기가 실패해도 이전 캐시는 유지한다.
TEST_CASE(ModStore_CorruptStateAndChangedTreeDoNotOverwriteGoodCache) {
    const auto user = Scratch("corrupt"); ModStore store(user, Sources()); store.Load(); store.Install(Package()); const auto old = store.List()[0].package.normalized, raw = Read(ModStatePath(user)); Write(ModStatePath(user), "{bad");
    CHECK(Fails([&] { store.Load(); })); CHECK(store.List()[0].package.normalized == old && Read(ModStatePath(user)) == "{bad"); CHECK(Fails([&] { store.SetEnabled("test.mod", true); })); CHECK(Read(ModStatePath(user)) == "{bad");
    Write(ModStatePath(user), "{\"version\":1.5,\"mods\":[]}"); CHECK(Fails([&] { store.Load(); })); CHECK(store.List()[0].package.normalized == old); // 잘못된 분수 버전을 정수1로 잘라 받지 않는다.
    Write(ModStatePath(user), raw); Write(ModRootPath(user) / "test.mod/main.js", "export default () => {}; "); CHECK(Fails([&] { store.Load(); })); CHECK(store.List()[0].package.normalized == old); CHECK(Fails([&] { store.Remove("test.mod"); })); CHECK(Read(ModStatePath(user)) == raw);
}
// Windows로 표현할 수 없는 id/디렉터리 대소문자 별칭은 설치를 확정하지 않는다.
TEST_CASE(ModStore_RejectsReservedIdsAndDirectoryCaseAliases) {
    const auto user = Scratch("paths"); ModStore store(user, Sources()); store.Load(); CHECK(Fails([&] { store.Install(Package("con")); })); CHECK(store.List().empty());
    auto input = *Json::Parse(Package("case.mod")); auto declaration = input["manifest"]; declaration.Set("entry", "Dir/main.js"); input.Set("manifest", declaration).Set("modules", Json::MakeObject().Set("Dir/main.js", "export default () => {};").Set("dir/extra.js", "export const extra = 1;"));
    CHECK(Fails([&] { store.Install(input.Dump()); })); CHECK(store.List().empty() && !std::filesystem::exists(ModRootPath(user) / "case.mod") && !std::filesystem::exists(ModStatePath(user)));
    std::filesystem::create_directories(ModRootPath(user) / "unknown.mod"); Write(ModRootPath(user) / "unknown.mod/keep.txt", "preserve"); CHECK(Fails([&] { store.Install(Package("unknown.mod")); })); CHECK(Read(ModRootPath(user) / "unknown.mod/keep.txt") == "preserve");
}
// 저장 개수8개와 ASCII id 순서를 지킨다.
TEST_CASE(ModStore_InstalledLimitAndStableIdOrder) {
    const auto user = Scratch("limit"); ModStore store(user, Sources()); store.Load();
    // 역순 설치 뒤에도 공개 목록/다음 미션 입력은 id 순서다.
    for (int index = 7; index >= 0; --index) store.Install(Package("m" + std::to_string(index) + ".mod"));
    CHECK(store.List().size() == 8 && Fails([&] { store.Install(Package("ninth.mod")); }));
    // 기존 저장 항목을 바꾸지 않고 최대값을 검사한다.
    for (unsigned index = 0; index < 8; ++index) CHECK(store.List()[index].package.package["manifest"]["id"].AsString() == "m" + std::to_string(index) + ".mod");
}
// 손상 상태도 명시 초기화할 수 있고 맵/로그/일반 진행 파일은 건드리지 않는다.
TEST_CASE(ModStore_ResetAllClearsModsAndPreservesOtherUserData) {
    const auto user = Scratch("reset"); ModStore store(user, Sources()); store.Load(); store.Install(Package()); const auto old = store.List()[0].package.normalized; store.Dispose(); Write(ModStatePath(user), "broken"); Write(user.CustomMaps() / "keep.fort", "map"); Write(user.Logs() / "keep.log", "log"); Write(user.OptionsFile(), "options"); ResetAllModData(user);
    CHECK(!std::filesystem::exists(ModRootPath(user) / "test.mod") && !store.DisableIfPackage("test.mod", old, "late")); CHECK(Read(user.CustomMaps() / "keep.fort") == "map" && Read(user.Logs() / "keep.log") == "log" && Read(user.OptionsFile()) == "options"); ModStore again(user, Sources()); again.Load(); CHECK(again.Loaded() && again.List().empty());
}
// 쓰기 잠금이 잡혀 있거나 초기 읽기를 안 했으면 정상 빈 자료로 저장하지 않는다.
TEST_CASE(ModStore_RequiresLoadAndHonorsExclusiveStoreLock) {
    const auto user = Scratch("lock"); ModStore store(user, Sources()); CHECK(Fails([&] { store.Install(Package()); })); CHECK(!std::filesystem::exists(user.Root())); store.Load();
    std::filesystem::create_directories(user.Saves()); const auto path = user.Saves() / L"mods.lock"; const auto handle = ::CreateFileW(path.c_str(), GENERIC_READ | GENERIC_WRITE, 0, nullptr, OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr); CHECK(handle != INVALID_HANDLE_VALUE);
    if (handle != INVALID_HANDLE_VALUE) { CHECK(Fails([&] { store.Install(Package()); })); CHECK(!std::filesystem::exists(ModStatePath(user))); ::CloseHandle(handle); }
    store.Install(Package()); CHECK(store.List().size() == 1);
}
// 사용자 루트/Mods/Saves의 실제 junction을 따라 쓰거나 초기화하지 않는다.
TEST_CASE(ModStore_RejectsRealJunctionRootsWithoutOutsideWrites) {
    // 모든 탈출 목표는 이 검사 전용 경로 안에 만들고 내용/목록을 보존한다.
    for (const auto part : {"root", "Mods", "Saves"}) {
        const auto user = Scratch(std::string("junction-") + part); const auto outside = user.Root().parent_path() / L"outside"; Write(outside / "keep.txt", "outside");
        if (std::string_view(part) == "root") CHECK(Junction(user.Root(), outside)); else { std::filesystem::create_directories(user.Root()); CHECK(Junction(user.Root() / part, outside)); }
        ModStore store(user, Sources()); CHECK(Fails([&] { store.Load(); })); CHECK(Fails([&] { ResetAllModData(user); })); CHECK(Read(outside / "keep.txt") == "outside" && std::distance(std::filesystem::directory_iterator(outside), std::filesystem::directory_iterator{}) == 1);
    }
}
