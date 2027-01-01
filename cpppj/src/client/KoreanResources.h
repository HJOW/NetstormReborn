// 한국어 번역표(xlat.korean)와 공통 설정의 외부 일반/굵은 글꼴 파일을 찾는 보조 함수 모음이다.
// 원본 10.78에는 없는 파일이므로 설치(휴대 배포) 폴더와 저장소 개발 폴더를 모두 탐색한다.
#pragma once
#include <cstdint>
#include <filesystem>
#include <optional>
#include <string>
#include <string_view>
#include <vector>

namespace netstorm::o { class BaseFileSystem; } // 실제 VFS의 우선권과 같은 이름 존재를 읽기만 한다.
namespace netstorm::client { // 클론 데이터 파일 탐색은 Client와 독립 검사가 같은 규칙을 공유한다.
// 실행 파일 폴더와 게임 폴더에서 위로 최대 maxLevels단계까지 올라가며 만든 탐색 시작 폴더 목록이다(중복 제거, 가까운 순서).
// 휴대 배포(exe 옆 fonts, lang)와 개발 환경(저장소 루트의 fonts, assets/lang)을 같은 함수로 찾기 위해 추가했다.
std::vector<std::filesystem::path> CloneDataRoots(const std::filesystem::path& gameDirectory, const std::filesystem::path& executableDirectory, int maxLevels = 6);
// 가까운 fonts/부터 공통 설정의 정확한 파일명을 찾는다. bold가 참이면 굵은 글꼴이며 없으면 빈 경로다.
std::filesystem::path FindKoreanFontFile(const std::vector<std::filesystem::path>& roots, bool bold = false);
// 탐색 폴더 아래 lang/xlat.korean, assets/lang/korean/xlat.korean 순서로 첫 파일을 UTF-8 텍스트(BOM 제거)로 읽는다. 없으면 빈 값이다.
std::optional<std::string> ReadKoreanTranslationFile(const std::vector<std::filesystem::path>& roots);
// 11차 일본어: 같은 규칙으로 언어 이름(korean/japanese)의 lang/<이름>/xlat.<이름>, lang/xlat.<이름>, assets/lang/<이름>/xlat.<이름> 순서로 읽는다.
std::optional<std::string> ReadLanguageTranslationFile(const std::vector<std::filesystem::path>& roots,std::string_view languageName);
// 11차 일본어: fonts 폴더에서 NotoSansJP*.ttf 중 이름순 마지막 파일을 돌려준다. 없으면 빈 경로다.
std::filesystem::path FindJapaneseFontFile(const std::vector<std::filesystem::path>& roots);
}

namespace netstorm::client { // 클론이 추가한 한국어·일본어 본문을 별도 배포 namespace로 연결한다.
bool IsOfficialMissionName(std::string_view name); // 게임에 들어 있는 튜토리얼·캠페인·데모 미션인지 대소문자를 무시하고 본다. 같은 이름의 사용자 nsmap이 공식 미션을 대신하지 못하게 할 때 쓴다(2026-12-31 CP-NSMAP-4).
// 기존 함수 이름은 유지한다. 논리 d/<공식이름>.korean/.japanese의43본문만 찾고 사용자/설치 정확파일을 우선한다.
std::optional<std::filesystem::path> FindBuiltinKoreanFile(const o::BaseFileSystem& files,const std::vector<std::filesystem::path>& roots,std::string_view name);
// 21차 캠페인의 자료(d/KeepIsland*.<여섯 언어>, d/keepIslandStages.json, d/keepIslandEndless.json)를 찾는다. 배포판은 게임 데이터의 d에 들어 있어 빈 값이고, 개발 실행은 저장소의 assets/keep-your-island를 읽는다. (2026-12-30 CP1595)
std::optional<std::filesystem::path> FindKeepIslandFile(const o::BaseFileSystem& files,const std::vector<std::filesystem::path>& roots,std::string_view name);
// 원문영어/사용자경로는같은VFS를읽고명시한국어·일본어본문만BOM그대로반환한다. Config가이후기존해독을소유한다.
std::optional<std::vector<std::uint8_t>> ReadLocalizedGameFile(const o::BaseFileSystem& files,const std::vector<std::filesystem::path>& roots,std::string_view name);
// 기존FileFinder순서를유지하면서요청언어의공식번들을추가하고같은stem의영어대체중복을제거한다.
std::vector<std::string> MatchLocalizedGameFiles(const o::BaseFileSystem& files,const std::vector<std::filesystem::path>& roots,std::string_view pattern);
// UTF8 BOM이있는클론본문만표시4BYTE로바꾸며BOM없는원문1252/제어BYTE는그대로반환한다.
std::string DecodeQuickHelpDisplaySource(std::string_view bytes);
}
