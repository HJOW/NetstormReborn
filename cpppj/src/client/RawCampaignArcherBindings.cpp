// 실제 모듈의 동일 풀·공간·시간 계약을 연결하고 미공급 효과는 선택 시 거부한다.
#include "client/RawCampaignArcherBindings.h"
#include "o/RawDiscRegular.h"
#include "o/RawCrossbowAnimation.h"
#include "o/RawCannonFire.h"
#include "o/RawIceCannonFire.h"
#include <bit>
#include <cmath>
#include <stdexcept>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 RawCampaignArcherBindings 형식이 있다.
namespace netstorm::client {
namespace { // 수신과 송신이 동일한 실제 객체 접두를 빌리며 필드 사본을 만들지 않는다.
std::span<std::uint8_t> AnimationFields(o::SquidProcess* process) { // 원문 공통 outer+20을 가진 현재 다섯 C++ 클래스만 선택한다.
    if (auto* value=dynamic_cast<o::GunAnimation*>(process)) return value->Fields().bytes;
    if (auto* value=dynamic_cast<o::CannonFire*>(process)) return value->Fields().bytes;
    if (auto* value=dynamic_cast<o::ArcherAnimation*>(process)) return value->Fields().bytes;
    if (auto* value=dynamic_cast<o::CrossbowAnimation*>(process)) return value->Fields().bytes;
    if (auto* value=dynamic_cast<o::IceCannonFire*>(process)) return value->Fields().common.bytes;
    return {};
}
}
// 현재 Core와 기존 실제 Archer/Missile 몸체의 참조만 조립한다.
struct RawCampaignArcherBindings::Impl {
    RawSurfaceWorld& world; // 모든 자산 공간과 삭제가 사용하는 같은 월드다.
    RawWorldCore core; // 원본 저장소의 참조 뷰이며 별도 풀/해시를 만들지 않는다.
    const o::RawGunTarget& target; // 동일 현재 자산의 실제 중심 조회다.
    o::GameRandom& random; // 다른 프로세스와 공유하는 같은 난수다.
    o::ArcherAnimationState& animationState; // 현재 원본 게임 시각/경과다.
    o::MissileState& missileState; // 투사체가 읽는 같은 게임 시각이다.
    std::unique_ptr<o::RawMissile> missile; // 같은 자산 생성/Host에 연결한 기존 실제 몸체다.
    std::unique_ptr<o::RawArcherAnimation> animation; // 같은 타입 방향수와 Fire 각상태 몸체다.
    o::GunAnimationState cannonState; // 같은 Kernel 시각을 읽는 실제 썬 캐논 전용 전역이다.
    std::unique_ptr<o::RawGunAnimation> cannon; // 기존 검증된 썬 캐논 회전/원위치의 같은 월드 본체다.
    o::GunAnimationState thunderRotateState; // TYPE131의 실제 공통 회전 시계와 부모 TYPE다.
    std::unique_ptr<o::RawGunAnimation> thunderRotate; // group1이 공유하는 실제00467130 회전만 소비한다.
    o::CannonFireState sunFireState,thunderFireState; // 실제 공통 발사의 두 파생 현재 시계/getter다.
    std::unique_ptr<o::RawCannonFire> sunFire,thunderFire; // 초기화 이후 공통 Fire와 별도 가상 단계 본체다.
    o::CannonFireState vanderFireState; // 반더의 동시 발사/완료·속도20·지연float0.3이다.
    std::unique_ptr<o::RawCannonFire> vanderFire; // 일반 Missile과 구별한 즉시 빔/피해 발사 몸체다.
    o::CannonFireState iceState; // 아이스129/표시130/지연float0.08과 같은 현재 게임 시각이다.
    std::unique_ptr<o::RawIceCannonFire> ice; // 공통 Fire와80BYTE 파생의 실제 상태를 함께 실행한다.
    std::function<std::array<std::uint32_t,8>(o::Sid)> iceContext; // GunHooks가 받은 같은 실제0045ae60을 장기 수명에 빌린다.
    o::ArcherAnimationState crossbowRotateState; // TYPE140의 실제 공유 회전이 읽는 같은 현재 시계다.
    o::CrossbowAnimationState crossbowState; // 실제 크로스보우 발사 getter와 현재 시계다.
    std::unique_ptr<o::RawArcherAnimation> crossbowRotate; //00467940의 실제 공통 회전만 재사용한다.
    std::unique_ptr<o::RawCrossbowAnimation> crossbow; // 별도004674c0의 크로스보우 발사 본체다.
    std::unique_ptr<o::RawDiscRegular> disc; // 실제 투사체 예약의 방향별 modulo 처리기다.
    bool writingAnimation{}; // 직전 실제 writer의 공통 버퍼 선택이며 다른 파생의 fallback 버퍼와 구별한다.
    // 모든 실제 공간/Host를 구성한 뒤 같은 원본 모듈에 공급한다.
    Impl(RawSurfaceWorld& input,const o::RawGunTarget& finder,o::GameRandom& rng,
        std::span<const o::ArcherTypeData> animationTypes,std::span<const o::PriestPlainCanonType> frameTypes,std::span<const o::MissileTypeData> missileTypes,
        o::ArcherAnimationState& animationGlobals,o::MissileState& missileGlobals,RawCampaignArcherEffects effects)
        :world(input),core(input.Core()),target(finder),random(rng),animationState(animationGlobals),missileState(missileGlobals) {
        if (&target.Pool()!=&core.pool) throw std::invalid_argument("캠페인 Archer 현재 표적 Pool 불일치");
        auto& aux=*world.Storage()->GameAux();animationState.currentType=&aux.SunArcherType();cannonState.currentSunCannonType=&aux.SunCannonType();sunFireState.currentType=&aux.SunCannonType();crossbowRotateState.currentType=&aux.WindArcherType();crossbowState.currentType=&aux.WindArcherType(); // 수신 공장과 일반 생성/프레임의 현재 세 TYPE를 같은 장기 주소로 빌린다.
        disc=std::make_unique<o::RawDiscRegular>(core.pool,animationTypes,core.frame);
        auto flight=std::move(effects.missile);
        flight.randomInteger=[this](auto low,auto high) { if (high<=low) throw std::invalid_argument("투사체 정수 난수 구간 오류");return low+static_cast<std::int32_t>(random.Next(static_cast<std::uint32_t>(high-low))); }; // 같은 게임 난수의 원문 min포함/max제외 변환이다.
        flight.randomFloat=[this](float low,float high) { return static_cast<double>(low)+(random.Next(65536)*(1.0/65536.0))*std::fabs(static_cast<double>(high)-low); }; //00455930은 같은 전역 PRNG의 상위WORD·2^-16·구간폭·시작점 순서로 계산한다.
        flight.owner=[this](o::Sid sid,std::uint8_t owner) { core.owner.Set(sid,owner); };
        flight.unpop=[this](o::Sid sid,std::uint32_t flags) { world.Unpop(sid,flags); };
        flight.pop=[this](o::Sid sid,float x,float y,std::uint32_t flags) { world.Pop(sid,x,y,flags); };
        flight.center=[this](o::Sid sid) { return target.Center(sid); };
        flight.destroy=[this](o::Sid sid,std::uint32_t flags) { world.Destroy(sid,flags); };
        missile=std::make_unique<o::RawMissile>(core.pool,core.types,missileTypes,missileState,
            o::MakeMissileFactoryHooks(core.pool,core.factory,std::move(flight)));
        auto hooks=std::move(effects.animation);
        hooks.common.center=[this](o::Sid sid) { return target.Center(sid); };
        hooks.common.unpop=[this](o::Sid sid,std::uint32_t flags) { world.Unpop(sid,flags); };
        hooks.common.repop=[this](o::Sid sid,std::uint32_t flags) { world.Repop(sid,flags); };
        hooks.common.randomInteger=[this](std::int32_t low,std::int32_t high) {
            return low+static_cast<std::int32_t>(random.Next(static_cast<std::uint32_t>(high-low)));
        };
        hooks.notifySurface=[this](o::Sid sid) { core.building.NotifySurface(sid); };
        auto cannonHooks=o::MakeGunAnimationHostHooks(core.processes,hooks.common); // 실제 Cannon의 notify/kill 타입을 Archer와 구별한다.
        cannonHooks=o::MakeGunMissileHooks(core.processes,*missile,std::move(cannonHooks));
        thunderRotateState.sunCannonType=131;
        thunderRotate=std::make_unique<o::RawGunAnimation>(core.pool,core.types,thunderRotateState,cannonHooks);
        cannon=std::make_unique<o::RawGunAnimation>(core.pool,core.types,cannonState,std::move(cannonHooks));
        auto fireHooks=o::MakeCannonFireHostHooks(core.processes,hooks.common); // 실제 Fire 클래스의 notify/kill을 공통 Missile과 연결한다.
        fireHooks=o::MakeGunMissileHooks(core.processes,*missile,std::move(fireHooks));
        sunFireState.kind=o::CannonFireKind::Sun;sunFireState.type=128;sunFireState.displayType=80;sunFireState.effectType=11;sunFireState.delay=.07f;
        sunFire=std::make_unique<o::RawCannonFire>(core.pool,core.types,frameTypes,sunFireState,fireHooks);
        vanderFireState.kind=o::CannonFireKind::Vander;vanderFireState.type=148;vanderFireState.displayType=80;vanderFireState.effectType=19;vanderFireState.delay=.3F;
        effects.beam.random=&random;vanderFire=std::make_unique<o::RawCannonFire>(core.pool,core.types,frameTypes,vanderFireState,fireHooks,std::move(effects.beam));
        iceState.type=129;iceState.displayType=130;iceState.delay=.08F;
        auto iceCommon=o::MakeIceCannonFireHostHooks(core.processes,hooks.common);iceCommon=o::MakeGunMissileHooks(core.processes,*missile,std::move(iceCommon));
        o::IceCannonFireHooks iceHooks;iceHooks.cooling=std::move(effects.iceCooling);
        iceHooks.context=[this](auto sid) { if (!iceContext) throw std::logic_error("아이스 발사의 실제 현재 문맥 미연결");return iceContext(sid); };
        iceHooks.mayTarget=[this](const auto& context,auto sid) { return target.MayTarget(std::bit_cast<o::GunTargetQuery>(context),sid); }; //같은8DWORD를 원문 값형 문맥으로 전달하며 표적 결과를 만들지 않는다.
        ice=std::make_unique<o::RawIceCannonFire>(core.pool,core.types,frameTypes,iceState,std::move(iceCommon),std::move(iceHooks));
        thunderFire=std::make_unique<o::RawCannonFire>(core.pool,core.types,frameTypes,thunderFireState,std::move(fireHooks));
        auto crossbowHooks=o::MakeCrossbowAnimationHostHooks(core.processes,hooks.common); // 같은 공간/Missile과 별도 발사 클래스의 수명을 연결한다.
        crossbowHooks=o::MakeGunMissileHooks(core.processes,*missile,std::move(crossbowHooks));
        crossbow=std::make_unique<o::RawCrossbowAnimation>(core.pool,core.types,animationTypes,crossbowState,std::move(crossbowHooks));
        hooks=o::MakeArcherAnimationHostHooks(core.processes,std::move(hooks));
        hooks=o::MakeArcherMissileHooks(core.processes,*missile,std::move(hooks));
        crossbowRotateState.type=140;
        crossbowRotateState.angles=animationState.angles; // 공통 회전도 같은 현재 Client 진단을 빌린다.
        crossbowRotate=std::make_unique<o::RawArcherAnimation>(core.pool,core.types,animationTypes,crossbowRotateState,hooks);
        animation=std::make_unique<o::RawArcherAnimation>(core.pool,core.types,animationTypes,animationState,std::move(hooks));
    }
};
// 동일 객체 주소를 사용하는 내부 구현만 소유하며 callback을 아직 실행하지 않는다.
RawCampaignArcherBindings::RawCampaignArcherBindings(RawSurfaceWorld& world,const o::RawGunTarget& target,o::GameRandom& random,
    std::span<const o::ArcherTypeData> animationTypes,std::span<const o::PriestPlainCanonType> frameTypes,std::span<const o::MissileTypeData> missileTypes,
    o::ArcherAnimationState& animation,o::MissileState& missile,RawCampaignArcherEffects effects)
    :impl_(std::make_unique<Impl>(world,target,random,animationTypes,frameTypes,missileTypes,animation,missile,std::move(effects))) {}
// 상위가 Kernel 및 callback 사용을 끝낸 뒤 실제 모듈을 해제한다.
RawCampaignArcherBindings::~RawCampaignArcherBindings()=default;
// 원본00460e90은 보정 뒤 음수 차분도 보존하고00467c80이 비양수 적분을 건너뛰므로 같은 유한 경과를 전달한다.
void RawCampaignArcherBindings::PrepareFrame(o::FrameTime time) {
    if (!std::isfinite(time.game) || !std::isfinite(time.delta)) throw std::invalid_argument("Archer 현재 clock/경과 오류");
    impl_->animationState.now=time.game;impl_->animationState.delta=time.delta;impl_->missileState.now=time.game;impl_->cannonState.now=time.game;
    impl_->crossbowRotateState.now=time.game;impl_->crossbowRotateState.delta=time.delta;impl_->crossbowState.now=time.game;
    impl_->thunderRotateState.now=time.game;impl_->sunFireState.now=time.game;impl_->thunderFireState.now=time.game;
    impl_->vanderFireState.now=time.game;
    impl_->iceState.now=time.game; // 아이스4초/6초 전환도 같은 Kernel 게임 시각을 읽는다.
}
// 실제71/128/131/140/148을 부모 TYPE/단계로 분배하고 원래 다른 소비자는 보존한다.
o::GunProcessHooks RawCampaignArcherBindings::GunHooks(o::GunProcessHooks hooks) const {
    impl_->iceContext=hooks.shotContext; // 실제 Query 연결 뒤의 같은 getter를 복사하며 호출 시 현재 raw를 읽는다.
    hooks.startAnimation=[this,fallback=std::move(hooks.startAnimation)](std::uint32_t stage,o::Sid form,o::Sid target) {
        const auto* gun=dynamic_cast<const o::GunProcess*>(impl_->core.processes.FromForm(form));if (!gun) throw std::logic_error("캠페인 총 애니메이션의 현재 GunProcess 조회 실패");
        const auto type=impl_->core.pool.Slot(gun->Parent())[10];
        if (type==impl_->ice->Type() && stage==5) { if (!o::CreateIceCannonFire(impl_->core.processes,*impl_->ice,form,target)) throw std::logic_error("캠페인 아이스 캐논 발사 부착 실패");return; }
        if (type==impl_->sunFire->Type() && stage==5) { if (!o::CreateCannonFire(impl_->core.processes,*impl_->sunFire,form,target)) throw std::logic_error("캠페인 썬 캐논 발사 부착 실패");return; }
        if (type==impl_->cannon->SunCannonType() && (stage==2 || stage==8)) { if (!o::CreateGunAnimation(impl_->core.processes,*impl_->cannon,stage,form,target)) throw std::logic_error("캠페인 썬 캐논 애니메이션 부착 실패");return; }
        if (type==impl_->thunderFire->Type() && stage==5) { if (!o::CreateCannonFire(impl_->core.processes,*impl_->thunderFire,form,target)) throw std::logic_error("캠페인 썬더 캐논 발사 부착 실패");return; }
        if (type==impl_->vanderFire->Type() && stage==5) { if (!o::CreateCannonFire(impl_->core.processes,*impl_->vanderFire,form,target)) throw std::logic_error("캠페인 반더 타워 발사 부착 실패");return; }
        if (type==impl_->thunderFire->Type() && stage==2) { if (!o::CreateGunAnimation(impl_->core.processes,*impl_->thunderRotate,stage,form,target)) throw std::logic_error("캠페인 썬더 캐논 회전 부착 실패");return; }
        if (type==impl_->crossbow->Type() && stage==2) { if (!o::CreateArcherAnimation(impl_->core.processes,*impl_->crossbowRotate,stage,form,target)) throw std::logic_error("캠페인 크로스보우 회전 부착 실패");return; }
        if (type==impl_->crossbow->Type() && stage==5) { if (!o::CreateCrossbowAnimation(impl_->core.processes,*impl_->crossbow,form,target)) throw std::logic_error("캠페인 크로스보우 발사 부착 실패");return; }
        if (!fallback) throw std::logic_error("캠페인 총 애니메이션 미복원 TYPE"+std::to_string(type)+" stage"+std::to_string(stage));fallback(stage,form,target);
    };
    return o::MakeArcherAnimationProcessHooks(impl_->core.processes,*impl_->animation,std::move(hooks));
}
// 같은 Kernel의 예약 처리에서 실제 투사체 가상 Handle만 추가한다.
o::RegularHandler RawCampaignArcherBindings::Handler(o::RegularHandler fallback) const { return impl_->disc->Handler(std::move(fallback)); }
// 같은 몸체를 후속 연결/검사에 제공한다.
const o::RawArcherAnimation& RawCampaignArcherBindings::Animation() const { return *impl_->animation; }
const o::RawMissile& RawCampaignArcherBindings::Missile() const { return *impl_->missile; }
const o::SidPool& RawCampaignArcherBindings::Pool() const { return impl_->core.pool; }
// 원문의 두 수신 공장은 패킷+9의 부모 TYPE로만 파생을 선택하고 공통 필드를 해석한다.
void RawCampaignArcherBindings::ReceiveAnimationPacket(std::uint32_t message,std::span<const std::uint8_t> packet) {
    if (message!=0x3bU && message!=0x3cU) throw std::invalid_argument("애니메이션 수신의 실제 메시지 범위");
    const auto read=[&](std::size_t at) { if (at>packet.size() || 4U>packet.size()-at) throw std::out_of_range("애니메이션 수신의 DWORD 부족");std::uint32_t value{};for (std::size_t index=0;index<4;++index) value|=std::uint32_t(packet[at+index])<<(8*index);return value; }; // 물리 패킷 밖을 읽지 않고 낮은 바이트부터 결합한다.
    if (packet.size()<9) throw std::out_of_range("애니메이션 수신의 실제9BYTE 머리 부족");const auto number=read(4);
    const auto sid=[this](std::uint32_t value) { if (value>65535U || value>=impl_->core.pool.Capacity()) throw std::out_of_range("애니메이션 수신의 DWORD SID 물리 범위");return o::Sid{static_cast<std::uint16_t>(value)}; }; // 부모0은 원문 공장/부착 위치에서 조회한다.
    if (!number) throw std::out_of_range("애니메이션 수신의 명시 Form0");const auto form=sid(number);const bool fire=message==0x3bU;const auto file=fire ? "c:\\ns\\o\\_p_fireanimprocessdata.cpp" : "c:\\ns\\o\\_p_rotateanimprocessdata.cpp";
    const auto storage=impl_->world.Storage();auto& aux=*storage->GameAux();const auto raw=impl_->core.pool.Slot(form);
    if (raw[11]&1U) {
        if (packet[8]!=0xffU) storage->AssertDisplay("*(( char *)((char *)zacket+8) ) == (char)0xFFFFFFFF",file,0x42);
        const auto type=impl_->core.pool.Slot(sid(read(9)))[10];std::unique_ptr<o::SquidProcess> pending;
        if (fire && type==aux.SunArcherType()) { o::ArcherAnimationFields value;o::InitializeReceivedGunAnimation(value.bytes,o::GunAnimationReceiveKind::ArcherFire);pending=std::make_unique<o::ArcherAnimation>(*impl_->animation,std::move(value),true); }
        else if (type==aux.SunCannonType()) { o::GunAnimationFields value;o::InitializeReceivedGunAnimation(value.bytes,fire ? o::GunAnimationReceiveKind::SunFire : o::GunAnimationReceiveKind::SunRotate);if (fire) pending=std::make_unique<o::CannonFire>(*impl_->sunFire,std::move(value));else pending=std::make_unique<o::GunAnimation>(*impl_->cannon,std::move(value),o::GunAnimationKind::SunRotate); }
        else if (!fire && type==aux.WindArcherType()) { o::ArcherAnimationFields value;o::InitializeReceivedGunAnimation(value.bytes,o::GunAnimationReceiveKind::ArcherRotate);pending=std::make_unique<o::ArcherAnimation>(*impl_->crossbowRotate,std::move(value),false); }
        else storage->AssertDisplay("false","\\Ns\\O\\Gunanim.cpp",fire ? 0x23bU : 0x248U); // 알 수 없는 TYPE는 원문의 NULL 반환 뒤 선택 필드 저장/부착 실패로 드러낸다.
        const auto parent=o::ReadGunAnimationProcessData(AnimationFields(pending.get()),packet);static_cast<void>(impl_->core.processes.Attach(std::move(pending),fire ? aux.FireAnimationProcessType() : aux.RotateAnimationProcessType(),sid(parent),0x10,form));return;
    }
    if (packet[8]&1U) storage->AssertDisplay("(*(char *)(( (char *)zacket+8) ) & 1) == 0",file,0x4d);
    static_cast<void>(o::ReadGunAnimationProcessData(AnimationFields(impl_->core.processes.FromForm(form)),packet)); // live 수신은 공장을 재실행하거나 부착/현재 시각을 덮어쓰지 않는다.
}
// 실제 일반/강제 writer가 작성한 같은 공통 버퍼를 packet 조회와 방송에 그대로 인계한다.
o::ProcessFormTransmission RawCampaignArcherBindings::Transmission(std::function<void(std::span<const std::uint8_t>)> send,o::ProcessFormTransmission fallback) {
    const auto write=[this](std::span<std::uint8_t> fields,bool parentChanged,bool force) { auto& aux=*impl_->world.Storage()->GameAux();const auto header=o::GunAnimationUsesFirePacket(fields) ? aux.FireAnimationHeader() : aux.RotateAnimationHeader();return static_cast<std::int32_t>(o::WriteGunAnimationProcessData(fields,aux.SquidTransmission().buffer,parentChanged,force,header[0],header[1])); }; // 현재 VT와 두 헤더BYTE를 실제 직렬화 위치에서 조회한다.
    o::ProcessFormTransmission hooks;
    hooks.writeData=[this,write,fallback](o::SquidProcess& process,bool parentChanged) { const auto fields=AnimationFields(&process);impl_->writingAnimation=!fields.empty();if (impl_->writingAnimation) { if (impl_->world.Storage()->UsesNativeTransmissionDevices()) return impl_->world.Storage()->SerializeProcessForm(process,impl_->world.Storage()->GameAux()->SquidTransmission().buffer,parentChanged,0);return write(fields,parentChanged,false); }if (!fallback.writeData) throw std::logic_error("다른 프로세스의 실제 일반 writer 미연결");return fallback.writeData(process,parentChanged); };
    hooks.writeFullData=[this,write,fallback](o::SquidProcess& process,std::uint32_t force) { const auto fields=AnimationFields(&process);impl_->writingAnimation=!fields.empty();if (impl_->writingAnimation) { if (impl_->world.Storage()->UsesNativeTransmissionDevices()) return impl_->world.Storage()->SerializeProcessForm(process,impl_->world.Storage()->GameAux()->SquidTransmission().buffer,false,force);return write(fields,false,force!=0); }if (!fallback.writeFullData) throw std::logic_error("다른 프로세스의 실제 전체 writer 미연결");return fallback.writeFullData(process,force); };
    hooks.packet=[this,fallback](std::int32_t length)->std::span<const std::uint8_t> { if (!impl_->writingAnimation) { if (!fallback.packet) throw std::logic_error("다른 프로세스의 실제 작성 버퍼 미연결");return fallback.packet(length); }const auto& buffer=impl_->world.Storage()->GameAux()->SquidTransmission().buffer;if (length<0 || static_cast<std::size_t>(length)>buffer.size()) throw std::out_of_range("애니메이션의 실제 작성 버퍼 범위");return std::span(buffer).first(static_cast<std::size_t>(length)); };
    hooks.transmit=[this,send,fallback](std::int32_t length) { if (!impl_->writingAnimation) { if (!fallback.transmit) throw std::logic_error("다른 프로세스의 실제 송신 미연결");fallback.transmit(length);return; }if (impl_->world.Storage()->UsesNativeTransmissionDevices()) { impl_->world.Storage()->BroadcastProcessForm(length);return; }if (!send) throw std::logic_error("애니메이션의 실제 송신 장치 미연결");const auto& buffer=impl_->world.Storage()->GameAux()->SquidTransmission().buffer;if (length<0 || static_cast<std::size_t>(length)>buffer.size()) throw std::out_of_range("애니메이션의 실제 송신 길이 범위");send(std::span(buffer).first(static_cast<std::size_t>(length))); };
    return hooks;
}
}
