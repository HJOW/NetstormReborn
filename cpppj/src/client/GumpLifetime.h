// 생성/트리와 같은 노드 저장소에서 원본의 지연 삭제와 기본 소멸자 수명을 처리한다.
#pragma once
#include "client/GumpCreate.h"
#include "o/RawCheckingFlag.h"
#include <optional>
#include <string_view>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 GumpLifetimeState, GumpOverlayParentHooks, GumpLifetimeHooks 등 형식이 있다.
namespace netstorm::client {
// 원본의 고정 크기 idle/overlay/삭제/dialog 표와 현재 삭제 전역이다.
// CD의 idle 표는 앞 80칸만 사용한다. override 포인터는 collection.overrideHead와 공유한다.
struct GumpLifetimeState {
    // idle: 매 프레임 Idle을 호출할 UI 노드 목록.
    std::array<std::uint32_t,500> idle{};
    // overlay: 화면 위 계층의 출력·입력 대상.
    std::array<std::uint32_t,100> overlay{};
    // kill: 삭제 요청을 받아 대기 중인 UI 노드 목록.
    std::array<std::uint32_t,1000> kill{};
    // dialogs: 현재 등록된 다이얼로그 목록.
    std::array<std::uint32_t,16> dialogs{};
    // killCount: 삭제대기 개수.
    // dialogCount: 다이얼로그 개수.
    // focus: 키 입력과 도움말을 전달할 현재 UI 토큰.
    // currentDialog: 현재 활성 다이얼로그 토큰.
    // diagnostics: 원본 assert 경계를 대조할 진단 기록.
    std::uint32_t killCount{},dialogCount{},focus{},currentDialog{},diagnostics{};
    std::optional<o::RawCheckingFlag> checking; //실제 Client의 같은 DWORD 뷰다. 독립 기존 입력은 diagnostics를 그대로 사용한다.
    o::RawCheckingFlag Checking() const { return checking ? *checking : o::RawCheckingFlag{diagnostics}; } //표/플래그 소비 지점에서 현재 owner를 읽으며 별도0/1 사본을 만들지 않는다.
};
//004653c0의 선택 진단 뒤 signed 슬롯 쓰기를 명시 장치로 분리한다. -1의 원문 쓰기는 호스트 배열 경계와 구별한다.
struct GumpOverlayParentHooks {
    std::function<void(std::int32_t,std::uint32_t)> write; //진단 전 선택한 마지막 free/found 슬롯에만 쓴다.
    std::function<std::uint32_t()> flags; //슬롯 쓰기 뒤의 현재 노드 플래그를 읽는다.
    std::function<void(std::uint32_t)> setFlags; //같은 노드에 overlay 비트만 적용한 결과를 쓴다.
    std::function<void(std::string_view,std::string_view,std::uint32_t)> assertion; //원문 조건/파일/줄의 진단이며 정상 복귀 뒤 처리를 계속한다.
};
void RunGumpOverlayParent(std::uint32_t token,bool enabled,std::span<const std::uint32_t,100> entries,o::RawCheckingFlag checking,const GumpOverlayParentHooks& hooks); //Patch 부모의 전체 탐색/진단/쓰기 순서이며 실제 포인터 역참조를 합성하지 않는다.
// 가상 Push/삭제 소멸자·Form 삭제·CRT free의 명시 경계다. 콜백은 현재 상태를 바꿀 수 있다.
// node는 실행 중 안정된 주소를 공급하며 가상 deletingDestructor/release만 실제 저장소를 해제한다.
struct GumpLifetimeHooks {
    // node: 토큰에 대응하는 저장 노드를 조회하는 콜백.
    std::function<GumpCreateNode*(std::uint32_t)> node;
    // push: 현재 대상을 처리 목록에 넣는 콜백.
    std::function<void(std::uint32_t)> push;
    // deleteForm: 부착된 Form을 삭제하는 콜백.
    std::function<void(std::uint32_t,std::uint32_t)> deleteForm;
    // deletingDestructor: 대상의 삭제 소멸자를 호출하는 콜백.
    std::function<void(std::uint32_t,std::uint32_t)> deletingDestructor;
    // release: 대상 저장소나 핸들을 해제하는 콜백.
    std::function<void(std::uint32_t)> release;
    std::function<void(std::string_view,std::string_view,std::uint32_t)> assertion; //기본 소멸/overlay의 실제 원문 진단을 선택한 때만 요구한다.
};
// Kill은 자식 우선 요청만 쌓고 Cleanup이 등록 해제 및 가상 소멸자를 실행한다.
class GumpLifetime {
public:
    // 생성 상태/수명 전역/노드 저장소는 처리기보다 오래 살아야 한다. node는 필수다.
    GumpLifetime(GumpCreateState& state,GumpLifetimeState& lifetime,GumpLifetimeHooks hooks);
    // 첫 빈 idle 칸에 넣거나 첫 일치 칸만 지운다. 현재 플래그가 이미 같으면 아무것도 하지 않는다.
    void SetIdle(std::uint32_t token,bool enabled) const;
    // 마지막 빈 overlay 칸에 넣거나 마지막 일치 칸만 지운다. 중복 enable은 원본 assert 계약이다.
    void SetOverlay(std::uint32_t token,bool enabled) const;
    // 첫 dialog 일치 칸을 제거/압축하고 현재 dialog를 마지막 항목으로 바꾼다.
    bool RemoveDialog(std::uint32_t token) const;
    // 자식 우선, idle/overlay/Form/Push/큐/포인터/dialog/dead 순서다. 중복 요청을 제거하지 않는다.
    void Kill(std::uint32_t token) const;
    // 비어 있지 않은 현재 큐 항목을 Destroy하고 그 직후 현재 개수로 반복 범위를 갱신한다.
    void Cleanup() const;
    // 004666d0/CD 00492a60: 등록표 1~999를 끝까지 읽고 현재 타입(+20)이 제외 타입과 다른 비 dead 노드만 Kill한다.
    // 제외 signed BYTE는 각 슬롯에서 다시 읽는다. count/visible/void/미등록 플래그로 추가 필터를 하지 않는다.
    void KillExceptType(const std::int8_t& excludedType) const;
    // 004666a0/CD 00492a20: 이전 루트가 있으면 Kill한 뒤 현재 삭제 큐를 Cleanup하고 새 루트/id 0을 쓴다.
    // count/serial과 새 객체의 기존 등록 칸은 초기화하지 않는다. 상위 Uber 교체가 기존 등록 칸을 먼저 제거한다.
    void ReplaceRoot(std::uint32_t token) const;
    // 자식 우선 등록 해제 후 dead를 지우고 destroying을 세워 가상 소멸자(1)를 호출한다.
    void Destroy(std::uint32_t token) const;
    // 기본 가상 표 복원→현재 텍스트 두 개 해제→overlay/idle/큐의 모든 일치 칸 제거다.
    void DestructBase(std::uint32_t token) const;
    // 기본 소멸자 뒤 flags의 하위 바이트 bit 0(값 1)일 때 객체 자체를 해제하고 원래 토큰을 반환한다.
    std::uint32_t DeleteScalar(std::uint32_t token,std::uint32_t flags) const;
private:
    // 유효 노드와 판본별 idle 표 길이를 조회한다. 잘못된 토큰은 호스트 예외로 거부한다.
    GumpCreateNode& Node(std::uint32_t token) const;
    // 현재 판본의 idle 등록 표 길이를 돌려준다.
    std::size_t IdleSize() const;
    // 링크 순환을 거부하면서 next를 호출 전에 보관하는 자식 우선 재귀를 유지한다.
    void Recurse(std::uint32_t token,bool destroy,std::vector<std::uint32_t>& active) const;
    // state_: 등록 표 +0이 실제 루트다. 외부에서 표를 바꿀 때 collection.root도 같은 토큰으로 맞춰야 한다 (GumpCreateState).
    GumpCreateState& state_;
    // lifetime_: 등록된 객체의 삭제·해제를 처리하는 수명 관리자.
    GumpLifetimeState& lifetime_;
    // hooks_: 외부 저장소 조회와 가상 동작을 연결하는 콜백 묶음 (GumpLifetimeHooks).
    GumpLifetimeHooks hooks_;
};
}
