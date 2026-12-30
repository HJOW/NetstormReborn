// 실제 캠페인의 사제 명령을 같은 raw 월드/BFS/ProcessHost/Kernel에 연결한다.
#pragma once
#include "client/RawSurfaceWorld.h"
#include "client/RawPriestWorldBindings.h"
#include "o/RawPathStart.h"
#include "o/RawPathSearch.h"
#include "o/RawPathData.h"
#include "o/RawPathCleanup.h"
#include "o/RawPriestHalt.h"
#include "o/RawPriestArrival.h"

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 RawCampaignPathEffects, RawCampaignPathBindings 형식이 있다.
namespace netstorm::client {
// 실제 자산 조회와 아직 별도로 연결해야 하는 큰 하위 효과의 명시 경계다.
struct RawCampaignPathEffects {
    std::function<o::RawPathStartType(o::Sid)> metadata; // 현재 raw 부모 타입의 실제 speed/turningSpeed/defaultFrame을 조회한다.
    std::function<std::uint32_t(o::Sid)> soundId; // 현재 타입의 stepSound를 실제 자산 저장소에서 조회한다.
    std::function<void(o::Sid,float,float,std::uint32_t)> stepSound; // 원본 step 요청의 현재 부모/x/y/소리 번호를 전달한다.
    std::function<void(o::RawPathPoint,std::uint32_t,std::uint32_t)> startBlocked; // PathStart 실패가 요청한 실제 위치/type/owner 겹침 정리다.
    std::function<void(o::Sid,o::RawPathPoint,std::uint32_t,std::uint32_t)> arrivalBlocked; // Path 도착의 실제 parent/point/genus/event 겹침 정리다.
    std::function<void(o::RawPathRuntime&,o::Sid)> retarget; // 실제 운반 대상 사망/변경 후 재탐색 몸체다. 미복원 선택은 caller가 예외로 드러낸다.
    std::function<std::uint64_t()> observationStamp; // CD 관찰 시계이며 원본 게임 시각과 별개다. 미연결이면 기존 Process의0 입력을 유지한다.
    std::function<std::uint32_t(o::Sid,std::uint32_t,std::uint32_t)> constructionArrival; // 검증한134/105의 실제 부모 도착 분배다. 필요한 시작에서만 요구한다.
    std::function<std::uint32_t(o::Sid,std::uint32_t,std::uint32_t)> carrierArrival; // 썬 워커/empty의 실제429800을 같은 Carrier 모듈로 호출한다.
    std::function<void(float,float)> balloonFlame; //현재 위치의 실제 balloonFlame.wav/loop0 장치다.
    std::function<std::int32_t(std::int32_t,std::int32_t)> bulfRandom; // 같은 게임의 반열린004558f0 범위를 소비한다.
    std::function<void(float,float,std::string_view)> bulfSound; // 원본41이 고른 파일/좌표의 실제 위치 음향이다.
    std::function<std::uint32_t(o::Sid)> crabHalt; //156의42ab80은 공유 포획 counter와 원본 CarrierSteal.Halt를 호출한다.
    std::function<std::uint32_t(o::Sid)> dudeHalt; //70/508cc8 부모+38의 현재 지면·Fall 판정이다.
    std::function<std::uint32_t(o::Sid)> dudeArrival; //같은 부모+3c의 task별 실제 삭제·반환이다. 자신과 Path를 지울 수 있다.
    std::function<void(std::string_view,std::string_view,std::uint32_t)> assertion; // 같은 현재 Client의 실제 경로 진단이며 정상 복귀를 유지한다.
    std::function<o::RawPathPoint(o::Sid,std::uint32_t)> stagePoint; // 수신 decoder가 같은447b30 의식 목표점을 필요할 때만 읽는다.
};
// 경로 계산과 프레임 실행을 새 이동 모형으로 대체하지 않는 같은 월드 연결부다.
// 참조하는 월드/사제/도착/cleanup/상태/effects는 이 객체 및 부착한 Path보다 오래 살아야 한다.
class RawCampaignPathBindings {
public:
    // 첫 명령 전에 실제 모듈/시계/판본/같은 풀 계약을 확인하며 Path 소유권은 기존 Host에 맡긴다.
    RawCampaignPathBindings(RawSurfaceWorld& world,RawWorldCore core,const RawPriestWorldBindings& priests,
        const o::RawPriestHalt& halt,const o::RawPriestArrival& arrival,const o::RawPathCleanup& cleanup,
        const o::RawContainedLookup& lookup,o::RawPathStartState& startState,o::RawPathProcessState& processState,
        o::RawPathSearchState& searchState,RawCampaignPathEffects effects);
    // 부착 경로 callback이 이 객체를 참조한다. 외부에서 ClearProcesses 뒤 이 객체를 해제한다.
    ~RawCampaignPathBindings();
    // 경로 콜백이 이 객체를 참조하므로 복사 생성을 금지한다.
    RawCampaignPathBindings(const RawCampaignPathBindings&)=delete;
    // 경로 콜백이 이 객체를 참조하므로 복사 대입을 금지한다.
    RawCampaignPathBindings& operator=(const RawCampaignPathBindings&)=delete;
    // 실제158/사제VT 명령만 기존 Start→Init→BFS→Prepare→Host54→부모 통지로 실행한다.
    // 원본 실패 후 재귀가 성공해도 바깥 반환은nullptr일 수 있으므로 현재 경로는 다시 조회한다.
    o::RawPathProcess* StartPriest(o::RawPathStartRequest request);
    o::RawPathProcess* StartDude(o::RawPathStartRequest request); //실제70/508cc8→24/50e3d8의 BFS·현재 속도·flags10 부착을 실행한다.
    // 원본134/VT5070c0의23과105/VT509810의39만 실제 분배로 시작한다.
    o::RawPathProcess* StartConstruction(o::RawPathStartRequest request);
    o::RawPathProcess* StartCarrier(o::RawPathStartRequest request); // 검증한133의 실제40 생성/시작/가상 통지를 실행한다.187의42ac60은 별도 경계다.
    // 탐색 없이 정해진 점만 따라가는 이동을 시작한다. 21차 캠페인의 적에 쓴다. points의 첫 점은 현재 위치, directions는 각 점의 방향(0 북·2 동·4 남·6 서)이고 벌룬은 마지막 점으로 곧장 난다.
    // speed는 초당 칸 수다. 끝에 닿으면 arrive를 한 번 부르고 경로를 끝낸다. 부착하지 못하면 nullptr이다. (2026-12-30 CP1595: 21차 캠페인)
    o::RawPathProcess* StartFixed(o::Sid parent,std::span<const o::RawPathPoint> points,std::span<const std::int32_t> directions,float speed,std::function<void()> arrive);
    bool SearchCandidate(o::RawPathRuntime& temporary,o::Sid parent,o::RawPathPoint start,o::RawPathPoint destination,std::uint32_t flags); // 후보 평가가 같은 BFS/작업 전역을 사용한다. Process/Form을 만들지 않는다.
    // 현재 종속 체인의 실제54 Form을 조회하고 같은 Host의 기존 Path 객체를 반환한다.
    o::RawPathProcess* CurrentPath(o::Sid parent) const;
    // CarrierArrival 등 순환 연결에서 같은 실제 현재 Path 저장소를 빌린다.
    o::RawPathRuntime* CurrentRuntime(o::Sid parent) const;
    // 이미 있는 경로의 두 target DWORD만 기존 Runtime API로 쓴다. 경로가 없으면false다.
    bool SetTargets(o::Sid parent,std::uint32_t first,std::uint32_t second) const;
    // 실제 운반 재탐색 callback을 현재 Path에 호출한다. 새 직선 경로를 계산하지 않는다.
    bool RetargetCurrent(o::Sid parent) const;
    // 서버 Form의 실제 raw 경로 직렬화와 같은 버퍼 전송을 만든다. 다른 프로세스 송신은 caller가 공급한다.
    o::ProcessFormTransmission Transmission(o::RawPathDataHeader& header,std::span<std::uint8_t> buffer,
        std::function<void(std::int32_t)> transport,o::ProcessFormTransmission other={}) const;
    // 외부 도착/프로토콜 모듈이 다른 월드 경로를 연결하지 않게 실제 풀을 제공한다.
    o::RawPathStart& Starter() const; // 의식 이동도 같은 원본 Start/BFS/Prepare/Host를 직접 재사용한다.
    // 경로 시작에 쓰는 SID 객체 풀을 돌려준다.
    const o::SidPool& Pool() const;
    // PATCH cdecl 함수 주소의 고정 클래스를 생성한다. 미지원은nullptr이며 Init/Attach/Frame은 하지 않는다.
    // 반환 객체는 이 연결부보다 먼저 해제하고, 실제 할당 실패는 caller가 원문 NULL 경계로 처리한다.
    std::unique_ptr<o::RawPathProcess> CreateByConstructor(std::uint32_t address);
    void ReceivePacket(std::span<const std::uint8_t> packet); //489ee0의free Form/실제 constructor/decoder/가상 Attach·부모 재배치와 live 진단을 실행한다.
private:
    // 실제 현재 parent의 raw 타입/가상 표와 살아 있는 자산 상태를 검사한다.
    void ValidatePriest(o::Sid parent) const;
    void ValidateDude(o::Sid parent) const; //현재70/VT508cc8·살아 있는 슬롯·실제 이동24를 확인한다.
    // Process hook은 공간/부모/cleanup 실제 모듈을 호출하고 탐색만 기존 BFS에 연결한다.
    std::unique_ptr<o::RawPathProcess> Create(bool priest);
    std::unique_ptr<o::RawPathProcess> CreateType(std::uint32_t type); // 실제23/39/54 생성자를 구분한다.
    // 현재 번호와 별개인 원문 가상 클래스의 같은 실제 효과를 조립한다. true는 한 종류만 허용한다.
    std::unique_ptr<o::RawPathProcess> CreateVariant(bool priest,bool flying,bool worm,bool balloon,bool dude,bool bulf,bool walker,const std::function<void(o::RawPathProcessHooks&)>& adjust={}); // adjust는 이 경로에만 쓰는 효과를 바꾼다(StartFixed).
    void ValidateConstruction(o::Sid parent) const; // 타입뿐 아니라 현재 정확한 생성자 VT를 함께 확인한다.
    void ValidateCarrier(o::Sid parent) const; // 133/40·135/41·벌룬42의 정확한 부모 VT와 이동 번호를 검사한다.
    RawSurfaceWorld& world_; // 실제 가상 Pop/Unpop/Repop과 유일한 Kernel을 소유한 월드다.
    RawWorldCore core_; // 실제 pool/hash/spot/type/frame/SHP/Host를 빌리는 참조 묶음이다.
    const RawPriestWorldBindings& priests_; // 기존 mutable 이동 프로세스 선택 몸체를 공유한다.
    const o::RawPriestHalt& halt_; // 실제 +38 부모의 지면/HP/Carrier 확인 몸체다.
    const o::RawPriestArrival& arrival_; // 실제 +3c 사제/Carrier 도착 몸체다.
    const o::RawPathCleanup& cleanup_; // 기존 Path 공간 접두 뒤 예약/의식/운반 정리 몸체다.
    const o::RawContainedLookup& lookup_; // 현재54 Form을 실제 종속 체인에서 찾는다.
    o::RawPathStartState& startState_; // root가 소유한 mutable 타입/권한/시각/스냅/재시도 상태를 직접 공유한다.
    o::RawPathProcessState& processState_; // 같은 ProcessHost 시계와 실제 사제 경로 상태다.
    RawCampaignPathEffects effects_; // 현재 metadata/소리/겹침/큰 재탐색의 명시 연결이다.
    o::RawPathSearch search_; // 같은 hash0/spot/type/frame에서 원본 BFS를 실행한다.
    std::unique_ptr<o::RawPathStart> start_; // 생성 callback이 이 객체를 참조하는 실제 명령 부모다.
};
}
