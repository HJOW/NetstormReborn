// Baseprocess.cpp·Regular.cpp: 객체에 부착되는 프로세스(ProcessForm 종속 SID + Kernel 슬롯)와 지연/주기 이벤트를 복원한다.
#pragma once
#include "o/Kernel.h"
#include "o/RawAuthorityState.h"
#include "o/RawBridgeLifecycle.h"
#include "o/RawSquidDestroy.h"
#include "o/SquidForms.h"
#include <functional>
#include <memory>
#include <string_view>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 SquidProcess, RegularProcess, SquidProcessState 등 형식이 있다.
namespace netstorm::o {
struct RawSquidTransmissionState; // ProcessForm이 현재 Client의 수신 허용/공유 Regular 헤더를 빌린다.
class SquidProcessHost;
class SquidFactory; // 현재 World가 빌려주는 공통 생성/수신 부모의 타입이다.
struct ProcessHostRuntimeBindings; // 짧은 World 대여의 C++ 반납만 식별하며 원문 process 필드로 직렬화하지 않는다.
// 원본 BaseProcess(+4 formSid, +8 attachToSid). 프로세스마다 ProcessForm 타입의 SID 하나가 부모 객체 안에 들어간다.
class SquidProcess : public BaseProcess {
public:
    // 부모의 종속 체인에 들어 있는 form과 부착 대상 객체다. 부착 전에는 0이다.
    Sid Form() const;
    // Form이 부착된 대상 객체의 SID를 돌려준다.
    Sid Parent() const;
    // form 삭제 직전(vtable +0xc), 부모 삭제 중(vtable +0x10), 부착 직후(vtable +0x14)의 가상 통지다. 원본 base는 빈 함수다.
    virtual void OnFormDestroy(std::uint32_t flags);
    // 부모 객체가 삭제되는 중에 불리는 가상 통지이다.
    virtual void OnParentDying(Sid parent);
    // Form이 부착된 직후에 불리는 가상 통지이다.
    virtual void OnAttached();
    // ProcessForm 가상34가 같은 Kernel 객체의 실제 내장 notify1c에 전달하는 event/info/value다.
    // 복원하지 않은 파생 통지는 선택 시 예외로 거부한다.
    virtual void Notify(std::uint32_t event,std::uint32_t info,std::uint32_t value);
protected:
    // 부착한 host다. 부착 전에는 null이다.
    SquidProcessHost* Host() const;
    // Kernel 슬롯 번호다. 부착 전에는 0이다. 파생 프로세스가 Kill 뒤의 등록 여부를 물으려면 Kill 전에 읽어 둔다.
    // 이력: 2026-10-11 추가 — 건설 프로세스가 한 프레임에 Kill을 두 번 판단하므로.
    ProcessId Pid() const;
private:
    friend class SquidProcessHost;
    // form_: 커널 프로세스와 연결된 객체 Form의 SID.
    // parent_: 부착·통지 대상인 부모 객체 또는 부모 SID.
    Sid form_{},parent_{};
    // pid_: 커널의 프로세스 등록 번호.
    ProcessId pid_{};
    // host_: Form이나 프로세스의 등록·통지·수명을 연결하는 호스트.
    SquidProcessHost* host_{};
    std::weak_ptr<ProcessHostRuntimeBindings> runtimeBinding_; // 독립 World 최종 fallback은 자기 대여가 만든 프로세스만 반납한다.
};
// 정해진 시각에 부모의 이벤트 처리기를 부르고 반환값으로 다음 시각을 정한다.
// 원본: Regular.cpp의 Regular(타입 46)와 SharedRegular(타입 61)는 같은 RunFrame 몸체를 쓴다.
class RegularProcess final : public SquidProcess {
public:
    // 00496e80 ↔ CD 0048efd0의 필드 초기값이다. 시각은 부착 때의 현재 시각으로 정해진다.
    RegularProcess(std::uint32_t event,float payload);
    // 00496cb0 ↔ CD 0048f0e0. 처리기 반환값이 양수면 재예약, 0이면 종료, 음수면 그대로 둔다.
    void RunFrame() override;
    // 원본 +0x18 이벤트 번호, +0x1c payload(재예약 뒤에는 직전 반환값), +0x20 호출 횟수, +0x10 다음 실행 시각이다.
    std::uint32_t Event() const;
    // Regular 이벤트의 현재 payload 값을 돌려준다. 재예약 뒤에는 직전 반환값이다.
    float Payload() const;
    // Regular 이벤트가 지금까지 호출된 횟수를 돌려준다.
    std::uint32_t Count() const;
    // Regular 이벤트의 다음 실행 시각을 돌려준다.
    double Time() const;
    // Dude task 변경의 event/count0/다음double시각 직접쓰기를 같은 기존 Regular 객체에 적용한다.
    void ResetTask(std::uint32_t event,double time);
    void SetNextTime(double time); // 생성자/부착 콜백 뒤 event/payload/count를 보존하며 실제 기한만 덮어쓴다.
    // Damageable 삭제 후 새 Regular에 원본 +0x20 초기 count를 쓴다. event/payload/time/Form은 보존한다.
    void SetInitialCount(std::uint32_t count);
    bool Shared() const; // 원문 SharedRegular의 실제 writer 가상 표와 일반 Regular를 구별한다. raw TYPE 변경으로 이 값을 추측하지 않는다.
private:
    friend class SquidProcessHost;
    // time_: 시각.
    double time_{};
    // event_: 대상 처리기에 전달할 이벤트 ID.
    std::uint32_t event_{};
    // payload_: 예약 이벤트와 함께 전달할 실수 인자.
    float payload_{};
    // count_: 현재 항목 또는 실행 횟수.
    std::uint32_t count_{};
    bool shared_{}; // 실제 공유 생성자로 준비한 객체의 가상 writer 구별이다. 실행/예약 수치와 별개다.
};
// 프로세스 계층이 읽거나 바꾸는 원본 전역이다. 패치 주소/CD 주소는 괄호에 둔다.
struct SquidProcessState {
    double now{};                 // 게임 시각(DAT_0055b4d0 / CD 005484a8).
    bool boss{true};              // 권한 플래그(DAT_00540bc4 / CD 00540a2c). 꺼져 있으면 서버 번호 form은 flag 0x10 없이 지우지 않는다.
    std::uint32_t typeRotation{}; // 패치 Kernel 등록이 전진시키는 타입 순환 값(DAT_0059af74). CD에는 없다.
    std::uint32_t pollType{122};  // geyser(DAT_00541240 / CD 0051cb2c): 0.5초보다 먼 예약을 현재 시각으로 당긴다.
    bool server{true}; // ProcessForm34가 매 통지 읽는 서버 전역(DAT_00540bc0 / CD00540a28)이다.
    RawAuthorityState* sharedAuthority{}; // 실행기보다 오래 사는 실제 두 bool이다. 미연결이면 기존 값형 입력만 읽는다.
    double* sharedNow{}; // 실제 Client FrameTime.game의 현재 주소다. 장치 소유자는 Host보다 오래 유지한다.
    std::uint32_t* sharedPollType{}; // 명시 장기 TYPE owner가 있을 때만 연결하며 Session 지역 슬롯은 빌리지 않는다.
    double& Now() { return sharedNow ? *sharedNow : now; } // 전체 제품의 같은 현재0055b4d0을 읽고 독립 입력만 fallback을 사용한다.
    const double& Now() const { return sharedNow ? *sharedNow : now; } // const 소비자도 같은 실제 시각 주소를 읽는다.
    std::uint32_t& PollType() { return sharedPollType ? *sharedPollType : pollType; } // Regular의 현재00541240을 같은 장기 DWORD에서 조회한다.
    const std::uint32_t& PollType() const { return sharedPollType ? *sharedPollType : pollType; } // TYPE 번호 사본을 동기화하지 않는다.
    bool& Boss() { return sharedAuthority ? sharedAuthority->boss : boss; } // Kill의 원문 소비 위치에서 현재 권한을 직접 읽거나 쓴다.
    const bool& Boss() const { return sharedAuthority ? sharedAuthority->boss : boss; } // const 조회도 같은 물리값을 읽는다.
    bool& Server() { return sharedAuthority ? sharedAuthority->server : server; } // Form 통지/서버 상태 출력이 현재 주소를 직접 사용한다.
    const bool& Server() const { return sharedAuthority ? sharedAuthority->server : server; } // fallback 동기화 사본을 만들지 않는다.
    std::uint32_t regularType{46},sharedRegularType{61},processTypeEnd{63}; // 독립 PATCH 입력의 현재 일반/공유 번호와 signed 상한 비트다.
    const std::uint32_t* currentRegularType{};const std::uint32_t* currentSharedRegularType{};const std::uint32_t* currentProcessTypeEnd{}; // 실제 Client의 같은 장기 세 DWORD를 빌린다.
    const std::uint32_t& RegularType() const { return currentRegularType ? *currentRegularType : regularType; } // getter 호출마다 현재 전체 번호를 읽는다.
    const std::uint32_t& SharedRegularType() const { return currentSharedRegularType ? *currentSharedRegularType : sharedRegularType; } // 생성/조회가 같은 공유 번호를 사용한다.
    const std::uint32_t& ProcessTypeEnd() const { return currentProcessTypeEnd ? *currentProcessTypeEnd : processTypeEnd; } // 상한을 읽기 전에 signed 변환/정규화를 하지 않는다.
    std::uint32_t postPopDepth{}; // 독립 SharedRegular 생성의 현재 basePostPop 입력이며 실제 World는 아래 대여 getter를 사용한다.
    std::function<void(std::string_view,std::string_view,std::uint32_t)> assertion; // 독립 진단 정상 복귀/실패를 명시하며 기본 깊이0에서는 요구하지 않는다.
    std::uint32_t processFormType{2}; // 독립 입력의 원문 최초 ProcessForm DWORD다.
    const std::uint32_t* currentProcessFormType{}; // 실제 Client GameAux의 같은 장기 번호 주소를 빌린다.
    std::uint32_t ProcessFormType() const { return currentProcessFormType ? *currentProcessFormType : processFormType; } // 각 생성/Take 위치마다 현재 전체 번호를 읽는다.
    std::uint32_t fireAnimationType{35},rotateAnimationType{36}; // 기존 독립 입력의 두 애니메이션 프로세스 번호다.
    const std::uint32_t* currentFireAnimationType{};const std::uint32_t* currentRotateAnimationType{}; // 실제 Client의005410fc/00541100 장기 주소를 빌린다.
    std::uint32_t FireAnimationType() const { return currentFireAnimationType ? *currentFireAnimationType : fireAnimationType; } // 일반 생성/조회와 전체 수신이 같은 현재 번호를 사용한다.
    std::uint32_t RotateAnimationType() const { return currentRotateAnimationType ? *currentRotateAnimationType : rotateAnimationType; } // 발사와 별개인 회전 DWORD를 복사 없이 읽는다.
};
// 부모 객체의 이벤트 처리기(vtable +0x5c)다. 원본 base(00496e70)는 payload를 그대로 돌려준다.
using RegularHandler=std::function<float(Sid parent,std::uint32_t event,std::uint32_t count,float payload)>;
// 004b1440/CD 004af380의 파생 WriteData→공유 버퍼 송신 경계다. 버퍼 자체는 직렬화기가 소유한다.
struct ProcessFormTransmission {
    // writeData: 전송할 Form 데이터를 버퍼에 작성하는 콜백.
    std::function<std::int32_t(SquidProcess&,bool parentChanged)> writeData;
    // transmit: 작성한 패킷이나 Form 데이터를 송신하는 콜백.
    std::function<void(std::int32_t length)> transmit;
    std::function<std::span<const std::uint8_t>(std::int32_t)> packet; // 마지막 writer가 작성한 같은 버퍼를 빌린다. 대상 지정 전송은 방송 콜백을 실행하지 않고 이 바이트만 복사한다.
    std::function<std::int32_t(SquidProcess&,std::uint32_t)> writeFullData; // ProcessForm+54의 실제 (buffer,부모변경0,force인자)를 전달한다. 평상시 부착 writer와 구별한다.
};

// 한 World가 빌리는 현재 삭제/사건/전송 처리기이며 Host 자체의 장기 수명과 구별한다.
struct ProcessHostRuntimeBindings {
    RawSquidDestroy* destroy{}; // 현재 World의 실제 공통 삭제 몸체다. Pool 정체성은 대여 시 검증한다.
    RegularHandler regular; // 현재 부모의 가상 Regular 사건이며 이전 World 콜백을 Host에 남기지 않는다.
    SquidDestroyHooks asset; // 같은 현재 가상 분배기의 자산 선택/삭제/공간 효과다.
    ProcessFormTransmission transmit; // 현재 실제 Form 직렬화와 송신 경계다.
    std::size_t activeCalls{}; // 선택된 Host 효과의 C++ 대여 수이며 진행 중 Native 반납을 거부한다.
    std::function<std::uint32_t()> postPopDepth; // 실제 현재 World의 공통 Pop 깊이를 생성 위치에서 읽는다.
    std::function<void(std::string_view,std::string_view,std::uint32_t)> assertion; // SharedRegular의 checking 무관70 진단을 같은 Client로 전달한다.
    SquidFactory* factory{}; // 현재 World의 같은 Pool 공장이다. 장기 Host 자체에 이 주소를 저장하지 않는다.
    std::function<std::shared_ptr<void>()> pin; //실제현재World/Session외곽owner를RuntimeCall동안보유하며binding자체의수명과구별한다.
};
// 현재 World 대여를 호출 위치에서 얻으며 반환된 공유 뷰는 외부 효과 호출 중 바인딩 자체의 수명을 유지한다.
using ProcessHostRuntimeGetter=std::function<std::shared_ptr<ProcessHostRuntimeBindings>()>;

// 객체 Form과 커널 프로세스의 부착·통지·수명을 연결하는 호스트이다.
class SquidProcessHost {
public:
    // 풀/Kernel/공통 삭제/상태는 호출자가 소유하며 host보다 오래 살아야 한다. asset은 form이 아닌 객체의 삭제 훅이다.
    SquidProcessHost(SidPool& pool,std::span<const RiftTypeRecord> types,Kernel& kernel,RawSquidDestroy& destroy,
        SquidProcessState& state,RegularHandler handler={},SquidDestroyHooks asset={},ProcessFormTransmission transmit={});
    // 장기 Pool/Kernel/상태를 빌리고 현재 World의 가상 처리기만 선택 위치에서 조회한다.
    SquidProcessHost(SidPool& pool,std::span<const RiftTypeRecord> types,Kernel& kernel,SquidProcessState& state,ProcessHostRuntimeGetter current);
    void BindDefaultLifecycle(std::function<RawSquidDestroy&()> destroy,RegularHandler regular,std::function<SquidDestroyHooks()> assets); //NoWorld의실제공통삭제/현재가상Regular/종속분배를장기getter로만결합한다.
    void BindDefaultFormFactory(std::function<SquidFactory&()> factory,std::function<std::uint32_t()> depth); //현재World대여밖의실제장기공장/공통깊이getter만결합하며조회/생성을실행하지않는다.
    void BindDefaultFormTransmission(ProcessFormTransmission transmit,std::function<void(std::string_view,std::string_view,std::uint32_t)> assertion); //장기Host의실제기본writer/진단만최초연결하며현재World대여나Kernel실행은만들지않는다.
    void BindFormFactory(SquidFactory& factory); // 같은 수명의 직접 Host에만 공장을 연결한다. 장기 Host는 현재 대여의 factory를 소비 위치에서 조회한다.
    bool Owns(const BaseProcess& process) const; // 잔류 객체가 실제로 이 Host를 빌리는지 조회하며 PID나 SID를 정규화하지 않는다.
    void DrainRuntimeBindings(const std::shared_ptr<ProcessHostRuntimeBindings>& runtime); // 독립 World의 최종 fallback만 자기 현재 대여를 정리하며 이전 Native 잔류는 보존한다.
    bool HasOnlyRegularProcesses() const; // 현재 Host의 잔류 중 C++ Regular 이외 수명은 별도 복원을 요구한다. 표시 TYPE와 C++ 실행 클래스는 구별한다.
    // 0041bd20 ↔ CD 0048f590: Kernel 등록 → ProcessForm 생성/지정 슬롯 Take → 타입/pid 기록 → 부모 부착 → OnAttached.
    // 패치판은 부모가 free/dead이면 등록하지 않고 null을 반환한다. CD판은 현재 진단 복귀 뒤 계속 진행한다.
    // form=0은 기존 번호 할당이다. 지정 form은 실제 공통 Take/현재 getter와 늦은 부모/PID 진단을 사용한다.
    // 이미 소유한 포인터는 Reattach로 넘긴다. live Form의 불일치는 원문 진단 뒤 정상 복귀할 수 있다.
    SquidProcess* Attach(std::unique_ptr<SquidProcess> process,std::uint32_t processType,Sid parent,std::uint32_t flags,Sid form={});
    // 같은 Kernel이 이미 소유한 포인터의 지정 Form을 재수신한다(0041bd20/CD 0048f590).
    // live Form은 기존 부모/PID를 원문 위치에서 진단한 뒤 OnAttached만 부르고 타입·링크·상태를 그대로 둔다.
    // free 서버 Form은 기존 PID로 Take/타입 쓰기/부착을 수행한다. 선행 genus/체인 검사나 생성 실패 rollback은 추가하지 않는다.
    SquidProcess* Reattach(SquidProcess& process,std::uint32_t processType,Sid parent,std::uint32_t flags,Sid form);
    // 00496e80 ↔ CD 0048efd0: RegularProcess를 붙이고 시각을 현재 시각으로 둔다. 원본 생성자의 flags는 항상 로컬 전용 0x50이며
    // 다른 값은 BaseProcess 생성자의 할당/권한 분기를 검사할 때만 쓴다.
    RegularProcess* AddRegular(Sid parent,std::uint32_t event,float payload,std::uint32_t flags=0x50);
    // 일반 Regular와 같은 실행 몸체를 타입 61로 부착한다. 시각은 부착 후 현재 시각이다.
    // 원본: SharedRegular 생성자00496f00/CD0048f1d0이며 같은 실제 객체의7eh writer/전체 수신도 연결되어 있다.
    RegularProcess* AddSharedRegular(Sid parent,std::uint32_t event,float payload);
    RegularProcess* ReceiveSharedRegular(std::span<const std::uint8_t> packet); //00497030/00496fa0의7eh28BYTE 수신이다. 실행 시각/횟수를 부착 전에 복원하고 현재 시각으로 덮지 않는다.
    RegularProcess* AttachRegular(std::unique_ptr<RegularProcess> process,Sid parent,bool shared=false,std::uint32_t flags=0x50); // 같은 확보 메모리에 현재 번호/공유 진단/부착 뒤 현재 시각을 적용한다. caller의 추가 계수/기한 쓰기는 유지한다.
    // 모듈을 연결할 때 다른 월드의 풀을 섞지 않도록 참조를 제공한다.
    const SidPool& Pool() const;
    // 월드 파생 사건을 등록할 때 기존 fallback을 합성한 실제 처리기를 교체한다. 다음 Regular 호출은 현재 처리기를 읽는다.
    void SetRegularHandler(RegularHandler handler);
    // 미션 runtime의 실제 직렬화기를 연결한다. 기존 프로세스도 다음 Pop에서 이 경계를 읽는다.
    void SetFormTransmit(ProcessFormTransmission transmit);
    std::int32_t WriteFormPacket(Sid form,std::uint32_t argument,std::span<std::uint8_t> packet,const RawSquidTransmissionState& transmission) const; //004ae360의 부모 SID 진단과 실제 PID의 가상 writer를 현재 공통 버퍼에 연결한다.
    // 0041c010/CD 0048f8d0: 현재 부모를 읽고 live Form Unpop(0)→같은 부모 Attach(flags0)을 수행한다.
    // 파생 OnAttached를 다시 부르지 않으며 서버 전송이 필요한 경우 현재 전송 경계를 사용한다.
    void RefreshForm(SquidProcess& process);
    // 0041bf10 ↔ CD 0048f7b0: 권한 조건이 맞으면 form을 공통 destroy로 지운다. 프로세스는 form의 preDestroy에서 소멸한다.
    void Kill(SquidProcess& process,std::uint32_t flags);
    void DiscardUnattached(SquidProcess& process); // Form 생성 전 실패한 이 Host의 Kernel 소유 객체만 반납한다.
    // 그 번호의 Kernel 슬롯에 지금도 이 프로세스가 등록돼 있는지 본다. 주소만 비교하고 객체를 읽지 않으므로
    // Kill이 프로세스를 없앴는지 확인할 때 쓸 수 있다. 번호와 주소는 Kill 전에 읽어 둔 값을 넘긴다.
    // 이력: 2026-10-11 추가 — 건설 프로세스의 둘째 Kill 판단을 위해.
    bool IsRegistered(ProcessId pid,const SquidProcess* process) const;
    // 004ae2d0 / CD 004af4e0: form +0x12의 현재 DWORD 번호로 Kernel의 프로세스를 조회한다. 비어 있으면 null이다.
    SquidProcess* FromForm(Sid form) const;
    // PATCH004ae280/CD004af490: server일 때 현재 Form PID의 실제 notify(2,dependForm,watched)를 호출한다.
    void NotifyDependency(Sid watcher,Sid watched,Sid dependForm) const;
    // 004afb40 ↔ CD 004ac890: 부모의 종속 체인에서 이벤트 번호가 같은 첫 Regular 프로세스를 찾는다.
    RegularProcess* FindEvent(Sid parent,std::uint32_t event) const;
    // 004afbe0 ↔ CD 004ac9c0: (이벤트 & mask) == value인 첫 Regular 프로세스를 찾는다.
    RegularProcess* FindEventMasked(Sid parent,std::uint32_t mask,std::uint32_t value) const;
    // 공통 destroy에 줄 훅이다. ProcessForm 루트/종속의 가상 pre/post/release/destroy/Unpop을 처리하고 나머지는 asset으로 넘긴다.
    SquidDestroyHooks Hooks();
    // 판본의 프로세스 타입 번호 범위 끝(패치 63, CD 62)과 form의 실제 가상 표 기록값이다.
    std::uint32_t ProcessTypeEnd() const;
    // form의 판본별 실제 가상 표 기록값을 돌려준다.
    std::uint32_t FormVtable() const;
    std::uint32_t AnimationProcessType(bool fire) const { return fire ? state_.FireAnimationType() : state_.RotateAnimationType(); } // 실제 공장들이 같은 장기35/36을 각 부착 위치에서 조회한다.
private:
    bool AttachBase(SquidProcess& process,std::uint32_t processType,Sid parent,std::uint32_t flags,Sid form,std::unique_ptr<SquidProcess>* owned); // 같은 상위 원문 부모에서 실제 신규/기존 Kernel 등록을 선택한다.
    friend class RegularProcess;
    // raw WORD를 호스트 정렬과 무관하게 읽는다.
    std::uint16_t Word(Sid sid,std::size_t offset) const;
    // 가상 삭제 효과를 처리할 현재 Process VT인지 판단한다. finder의 원문 TYPE/상한 관문과 구별한다.
    bool IsProcessForm(Sid sid) const;
    // 004b1440→004ac800→004ac560 ↔ CD 004af380→004ac2e0→004abfb0: 부모의 종속 체인 머리에 넣고 contained를 켠 뒤 Pop한다.
    void AttachForm(Sid form,Sid parent,std::uint32_t flags);
    // 004ae140/004ac6b0 ↔ CD 004af270/004ac160: void를 켜고, 부모가 free/dead가 아니면 체인에서 뺀다.
    void UnpopForm(Sid form);
    // 004ae240 ↔ CD 004af450: 프로세스에 통지하고 Kernel에서 제거한 뒤 삭제 깊이를 줄인다.
    void FormPreDestroy(Sid form,std::uint32_t flags);
    // 004ae2b0 ↔ CD 004af4c0: 부모가 지워질 때 프로세스에 통지한다.
    void FormParentDying(Sid form,Sid parent);
    // Regular 실행 몸체. 판본별 abstract 처리와 처리기 반환값 분기를 구별한다.
    void RunRegular(RegularProcess& process);
    // 부모에 붙은 Regular 프로세스 중 match 조건에 맞는 것을 찾아 돌려준다.
    template<class Predicate> RegularProcess* Find(Sid parent,Predicate match) const;
    std::shared_ptr<ProcessHostRuntimeBindings> Runtime() const; // 실제 선택된 현재 World 대여를 요구한다.
    RawSquidDestroy& Destroy() const; // 소비 위치마다 현재 공통 삭제 몸체를 조회한다.
    const RiftTypeRecord& Type(std::size_t type) const; // 현재 TYPE 배열의 정확한 한 항목을 확인한다.
    std::size_t TypeCount() const; // 현재 실제 타입 표의 판본 길이다.
    RegularHandler Regular() const; // 호출 중 현재 대여 반납이 있어도 복사한 외부 함수의 수명을 지킨다.
    SquidDestroyHooks Asset() const; // 현재 자산 가상 분배를 원래 효과 직전에 조회한다.
    SquidFactory* FormFactory() const; //현재World의실제공장을우선하고없으면명시된장기기본공장을선택한다.
    std::function<void(std::string_view,std::string_view,std::uint32_t)> AssertionDevice() const; //현재대여또는같은장기State의실제진단을선택위치에서복사한다.
    ProcessFormTransmission Transmission() const; // 직렬화와 송신의 각 소비 위치에서 현재 경계를 얻는다.
    Sid CreateOrTakeForm(std::uint32_t flags,Sid form); // 현재 번호와 같은 공장의 원문 Create/Take를 사용한다. 독립 입력도 고정 VT를 합성하지 않는다.
    ProcessHostRuntimeGetter currentRuntime_; // 장기 owner만 캡처하며 old World 구현 주소는 저장하지 않는다.
    // pool_: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀.
    SidPool& pool_;
    // types_: 타입 번호로 속성·플래그를 조회하는 타입 표.
    std::vector<RiftTypeRecord> types_; // 기존 직접 생성자 fixture의 타입 snapshot을 보존한다.
    std::span<const RiftTypeRecord> sharedTypes_; // 장기 Host는 같은 Storage의 실제 현재 TYPE를 직접 읽는다.
    // kernel_: 프로세스 등록과 프레임 실행을 담당하는 커널.
    Kernel& kernel_;
    // destroy_: 객체 삭제의 전처리·공간 해제·후처리를 실행하는 처리기.
    RawSquidDestroy* destroy_{}; // 기존 독립 생성자의 직접 대여이며 장기 Host에서는 사용하지 않는다.
    std::function<RawSquidDestroy&()> defaultDestroy_; //같은Storage의공통삭제깊이/Pool/Unpop실행기를선택시조회한다.
    RegularHandler defaultRegular_; //원문현재VT가고른복원된실제기본Handle만실행한다.
    std::function<SquidDestroyHooks()> defaultAssets_; //장기Form분배/현재선택/실제삭제방송의실제부모getter다.
    std::function<SquidFactory&()> defaultFormFactory_; //장기Storage의실제Factory를선택시조회하며짧은World주소를보유하지않는다.
    std::function<std::uint32_t()> defaultPostPopDepth_; //같은장기PostPopDWORD를SharedRegular진단위치에서읽는다.
    SquidFactory* directFormFactory_{}; // 직접 Host와 같은 World 수명일 때만 빌린다. 장기 현재 대여 경로에는 쓰지 않는다.
    // state_: 프로세스 계층이 읽거나 바꾸는 원본 전역이다. 패치 주소/CD 주소는 괄호에 둔다 (SquidProcessState).
    SquidProcessState& state_;
    // handler_: 외부 이벤트·프로세스 동작을 실제 코드에 전달하는 처리기.
    RegularHandler handler_;
    // asset_: 출력할 타입 정의와 셰이프 블록을 연결한 자산.
    SquidDestroyHooks asset_;
    ProcessFormTransmission transmit_; // 실제 서버 부착의 파생 WriteData/공유 버퍼 송신 경계다.
};
// 00421530 ↔ CD 004490b0: 다리 칸에 지연 낙하 이벤트(0x2692)를 예약한다. payload는 좌표를 포장한 값이다.
RegularProcess* ScheduleBridgeFall(SquidProcessHost& host,Sid bridge,float x,float y);
// 00421fe0 ↔ CD 00449170: 그 칸에 예약된 지연 낙하가 있는지 본다.
bool HasScheduledBridgeFall(const SquidProcessHost& host,Sid bridge);
}
