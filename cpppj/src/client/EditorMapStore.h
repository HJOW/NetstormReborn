// 편집기의 맵을 nsmap으로 읽고 저장하는 저장소다. 기존 편집 코드가 쓰는 `.fort` 경로를 그대로 받아 실제 파일만 바꾼다. (2026-12-31 CP-NSMAP-3)
#pragma once
#include "client/EditorFiles.h"
#include "client/NsmapDocument.h"
#include "o/ConfigInterface.h"
#include <functional>
#include <memory>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 EditorMapStore와 그 연결 형식이 있다.
namespace netstorm::client {
class EditorCatalogWorkspace; // 사용자 맵 폴더와 이관 장부의 소유자다.
// 저장소가 게임에 묻거나 알리는 연결이다.
struct EditorMapStoreHooks {
    std::function<bool()> editing; // 지금 편집 화면이면 참이다. Test Battle 중에는 거짓이며 그동안의 지도 저장 요청은 무시한다.
    std::function<std::string()> language; // 지금 게임 언어의 파일 확장자다(korean 등).
    std::function<void(const std::vector<NsmapMergeIssue>&)> merged; // 기존 맵을 처음 저장할 때 합치지 못한 구역이 있으면 한 번 부른다.
    std::function<void()> changed; // 새 파일이 생겨 맵 목록을 다시 만들어야 할 때 부른다.
    std::function<void(std::string_view)> log; // 읽기 실패 이유를 진단 기록에 남긴다.
};
// 이름 하나의 맵을 열어 두고 저장을 맡는다. 목록 조회와 미션 읽기는 맵을 열지 않아도 쓸 수 있다.
class EditorMapStore {
public:
    EditorMapStore(std::shared_ptr<EditorCatalogWorkspace> workspace,o::ConfigInterface& config,EditorMapStoreHooks hooks); // workspace와 config는 저장소보다 오래 살아야 한다. 생성만으로 파일을 읽지 않는다.
    std::shared_ptr<const EditorMapOverlay> Overlay() const; // EditorFiles에 연결할 `.fort` 읽기·쓰기 대체다. 저장소보다 오래 쓰면 안 된다.

    std::vector<std::string> Enumerate(std::string_view fortPattern); // Edit 목록에 쓸 경로다. nsmap만 있는 이름도 같은 이름의 `.fort` 경로로 넣고, 둘 다 있으면 한 번만 넣는다.
    std::optional<std::vector<std::uint8_t>> ReadForList(std::string_view fortPath); // 목록이 종류와 상태를 읽을 지도 바이트다. 손상된 nsmap은 손상 표시가 나는 빈 지도로 준다.
    bool Taken(std::string_view name) const; // 새 이름으로 쓸 수 없으면 참이다. nsmap이나 기존 `.fort`가 있는지 본다.
    void Check(std::string_view name) const; // nsmap이 있으면 열 수 있는지 확인한다. 열 수 없으면 NsmapError를 던진다. 없으면 아무 일도 하지 않는다.

    void Open(std::string_view name); // 편집할 맵을 연다. 파일은 만들지 않는다. FinishOpening 전의 지도 저장 요청은 비교 기준으로만 쓴다.
    void FinishOpening(); // 편집 화면이 다 열렸음을 알린다. 새로 만든 맵이면 이때 처음 저장한다.
    void Close(); // 편집을 끝낸다. 저장하지 않은 내용은 버린다.
    bool Active() const; // 열어 둔 맵이 있는지다.
    const std::string& Name() const; // 열어 둔 맵의 이름이다.
    bool Stored() const; // 열어 둔 맵이 nsmap 파일로 있는지다. 기존 맵을 아직 저장하지 않았으면 거짓이다.
    const NsmapDocument& Document() const; // 열어 둔 맵의 문서다. 기존 맵이면 변환한 결과다.
    void SaveScenario(const NsmapDocument& document); // 시나리오와 문구를 바꾸고 지금 지도와 함께 저장한다.
    void Save(); // 지금 지도와 시나리오를 저장한다. 바뀐 것이 없어도 nsmap 파일이 없으면 만든다.
    void SaveAs(std::string_view name,const NsmapDocument* scenario,const std::function<void()>& rename); // 새 이름으로 저장한다. rename은 게임 안의 이름과 지도 상태를 바꾸는 기존 동작이다. 원래 파일은 그대로 둔다.
    void ThrowFailure(); // 지도 저장 요청 안에서 생긴 오류가 있으면 여기서 던진다. 저장을 시킨 쪽이 끝난 뒤에 부른다.

    o::ConfigInterface::FileReader MissionReader(o::ConfigInterface::FileReader fallback) const; // 미션이 쓸 파일 읽기다. 같은 이름의 nsmap이 있으면 지도와 대본을 그 파일에서 주고, 없으면 fallback을 쓴다. 처음 읽은 내용을 끝까지 쓴다.
    o::ConfigInterface::FileReader TestReader() const; // Test Battle용이다. nsmap이 없는 이름은 사용자 맵 폴더의 기존 파일을 읽고, 없는 언어는 영어 대본으로 대신한다.
    bool HasMission(std::string_view name) const; // 이름의 nsmap 파일이 있는지다. 내용은 확인하지 않는다.
private:
    struct Session; // 열어 둔 맵 하나의 상태다.
    std::string FortPath(std::string_view name) const; // 이름의 `.fort` 설정 경로다.
    std::string Key(std::string_view fortPath) const; // 같은 파일인지 비교할 소문자 실제 경로다.
    std::optional<NsmapDocument> Legacy(std::string_view name,std::vector<NsmapMergeIssue>& issues) const; // 기존 파일을 읽어 합친다. `.fort`가 없으면 빈 값이다.
    bool Write(const std::filesystem::path& path,std::span<const std::uint8_t> bytes); // 편집 코드의 지도 저장 요청을 받는다. 처리했으면 참이다.
    void Persist(); // 검사하고 파일을 바꾼다.
    std::shared_ptr<EditorCatalogWorkspace> workspace_; // 실제 파일과 이관 장부다.
    o::ConfigInterface& config_; // 경로 설정을 읽는다.
    EditorMapStoreHooks hooks_; // 게임과의 연결이다.
    std::unique_ptr<Session> session_; // 열어 둔 맵이다. 없으면 비어 있다.
    std::shared_ptr<EditorMapOverlay> overlay_; // EditorFiles에 빌려주는 연결이다.
public:
    ~EditorMapStore(); // Session의 정의가 있는 곳에서 정리한다.
};
}
