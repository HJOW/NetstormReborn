// 원본 몸체를 현재 Windows 할당과 실제 Renderer의8비트 표면에 연결한다.
#include "client/RawCampaignParticles.h"
#include "client/VFXLine.h"
#include "client/VFXEllipse.h"
#include "o/RawRiftShapeAccess.h"
#include "o/ParticleGradient.h"
#include "o/RawGameAuxState.h"
#include <bit>
#include <cmath>
#include <limits>
#include <new>
#include <stdexcept>
#include <utility>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 RawCampaignParticles 형식의 함수 본문이 있다.
namespace netstorm::client {
// raw 풀/시계는 복사하지 않으며 같은 공통 Host를 실제 표시 시스템에 공급한다.
RawCampaignParticles::RawCampaignParticles(RawWorldCore core,o::GameRandom& random,const GamePalette& palette,
    std::function<void(float,float,std::string_view)> sound,std::optional<CampaignShrapnelHooks> shrapnel)
    :core_(core),random_(random),source_(palette),sound_(std::move(sound)),rendering_(core.pool,core.processes,renderState_,RegistryHooks()),
     fiery_(rendering_,random,lifetime_,frame_,colors_,FieryHooks()),lightning_(rendering_,random,lightningLifetime_,frame_,LightningHooks()) {
    streakLifetime_.sharedPalette=&lightningLifetime_.palette; // 원본458680과 빔 생성자가 같은0055a758을 공유한다.
    auto streakHooks=FieryHooks();const auto beamHooks=LightningHooks(); // 프레임/출력은 불꽃과 같고 첫 색 생성만 빔과 같다.
    streakHooks.lifetime.reserve=beamHooks.lifetime.reserve;streakHooks.lifetime.createPalette=beamHooks.lifetime.createPalette;streakHooks.lifetime.buildPalette=beamHooks.lifetime.buildPalette;
    streak_=std::make_unique<o::FieryTailVisualSystem>(rendering_,random_,streakLifetime_,frame_,streakColors_,std::move(streakHooks),o::FieryTailVariant::Streak);
    smoke_=std::make_unique<o::SmokeVisualSystem>(rendering_,random_,smokeLifetime_,frame_,smokeColors_,SmokeHooks());
    evil_=std::make_unique<o::EvilRayVisualSystem>(rendering_,evilLifetime_,frame_,evilColors_,EvilRayHooks());
    if (shrapnel) {
        if (!shrapnel->crt) throw std::invalid_argument("파편 실제 공유 CRT 상태 미연결");auto& crt=*shrapnel->crt;
        dissolve_=std::make_unique<o::DissolveVisualSystem>(rendering_,random_,frame_,DissolveHooks(*shrapnel));
        shrapnel_=std::make_unique<o::ShrapnelVisualSystem>(rendering_,random_,crt,frame_,ShrapnelHooks(std::move(*shrapnel)));
    }
}
// 원본12를 공통 표시 목록/Kernel에 부착하며 빔이 먼저 초기화한 색 메모리도 현재 상태로 읽는다.
o::FieryTailVisualProcess* RawCampaignParticles::AddStreak(o::Sid parent) {
    RefreshCamera();try {
        auto* process=streak_->Add(parent);streakColors_.count=static_cast<std::int32_t>(lightningMemory_.Count());streakColors_.readable=lightningMemory_.Snapshot();return process;
    } catch (const std::bad_alloc&) { return nullptr; }
}
void RawCampaignParticles::BindTailProcessTypes(const o::RawGameAuxState& state) { // 같은 장기 전역 주소를 공유하고 다른 살아 있는 owner로의 교체를 거부한다.
    if ((lifetime_.sharedProcessType && lifetime_.sharedProcessType!=&state.FieryTailProcessType()) || (streakLifetime_.sharedProcessType && streakLifetime_.sharedProcessType!=&state.StreakProcessType()) || (evilLifetime_.sharedProcessType && evilLifetime_.sharedProcessType!=&state.EvilRayProcessType()) || (evilLifetime_.sharedSource && evilLifetime_.sharedSource!=&state.ParticleSource())) throw std::logic_error("입자 현재 TYPE 소유자 재연결 오류");
    lifetime_.sharedProcessType=&state.FieryTailProcessType();streakLifetime_.sharedProcessType=&state.StreakProcessType();
    evilLifetime_.sharedProcessType=&state.EvilRayProcessType();evilLifetime_.sharedSource=&state.ParticleSource();
}
void RawCampaignParticles::CreateTailByConstructor(std::uint32_t address,o::Sid parent,
    const std::function<void(std::string_view,std::string_view,std::uint32_t)>& assertion) { // 원본 cdecl 생성 함수와 내부 TYPE 전역을 구별하며 호출자가 무시하는 NULL 반환도 원문대로 복귀한다.
    const std::array<std::array<std::uint32_t,2>,4> forms{{{0x004ae760U,1U},{0x004ae3d0U,2U},{0x004ae9f0U,3U},{0x004aea40U,6U}}}; // 이 네 함수의 첫 인자는 새 객체의 부모가 아니라 덮어쓸 물리 SID다.
    for (const auto& form:forms) if (address==form[0]) { o::SquidForms(core_.pool).ConstructVtableAt(form[1],parent);return; } // 원문처럼 현재 슬롯 VT만 바꾸고 공통 부모로 복귀한다.
    if (address==0x00470b00U || address==0x00487ef0U) {
        const auto selected=assertion; // 진단이 자기 연결을 반납해도 현재 호출의 캡처 수명은 종료까지 보존한다.
        if (!selected) throw std::logic_error("현재 TYPE 생성 함수의 원문 진단 장치 미연결");
        selected("0",address==0x00470b00U ? ".\\Kaboom.cpp" : ".\\Particle.cpp",address==0x00470b00U ? 0xbcU : 0x1b0U);
        return; // 두 원본 함수는 진단 복귀 뒤 확보/등록 없이 NULL을 반환하며 Teleport caller는 이를 사용하지 않는다.
    }
    if (address==0x00458760U) { static_cast<void>(AddStreak(parent));return; }
    if (address==0x00458700U) { try { Add(11,parent); }catch (const std::bad_alloc&) {}return; } // 원본 new 실패의 NULL 반환은 호출자가 사용하지 않는다.
    if (address==0x004536a0U) { static_cast<void>(AddEvilRay(parent));return; } // 같은 caller가 전달한 두 번째 인자는 항상0이며 현재10/원천은 생성자 안에서 따로 읽는다.
    throw std::logic_error("현재 TYPE가 선택한 다른 입자 생성 함수 미복원");
}
o::EvilRayVisualProcess* RawCampaignParticles::AddEvilRay(o::Sid parent) { RefreshCamera();try { return evil_->Add(parent); }catch (const std::bad_alloc&) { return nullptr; } } // 원문 확보 실패의NULL만 소비자에게 반환한다.
void RawCampaignParticles::ConnectEvilRayDevices(CampaignEvilRayDevices devices) { evilDevices_=std::move(devices); } // 도달하지 않는 장치는 강제하지 않으며 다음 호출이 현재 장치를 읽는다.
o::EvilRaySystemHooks RawCampaignParticles::EvilRayHooks() { // 원문 수치 몸체는 유지하고 같은 실제 메모리/메타데이터/출력에 연결한다.
    o::EvilRaySystemHooks hooks;hooks.lifetime.reserve=[](std::uint32_t bytes) { if (bytes!=1200 && bytes!=8) throw std::logic_error("EvilRay 실제 확보량 오류");return true; }; // 실제 vector/팔레트 소유자가 확보한다.
    hooks.lifetime.createPalette=[] { return 4U; };hooks.lifetime.buildPalette=[this](auto token) {
        if (token!=4) throw std::logic_error("EvilRay 공유 색 토큰 오류");std::array<std::uint32_t,256> logical{}; // 실제 현재256색 RGBX 입력이다.
        for (std::size_t index=0;index<logical.size();++index) { const auto color=source_.Color(static_cast<std::uint8_t>(index));logical[index]=std::uint32_t(color.red)|(std::uint32_t(color.green)<<8)|(std::uint32_t(color.blue)<<16); } // 예약 BYTE는 색 계산에 쓰지 않는다.
        evilMemory_.Assign(o::BuildEvilRayPalette(logical));evilColors_.count=static_cast<std::int32_t>(evilMemory_.Count());evilColors_.readable=evilMemory_.Snapshot();
    };
    const auto assertion=[this](std::string_view expression,std::string_view file,std::uint32_t line) { const auto selected=evilDevices_.assertion;if (!selected) throw std::logic_error("EvilRay 실제 진단 장치 미연결");selected(expression,file,line); }; // 선택 서비스의 자기 연결 반납에도 이번 캡처를 유지한다.
    hooks.lifetime.assertion=assertion;hooks.frame.assertion=assertion;
    hooks.frame.shapeWidth=[this,assertion](o::Sid sid) {
        const auto raw=core_.pool.Slot(sid);const auto type=std::uint32_t(raw[10]);std::uint32_t frame=0;for (std::size_t index=0;index<4;++index) frame|=std::uint32_t(raw[36+index])<<(index*8); // 현재 TYPE/저장frame/abstract의 원문 인자를 읽는다.
        if (type>=core_.types.size() || type>=core_.shapes.size()) throw std::out_of_range("EvilRay 현재 SHP TYPE 물리 범위");o::RiftShapeAccessHooks access;
        access.typeNumber=[](auto selected) { return selected.token; };access.assertion=assertion;access.frameError=[this](auto number,auto savedFrame,auto abstract) { const auto selected=evilDevices_.frameError;if (!selected) throw std::logic_error("EvilRay 실제 SHP 상세 장치 미연결");selected(number,savedFrame,abstract); }; // 진단 앞의 실제 Client 상세 owner를 선택한다.
        access.shape=[this](auto selected,auto currentFrame) { const auto& shape=core_.shapes[selected];if (!shape.loaded || currentFrame<0 || static_cast<std::size_t>(currentFrame)>=shape.frames.size()) throw std::out_of_range("EvilRay 진단 복귀 뒤 SHP 물리 범위");return std::array<float,2>{static_cast<float>(shape.frames[static_cast<std::size_t>(currentFrame)].width),0}; };
        const auto width=o::ReadRiftShapeFrame({type,core_.types[type].flags1,core_.shapes[type].frameCount,core_.shapes[type].loaded,core_.types[type].maxHitPoints},std::bit_cast<std::int32_t>(frame),raw[40]&1U,access)[0];return static_cast<std::int16_t>(width);
    };
    hooks.frame.soundId=[this](auto sid,auto end) { const auto selected=evilDevices_.soundId;if (!selected) throw std::logic_error("EvilRay 실제 TYPE 음향 장치 미연결");return selected(sid,end); };hooks.frame.sound=[this](auto x,auto y,auto id) { const auto selected=evilDevices_.sound;if (!selected) throw std::logic_error("EvilRay 실제 위치 음향 장치 미연결");selected(x,y,id); };
    hooks.frame.invalidate=[this](auto rect) { Invalidate(rect); };hooks.frame.clip=[this](auto rect) { if (!target_) throw std::logic_error("EvilRay 실제 타원 표면 미연결");evilClip_={rect[0],rect[1],rect[2]+1,rect[3]+1}; }; // 원문 강제pane이며 다른 Sprite의 cut으로 이 clip을 축소하지 않는다.
    hooks.frame.circle=[this](auto circle) { if (!target_) throw std::logic_error("EvilRay 실제 타원 표면 미연결");DrawVfxEllipse(target_->pixels,target_->pitch,target_->height,evilClip_,{circle.x,circle.y},circle.radius,circle.radius-1,circle.color); };
    hooks.release=[](o::EvilRayRelease) {};return hooks; // vector/공통 등록/Kernel이 실제 입자/객체를 반납한다.
}
// 실제 포인터 배열의 메모리는 RawRenderRegistry의 vector가 소유한다. 중복 외부 확보/반납을 하지 않는다.
o::RenderRegistryHooks RawCampaignParticles::RegistryHooks() {
    o::RenderRegistryHooks hooks;hooks.reserve=[](std::uint32_t) { return true; };hooks.releaseArray=[] {};return hooks;
}
// 색 선택/초기화/프레임은 기존 원본 몸체이며 외부 메모리와 장치 경계만 공급한다.
o::FieryTailSystemHooks RawCampaignParticles::FieryHooks() {
    o::FieryTailSystemHooks hooks;
    // 입자 vector와 색 메모리 객체가 실제 확보를 수행한다. 이 경계는 원본 요청 종류를 확인한다.
    hooks.lifetime.reserve=[](std::uint32_t bytes) { if (bytes!=2880 && bytes!=8) throw std::logic_error("Fiery Tail 실제 확보량 오류");return true; };
    hooks.lifetime.createPalette=[] { return 1U; }; // 단일 공유 색 객체의 호스트 토큰이며 색 번호가 아니다.
    hooks.lifetime.buildPalette=[this](std::uint32_t token) {
        if (token!=1) throw std::logic_error("Fiery Tail 공유 색 객체 토큰 오류");
        std::array<std::uint32_t,256> logical{}; // 실제 COL의 RGBX DWORD 입력이다.
        // 예약 바이트는 색 축 계산에 쓰지 않으며 실제256색 RGB만 옮긴다.
        for (std::size_t index=0;index<logical.size();++index) {
            const auto color=source_.Color(static_cast<std::uint8_t>(index));
            logical[index]=std::uint32_t(color.red)|(std::uint32_t(color.green)<<8)|(std::uint32_t(color.blue)<<16);
        }
        const auto built=o::BuildFieryTailPalette(logical);memory_.Assign(built);
        colors_.count=static_cast<std::int32_t>(memory_.Count());colors_.readable=memory_.Snapshot();
    };
    hooks.frame.invalidate=[this](o::FieryTailDirtyRect rect) { Invalidate(rect); };
    hooks.frame.line=[this](o::FieryTailLine line) {
        if (!target_) throw std::logic_error("Fiery Tail 실제 그리기 표면 미연결");
        DrawVfxLine(target_->pixels,target_->pitch,target_->height,target_->clip,{line.x1,line.y1},{line.x2,line.y2},line.color);
    };
    hooks.endpoint=[this](o::Sid sid) {
        const auto raw=core_.pool.Slot(sid);std::uint32_t x=0,y=0;
        // 현재 부모 raw 좌표를 읽으며 최초 발사 위치를 캐시하지 않는다.
        for (std::size_t index=0;index<4;++index) { x|=std::uint32_t(raw[14+index])<<(8*index);y|=std::uint32_t(raw[18+index])<<(8*index); }
        const auto point=SoundToScreen(CurrentView(),std::bit_cast<float>(x),std::bit_cast<float>(y));return std::array<std::int32_t,2>{point.x,point.y};
    };
    hooks.release=[](o::FieryTailRelease) {}; // 실제 입자 저장소/객체는 원본 수명 몸체와 Kernel이 반납한다.
    return hooks;
}
// 지원하지 않는 효과를 빈 성공으로 통과시키지 않는다.
void RawCampaignParticles::Add(std::uint32_t type,o::Sid parent) { RefreshCamera();
    if (type!=11) throw std::logic_error("캠페인 비행 표시 효과 미복원 TYPE"+std::to_string(type));
    static_cast<void>(fiery_.Add(parent));
}
// 실제48BYTE 색 배열과 원본2픽셀 선/dirty를 같은8비트 표면에 연결한다.
o::SmokeSystemHooks RawCampaignParticles::SmokeHooks() {
    o::SmokeSystemHooks hooks;hooks.lifetime.reserve=[](std::uint32_t bytes) { if (bytes!=4800 && bytes!=8) throw std::logic_error("냉각 연기 실제 확보량 오류");return true; }; // vector/공유 색 소유자가 실제 확보한다.
    hooks.lifetime.createPalette=[] { return 3U; }; // 다른 표시와 구별하는 공유 색 객체 토큰이며 색 번호가 아니다.
    hooks.lifetime.buildPalette=[this](std::uint32_t token) { if (token!=3) throw std::logic_error("냉각 연기 공유 색 객체 오류");const auto colors=o::BuildSmokePalette();smokeMemory_.Assign(colors);smokeColors_.count=static_cast<std::int32_t>(smokeMemory_.Count());smokeColors_.readable=smokeMemory_.Snapshot(); };
    hooks.frame.invalidate=[this](o::FieryTailDirtyRect rect) { Invalidate(rect); };
    hooks.frame.line=[this](o::FieryTailLine line) { if (!target_) throw std::logic_error("냉각 연기 실제 그리기 표면 미연결");DrawVfxLine(target_->pixels,target_->pitch,target_->height,target_->clip,{line.x1,line.y1},{line.x2,line.y2},line.color); };
    hooks.release=[](o::SmokeRelease) {}; // 실제 vector/공통 registry와 Kernel이 입자/객체를 반납한다.
    return hooks;
}
//004a8770의 포인트 추출은 같은 실제 Geometry가 수행하며 확보 실패만 원문처럼0을 반환한다.
o::SmokeVisualProcess* RawCampaignParticles::AddCooling(o::Sid parent,std::array<std::int32_t,2> hotspot) { RefreshCamera();
    try { return smoke_->AddCooling(parent,hotspot); }catch (const std::bad_alloc&) { return nullptr; }
}
// 일반 연기는 냉각 wrapper의10회/3간격 후처리 없이 원문 기본 생성자를 사용한다.
o::SmokeVisualProcess* RawCampaignParticles::AddSmoke(const o::SmokeRequest& request) { RefreshCamera();
    try { return smoke_->Add(request); }catch (const std::bad_alloc&) { return nullptr; }
}
// 공유 빔의 계산은 원본 몸체이며 현재 중심/메모리/출력 장치만 실제 클라이언트에 연결한다.
o::LightningSystemHooks RawCampaignParticles::LightningHooks() {
    o::LightningSystemHooks hooks;hooks.lifetime.reserve=[](std::uint32_t bytes) {
        if (bytes!=2880 && bytes!=8 && bytes!=64) throw std::logic_error("빔 실제 확보량 오류");return true;
    };
    hooks.lifetime.createPalette=[] { return 2U; }; // 빔 전용 공유 색 객체 토큰이며 색 번호가 아니다.
    hooks.lifetime.buildPalette=[this](std::uint32_t token) {
        if (token!=2) throw std::logic_error("빔 공유 색 객체 토큰 오류");std::array<std::uint32_t,256> logical{}; // 현재 실제 RGBX 입력이다.
        // 예약 바이트와 무관한 원본256색을 같은 순서로 옮긴다.
        for (std::size_t index=0;index<logical.size();++index) {
            const auto color=source_.Color(static_cast<std::uint8_t>(index));logical[index]=std::uint32_t(color.red)|(std::uint32_t(color.green)<<8)|(std::uint32_t(color.blue)<<16);
        }
        const auto built=o::BuildLightningPalette(logical);lightningMemory_.Assign(built);
    };
    hooks.center=[this](o::Sid sid) { return core_.neighbors.Center(sid); };
    hooks.frame.invalidate=[this](o::LightningDirtyRect rect) { Invalidate(rect); };
    hooks.frame.line=[this](o::LightningLine line) {
        if (!target_) throw std::logic_error("빔 실제 그리기 표면 미연결");DrawVfxLine(target_->pixels,target_->pitch,target_->height,target_->clip,{line.x1,line.y1},{line.x2,line.y2},line.color);
    };
    hooks.frame.sound=[this](float x,float y,const std::string& name) {
        if (!sound_) throw std::logic_error("빔 실제 파일명 위치 음향 미연결");sound_(x,y,name);
    };
    hooks.release=[](o::LightningRelease) {}; // 경로/입자 저장소와 객체는 실제 수명 몸체/Kernel이 반납한다.
    return hooks;
}
// 죽은 표적의 raw 주소 의미와 확보 실패0을 구별하고 실제 생성 성공을 반환한다.
o::LightningCreateResult RawCampaignParticles::AddBeam(o::Sid parent,o::Sid target,std::optional<std::string> sound) { RefreshCamera();
    return o::CreateLightning(core_.pool,parent,target,std::move(sound),[this](o::Sid source,o::Sid victim,std::optional<std::string> name) {
        if (name && !sound_) throw std::logic_error("빔 실제 파일명 음향 소비자 미연결");
        try { return lightning_.Add(source,victim,std::move(name)); }
        catch (const std::bad_alloc&) { return static_cast<o::LightningVisualProcess*>(nullptr); }
    });
}
// 현재viewport와공유색/표시목록을사용하며대체표적SID를만들지않는다.
o::LightningVisualProcess* RawCampaignParticles::AddScreenBolt(o::Sid parent,std::array<std::int32_t,2> from,std::array<std::int32_t,2> to,float life) { RefreshCamera();
    return o::CreateLightningAtScreen(parent,from,to,life,CurrentView().cameraX,CurrentView().cameraY,[this](o::Sid source,std::array<std::int32_t,2> first,std::array<std::int32_t,2> last,float duration,std::string name) {
        if (!sound_) throw std::logic_error("화면빔 실제파일명 음향미연결");try { return lightning_.AddAtScreen(source,first,last,duration,std::move(name)); }catch (const std::bad_alloc&) { return static_cast<o::LightningVisualProcess*>(nullptr); }
    });
}
// 실제 캡처 그림은 원본 준비 몸체가 읽고 현재8비트 장치에 같은 색 번호를 쓴다.
o::ShrapnelSystemHooks RawCampaignParticles::ShrapnelHooks(CampaignShrapnelHooks input) {
    o::ShrapnelSystemHooks hooks;hooks.lifetime=std::move(input.lifetime);hooks.destroyUnpaired=std::move(input.destroyUnpaired);
    hooks.lifetime.reserve=[](std::uint32_t bytes) { if (bytes!=104) throw std::logic_error("파편 실제 객체 확보량 오류");return true; };
    hooks.frame.reserve=[](std::uint32_t bytes) { if (!bytes) throw std::logic_error("파편 실제 저장소 확보량0 오류");return true; }; // 실제 vector가 요청 저장소를 확보한다.
    hooks.frame.release=[](bool) {}; // 실제 이전 입자/작업 복사본은 RawShrapnelFrame의 소유 저장소가 반납한다.
    hooks.frame.invalidate=[this](o::FieryTailDirtyRect rect) { Invalidate(rect); };
    hooks.frame.pixel=[this](o::ShrapnelPixel pixel) {
        if (!target_) throw std::logic_error("파편 실제 픽셀 표면 미연결");const auto& cut=target_->clip;
        if (pixel.x<cut.left || pixel.x>=cut.right || pixel.y<cut.top || pixel.y>=cut.bottom) return;
        if (pixel.x<0 || pixel.x>=target_->pitch || pixel.y<0 || pixel.y>=target_->height) throw std::out_of_range("파편 실제 clip/표면 경계 불일치");
        target_->pixels[static_cast<std::size_t>(pixel.y)*static_cast<std::size_t>(target_->pitch)+static_cast<std::size_t>(pixel.x)]=static_cast<std::uint8_t>(pixel.color);
    };
    hooks.release=[](o::ShrapnelRelease) {}; // 실제 bitmap/입자/객체는 원본 수명 몸체와 Kernel이 반납한다.
    return hooks;
}
// 실패0과 실제 생성 성공만 반환하며 미연결 캡처를 빈 그림으로 대체하지 않는다.
o::ShrapnelVisualProcess* RawCampaignParticles::AddShrapnel(o::Sid source,o::ShrapnelKind kind) {
    if (!shrapnel_) throw std::logic_error("캠페인 실제 파편 세계/캡처 미연결");
    try { return shrapnel_->Add(source,kind); }catch (const std::bad_alloc&) { return nullptr; }
}
// 캡처가 소유한 픽셀을 같은 원본18의 무중력 이동/수명/현재 표면에 연결한다.
o::DissolveSystemHooks RawCampaignParticles::DissolveHooks(const CampaignShrapnelHooks& input) {
    const auto shared=ShrapnelHooks(input);o::DissolveSystemHooks hooks;
    hooks.lifetime.create=input.lifetime.create;hooks.lifetime.pop=input.lifetime.pop;hooks.lifetime.depend=input.lifetime.depend;hooks.lifetime.capture=input.lifetime.capture;hooks.destroyUnpaired=input.destroyUnpaired;
    hooks.lifetime.reserve=[](std::uint32_t bytes) { if (bytes!=120) throw std::logic_error("분해 실제 객체 확보량 오류");return true; };
    hooks.frame=shared.frame;hooks.frame.reserve=[](std::uint32_t) { return true; }; //원본new0도 성공 포인터이며 실제 저장소는vector가 소유한다.
    hooks.release=shared.release;return hooks;
}
// 실제 실패는nullptr이며 캡처/색표 오류를 빈 효과로 무시하지 않는다.
o::DissolveVisualProcess* RawCampaignParticles::AddDissolve(o::Sid source,o::Sid first,o::Sid second,std::int32_t xOriented) {
    if (!dissolve_) throw std::logic_error("캠페인 실제 분해 세계/캡처 미연결");
    try { return dissolve_->Add(source,first,second,xOriented); }catch (const std::bad_alloc&) { return nullptr; }
}
// 원본 게임 시각을 별도 고정 틱이나 벽시각으로 대체하지 않는다.
void RawCampaignParticles::PrepareFrame(double now,std::uint32_t frameNumber,bool weakenedMana) { RefreshCamera();
    PrepareBridgeClock(now,frameNumber);burningSources_.weakenedMana=weakenedMana;
    if (constructionMemory_.Count()) constructionColors_.entries=constructionMemory_.Snapshot();
}
//원문55b4d0/55b4a8은 스캔보다 먼저 고정된다. 준비를 중첩 실행하지 않고 같은 필드에 현재값만 공급한다.
void RawCampaignParticles::PrepareBridgeClock(double now,std::uint32_t frameNumber) { if (!std::isfinite(now)) throw std::invalid_argument("캠페인 입자 게임 시각 오류");frame_.now=now;constructionFrame_.now=now;burningFrame_.now=now;burningFrameNumber_=frameNumber; }
// 카메라가 바뀌면 표시 영역을 함께 다시 그린다. 같은 view 호출도 대기 dirty를 장치에 전달한다.
void RawCampaignParticles::SetView(SoundView view,SurfaceDisplayHooks display) {
    const auto pixels=cameraView_ ? cameraView_->pixels : std::array<std::int32_t,2>{view.cameraX,view.cameraY}; // 현재 소유자와 직전 통지 이력을 구별한다.
    const bool changed=pixels!=notifiedPixels_ || view.left!=view_.left || view.top!=view_.top || view.right!=view_.right || view.bottom!=view_.bottom;
    notifiedPixels_=pixels;
    view_=view;if (cameraView_) { view_.cameraX=0;view_.cameraY=0; }RefreshCamera();display_=std::move(display);
    burningFrame_.viewport={view.left,view.top,view.right,view.bottom};
    if (changed) { pending_=DirtyRegions(view.right,view.bottom);pending_.InvalidateAll(); }FlushDirty();
}
// 원본 현재/이전 영역 요청을 실제 renderer 또는 제한된 대기 표로 보낸다.
void RawCampaignParticles::Invalidate(o::FieryTailDirtyRect rect) {
    if (display_.invalidate) { display_.invalidate({rect.left,rect.top,rect.right,rect.bottom},0);return; }
    pending_.Add({rect.left,rect.top,rect.right,rect.bottom});
}
// 실제 장치가 없을 때는 큐를 지우지 않는다. 장치 연결 후에는 각 원본 요청을 한 번씩 전달한다.
void RawCampaignParticles::FlushDirty() {
    if (!display_.invalidate) return;
    if (pending_.FullRedraw()) display_.invalidate({view_.left,view_.top,view_.right,view_.bottom},0);
    else {
        // 장치가 연결된 뒤에도 원본 변경 표의 요청 순서를 보존한다.
        for (const auto& entry:pending_.Entries()) display_.invalidate({entry.rect.left,entry.rect.top,entry.rect.right,entry.rect.bottom},entry.flags);
    }
    pending_.Clear();
}
// 하나의 원본 수집 결과를 다른 SHP와 같은 전체 정렬에 넣는다. 실제 출력은 dirty 표면이 생긴 뒤 수행한다.
std::vector<RenderSprite> RawCampaignParticles::Sprites(ScreenRect clip) { RefreshCamera();
    std::vector<o::RenderCollectionEntry> entries(rendering_.Slots().size());
    if (entries.size()>static_cast<std::size_t>(std::numeric_limits<std::int32_t>::max())) throw std::length_error("입자 표시 목록 크기 오류");
    const o::RenderWorldRect view{static_cast<float>((static_cast<double>(clip.left)+CurrentView().cameraX)/16),static_cast<float>((static_cast<double>(clip.top)+CurrentView().cameraY)/11),
        static_cast<float>((static_cast<double>(clip.right)+CurrentView().cameraX)/16),static_cast<float>((static_cast<double>(clip.bottom)+CurrentView().cameraY)/11)};
    const auto count=rendering_.Collect(view,entries,static_cast<std::int32_t>(entries.size()));std::vector<RenderSprite> result;
    // 공통 kind3의 실제 부모 x/y+0.001·signed 깊이를 보존하고 여기서 종류별 정렬을 하지 않는다.
    for (std::int32_t index=0;index<count;++index) {
        const auto& entry=entries[static_cast<std::size_t>(index)];const auto* fields=rendering_.Lookup(entry.token);if (!fields) continue;
        const auto bounds=o::RenderProcessRemovalBounds(*fields,frame_.cameraX,frame_.cameraY);RenderSprite sprite;
        sprite.clip=clip;sprite.order={entry.x,entry.y,entry.depth};
        sprite.procedure=RenderProcedure{{bounds[0],bounds[1],bounds[2],bounds[3]},[this,token=entry.token](std::span<std::uint8_t> pixels,int pitch,int height,ScreenRect cut) { Draw(token,pixels,pitch,height,cut); }};
        result.push_back(std::move(sprite));
    }
    return result;
}
// C++ 범위 밖 읽기를 하지 않고 실제 allocator snapshot을 원본 색 조회 span에 공급한다.
void RawCampaignParticles::Draw(std::uint32_t token,std::span<std::uint8_t> pixels,int pitch,int height,ScreenRect clip) { RefreshCamera();
    if (!rendering_.Lookup(token)) return;if (target_) throw std::logic_error("입자 표면 중첩 그리기 오류");
    target_=Target{pixels,pitch,height,clip};
    try { if (memory_.Count()) colors_.readable=memory_.Snapshot();if (lightningMemory_.Count()) streakColors_.readable=lightningMemory_.Snapshot();if (burningMemory_.Count()) burningColors_.readable=burningMemory_.Snapshot();if (smokeMemory_.Count()) smokeColors_.readable=smokeMemory_.Snapshot();if (evilMemory_.Count()) evilColors_.readable=evilMemory_.Snapshot();rendering_.DrawToken(token); }
    catch (...) { target_.reset();throw; }
    target_.reset();
}
// 실제 등록/프로세스 수명 검사용 단일 저장소다.
const o::RenderProcessSystem& RawCampaignParticles::Rendering() const { return rendering_; }
std::int32_t RawCampaignParticles::CollectDrawing(o::RenderWorldRect view,std::span<o::RenderCollectionEntry> output,std::int32_t limit) { RefreshCamera();return rendering_.Collect(view,output,limit); } //같은16/11 배율/현재 목록이며 종류별로 다시 나누지 않는다.
void RawCampaignParticles::DrawEntry(std::uint32_t token,std::span<std::uint8_t> pixels,int pitch,int height,ScreenRect clip) { Draw(token,pixels,pitch,height,clip); } //기존 VFX 잠금/예외 정리를 공유한다.
// 건설 계산은 기존 복원 몸체에 맡기고 실제 캡처/색 할당/화면 장치만 공급한다.
void RawCampaignParticles::ConnectConstruction(std::function<o::ConstructionVisualImage(o::Sid)> capture,std::function<std::int32_t(o::Sid)> maximum) {
    if (construction_ || !capture || !maximum) throw std::invalid_argument("실제 건설 표시 연결 오류");
    o::ConstructionVisualHooks visual; // 원본 Create가 요청하는 저장소/두 색 띠/현재 SHP 경계다.
    visual.reserve=[](std::uint32_t) { return true; }; // 실제 vector와 색 할당이 실패하면 예외로 보고한다.
    visual.createPalette=[] { return 3U; }; // 건설 전용 호스트 토큰이며 팔레트 색 번호와 구별한다.
    visual.gradient=[this](std::uint32_t count,std::array<double,3> from,std::array<double,3> to,double width) {
        std::array<std::uint32_t,256> palette{}; // 현재 원본 RGBX 팔레트다.
        // 실제256색을 원래 순서로 색 띠 계산에 공급한다.
        for (std::size_t index=0;index<palette.size();++index) { const auto rgb=source_.Color(static_cast<std::uint8_t>(index));palette[index]=std::uint32_t(rgb.red)|(std::uint32_t(rgb.green)<<8)|(std::uint32_t(rgb.blue)<<16); }
        constructionGradients_.push_back(o::BuildParticleGradient(palette,from,to,static_cast<std::int32_t>(count),width));
    };
    visual.buildPalette=[this](std::uint32_t token) {
        if (token!=3 || constructionGradients_.size()!=2) throw std::logic_error("건설 실제 공유 색 띠 연결 오류");
        constructionMemory_.Assign(o::MergeParticleGradients(constructionGradients_));constructionColors_={token,static_cast<std::int32_t>(constructionMemory_.Count()),constructionMemory_.Snapshot()};
        constructionGradients_.clear();
    };
    visual.capture=std::move(capture);visual.releaseParticles=[] {}; // 이전 입자 vector는 원본 몸체가 직접 반납한다.
    o::ConstructionFrameHooks frame;frame.maxHitPoints=std::move(maximum); // 같은 실제 보상 최대 HP 조회다.
    frame.invalidate=[this](o::ConstructionFrameRect rect) { Invalidate({rect.left,rect.top,rect.right,rect.bottom}); };
    frame.draw=[this](const o::ConstructionFrameDraw& draw) {
        if (!target_) throw std::logic_error("건설 실제 그리기 표면 미연결");
        const auto& target=*target_; // 이번 Draw 동안만 살아 있는 실제8비트 출력 표면이다.
        // 원본 입력 사각형의 각 행을 현재 dirty clip 안에서만 복사한다.
        for (int row=draw.clip.top;row<draw.clip.bottom;++row) {
            const auto y=static_cast<std::int64_t>(draw.y)+row;if (y<target.clip.top || y>=target.clip.bottom || y<0 || y>=target.height) continue;
            // 255 투명 픽셀은 기존 화면을 보존한다.
            for (int column=draw.clip.left;column<draw.clip.right;++column) {
                const auto x=static_cast<std::int64_t>(draw.x)+column;if (x<target.clip.left || x>=target.clip.right || x<0 || x>=target.pitch) continue;
                const auto color=draw.pixels[static_cast<std::size_t>(row)*draw.pitch+column];if (color!=255) target.pixels[static_cast<std::size_t>(y)*target.pitch+static_cast<std::size_t>(x)]=color;
            }
        }
    };
    construction_=std::make_unique<o::ConstructionVisualSystem>(rendering_,constructionFrame_,constructionColors_,random_,std::move(visual),std::move(frame),[](o::ConstructionRelease) {});
}
// 공통 등록 배열에 실제17 프로세스를 추가한다. 미연결을 빈 효과로 바꾸지 않는다.
o::ConstructionVisualProcess* RawCampaignParticles::AddConstruction(o::Sid parent,bool instant) { RefreshCamera();
    if (!construction_) throw std::logic_error("실제 건설 표시 미연결");return construction_->Add(parent,instant);
}
// 첫 색 표도 원본 gradient/병합 몸체로 만들고 실제 같은 단일 표시 목록을 사용한다.
void RawCampaignParticles::ConnectBurning(std::function<o::ConstructionVisualImage(o::Sid)> capture,std::function<void(std::uint32_t)> stopSound,o::BurningVictimState victim) {
    if (burning_ || !capture || !stopSound) throw std::invalid_argument("실제 Burning 연결 중복/필수 경계 누락");o::BurningSystemHooks hooks;
    hooks.visual.reserve=[](std::uint32_t bytes) { if (bytes!=3600 && bytes!=8) throw std::logic_error("Burning 실제 확보량 오류");return true; }; // 실제 vector/공유 색 객체가 저장소를 소유한다.
    hooks.visual.createPalette=[] { return 4U; }; // 색 번호와 다른 공유 객체 토큰이다.
    hooks.visual.gradient=[this](std::array<double,3> from,std::array<double,3> to,std::uint32_t count,double width) {
        std::array<std::uint32_t,256> logical{}; // 같은 원본 COL RGBX 입력이다.
        for (std::size_t index=0;index<logical.size();++index) { const auto color=source_.Color(static_cast<std::uint8_t>(index));logical[index]=std::uint32_t(color.red)|(std::uint32_t(color.green)<<8)|(std::uint32_t(color.blue)<<16); } // 실제 전체 팔레트 순서를 유지한다.
        burningGradients_.push_back(o::BuildParticleGradient(logical,from,to,static_cast<std::int32_t>(count),width));
    };
    hooks.visual.buildPalette=[this](std::uint32_t token) {
        if (token!=4 || burningGradients_.size()!=1) throw std::logic_error("Burning 실제 첫 색표 연결 오류");burningMemory_.Assign(o::MergeParticleGradients(burningGradients_));burningColors_={static_cast<std::int32_t>(burningMemory_.Count()),burningMemory_.Snapshot()};burningGradients_.clear();
    };
    hooks.frame.capture=std::move(capture);hooks.frame.stopSound=std::move(stopSound);burningFrame_.victim=victim;burningSources_.victim=std::move(victim); //두 상태의 뷰/장치도 같은 Client owner를 가리키며 자체 진단 DWORD를 만들지 않는다.
    hooks.invalidate=[this](o::SquidDisplayRect rect) { Invalidate({rect.left,rect.top,rect.right,rect.bottom}); };
    hooks.clip=[this] { if (!target_) throw std::logic_error("Burning 실제 VFX clip 미연결");const auto& clip=target_->clip;return o::SquidDisplayRect{clip.left,clip.top,clip.right,clip.bottom}; };
    hooks.pixel=[this](std::int32_t x,std::int32_t y,std::uint8_t color) { if (!target_ || x<0 || x>=target_->pitch || y<0 || y>=target_->height) throw std::out_of_range("Burning 실제 표면/좌표 오류");target_->pixels[static_cast<std::size_t>(y)*target_->pitch+x]=color; };
    hooks.release=[](o::BurningRelease) {}; // 실제 버퍼와 객체는 원본 몸체/Kernel이 반납한다.
    burningFrame_.pixelScaleX=renderState_.scaleX;burningFrame_.pixelScaleY=renderState_.scaleY;RefreshCamera();burningFrame_.viewport={view_.left,view_.top,view_.right,view_.bottom};
    burning_=std::make_unique<o::BurningVisualSystem>(rendering_,random_,core_.types,burningVisual_,burningSources_,burningFrame_,burningColors_,burningFrameNumber_,std::move(hooks));
}
// wrapper의new90 실패만 자연0이며 실제 미연결/계산 오류를 숨기지 않는다.
o::BurningVisualProcess* RawCampaignParticles::AddBurning(o::Sid victim,std::uint32_t mode) { RefreshCamera(); if (!burning_) throw std::logic_error("실제 Burning14 캡처/수명 미연결");try { return burning_->Add(victim,mode); }catch (const std::bad_alloc&) { return nullptr; } }

}

