// 경로 문자열 검사뿐 아니라 최종 파일 핸들의 종류/재분석 속성/실제 경로를 확인한다.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include "platform/ModFiles.h"
#include "platform/ModContract.h"
#include "platform/Utf8Path.h"
#include <algorithm>
#include <array>
#include <memory>
#include <stdexcept>
#include <string>
#include <vector>
#include <windows.h>

namespace netstorm::platform::modding { // 파일 사본을 확보한 뒤에만 공통 AST 검증기로 전달한다.
namespace { // 열린 디렉터리를 끝까지 고정하는 읽기 장치다.
// Windows 장치 실패를 공통 오류 코드와 함께 상위 결과로 전달한다.
struct FileFailure : std::runtime_error {
    std::string code; // 패키지 미존재/권한/형식/한도 코드다.
    FileFailure(std::string inputCode, std::string message) : std::runtime_error(std::move(message)), code(std::move(inputCode)) {} // 경로를 쓰거나 자동 교정하지 않는다.
};
// 핸들을 단독 소유하며 예외 경로에서도 닫는다.
class Handle {
public:
    explicit Handle(HANDLE value) : value_(value) {} // CreateFileW가 돌려준 유효 핸들을 소유한다.
    ~Handle() { if (value_ != INVALID_HANDLE_VALUE) ::CloseHandle(value_); } // 파일/디렉터리 고정을 반납한다.
    Handle(const Handle&) = delete; // 같은 핸들을 두 번 닫지 않는다.
    Handle& operator=(const Handle&) = delete; // 소유 핸들을 복제하지 않는다.
    HANDLE Get() const { return value_; } // 같은 핸들의 메타데이터/내용만 읽는다.
private:
    HANDLE value_; // 다른 프로세스에 상속하지 않은 디스크 핸들이다.
};

// Windows 예약 장치의 basename을 확장자와 관계없이 검사한다.
bool ReservedName(std::string_view name) {
    std::string base(name.substr(0, name.find('.')));
    // ASCII만 받는 경로에서 locale에 의존하지 않고 대문자로 접는다.
    for (auto& character : base) if (character >= 'a' && character <= 'z') character -= 'a' - 'A';
    if (base == "CON" || base == "PRN" || base == "AUX" || base == "NUL") return true;
    return base.size() == 4 && (base.starts_with("COM") || base.starts_with("LPT")) && base[3] >= '1' && base[3] <= '9';
}
// 공통 경로의 디렉터리/파일 구간 어휘를 실제 파일을 열기 전에 검사한다.
bool AsciiPart(std::string_view name) {
    if (name.empty() || ReservedName(name)) return false;
    // 경로 구분자/점/유니코드/장치 이름을 모듈 디렉터리 구간으로 받지 않는다.
    for (const auto character : name) if (!((character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z') || (character >= '0' && character <= '9') || character == '_' || character == '-')) return false;
    return true;
}
// id는 공통 선언의 소문자 문법과 Windows 저장 가능 조건을 함께 만족해야 한다.
bool ValidId(std::string_view id) {
    if (id.empty() || id.size() > 64 || id[0] < 'a' || id[0] > 'z' || ReservedName(id)) return false;
    bool separator = false;
    // '-'와 '.' 뒤에는 영숫자 구간이 반드시 이어져야 한다.
    for (std::size_t index = 0; index < id.size(); ++index) {
        const auto character = id[index];
        if (character == '.' || character == '-') { if (separator) return false; separator = true; }
        else if ((character >= 'a' && character <= 'z') || (character >= '0' && character <= '9')) separator = false;
        else return false;
    }
    return !separator;
}
// 파일 시스템의 실제 이름을 UTF-8 패키지 키로 쓴다. ASCII 검사는 호출자가 별도로 수행한다.
std::string Utf8Path(const std::filesystem::path& path) {
    const auto value = path.generic_u8string();
    return {value.begin(), value.end()};
}
// 최종 핸들의 실제 정규 경로를 Windows가 정한 표기로 받는다.
std::wstring FinalPath(HANDLE handle) {
    const auto count = ::GetFinalPathNameByHandleW(handle, nullptr, 0, FILE_NAME_NORMALIZED | VOLUME_NAME_DOS);
    if (!count) throw FileFailure("permissionDenied", "모드 파일의 실제 경로 조회 실패");
    std::wstring path(count, L'\0');
    const auto written = ::GetFinalPathNameByHandleW(handle, path.data(), count, FILE_NAME_NORMALIZED | VOLUME_NAME_DOS);
    if (!written || written >= count) throw FileFailure("permissionDenied", "모드 파일의 실제 경로 크기 오류");
    path.resize(written);
    return path;
}
// Windows의 대소문자 규칙으로 같은 실제 루트 아래인지 경계 구분자까지 검사한다.
bool Below(std::wstring root, const std::wstring& candidate) {
    if (root.empty() || root.back() != L'\\') root.push_back(L'\\');
    return candidate.size() > root.size() && ::CompareStringOrdinal(root.c_str(), static_cast<int>(root.size()), candidate.c_str(), static_cast<int>(root.size()), TRUE) == CSTR_EQUAL;
}
// 링크를 따라가지 않고 최종 핸들을 열어 디스크/종류/재분석 속성/실제 루트를 확인한다.
std::unique_ptr<Handle> OpenLocked(const std::filesystem::path& path, bool directory, const std::wstring& parent = {}) {
    const auto flags = FILE_FLAG_OPEN_REPARSE_POINT | (directory ? FILE_FLAG_BACKUP_SEMANTICS : FILE_FLAG_SEQUENTIAL_SCAN);
    const auto raw = ::CreateFileW(path.c_str(), directory ? FILE_READ_ATTRIBUTES | FILE_LIST_DIRECTORY : GENERIC_READ, FILE_SHARE_READ, nullptr, OPEN_EXISTING, flags, nullptr);
    if (raw == INVALID_HANDLE_VALUE) {
        const auto error = ::GetLastError();
        throw FileFailure(error == ERROR_FILE_NOT_FOUND || error == ERROR_PATH_NOT_FOUND ? "moduleNotFound" : "permissionDenied", "모드 파일 열기 실패: " + std::to_string(error));
    }
    auto handle = std::make_unique<Handle>(raw);
    FILE_ATTRIBUTE_TAG_INFO attributes{};
    if (::GetFileType(raw) != FILE_TYPE_DISK || !::GetFileInformationByHandleEx(raw, FileAttributeTagInfo, &attributes, sizeof attributes)) throw FileFailure("permissionDenied", "모드 파일 메타데이터 조회 실패");
    if (attributes.FileAttributes & FILE_ATTRIBUTE_REPARSE_POINT) throw FileFailure("permissionDenied", "모드 링크/재분석 지점 거절");
    if (bool(attributes.FileAttributes & FILE_ATTRIBUTE_DIRECTORY) != directory) throw FileFailure("invalidPackage", "모드 파일/디렉터리 종류 불일치");
    if (!parent.empty() && !Below(parent, FinalPath(raw))) throw FileFailure("permissionDenied", "모드 실제 경로가 사용자 루트 밖입니다.");
    return handle;
}
// 쓰기/삭제 공유를 허용하지 않은 같은 디스크 핸들에서 제한된 원문만 읽는다.
std::string ReadBytes(HANDLE handle, std::size_t maximum) {
    LARGE_INTEGER size{};
    if (!::GetFileSizeEx(handle, &size) || size.QuadPart < 0 || static_cast<std::uint64_t>(size.QuadPart) > maximum) throw FileFailure("invalidPackage", "모드 파일 바이트 한도 초과");
    std::string result(static_cast<std::size_t>(size.QuadPart), '\0');
    std::size_t position = 0;
    // 파일 크기 안에서만 읽고 조기 EOF나 장치 오류를 숨기지 않는다.
    while (position < result.size()) {
        DWORD read = 0;
        const auto chunk = static_cast<DWORD>(std::min<std::size_t>(65536, result.size() - position));
        if (!::ReadFile(handle, result.data() + position, chunk, &read, nullptr) || !read) throw FileFailure("permissionDenied", "모드 파일 읽기 실패");
        position += read;
    }
    char extra = 0;
    DWORD read = 0;
    if (!::ReadFile(handle, &extra, 1, &read, nullptr) || read) throw FileFailure("permissionDenied", "모드 파일 읽는 중 크기 변경");
    return result;
}
// 예외를 부분 패키지 없는 공통 실패 값으로 바꾼다.
ModPackageResult Failure(const FileFailure& error) { return {false, {}, {}, error.code, error.what()}; }
}

// 설치 쓰기와 읽기가 동일한 디렉터리 이름 규칙을 사용하게 한다.
bool ModDirectoryIdAllowed(std::string_view id) { return ValidId(id); }

// 실제 사용자 Mods 디렉터리를 핸들로 고정한 뒤 같은 manifest/modules 봉투로 정규화한다.
ModPackageResult ReadModDirectory(const UserDataRoot& root, std::string_view id, const ModPackageValidator& validator) {
    if (!ValidId(id)) return {false, {}, {}, "permissionDenied", "모드 디렉터리 id 형식 오류"};
    try {
        auto userRoot = OpenLocked(root.Root(), true);
        const auto userFinal = FinalPath(userRoot->Get());
        const auto modsPath = root.Root() / L"Mods";
        auto modsRoot = OpenLocked(modsPath, true, userFinal);
        const auto modsFinal = FinalPath(modsRoot->Get());
        const auto packagePath = modsPath / PathFromUtf8(id);
        bool exactName = false;
        // Windows의 대소문자 자동 별칭으로 다른 디렉터리를 실행하지 않는다.
        for (const auto& entry : std::filesystem::directory_iterator(modsPath)) if (Utf8Path(entry.path().filename()) == id) { exactName = true; break; }
        if (!exactName) return {false, {}, {}, "moduleNotFound", "대소문자까지 일치하는 모드 디렉터리가 없습니다."};
        std::vector<std::unique_ptr<Handle>> directories;
        directories.push_back(OpenLocked(packagePath, true, modsFinal));
        const auto packageFinal = FinalPath(directories.front()->Get());
        std::vector<std::filesystem::path> pending{packagePath};
        Json modules = Json::MakeObject();
        std::string manifest;
        std::size_t totalBytes = 0;
        // 부모 핸들을 끝까지 보유해 검사 뒤 디렉터리 이름/링크 교체를 막는다.
        while (!pending.empty()) {
            const auto directory = pending.back(); pending.pop_back();
            // 실제 이름을 검증한 뒤에만 하위 파일/디렉터리를 연다.
            for (const auto& entry : std::filesystem::directory_iterator(directory)) {
                const auto relativePath = entry.path().lexically_relative(packagePath);
                const auto relative = Utf8Path(relativePath), name = Utf8Path(entry.path().filename());
                if (relative.size() > 128) throw FileFailure("permissionDenied", "모드 상대 경로 길이 초과");
                const auto attributes = ::GetFileAttributesW(entry.path().c_str());
                if (attributes == INVALID_FILE_ATTRIBUTES || (attributes & FILE_ATTRIBUTE_REPARSE_POINT)) throw FileFailure("permissionDenied", "모드 링크/재분석 지점 거절");
                if (attributes & FILE_ATTRIBUTE_DIRECTORY) {
                    if (!AsciiPart(name) || directories.size() >= 4096) throw FileFailure("permissionDenied", "모드 디렉터리 이름/개수 오류");
                    directories.push_back(OpenLocked(entry.path(), true, packageFinal));
                    pending.push_back(entry.path());
                    continue;
                }
                const bool isManifest = relative == "manifest.json";
                if (!isManifest && (name.size() <= 3 || !name.ends_with(".js") || !AsciiPart(std::string_view(name).substr(0, name.size() - 3)))) throw FileFailure("permissionDenied", "허용되지 않은 모드 파일 이름");
                if (!isManifest && modules.Members().size() >= kMaxModules) throw FileFailure("invalidPackage", "모드 파일 개수 초과");
                auto file = OpenLocked(entry.path(), false, packageFinal);
                auto text = ReadBytes(file->Get(), isManifest ? kMaxPackageBytes : kMaxModuleBytes);
                totalBytes += text.size();
                if (totalBytes > kMaxPackageBytes) throw FileFailure("invalidPackage", "모드 디렉터리 전체 바이트 한도 초과");
                if (isManifest) manifest = std::move(text); else modules.Set(relative, std::move(text));
            }
        }
        if (manifest.empty()) return {false, {}, {}, "moduleNotFound", "모드 manifest.json이 없습니다."};
        // 원문 manifest를 그대로 넣어 중복 키/UTF-8 오류를 공통 검증기가 검출하게 한다.
        const auto text = "{\"format\":\"netstorm-mod-package\",\"formatVersion\":1,\"manifest\":" + manifest + ",\"modules\":" + modules.Dump() + "}";
        auto result = validator.Validate(text);
        if (result.succeeded && result.package["manifest"]["id"].AsString() != id) return {false, {}, {}, "invalidPackage", "모드 선언 id와 디렉터리가 다릅니다."};
        return result;
    } catch (const FileFailure& error) { return Failure(error); }
    catch (const std::exception& error) { return {false, {}, {}, "permissionDenied", error.what()}; }
}

// 명시 선택 파일을 사본으로 읽어 검증하며 자동 설치/실행은 하지 않는다.
ModPackageResult ReadModPackageFile(const std::filesystem::path& path, const ModPackageValidator& validator) {
    try {
        if (ReservedName(Utf8Path(path.filename()))) throw FileFailure("permissionDenied", "예약된 모드 파일 이름");
        auto file = OpenLocked(path, false);
        return validator.Validate(ReadBytes(file->Get(), kMaxPackageBytes));
    } catch (const FileFailure& error) { return Failure(error); }
    catch (const std::exception& error) { return {false, {}, {}, "permissionDenied", error.what()}; }
}
} // namespace netstorm::platform::modding
