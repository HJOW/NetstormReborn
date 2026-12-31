// 커스텀 맵 새 포맷 nsmap의 읽기·쓰기·문구 바꾸기·기존 맵 변환이다. 파일과 게임 상태를 다루지 않는다.
// 규칙은 docs/nsmap-contract-20261231.md, 기준 구현은 tools/nsmap_check.py, 공통 표본은 shared/nsmap이다. (2026-12-31 CP-NSMAP-1)
#pragma once
#include "platform/Json.h"
#include <cstdint>
#include <map>
#include <set>
#include <span>
#include <stdexcept>
#include <string>
#include <string_view>
#include <vector>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 NsmapDocument와 이를 다루는 함수가 있다.
namespace netstorm::client {
// 게임이 지원하는 여섯 언어다. 파일에 쓰는 순서와 변환할 때 찾는 순서로 쓴다. (2026-12-31)
inline constexpr std::string_view kNsmapLanguages[]{"english","korean","japanese","german","french","spanish"};
inline constexpr std::size_t kNsmapMaximumBytes=4U*1024U*1024U; // 열 수 있는 파일의 최대 크기다. 받은 맵이 메모리를 과하게 쓰지 못하게 한다.
inline constexpr std::size_t kNsmapLabelBytes=80; // 원본 대본 해석기의 버튼 문구 버퍼다. 끝의 NUL을 포함한다.
inline constexpr std::size_t kNsmapSectionBytes=8192; // 원본 대본 해석기의 메시지 본문 버퍼다. 끝의 NUL을 포함한다.

// 파일을 열 수 없는 이유다. Code()는 세 판본이 함께 쓰는 짧은 이름이고 what()은 로그용 설명이다.
class NsmapError:public std::runtime_error {
public:
    NsmapError(std::string code,const std::string& message):std::runtime_error(code+": "+message),code_(std::move(code)) {} // 이름과 설명을 함께 보관한다.
    const std::string& Code() const { return code_; } // tooLarge, badJson, badFormat, newerVersion, badField, badMap, badId, badScript 가운데 하나다.
private:
    std::string code_; // 화면 문구를 고를 때 쓰는 이름이다.
};
using NsmapTable=std::map<std::string,std::string>; // 한 언어의 문구 표다(ID → LF로 맞춘 문구).
// 읽은 파일 하나다. extra와 mapExtra는 이 판본이 모르는 항목이며 저장할 때 그대로 쓴다.
struct NsmapDocument {
    std::string defaultLanguage{"english"}; // 번역이 없을 때 쓰는 언어다.
    std::vector<std::uint8_t> fort; // `.fort` 전체 바이트다.
    std::string scenario; // LF로 이은 공통 대본이다. 문구 자리에는 {t:ID}가 있다.
    std::map<std::string,NsmapTable> texts; // 언어별 문구다. 모르는 언어도 보존한다.
    platform::Json::Object extra; // 최상위의 모르는 항목이다.
    platform::Json::Object mapExtra; // map 안의 모르는 항목이다.
};
// 저장하기 전 검사에서 찾은 문제다. error가 하나라도 있으면 저장하지 않는다.
struct NsmapIssue {
    bool error{}; // 참이면 저장을 거부할 문제, 거짓이면 알리기만 할 문제다.
    std::string code; // badLabel처럼 세 판본이 함께 쓰는 이름이다.
    std::string language; // 문제가 있는 언어다. 언어와 관계없으면 비어 있다.
    std::string where; // 문구 ID나 구역 이름이다.
    auto operator<=>(const NsmapIssue&) const=default; // 표본의 순서와 비교하는 데 쓴다.
};
// 기존 언어별 파일을 합칠 때 옮기지 못한 구역이다.
struct NsmapMergeIssue {
    std::string language; // 옮기지 못한 언어다.
    std::string section; // [succeeded][badteamdead]처럼 소문자로 쓴 구역 이름이다.
    int occurrence{}; // 같은 이름의 구역 가운데 몇 번째인지다. 1부터 센다.
    std::string reason; // settings, layout, missing, extra 가운데 하나다.
    bool operator==(const NsmapMergeIssue&) const=default; // 표본과 비교하는 데 쓴다.
};
// 기존 맵을 합친 결과다.
struct NsmapConversion {
    NsmapDocument document; // 저장할 새 문서다.
    std::vector<NsmapMergeIssue> issues; // 비어 있으면 모든 언어를 그대로 합쳤다.
};
// 대본을 나눈 조각의 종류다. 조각을 순서대로 이으면 원래 대본과 같다.
enum class NsmapPiece { Section, Raw, Name, Body, Command, Label, Tail };
// 대본의 한 조각이다. 편집 화면이 메시지와 버튼을 찾을 때도 쓴다.
struct NsmapToken {
    NsmapPiece kind{}; // 구역 머리, 설정·여백, 이름 값, 본문, 명령 앞부분, 명령의 문구, 명령의 나머지다.
    std::string text; // 대본에 있는 글자 그대로다.
    std::string name; // 이름 값의 소문자 키 또는 명령 이름이다.
    std::vector<std::string> sections; // 구역 머리의 이름들이다. 다른 조각에서는 비어 있다.
};

std::vector<std::uint8_t> EncodeNsmap(const NsmapDocument& document); // 세 판본이 같은 바이트를 쓰는 저장 형식으로 만든다. 검사는 하지 않는다.
NsmapDocument DecodeNsmap(std::span<const std::uint8_t> bytes); // 바이트를 읽는다. 구조가 잘못되면 NsmapError를 던진다.
void CheckNsmapFort(std::span<const std::uint8_t> fort); // 지도로 읽을 수 있는 바이트인지 구역 길이만 확인한다. 아니면 NsmapError(badMap)다.
std::string ExpandNsmap(const NsmapDocument& document,std::string_view language); // 문구를 넣은 LF 대본이다. 없는 번역은 기본 언어, 그것도 없으면 ID로 쓴다.
std::vector<std::uint8_t> NsmapScriptBytes(const NsmapDocument& document,std::string_view language); // 게임 로더에 넘길 BOM·UTF-8·CRLF 대본 바이트다.
std::vector<NsmapIssue> InspectNsmap(const NsmapDocument& document); // 저장하기 전의 검사다. 정렬한 목록을 준다.
NsmapConversion ConvertNsmap(std::span<const std::uint8_t> fort,const std::map<std::string,std::string>& scripts,std::string_view current="english"); // 지도와 {언어: LF 대본}을 합친다. 영어, current, 나머지 순서로 기준을 고른다.
std::vector<NsmapToken> TokenizeNsmapScenario(std::string_view text); // LF 대본을 조각으로 나눈다.
std::vector<std::string> NsmapMarks(std::string_view text); // 글자 안의 {t:ID}에서 ID를 나온 순서대로 뽑는다. 되풀이되면 되풀이해 준다.
std::string NsmapSectionKey(const std::vector<std::string>& sections); // 구역 이름들을 [succeeded][badteamdead] 모양의 비교용 이름으로 만든다.
std::string NsmapSectionSlug(const std::vector<std::string>& sections); // 구역 이름들로 문구 ID의 앞부분을 만든다.
std::string NormalizeNsmapNewlines(std::string_view text); // CRLF와 CR을 LF로 맞춘다.
std::size_t NsmapDisplayBytes(std::string_view text); // 게임 글꼴 바이트 수다. Windows-1252에 없는 글자는 네 바이트로 센다.
bool ValidNsmapId(std::string_view id); // 문구 ID 문법에 맞는지다.
}
