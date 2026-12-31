// 시나리오 편집 화면의 페이지와 입력을 nsmap 편집 모델과 맵 저장소에 연결한다. 화면 부품은 다루지 않는다.
// 2026-12-31 CP-NSMAP-5·6에서 언어별 `.english` 파일 대신 nsmap을 고치도록 다시 만들었다.
#pragma once
#include "client/EditorMapStore.h"
#include "client/EditorScenarioModel.h"
#include "client/EditorScenarioText.h"
#include "client/NsmapEdit.h"

namespace netstorm::client { // 원문 명령과 겹치지 않는 명시 클론 확장 UI다.
inline constexpr std::uint32_t kEditorScenarioOpen=0x0300e100U; // Edit 메뉴의 Scenario 진입 명령이다.
inline constexpr std::uint32_t kEditorScenarioPage=0x0300e101U; // 인자 페이지로 별도 시나리오 패널을 연다.
inline constexpr std::uint32_t kEditorScenarioEdit=0x0300e102U; // 인자 필드의 실제 TextEntry 모달을 연다.
inline constexpr std::uint32_t kEditorScenarioSave=0x0300e103U; // 사용자 work에 명시 저장하고 패널을 닫는다.
inline constexpr std::uint32_t kEditorScenarioDiscard=0x0300e104U; // 저장하지 않은 변경을 버리고 닫는다.
inline constexpr std::uint32_t kEditorScenarioInherit=0x0300e105U; // AI override를 명시 빈 값으로 바꾼다.
inline constexpr std::uint32_t kEditorScenarioAction=0x0300e106U; // 마지막으로 만든 페이지의 동작 하나를 실행하고 이어질 페이지를 연다.
// 메뉴/패널 행이 보낼 수 있는 Scenario 확장 명령인지 판정한다. 일반 메뉴 명령 관문이 원문 미연결 명령과 구별하는 데 사용한다(S1).
constexpr bool IsEditorScenarioCommand(std::uint32_t code) { return code>=kEditorScenarioOpen && code<=kEditorScenarioAction; }
// 메뉴 한 행의 표시 UTF-8와 원시 일반 명령이다.
struct EditorScenarioRow { std::string label;std::uint32_t command{},parameter{};bool enabled{true}; }; // label/code/인자는 순서대로 같은 Gump에 전달한다.
// 고정 필드 ID는 페이지가 바뀌어도 다른 키를 가리키지 않는다.
struct EditorScenarioEditRequest { std::string key,title,initial;std::int32_t maximum{512};bool multiline{}; }; // initial은 UTF-8이며 maximum은 NUL 포함 BYTE 상한이다.
// 편집기 시나리오 패널의 페이지 이동, 편집, 저장, 취소를 관리하는 클래스이다.
class EditorScenarioController {
public:
    EditorScenarioController(EditorMapStore& store,EditorScenarioContext context,std::string language); // 저장소에 열어 둔 맵의 문서를 복사해 고친다. language는 지금 게임 언어이며 화면 문구와 처음 편집할 언어로 쓴다.
    std::vector<EditorScenarioRow> Page(std::uint32_t page,const std::function<bool(std::uint32_t)>& hasPriest={}); // 0 첫 화면, 1 플레이어 시작, 2 제목과 규칙, 4 언어, 10 AI 공통, 11~18 AI별, 그 밖은 메시지 화면이다. 한 페이지는 40행을 넘지 않는다.
    EditorScenarioEditRequest Edit(std::uint32_t field) const; // 고정 ID는 설정의 원문 값을, 나머지는 마지막 페이지가 만든 입력을 준다.
    std::uint32_t Apply(std::uint32_t field,std::string_view value); // 입력을 검사해 반영하고 이어서 보일 페이지를 준다. 고정 ID는 지금 페이지를 유지한다는 뜻으로 kStay를 준다.
    std::uint32_t Act(std::uint32_t action); // 마지막 페이지의 동작을 실행하고 이어서 보일 페이지를 준다.
    void Inherit(std::uint32_t field); // AI 공통값과 가산 관계를 그대로 유지한다.
    void Save(); // 저장이 끝난 뒤에만 바뀐 내용이 없는 상태가 된다.
    bool Dirty() const; // 저장하지 않은 변경이 있는지다.
    const std::string& Map() const; // 맵 전환 뒤의 지연 callback을 거부하는 identity다.
    const NsmapDocument& Document() const; // 고치는 중인 문서다. 다른 이름으로 저장할 때 함께 넘긴다.
    const std::string& Language() const; // 지금 편집하는 언어다.
    static constexpr std::uint32_t kStay=0xffffffffU; // 지금 페이지를 다시 보이라는 뜻이다.
private:
    // 마지막 페이지가 만든 입력 하나다.
    struct Input {
        EditorScenarioEditRequest request; // 입력 창의 제목, 처음 값, 길이다.
        std::function<std::uint32_t(std::string_view)> accept; // 확정한 글자를 반영하고 다음 페이지를 준다.
        ScenarioText reason{ScenarioText::Invalid}; // 입력을 거부했을 때 보일 문구다.
    };
    std::string Say(ScenarioText text) const; // 화면 언어의 문구다.
    std::string Say(ScenarioText text,std::string_view value) const; // {0}을 채운 화면 언어의 문구다.
    std::uint32_t Accept(std::uint32_t field,std::string_view value); // 입력을 검사해 반영한다. 거부 이유는 Apply가 화면 언어로 바꾼다.
    void Refresh(); // 고친 문서를 편집 언어로 풀어 설정 화면의 값을 다시 만든다.
    EditorScenarioRow ActionRow(std::string label,std::function<std::uint32_t()> action); // 누르면 action을 실행하는 행이다.
    EditorScenarioRow InputRow(std::string label,Input input); // 누르면 입력 창을 여는 행이다.
    std::string Condition(const NsmapMessage& message) const; // 메시지 조건을 사람이 읽는 이름으로 바꾼다.
    std::string ItemLabel(const NsmapMessageItem& item) const; // 본문이나 버튼 한 줄의 표시다.
    void Languages(std::vector<EditorScenarioRow>& rows); // 언어 화면이다.
    void MessageList(std::vector<EditorScenarioRow>& rows,std::uint32_t first); // 메시지 목록이다.
    void MessagePage(std::vector<EditorScenarioRow>& rows,std::uint32_t message,std::uint32_t first); // 메시지 하나의 본문과 버튼이다.
    void ItemPage(std::vector<EditorScenarioRow>& rows,std::uint32_t message,std::uint32_t item); // 본문이나 버튼 하나의 편집·번역 지우기·삭제다.
    void ConditionPage(std::vector<EditorScenarioRow>& rows,std::uint32_t owner); // 새 메시지의 조건을 고른다. owner가 있으면 그 AI의 조건이다.
    void ButtonPage(std::vector<EditorScenarioRow>& rows,std::uint32_t message); // 새 버튼의 동작을 고른다.
    std::uint32_t CreateMessage(std::vector<std::string> sections); // 기본 본문과 버튼으로 메시지를 만들고 그 화면을 준다.
    std::uint32_t CreateButton(std::uint32_t message,ScenarioText label,std::string command,std::string argument); // 기본 문구로 버튼을 만들고 메시지 화면을 준다.
    EditorMapStore& store_; // 열어 둔 맵과 저장을 맡는다. 화면보다 오래 산다.
    std::string map_; // 처음 연 맵의 이름이다.
    std::string screen_; // 화면 문구의 언어다.
    std::string language_; // 지금 편집하는 언어다.
    EditorScenarioContext context_; // staged 문서를 실제 Config 스냅샷으로 해석한다.
    NsmapEdit edit_; // 저장 전의 문서다.
    EditorScenarioModel model_; // 편집 언어로 푼 대본이다. 값 표시와 입력 검사에만 쓴다.
    std::vector<std::function<std::uint32_t()>> actions_; // 마지막 페이지의 동작이다.
    std::vector<Input> inputs_; // 마지막 페이지의 입력이다.
};
}
