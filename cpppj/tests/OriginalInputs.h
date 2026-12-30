// 원본 게임 자료를 읽는 시험의 공용 위치다.
//
// 10.78 자료는 저장소에 담긴 사본으로 원본과 같은 폴더를 만들어 읽는다. 저장소에 담지 않는 CD판 10.72와
// 원본 실행 파일은 있을 때만 읽고, 없으면 SkipTest를 던져 TestMain이 그 시험을 "건너뜀"으로 센다. 모든 파일은 읽기만 한다.
// (2026-12-27 D15 사용자 결정: originals 폴더가 없는 새 체크아웃에서도 시험을 돌리려고 추가)
#pragma once

#include <filesystem>
#include <set>
#include <string>
#include <system_error>
#include <utility>

// 시험들이 함께 쓰는 도우미의 네임스페이스다. 이 파일에는 SkipTest 형식이 있다.
namespace netstorm::test {

// 필요한 원본 자료가 없어 시험을 건너뛸 때 던진다. 시험 본문의 std::exception 처리에 실패로 잡히지 않도록 상속하지 않는다.
struct SkipTest {
    // reason: 건너뛴 까닭. 실행 결과 줄에 그대로 출력한다.
    std::string reason;
};

// 저장소 최상위 폴더. 이 헤더의 위치(cpppj/tests)에서 두 단계 위다.
inline std::filesystem::path RepositoryRoot() {
    return std::filesystem::path(__FILE__).parent_path().parent_path().parent_path();
}

// 자료 파일 이름을 대소문자 구분 없이 비교하려고 소문자로 바꾼다. 원본 자료의 파일 이름은 ASCII뿐이다.
inline std::string LowerName(const std::filesystem::path& path) {
    auto name = path.filename().string();
    for (auto& letter : name) if (letter >= 'A' && letter <= 'Z') letter = static_cast<char>(letter - 'A' + 'a');  // ASCII 대문자만 바꾼다.
    return name;
}

// source의 파일을 target으로 옮긴다. skip에 든 소문자 이름은 빼고, 크기가 같고 더 새롭지 않은 파일은 다시 복사하지 않는다.
inline void CopyDataFolder(const std::filesystem::path& source, const std::filesystem::path& target, const std::set<std::string>& skip) {
    namespace fs = std::filesystem;
    fs::create_directories(target);
    for (const auto& entry : fs::directory_iterator(source)) {  // 자료 폴더는 한 단계뿐이라 하위 폴더는 부르는 쪽이 따로 옮긴다.
        if (!entry.is_regular_file() || skip.contains(LowerName(entry.path()))) continue;
        const auto output = target / entry.path().filename();
        std::error_code missing;
        const auto size = fs::file_size(output, missing);
        if (!missing && size == entry.file_size() && fs::last_write_time(output) >= entry.last_write_time()) continue;
        fs::copy_file(entry.path(), output, fs::copy_options::overwrite_existing);
    }
}

// 원본 10.78과 같은 내용의 게임 자료 폴더를 돌려준다. 프로세스에서 처음 부를 때 cpppj/build/test-data 아래에 준비한다.
//
// assets/game-data는 네 판본이 쓰는 실행 자료라 원본과 다른 파일이 있다(조정한 단가 TYPE 두 개, 설정, 제목 그림, 줄바꿈이 다른
// 본문, 옛 TEST02). 그 파일을 빼고 원본 바이트를 보존한 assets/original-maps를 덮어 쓴다. 사본이므로 시험이 저장소 파일을 바꾸지 않는다.
inline const std::filesystem::path& PatchRoot() {
    static const std::filesystem::path root = [] {
        const auto target = RepositoryRoot() / "cpppj" / "build" / "test-data" / "original-1078";
        const auto data = RepositoryRoot() / "assets" / "game-data", maps = RepositoryRoot() / "assets" / "original-maps" / "d";
        std::set<std::string> replaced{"options.cfg", "sunarcher.type", "sunblocker.type", "titlemenu2x.bmp"};  // 원본에 없는 파일이다.
        for (const auto& entry : std::filesystem::directory_iterator(maps)) replaced.insert(LowerName(entry.path()));  // 원본 바이트 사본이 있는 이름이다.
        CopyDataFolder(data, target, {});
        for (const auto* folder : {"music", "sound"}) CopyDataFolder(data / folder, target / folder, {});  // 소리 자료는 원본과 같다.
        CopyDataFolder(data / "d", target / "d", replaced);
        CopyDataFolder(maps, target / "d", {});
        return target;
    }();
    return root;
}

// 저장소 기준 경로의 원본 파일이 없으면 현재 시험을 건너뛴다. 있으면 전체 경로를 돌려준다.
inline std::filesystem::path RequireOriginal(const std::filesystem::path& relative) {
    auto path = RepositoryRoot() / relative;
    if (!std::filesystem::exists(path)) throw SkipTest{relative.generic_string() + " 없음"};
    return path;
}

// CD판 10.72 자료 폴더. 없으면 현재 시험을 건너뛴다.
inline std::filesystem::path CdRoot() { return RequireOriginal("originalCD/NETSTORM.TARC").parent_path(); }

// 판본에 맞는 자료 폴더. patch가 참이면 10.78, 거짓이면 CD판이다.
inline std::filesystem::path OriginalRoot(bool patch) { return patch ? PatchRoot() : CdRoot(); }

}  // namespace netstorm::test
