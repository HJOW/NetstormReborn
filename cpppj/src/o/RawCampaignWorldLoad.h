// 실제 미션 새login의 저장 월드 부모를 generic Fort 메뉴 부모와 별도 몸체로 연결한다.
#pragma once
#include "o/RawFortWorldLoad.h"
#include "o/RawPlayerWorld.h"
#include <string_view>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 CampaignWorldGlobals, BorrowTag, SubscriberBinding 등 형식이 있다.
namespace netstorm::o {
// 실제 부모 prologue와 선택한 mission 후처리가 읽는 현재 전역이다.
struct CampaignWorldGlobals {
private:
    std::uint32_t localMy_{},localLogin_{}; // 소유자 없는 독립 장치와 명시 값사본만 기존0/0부터 시작한다.
    struct BorrowTag {}; // 명시 바인딩과 기존 값 생성의 overload를 구별한다.
    // 실제 두 DWORD 참조만 연결하며 외부 owner에 초기화 쓰기를 하지 않는다.
    CampaignWorldGlobals(BorrowTag,std::uint32_t& my,std::uint32_t& login):mySubscriber(my),loginSubscriber(login) {}
public:
    // 외부 DWORD 주소만 전달하는 새 C++ 구성 입력이다. null인 슬롯은 해당 view의 독립0 저장소를 쓴다.
    // 사용: 조건식으로 CampaignWorldGlobals 값을 만들지 말고 이 입력으로 필드를 직접 구성한다.
    struct SubscriberBinding {
        std::uint32_t* my{}; // 원본00540c74의 장기 주소이며 view보다 오래 살아야 한다.
        std::uint32_t* login{}; // 원본0054265c의 장기 주소이며 생략하면 자기 localLogin_을 쓴다.
    };
    std::uint32_t& mySubscriber; // PATCH540c74/CD50f6cc: 명시 외부 owner 또는 자기 fallback의 같은 DWORD다.
    std::uint32_t& loginSubscriber; // PATCH54265c/CD511c7c: 명시 외부 owner 또는 자기 fallback의 같은 DWORD다.
    std::uint32_t editor{}; // PATCH5c85a4/CD518904: 현재 Player의 residence/island DWORD를0으로 쓴다.
    bool missionPost{true}; // PATCH594fa4/CD52e170: 후처리923e0/40daf0의 두큰분기를 모두 생략하는 실제 미션 전역이다.
    CampaignWorldGlobals():mySubscriber(localMy_),loginSubscriber(localLogin_) {} // 기존 독립 기본값0/0/0/true를 보존한다.
    // 같은 두 주소를 직접 빌리며 외부 값에 쓰지 않는다. 원본 Init004c3290/World004b5300의 공유 전역을 유지한다.
    // 이력: 2026-10-27 — MSVC19.44의 조건식 임시값 이동으로 참조가 독립 사본이 되는 경로를 피한다.
    explicit CampaignWorldGlobals(SubscriberBinding binding)
        :mySubscriber(binding.my?*binding.my:localMy_),loginSubscriber(binding.login?*binding.login:localLogin_) {}
    // 기존 {my,login,editor,post}와 부분 값 초기화는 자기 fallback을 소유하는 값 생성이다.
    CampaignWorldGlobals(std::uint32_t my,std::uint32_t login=0,std::uint32_t selectedEditor=0,bool post=true)
        :localMy_(my),localLogin_(login),mySubscriber(localMy_),loginSubscriber(localLogin_),editor(selectedEditor),missionPost(post) {}
    // 복사/이동은 현재 네 값을 자기 fallback으로 복제하며 외부 참조를 암묵 전파하지 않는다.
    CampaignWorldGlobals(const CampaignWorldGlobals& source):CampaignWorldGlobals(source.mySubscriber,source.loginSubscriber,source.editor,source.missionPost) {}
    CampaignWorldGlobals(CampaignWorldGlobals&& source):CampaignWorldGlobals(static_cast<const CampaignWorldGlobals&>(source)) {} // 원본 값형의 이동과 같이 source 값은 보존한다.
    // 대입은 destination의 기존 binding을 유지하고 source 네 값을 먼저 캡처한 뒤 쓴다.
    CampaignWorldGlobals& operator=(const CampaignWorldGlobals& source) {
        const auto my=source.mySubscriber,login=source.loginSubscriber,selectedEditor=source.editor;const bool post=source.missionPost; // 교차 alias에서도 source 값 묶음을 보존한다.
        mySubscriber=my;loginSubscriber=login;editor=selectedEditor;missionPost=post;return *this;
    }
    CampaignWorldGlobals& operator=(CampaignWorldGlobals&& source) { return operator=(static_cast<const CampaignWorldGlobals&>(source)); } // destination 주소를 재바인딩하지 않는다.
    // 외부 저장소는 이 view보다 오래 살아야 한다. C++17의 prvalue 반환으로 명시 binding을 직접 구성한다.
    static CampaignWorldGlobals BorrowSubscribers(std::uint32_t& my,std::uint32_t& login) { return CampaignWorldGlobals(BorrowTag{},my,login); }
};
// 이미 완료한 동일 월드 하위 몸체와 명시 번역/config/spec/UI 경계를 공급한다.
struct CampaignWorldLoadHooks {
    std::function<std::span<const std::uint8_t>()> translateYou; // 원본 번역키"You"의 NUL 포함 실제 결과 BYTE다.
    std::function<void(std::string_view,std::span<const std::uint8_t>)> setConfig; // fort.mySubHandle과 NUL 포함 현재handle을 원본config 경계로 전달한다.
    std::function<void()> refreshWindowTitle; // PATCH460730/CD4ca4e0의 현재 창 제목 갱신 경계다.
    std::function<void(RawIslandBuilderAssertion)> builderAssertion; // 실제 PlaceAll/Add/Bounds/CanonDecoder 진단을 보존한다.
    std::function<void(const RawIslandBuilderState&,std::int32_t)> generate; // 같은지도/3204BYTE/두난수의 현재 정상 지형 생성이다.
    std::function<const FortTemplate&(std::uint32_t)> currentTemplate; // Objects 직전의 현재Template owner를 다시 선택한다.
    std::function<void(const FortTemplate&,std::uint32_t)> objects; // 기존 실제 ObjectLoad(현재owner,0,20)를 같은 Factory/Pool로 실행한다.
    std::function<void(bool)> rebuildGraph; // 실제 Graph.Rebuild(false)를 정확히 한 번 요청한다.
    std::function<void()> resetCamera; // PATCH4340d0/CD488f50의 미복원 카메라/UI 경계다.
    const CanonDecoderDiagnostics* decoderDiagnostics{}; // 현재 Canon 진단 owner를 같은 섬/지형/설치 수명 동안 빌린다.
    std::function<void()> preparePriests; // missionPost0에서 실제004923e0 부모를 선택한다. 자연 mission1은 이 장치를 요구하지 않는다.
};
// PATCH4b5300/CD4322e0은 Money/Badges/Technology를 호출하지 않는 실제 미션 설치 부모다.
class RawCampaignWorldLoad {
public:
    // 모든 현재 자료는 부모보다 오래 살고 동일 Pool·지도·현재 Player9 저장소를 사용해야 한다.
    RawCampaignWorldLoad(ChunkMap& world,RawIslandRuntime& islands,std::span<const RiftTypeFrames> frames,
        std::uint32_t& puzzlePiece,std::int32_t& noRegion,const RawFortWorldLoad& territory,RawPlayerWorld& player,
        CampaignWorldGlobals& globals,std::span<std::uint8_t> templateHeaders,std::span<std::uint8_t> currentHandle,CampaignWorldLoadHooks hooks);
    // 실제 prologue→Player→Builder/Territory/PlaceAll→Generate→Objects→Graph0→mission finish→Camera→현재이름 순서다.
    void Load() const;
    // 실제923e0/CD40daf0의 mission1 자연 반환과 선택된 현재 기술/사제 부모를 호출한다.
    void FinishMissionPriests() const;
    // 실제 소비자의 동일 Pool 연결을 확인한다.
    const SidPool& Pool() const;
private:
    // NUL 포함 현재 좁은문자 입력을 실제 저장소에 복사하며 물리메모리 밖 실행을 거부한다.
    static void CopyName(std::span<std::uint8_t> target,std::span<const std::uint8_t> source);
    // 현재 battleOwner의 실제 Player9 기록을 직접 빌린다.
    std::span<std::uint8_t> CurrentPlayer() const;
    ChunkMap& world_; // 실제builder attach의 원본 ChunkMap이며 사본을 만들지 않는다.
    RawIslandRuntime& islands_; // 실제 current count/Exists/Owner/Bounds의3204BYTE 저장소다.
    std::span<const RiftTypeFrames> frames_; // 기존PlaceAll decoder가 읽는 같은 TYPE 프레임이다.
    std::uint32_t& puzzlePiece_; // 현재 원본 puzzlePiece 타입 전역이다.
    std::int32_t& noRegion_; // Generate 직전 재조회하는 현재 지역없음 전역이다.
    const RawFortWorldLoad& territory_; // 기존 실제120BYTE getter/CD depth 진단 몸체를 읽기 재사용한다.
    RawPlayerWorld& player_; // 실제152 wrapper/Post와 현재9기록/두owner를 직접 공유한다.
    CampaignWorldGlobals& globals_; // 매 단계의 현재subscriber/editor/missionPost를 참조한다.
    std::span<std::uint8_t> templates_; // 현재9×20BYTE Template header이며+8 DWORD를 직접 쓴다.
    std::span<std::uint8_t> handle_; // 현재mySubHandle의 실제 NUL 저장소다.
    CampaignWorldLoadHooks hooks_; // 미복원 번역/config/spec/UI를 기본성공으로 덮지 않는다.
};
}
