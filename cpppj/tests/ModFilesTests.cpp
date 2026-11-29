// 사용자 Mods의 실제 NTFS 핸들/재분석 지점/공유 잠금과 비실행 검증→메모리 로드를 검사한다.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include "TestSupport.h"
#include "platform/ModFiles.h"
#include "platform/ModRuntime.h"
#include "platform/ModContract.h"
#include "platform/Utf8Path.h"
#include <chrono>
#include <cstring>
#include <fstream>
#include <iterator>
#include <stdexcept>
#include <vector>
#include <windows.h>
#include <winioctl.h>

namespace { // 새 임시 디렉터리만 생성하며 기존 원본/설치 파일을 변경하거나 삭제하지 않는다.
using netstorm::platform::Json; // 패키지/실행 경계의 같은 JSON 값이다.
using netstorm::platform::UserDataRoot; // 명시한 임시 사용자 루트다.
using namespace netstorm::platform::modding; // 검사 대상 모드 파일/패키지/실행기다.
// 매번 새 한글 사용자 경로를 쓴다. 기존 디렉터리를 정리하거나 덮지 않는다.
std::filesystem::path Scratch(std::string_view name) {
    const auto stamp = std::chrono::steady_clock::now().time_since_epoch().count();
    return std::filesystem::path(NETSTORM_MOD_FILES_ROOT) / "cpppj/build/test-data" / ("mod-files-" + std::string(name) + '-' + std::to_string(stamp)) / L"한글 사용자";
}
// 신뢰 자산 또는 검사 결과 원문을 바이트 그대로 읽는다.
std::string Read(const std::filesystem::path& path) {
    std::ifstream input(path, std::ios::binary);
    CHECK(input.good());
    return {std::istreambuf_iterator<char>(input), std::istreambuf_iterator<char>()};
}
// 검사에서 새로 만든 파일만 쓴다.
void Write(const std::filesystem::path& path, std::string_view bytes) {
    std::filesystem::create_directories(path.parent_path());
    std::ofstream output(path, std::ios::binary);
    output.write(bytes.data(), static_cast<std::streamsize>(bytes.size()));
    CHECK(output.good());
}
// 배포할 신뢰 자료를 그대로 사용한다.
ModPackageValidator Validator() {
    const auto root = std::filesystem::path(NETSTORM_MOD_FILES_ROOT);
    return ModPackageValidator({Read(root / "cpppj/assets/modding/v0/mod-api.js"), Read(root / "cpppj/assets/modding/v0/mod-package.js"), Read(root / "cpppj/third_party/acorn/acorn.mjs")});
}
// 실제 모듈 의존성도 있는 작은 패키지를 만든다.
Json Package() {
    return Json::MakeObject().Set("format", "netstorm-mod-package").Set("formatVersion", 1)
        .Set("manifest", Json::MakeObject().Set("id", "test.mod").Set("name", "파일 검사").Set("version", "1.0.0").Set("apiVersion", "0.1.0").Set("entry", "main.js"))
        .Set("modules", Json::MakeObject().Set("main.js", "import {value} from './sub/value.js'; export default ns => ns.log('info', value);").Set("sub/value.js", "export const value = '사제';"));
}
// 설치는 검사 준비이며 아직 검증기/entry를 실행하지 않는다.
void Prepare(const std::filesystem::path& directory, const Json& package) {
    Write(directory / "manifest.json", package["manifest"].Dump());
    // 각 모듈 원문을 같은 상대 경로에 쓴다.
    for (const auto& [name, source] : package["modules"].Members()) Write(directory / netstorm::platform::PathFromUtf8(name), source.AsString());
}
// 관리자 권한이 필요 없는 NTFS mount-point 재분석 지점으로 실제 디렉터리 탈출을 구성한다.
bool Junction(const std::filesystem::path& link, const std::filesystem::path& target) {
    std::filesystem::create_directories(link);
    const auto substitute = L"\\??\\" + std::filesystem::absolute(target).native();
    const auto printable = std::filesystem::absolute(target).native();
    const auto substituteBytes = substitute.size() * sizeof(wchar_t), printBytes = printable.size() * sizeof(wchar_t);
    std::vector<std::uint8_t> buffer(16 + substituteBytes + sizeof(wchar_t) + printBytes + sizeof(wchar_t));
    const DWORD tag = IO_REPARSE_TAG_MOUNT_POINT;
    const WORD dataLength = static_cast<WORD>(buffer.size() - 8), substituteOffset = 0, substituteLength = static_cast<WORD>(substituteBytes), printOffset = static_cast<WORD>(substituteBytes + sizeof(wchar_t)), printLength = static_cast<WORD>(printBytes);
    std::memcpy(buffer.data(), &tag, 4); std::memcpy(buffer.data() + 4, &dataLength, 2);
    std::memcpy(buffer.data() + 8, &substituteOffset, 2); std::memcpy(buffer.data() + 10, &substituteLength, 2);
    std::memcpy(buffer.data() + 12, &printOffset, 2); std::memcpy(buffer.data() + 14, &printLength, 2);
    std::memcpy(buffer.data() + 16, substitute.data(), substituteBytes); std::memcpy(buffer.data() + 16 + printOffset, printable.data(), printBytes);
    const auto handle = ::CreateFileW(link.c_str(), GENERIC_WRITE, 0, nullptr, OPEN_EXISTING, FILE_FLAG_BACKUP_SEMANTICS | FILE_FLAG_OPEN_REPARSE_POINT, nullptr);
    if (handle == INVALID_HANDLE_VALUE) return false;
    DWORD returned = 0;
    const bool success = ::DeviceIoControl(handle, FSCTL_SET_REPARSE_POINT, buffer.data(), static_cast<DWORD>(buffer.size()), nullptr, 0, &returned, nullptr) != FALSE;
    ::CloseHandle(handle);
    return success;
}
}

