// 돌 버튼의 라벨/글자 문맥/자식 배경 생성과 가상 부착·기본 소멸자 위임을 복원한다.
#pragma once
#include "client/ButtonGump.h"
#include "client/GumpBackgroundCreate.h"
#include "client/GumpTree.h"

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 StoneButtonGumpNode, StoneButtonGumpState, StoneButtonGumpHooks 등 형식이 있다.
namespace netstorm::client {
class GumpTextDraw;
class GumpPixelTarget;
struct GumpDrawHooks;
// 라벨 +c0..+ff, 글자 문맥 +104/+124/+144, 측정값 +164/+168이다. background는 기본 버튼 +100을 공유한다.
struct StoneButtonGumpNode : ButtonGumpNode {
    // label: 화면에 표시할 항목 문구 또는 패턴 번호.
    std::array<char,64> label{};
    // contexts: 문맥.
    std::array<GumpTextContext,3> contexts{};
    // textWidth: 출력 문자열의 픽셀 너비.
    // textHeight: 출력 문자열의 픽셀 높이.
    std::int32_t textWidth{},textHeight{};
};
// 생성 시 읽는 색 BYTE·기본 글자 문맥·팔레트와 현재 배경 타입/프레임 전역이다.
// palette는 일시 번개 팔레트가 아닌 기존 ButtonColors 결과를 공급한다.
struct StoneButtonGumpState {
    // color: 그림·글자 출력에 사용할 팔레트 색 인덱스 또는 색 상태.
    std::int8_t color{};
    // defaultContext: 기본 문맥.
    std::array<std::uint32_t,8> defaultContext{};
    // palette: 그림의 색 인덱스를 실제 출력 색으로 바꿀 팔레트.
    ButtonPalette palette;
    // backgroundType: 배경을 출력할 타입 번호.
    // backgroundFrame: 배경을 출력할 프레임 번호.
    std::uint32_t backgroundType{},backgroundFrame{};
};
// allocate(0xb8)는 배경 저장소 토큰이다. push/attach는 배경의 가상 +18/+20을 실제 GumpTree에 분배한다.
// measure는 원본 글자 측정 경계이며 입력 64바이트와 현재 기본 문맥, 출력 참조, 최대 길이 DWORD를 받는다.
// 측정 콜백은 같은 노드의 폭/높이/scale도 바꿀 수 있다. 원본 폰트/장치 연결은 호출자가 공급한다.
struct StoneButtonGumpHooks {
    // node: 토큰에 대응하는 저장 노드를 조회하는 콜백.
    std::function<StoneButtonGumpNode*(std::uint32_t)> node;
    // allocate: 새 대상의 저장소를 확보하는 콜백.
    std::function<std::uint32_t(std::size_t)> allocate;
    // push: 현재 대상을 처리 목록에 넣는 콜백.
    std::function<void(std::uint32_t)> push;
    // attach: 대상을 부모 또는 처리 목록에 부착하는 콜백.
    std::function<void(std::uint32_t,float,float,std::uint32_t,std::uint32_t)> attach;
    // measure: 지정 글꼴 문맥에서 텍스트의 출력 크기를 측정하는 콜백.
    std::function<void(std::uint32_t,const std::array<char,64>&,const std::array<std::uint32_t,8>&,
        std::int32_t&,std::int32_t&,std::uint32_t)> measure;
};
// 같은 ButtonGump/GumpCreate/GumpTree/GumpLifetime을 사용한다. 자동 Client 연결은 별도 계층이 맡는다.
class StoneButtonGump {
public:
    // 참조한 처리기/전역/안정된 파생 저장소는 돌 버튼 분배기보다 오래 살아야 한다.
    StoneButtonGump(GumpCreateState& create,StoneButtonGumpState& state,const GumpCreate& factory,
        const ButtonGump& buttons,const GumpBackgroundCreate& backgrounds,const GumpTree& tree,
        const GumpLifetime& lifetime,StoneButtonGumpHooks hooks);
    // 004254b0/CD 00441310: 다섯 원본 인자 중 unused는 읽지 않는다. 기본 버튼 flags는 항상 0이다.
    // label=nullptr는 첫 바이트만 0으로 쓴다. context=nullptr이면 현재 기본 32바이트 문맥을 쓴다.
    // 배경 할당 실패는 원본 null 접근에 해당하는 호스트 예외로 거부하며 이미 쓴 필드는 유지한다.
    std::uint32_t Construct(std::uint32_t token,std::int32_t width,std::int32_t height,const char* label,
        std::uint32_t unused=0,const std::array<std::uint32_t,8>* context=nullptr) const;
    // 원본 strncpy(63) 규칙으로 복사한다. 마지막 label[63]은 보존하며 짧은 문자열은 63칸까지 0으로 채운다.
    // CD 00441610의 라벨 변경 뒤 측정만 수행한다. 자동 크기/배경 부착/재그리기는 추가하지 않는다.
    void SetLabel(std::uint32_t token,const char* label) const;
    // 00424f90/CD 004415c0: 현재 문맥으로 측정 후 폭 +12/높이 +6을 기본/배율 크기에 저장한다.
    // 배경 크기는 Attach에서 맞추므로 여기서는 부모 크기만 변경한다.
    void FitToText(std::uint32_t token) const;
    // 00424f00/CD 00441520: 배경 Push→현재 부모 크기 -2→배경 Attach(1,1,this,0)→기본 부모 Attach 순서다.
    void Attach(std::uint32_t token,float x,float y,std::uint32_t parent,std::uint32_t mode) const;
    // 돌 버튼 가상 소멸자는 추가 배경 free 없이 기본 scalar 소멸자에 위임한다.
    // 자식 파괴는 GumpLifetime::Destroy의 자식 우선 순회가 맡는다. 반환은 원래 토큰이다.
    std::uint32_t DeleteScalar(std::uint32_t token,std::uint32_t flags) const;
    // 실제 저장 문맥/측정값을 기존 버튼 Draw 계획에 전달한다. 미작성 문맥 필드도 보존한다.
    ButtonDrawPlan DrawPlan(std::uint32_t token) const;
    // 원본 00424ff0/CD 00441660의 선→현재 Position→라벨 출력이다. 배경 자식은 별도 kind 2 항목으로 그린다.
    void Draw(std::uint32_t token,const GumpCollection& collection,const GumpTextDraw& text,const GumpPixelTarget& target) const;
private:
    // 기본 생성/표시 노드와 파생 저장소가 동일한 주소인지 호출 시 확인한다.
    StoneButtonGumpNode& Node(std::uint32_t token) const;
    // 토큰에 해당하는 생성/표시 기본 노드를 찾아 돌려준다. 파생 저장소와 같은 주소인지 호출 시 확인한다.
    GumpCreateNode& BaseNode(std::uint32_t token) const;
    // null 허용 여부는 공개 메서드에서 정하며 복사/측정은 실제 도달 시에만 수행한다.
    void CopyLabel(StoneButtonGumpNode& node,const char* label) const;
    // 토큰이 가리키는 돌 버튼의 라벨 크기를 잰다. 복사와 측정은 실제로 도달할 때만 수행한다.
    void Measure(std::uint32_t token) const;
    // create_: 등록 표 +0이 실제 루트다. 외부에서 표를 바꿀 때 collection.root도 같은 토큰으로 맞춰야 한다 (GumpCreateState).
    GumpCreateState& create_;
    // state_: 생성 시 읽는 색 BYTE·기본 글자 문맥·팔레트와 현재 배경 타입/프레임 전역이다 (StoneButtonGumpState).
    StoneButtonGumpState& state_;
    // factory_: 타입에 맞는 객체를 생성하는 처리기.
    const GumpCreate& factory_;
    // buttons_: 돌 버튼 생성/텍스트/부착은 StoneButtonGump에 맡기는 상태 처리기다. GumpEvents/입력/프레임 훅에 연결한다 (ButtonGump).
    const ButtonGump& buttons_;
    // backgrounds_: 기본 생성/등록은 GumpCreate, 부착/파괴는 같은 저장소의 GumpTree/GumpLifetime이 맡는다 (GumpBackgroundCreate).
    const GumpBackgroundCreate& backgrounds_;
    // tree_: 00466750/CD 00493070의 머리 삽입과 원본의 후속 정렬/현재 자식 재배치를 담당한다 (GumpTree).
    const GumpTree& tree_;
    // lifetime_: 등록된 객체의 삭제·해제를 처리하는 수명 관리자.
    const GumpLifetime& lifetime_;
    // hooks_: 외부 저장소 조회와 가상 동작을 연결하는 콜백 묶음 (StoneButtonGumpHooks).
    StoneButtonGumpHooks hooks_;
};
// 돌 버튼만 파생 Attach/scalar 소멸자를 사용한다. 나머지는 기존 분배기를 보존한다.
// resolve는 호출 때 현재 처리기를 반환하며 트리/수명 처리기 생성 뒤 순환 의존을 연결할 수 있다.
void BindStoneButtonGump(GumpTreeHooks& tree,GumpLifetimeHooks& lifetime,
    std::function<const StoneButtonGump*(std::uint32_t)> resolve);
// 돌 버튼 가상 Draw만 분배하고 나머지 기존 처리기를 보존한다. 모든 참조는 분배 훅보다 오래 살아야 한다.
void BindStoneButtonDraw(GumpDrawHooks& hooks,const GumpCollection& collection,const GumpTextDraw& text,
    const GumpPixelTarget& target,std::function<const StoneButtonGump*(std::uint32_t)> resolve);
}