namespace netstorm::client { // 실제 전역 owner와 기존 값형 하위 frame입력의 경계를 드러낸다.
void RawCampaignParticles::BindCameraView(const RawCameraViewState& view) { cameraView_=&view;view_.cameraX=0;view_.cameraY=0;RefreshCamera(); }
// 이전 프레임 사본을 공급하지 않고 각 입자가 같은 Client 바람X를 읽게 한다.
void RawCampaignParticles::BindWind(const float& current) {
    if (burningFrame_.sharedWind && burningFrame_.sharedWind!=&current) throw std::invalid_argument("연소 바람의 다른 owner 중복 연결");burningFrame_.sharedWind=&current;
}
// 현재 연소 처리기가 같은 장기 옵션을 읽고 Frame 인자 사본으로 대여를 교체하지 않게 한다.
void RawCampaignParticles::BindWeakenedMana(const bool& current) {
    if (burningSources_.sharedWeakenedMana && burningSources_.sharedWeakenedMana!=&current) throw std::invalid_argument("연소 HP의 약화 전역 중복 다른 주소 연결");burningSources_.sharedWeakenedMana=&current;
}
void RawCampaignParticles::BindHitPointTypes(const o::RawGameAuxState& current) { // 입자/Host보다 오래 사는 실제 게임 보조 owner만 연결한다.
    if ((burningSources_.sharedManaType && burningSources_.sharedManaType!=&current.PriestType()) || (burningSources_.sharedDaisType && burningSources_.sharedDaisType!=&current.DaisType())) throw std::invalid_argument("연소점 HP의 현재 TYPE owner 재연결 오류");
    burningSources_.sharedManaType=&current.PriestType();burningSources_.sharedDaisType=&current.DaisType();
}
SoundView RawCampaignParticles::CurrentView() const { auto view=view_;if (cameraView_) { view.cameraX=cameraView_->pixels[0];view.cameraY=cameraView_->pixels[1]; }return view; }
void RawCampaignParticles::RefreshCamera() { const auto view=CurrentView();frame_.cameraX=cameraView_ ? std::bit_cast<float>(cameraView_->pixelFloatBits[0]) : static_cast<float>(view.cameraX);frame_.cameraY=cameraView_ ? std::bit_cast<float>(cameraView_->pixelFloatBits[1]) : static_cast<float>(view.cameraY);constructionFrame_.cameraX=burningFrame_.cameraX=frame_.cameraX;constructionFrame_.cameraY=burningFrame_.cameraY=frame_.cameraY; }
}