// 디렉터리와 .nsmod.json은 같은 manifest/modules 원문으로 정규화된다. 읽기는 파일을 바꾸지 않는다.
TEST_CASE(ModFiles_DirectoryAndExplicitPackageNormalizeIdentically) {
    const auto base = Scratch("equivalent"), directory = base / "Mods/test.mod";
    const auto package = Package(); Prepare(directory, package);
    const auto file = base / L"가져올 모드.nsmod.json"; Write(file, package.Dump());
    const auto validator = Validator();
    const auto fromDirectory = ReadModDirectory(UserDataRoot(base), "test.mod", validator), fromFile = ReadModPackageFile(file, validator);
    if (!fromDirectory.succeeded) netstorm::test::ReportFailure(__FILE__, __LINE__, fromDirectory.message.c_str());
    CHECK(fromDirectory.succeeded && fromFile.succeeded && fromDirectory.normalized == fromFile.normalized);
    CHECK(Read(file) == package.Dump() && Read(directory / "manifest.json") == package["manifest"].Dump());
    CHECK(!std::filesystem::exists(base / "Saves"));
}

// 검증한 파일 사본으로만 실행하며 검증 후 디스크의 수정/삭제를 다시 읽지 않는다.
TEST_CASE(ModFiles_ValidatedSnapshotFeedsMemoryLoaderWithoutRereadingFiles) {
    const auto base = Scratch("loader"), directory = base / "Mods/test.mod";
    Prepare(directory, Package());
    const auto validator = Validator();
    const auto package = ReadModDirectory(UserDataRoot(base), "test.mod", validator);
    CHECK(package.succeeded);
    Write(directory / "main.js", "throw new Error('changed after validation'); export default () => {}; ");
    const auto assets = std::filesystem::path(NETSTORM_MOD_FILES_ROOT) / "cpppj/assets/modding/v0";
    auto runtime = CreateValidatedModRuntime(package, 1, {Read(assets / "mod-api.js"), Read(assets / "mod-math.js")});
    const auto result = runtime->Register();
    CHECK(result.succeeded && result.output["logs"].Items().size() == 1);
    CHECK(result.output["logs"].Items().front()["text"].AsString() == "사제");
    runtime->Dispose(); CHECK(runtime->MemoryUsedBytes() == 0);
}

// 없는 경로를 자동 생성하거나 id의 경로/장치 우회를 시도하지 않는다.
TEST_CASE(ModFiles_MissingRootsAndInvalidIdsDoNotCreateFiles) {
    const auto base = Scratch("missing"); const auto validator = Validator();
    CHECK(ReadModDirectory(UserDataRoot(base), "test.mod", validator).code == "moduleNotFound");
    // Windows 예약 id는 네이티브 파일 이름으로 표현할 수 없어 코드 실행 전에 거절한다.
    for (const std::string id : {"../outside", "C:/drive", "TEST.mod", "con", "aux.mod", "test..mod", "test-"}) CHECK(ReadModDirectory(UserDataRoot(base), id, validator).code == "permissionDenied");
    CHECK(!std::filesystem::exists(base));
}

// 선언 id/실제 디렉터리/파일 대소문자와 누락을 구별한다.
TEST_CASE(ModFiles_RejectsIdMismatchCaseAliasAndMissingManifest) {
    const auto validator = Validator();
    auto base = Scratch("id"); Prepare(base / "Mods/other.mod", Package());
    CHECK(ReadModDirectory(UserDataRoot(base), "other.mod", validator).code == "invalidPackage");
    base = Scratch("case"); Prepare(base / "Mods/Test.mod", Package());
    CHECK(ReadModDirectory(UserDataRoot(base), "test.mod", validator).code == "moduleNotFound");
    base = Scratch("manifest"); Write(base / "Mods/test.mod/main.js", "export default ns => {}; ");
    CHECK(ReadModDirectory(UserDataRoot(base), "test.mod", validator).code == "moduleNotFound");
}

