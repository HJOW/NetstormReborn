// nsmap 문서의 설정·언어·메시지·버튼을 고치는 편집 모델이다. 화면과 파일을 다루지 않는다. (2026-12-31 CP-NSMAP-5·6)
#pragma once
#include "client/NsmapDocument.h"

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 NsmapEdit와 메시지 조회 형식이 있다.
namespace netstorm::client {
// 메시지 안의 한 줄이다. 본문 덩어리나 명령 하나를 나타낸다.
struct NsmapMessageItem {
    std::string command; // 비어 있으면 본문, 아니면 Button·Menu·Timeout 같은 명령 이름이다.
    std::string id; // 문구 ID다. 시간처럼 번역할 문구가 없는 명령은 비어 있다.
    std::string argument; // 문구 뒤의 인자다. "MissionAbort,1"처럼 앞의 쉼표를 뺀다.
    std::size_t first{},last{}; // 이 줄을 이루는 대본 조각의 범위다. last는 마지막 다음 번호다.
};
// 조건 하나에 딸린 메시지다.
struct NsmapMessage {
    std::vector<std::string> sections; // [Succeeded][BadTeamDead]의 이름들이다. 원래 대소문자를 지킨다.
    std::string key; // 비교용 소문자 이름이다.
    std::vector<NsmapMessageItem> items; // 나온 순서의 본문과 명령이다.
    std::size_t first{},last{}; // 구역 머리부터 다음 구역 앞까지의 조각 범위다.
};
// 문서 하나를 고친다. 잘못된 입력은 std::invalid_argument나 std::length_error로 거부하고 문서를 바꾸지 않는다.
class NsmapEdit {
public:
    explicit NsmapEdit(NsmapDocument document); // 문서를 값으로 소유한다.
    const NsmapDocument& Document() const; // 지금까지 고친 문서다.
    bool Changed() const; // 처음 문서나 마지막 Accept 뒤와 다른지다.
    void Accept(); // 저장이 끝난 상태를 새 기준으로 삼는다.
    void SetSetting(std::string_view key,std::string_view value,std::string_view language); // 설정 하나를 사용자가 입력한 글자로 바꾼다. 제목과 AI 이름은 그 언어의 문구로 들어간다.
    std::vector<std::string> Languages() const; // 문구가 있는 언어다. 기본 언어가 맨 앞이다.
    std::size_t Missing(std::string_view language) const; // 대본에 있으나 그 언어로 번역하지 않은 문구 수다.
    void SetDefaultLanguage(std::string_view language); // 기본 언어를 바꾼다. 빠진 번역은 지금 기본 언어의 문구로 채운다.
    void RemoveLanguage(std::string_view language); // 한 언어의 번역을 모두 지운다. 기본 언어는 거부한다.
    const std::string* Own(std::string_view id,std::string_view language) const; // 그 언어에 직접 적힌 문구다. 없으면 nullptr이다.
    std::string Text(std::string_view id,std::string_view language) const; // 화면에 나올 문구다. 번역이 없으면 기본 언어, 그것도 없으면 ID다.
    void SetText(std::string_view id,std::string_view language,std::string_view value); // 문구를 바꾼다. 빈 값은 번역을 지우며 기본 언어에서는 거부한다.
    std::vector<NsmapMessage> Messages() const; // [END]를 뺀 모든 메시지다.
    std::size_t AddMessage(const std::vector<std::string>& sections,std::string_view language,std::string_view body,std::string_view label,std::string_view command,std::string_view argument); // 본문과 버튼 하나가 있는 메시지를 [END] 앞에 더하고 그 번호를 준다. 같은 조건이 있으면 거부한다.
    void RemoveMessage(std::size_t message); // 메시지와 모든 언어의 문구를 지운다. 첫 브리핑 [A.]는 거부한다.
    void AddBody(std::size_t message,std::string_view language,std::string_view text); // 본문이 없는 메시지의 맨 앞에 본문을 더한다.
    void AddButton(std::size_t message,std::string_view language,std::string_view label,std::string_view command,std::string_view argument); // 메시지 끝에 버튼을 더한다.
    void RemoveItem(std::size_t message,std::size_t item); // 본문이나 명령 한 줄과 그 문구를 지운다.
private:
    std::string NewId(const std::string& prefix) const; // prefix 뒤에 1부터 번호를 붙여 아직 쓰지 않은 ID를 만든다.
    void AddText(NsmapDocument& document,const std::string& id,std::string_view language,std::string_view value) const; // 새 문구를 기본 언어에 넣고, 다른 언어로 편집 중이면 그 언어에도 넣는다.
    void Commit(NsmapDocument document,const std::set<std::string>& touched); // 고친 문구에 오류가 없을 때만 문서를 바꾸고 쓰지 않게 된 문구를 지운다.
    NsmapDocument document_; // 고치는 중인 문서다.
    std::vector<std::uint8_t> accepted_; // 마지막으로 저장한 내용의 바이트다. 바뀌었는지 볼 때 쓴다.
};
}
