// Squid.cpp의 GumpForm을 기존 SID 풀/종속 체인/공통 삭제에 연결한다. UI 등록 표는 client 쪽 알림이 조회한다.
#pragma once
#include "o/SquidFactory.h"
#include "o/RawSquidDestroy.h"

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 GumpFormHost 형식이 있다.
namespace netstorm::o {
// 두 판본의 내장 GumpForm 번호다. ProcessForm(2)/ContentForm(6)과 별도 타입이다.
inline constexpr std::uint32_t kGumpFormType=3;
// 현재 Form의 +0x12 DWORD 소유 ID와 +0x10 WORD 부모를 전달한다. 콜백은 같은 풀을 중첩 삭제할 수 있다.
using GumpFormNotice=std::function<void(std::uint32_t owner,Sid object)>;

// 자산/프로세스와 같은 실제 SID 풀에서 GumpForm의 생성·소유·부착·알림·삭제를 처리한다.
class GumpFormHost {
public:
    // 모든 참조는 host/반환 훅보다 오래 살아야 한다. fallback은 ProcessForm/자산의 기존 가상 삭제 처리다.
    // notice는 소유 ID가 비영일 때만 필요하다. 서로 다른 풀/판본 타입 표는 생성 단계에서 거부한다.
    GumpFormHost(SidPool& pool,SquidFactory& factory,std::span<const RiftTypeRecord> types,
        RawSquidDestroy& destroy,GumpFormNotice notice={},SquidDestroyHooks fallback={});
    void BindCurrent(const std::uint32_t& type,std::function<void(Sid,std::uint32_t)> destroy); // Native는 같은 현재 TYPE DWORD와 실제 현재 가상 삭제를 빌린다.
    std::uint32_t CurrentType() const; // 독립 typed 입력은 기존3, Native는 소비 시점의 전체 현재 번호를 반환한다.
    // 메뉴의 Form(type,2)을 실제 factory에 연결한다. 생성 자체는 부모/소유 ID를 쓰지 않는다.
    Sid Create(std::uint32_t flags=2) const;
    // 서버/예측 번호를 수신한다. 기존 GumpForm이면 부모에서 해제한 뒤 소유 ID/payload를 유지한다.
    Sid Take(Sid form) const;
    // 기존 처리기와 같은 풀/판본인지 연결 단계에서 확인할 수 있다.
    const SidPool& Pool() const;
    // 사용중/dead는현재GumpVT로판정하고반납된슬롯은기존타입기록조회계약을유지한다.
    bool IsGumpForm(Sid form) const;
    // 현재 raw DWORD 소유 ID와 WORD 부모를 읽는다. free 슬롯은 읽기 계약 밖이다.
    std::uint32_t Owner(Sid form) const;
    // GumpForm의 현재 부모 번호를 읽어 돌려준다.
    Sid Parent(Sid form) const;
    // 004644e0/CD 00492f80이 +0x12에 쓰는 Gump 등록 ID다. WORD로 절단하거나 호스트 포인터로 해석하지 않는다.
    void SetOwner(Sid form,std::uint32_t owner) const;
    // 가상 +0x74→공통 contained 부착이다. 패치 parent=0은 무동작, CD의 assert 뒤 계속 경로는 거부한다.
    // 비영 부모는 종속 머리 앞에 넣고 void를 끈다.
    // client SID의 메뉴 경로와 전송 억제 flags를 지원한다. 서버 Form의 실제 Pop 직렬화/전송은 후속이다.
    void Attach(Sid form,Sid parent,std::uint32_t flags=0) const;
    // 004ae140/CD 004af270: Factory의 현재 진단/VT/종속 분리로 이어지며 부모 free/dead의 링크 보존 순서를 유지한다.
    void Unpop(Sid form) const;
    // 가상 +0x1c와 +0x78은 같은 알림이다. 호출 인자로 받은 삭제 부모 대신 Form의 현재 부모를 보낸다.
    void Notify(Sid form) const;
    // 가상 +0x10을 공통 삭제→실제 Unpop→SID 반납으로 연결한다. Form 자체의 삭제에는 소유 UI 알림이 없다.
    void Destroy(Sid form,std::uint32_t flags=0) const;
    // GumpForm pre/post 깊이·부모 삭제 알림·종속 삭제·Unpop을 처리하고 다른 타입은 fallback으로 전달한다.
    // 전체 월드 삭제도 이 훅을 사용해야 자산의 종속 GumpForm에 실제 UI 알림이 도달한다.
    SquidDestroyHooks Hooks() const;
private:
    const std::uint32_t* currentType_{}; // 같은 Client의 Gump TYPE 주소이며 생성/대여/화면 교체 때 초기화하지 않는다.
    std::function<void(Sid,std::uint32_t)> virtualDestroy_; // Native는 현재 Form/자산 VT의 실제+10을 선택하고 typed는 기존 검사를 유지한다.
    // 원본 필드를 읽되 범위/타입/free 상태를 검사한다. dead는 공통 삭제 중에 필요하므로 허용한다.
    std::span<const std::uint8_t> Form(Sid form) const;
    // GumpForm 슬롯의 offset 위치에서 16비트 값을 읽는다.
    std::uint16_t Word(Sid sid,std::size_t offset) const;
    // raw little endian 쓰기는 할당된 슬롯에만 적용한다.
    void Put(Sid sid,std::size_t offset,std::uint32_t value,std::size_t width) const;
    // pool_: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀.
    SidPool& pool_;
    // factory_: 타입에 맞는 객체를 생성하는 처리기.
    SquidFactory& factory_;
    // destroy_: 객체 삭제의 전처리·공간 해제·후처리를 실행하는 처리기.
    RawSquidDestroy& destroy_;
    // notice_: 통지.
    GumpFormNotice notice_;
    // fallback_: emit은 같은 풀을 바꿀 수 있다. 종속 next는 ReleaseDependent 전에 저장한다 (SquidDestroyHooks).
    SquidDestroyHooks fallback_;
};
}