// raw manifest의 중복 키와 잘못된 UTF-8을 파일 사본 조립 과정에서 숨기지 않는다.
TEST_CASE(ModFiles_PreservesManifestDuplicatesAndRejectsInvalidUtf8) {
    const auto validator = Validator();
    auto base = Scratch("duplicate"); Prepare(base / "Mods/test.mod", Package());
    auto manifest = Package()["manifest"].Dump(); manifest.insert(1, "\"id\":\"other.mod\","); Write(base / "Mods/test.mod/manifest.json", manifest);
    CHECK(ReadModDirectory(UserDataRoot(base), "test.mod", validator).code == "invalidPackage");
    base = Scratch("utf8"); Prepare(base / "Mods/test.mod", Package()); Write(base / "Mods/test.mod/main.js", std::string("\xed\xa0\x80"));
    CHECK(ReadModDirectory(UserDataRoot(base), "test.mod", validator).code == "invalidPackage");
}

// 실제 디스크 파일의 크기 상한과 임의 추가 파일/대소문자 오류를 검사한다.
TEST_CASE(ModFiles_RejectsOversizedAndUnexpectedFiles) {
    const auto validator = Validator();
    auto base = Scratch("large"); Prepare(base / "Mods/test.mod", Package());
    Write(base / "Mods/test.mod/main.js", std::string(kMaxModuleBytes + 1, ' '));
    CHECK(ReadModDirectory(UserDataRoot(base), "test.mod", validator).code == "invalidPackage");
    base = Scratch("extra"); Prepare(base / "Mods/test.mod", Package()); Write(base / "Mods/test.mod/extra.bin", "ignored authority");
    CHECK(ReadModDirectory(UserDataRoot(base), "test.mod", validator).code == "permissionDenied");
    base = Scratch("upper"); Prepare(base / "Mods/test.mod", Package()); Write(base / "Mods/test.mod/OTHER.JS", "export const a=1;");
    CHECK(ReadModDirectory(UserDataRoot(base), "test.mod", validator).code == "permissionDenied");
}

// Mods 자체·개별 모드·하위 디렉터리의 실제 junction 탈출을 모두 거절한다.
TEST_CASE(ModFiles_RejectsActualRootPackageAndNestedReparsePoints) {
    const auto validator = Validator();
    auto base = Scratch("mods-junction"); const auto outside = base / "outside"; Prepare(outside / "test.mod", Package());
    CHECK(Junction(base / "home/Mods", outside));
    CHECK(ReadModDirectory(UserDataRoot(base / "home"), "test.mod", validator).code == "permissionDenied");
    base = Scratch("package-junction"); Prepare(base / "outside", Package());
    CHECK(Junction(base / "home/Mods/test.mod", base / "outside"));
    CHECK(ReadModDirectory(UserDataRoot(base / "home"), "test.mod", validator).code == "permissionDenied");
    base = Scratch("nested-junction"); Prepare(base / "home/Mods/test.mod", Package()); std::filesystem::create_directories(base / "outside");
    CHECK(Junction(base / "home/Mods/test.mod/escape", base / "outside"));
    CHECK(ReadModDirectory(UserDataRoot(base / "home"), "test.mod", validator).code == "permissionDenied");
}

// 기존 writer가 있으면 불안정한 사본을 읽지 않고 거절한다. 실패 뒤 파일 핸들도 반납한다.
TEST_CASE(ModFiles_WriteSharingConflictRejectsAndAllHandlesRelease) {
    const auto base = Scratch("sharing"), directory = base / "Mods/test.mod"; Prepare(directory, Package());
    const auto validator = Validator();
    const auto writer = ::CreateFileW((directory / "main.js").c_str(), GENERIC_WRITE, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, nullptr, OPEN_EXISTING, 0, nullptr);
    CHECK(writer != INVALID_HANDLE_VALUE);
    CHECK(ReadModDirectory(UserDataRoot(base), "test.mod", validator).code == "permissionDenied");
    if (writer != INVALID_HANDLE_VALUE) ::CloseHandle(writer);
    CHECK(ReadModDirectory(UserDataRoot(base), "test.mod", validator).succeeded);
    const auto after = ::CreateFileW(directory.c_str(), GENERIC_READ | GENERIC_WRITE, 0, nullptr, OPEN_EXISTING, FILE_FLAG_BACKUP_SEMANTICS, nullptr);
    CHECK(after != INVALID_HANDLE_VALUE);
    if (after != INVALID_HANDLE_VALUE) ::CloseHandle(after);
}

// 검증 실패/검증 뒤 바뀐 사본은 실행기 생성으로 우회하지 않는다.
TEST_CASE(ModFiles_RuntimeFactoryRejectsUnvalidatedOrMutatedPackage) {
    bool failed = false;
    try { static_cast<void>(CreateValidatedModRuntime({}, 1, {})); } catch (const std::invalid_argument&) { failed = true; }
    CHECK(failed);
    auto package = Validator().Validate(Package().Dump()); CHECK(package.succeeded);
    package.package.Set("unexpected", true); failed = false;
    try { static_cast<void>(CreateValidatedModRuntime(package, 1, {})); } catch (const std::invalid_argument&) { failed = true; }
    CHECK(failed);
}
