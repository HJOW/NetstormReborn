// 기존 전투 시작이나 ACK를 합성하지 않고 살아 있는 LAN의 마지막 의식 구간만 준비한다.
#include "app/DaisSacrificeProbe.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/RawCampaignSession.h"
#include "client/RawSurfaceWorld.h"
#include "o/RawSquidFinder.h"
#include "platform/Utf8Path.h" //  실제 UTF-8 경로를 기존 OS 경계로 변환한다.
#include <bit>
#include <cstdlib>
#include <filesystem>
#include <stdexcept>

namespace netstorm::app { // 소유 격리 프로필의 실제 Native 두 참가자만 허용한다.
namespace { // 원문 폭의 현재 Player/좌표 읽기와 격리 경계만 검사한다.
std::uint32_t Read(std::span<const std::uint8_t> bytes,std::size_t at,std::size_t width=4) { if (at>bytes.size() || width>bytes.size()-at) throw std::out_of_range("희생 준비의 현재 물리 범위");std::uint32_t value{};for (std::size_t i=0;i<width;++i) value|=std::uint32_t(bytes[at+i])<<(8*i);return value; } // 필요한 실제 BYTE만 조립한다.
// 격리한 NETSTORM_USER_DATA 프로필에서 실행 중인지 검사하고 아니면 예외를 던져 사용자 저장을 보호한다.
void RequireEvidenceProfile() {
    const auto text=std::getenv("NETSTORM_USER_DATA");if (!text || !*text) throw std::logic_error("희생 준비에는 격리 NETSTORM_USER_DATA가 필요합니다");const auto root=(std::filesystem::path(__FILE__).parent_path().parent_path().parent_path().parent_path()/"extracted").lexically_normal();const auto profile=std::filesystem::absolute(platform::PathFromUtf8(text)).lexically_normal();const auto relative=profile.lexically_relative(root);
    if (relative.empty() || relative.is_absolute() || *relative.begin()=="..") throw std::logic_error("희생 준비는 이 작업 루트 extracted 내부 프로필만 허용합니다");
} // 실제 사용자 저장 폴더와 배포본의 일반 실행에서는 준비 작업을 거부한다.
}
// 살아 있는 LAN 주최 전투에서 조건을 검사한 뒤 다른 참가자를 대상으로 희생 의식 직전 상태를 만든다.
std::string PrepareLanRankSacrifice(client::Client& client) {
    RequireEvidenceProfile();const auto game=client.GameplayGlobals();auto& session=game->RequireSession();const auto pin=game->PinCurrentRuntime(session);const auto state=client.LocalStateGlobals()->State();auto core=session.Core();
    if (!game->Server() || !game->Boss() || game->world.missionPost || !core.ownerMode.battle || core.ownerMode.challenge || state.phase[0]!=14) throw std::logic_error("희생 준비는 설치를 마친 실제 LAN 주최 전투14에서만 허용합니다");
    const auto login=session.LoginStartReport();if (login.find("\t0.000000\t1\t")==std::string::npos) throw std::logic_error("희생 준비 전에 실제 시작 타이머 완료가 필요합니다");const auto players=session.PlayerRecords();const auto local=session.LocalOwner();std::uint32_t victim{},others{};
    for (std::uint32_t owner=1;owner<9;++owner) { if (owner!=local && Read(players,owner*180+0x2c) && (Read(players,owner*180+0x50)&1U)) { victim=owner;++others; } } // 실제 다른 로그인 참가자 하나만 선택한다.
    if (others!=1 || !victim) throw std::logic_error("희생 준비에는 실제 로그인한 상대가 정확히 한 명이어야 합니다");const auto priest=session.FindPriestParticipation(victim);if (!priest || priest>=core.pool.Capacity() || priest>65535) throw std::logic_error("희생 준비의 실제 상대 사제가 없습니다");const o::Sid original{static_cast<std::uint16_t>(priest)};const auto word=Read(core.pool.Slot(original),12,2);
    std::int32_t px{},py{};const auto limit=game->WorldCells();
    for (std::int32_t y=8;y<limit-8 && !px;y+=8) { for (std::int32_t x=8;x<limit-8;++x) { o::RawSquidFinder finder(core.pool,core.hash,core.types);if (!finder.Begin({x-3,y-3,x+3,y+3}).value) { px=x;py=y;break; } } } // 기존 객체를 덮지 않는 빈 시험 구역만 찾는다.
    if (!px) throw std::logic_error("희생 준비의 빈 구역을 찾지 못했습니다");auto& world=session.World();const auto dais=world.Create(165,0);core.owner.Set(dais,local);world.Pop(dais,static_cast<float>(px),static_cast<float>(py),0);
    const auto altar=world.Find(static_cast<float>(px),static_cast<float>(py),164);if (!altar.value) throw std::logic_error("다이스 최초 Pop이 생성한 실제 제단이 없습니다"); // 최초 Pop의 원래 자동 제단을 사용한다. 별도 중복 제단은 만들지 않는다.
    const auto captured=session.CreateContained(dais,158,word,0,0,0);const auto reward=session.CreateContained(dais,93,0,4,0,0); // 실제 서버 Form6·부착/부모 알림과 원문 보상 선택 상태를 사용한다.
    if (!world.Destroy(original,8)) throw std::logic_error("희생 준비의 기존 사제 반납 실패");const auto altarRun=core.frames[164].Run('M'),daisRun=core.frames[165].Run('K');if (!altarRun.count || !daisRun.count) throw std::logic_error("희생 준비의 실제 제단M/다이스K 프레임 누락");core.frame.Set(altar,altarRun.first,0);core.frame.Set(dais,daisRun.first,0); // 이미 포획된 상태의 최종 삭제 직전 프레임을 준비하며 피해/공격은 실행하지 않는다.
    const auto process=core.processes.AddSharedRegular(altar,24,0.12F);if (!process) throw std::logic_error("희생 준비의 실제 공유Regular24 확보 실패");
    auto& transmission=game->GameAux()->SquidTransmission();auto synchronization=transmission;synchronization.clientSidAllowed=1;const auto size=core.processes.WriteFormPacket(process->Form(),1,transmission.buffer,synchronization);if (size!=28) throw std::logic_error("희생 준비의 실제 SharedRegular28BYTE 작성 실패");world.Storage()->BroadcastProcessForm(size); // 준비한 현존 예약을 원래 재동기화 문맥의 사본과7eh writer/Native 방송으로 전달한다. 전역 허용 모드는 변경하지 않는다.
    return "test_dais_prepared\t"+std::to_string(local)+'\t'+std::to_string(victim)+'\t'+std::to_string(dais.value)+'\t'+std::to_string(altar.value)+'\t'+std::to_string(captured.value)+'\t'+std::to_string(reward.value)+'\t'+std::to_string(word)+'\t'+std::to_string(Read(core.pool.Slot(altar),12,2))+'\t'+std::to_string(players[local*180+0x70])+"\n";
}
// 전투 중인 내 사제 둘레 3칸 안에 빈 자리를 찾아 제단을 놓고, active면 의식 2단계 프레임, 아니면 첫 프레임으로 바꾼다. 두 번째 호출부터는 같은 제단을 쓴다.
std::string SetLanRitualMusicScene(client::Client& client,bool active) {
    RequireEvidenceProfile();const auto game=client.GameplayGlobals();auto& session=game->RequireSession();const auto pin=game->PinCurrentRuntime(session);auto core=session.Core();
    if (!game->Boss() || !core.ownerMode.battle || core.ownerMode.challenge) throw std::logic_error("의식 음악 준비는 실제 LAN 주최 전투에서만 허용합니다");
    const auto local=session.LocalOwner(),own=session.FindPriestParticipation(local);if (!own || own>=core.pool.Capacity()) throw std::logic_error("의식 음악 준비의 실제 내 사제가 없습니다");
    const auto raw=core.pool.Slot(o::Sid{static_cast<std::uint16_t>(own)});const auto cx=static_cast<std::int32_t>(std::bit_cast<float>(Read(raw,14))),cy=static_cast<std::int32_t>(std::bit_cast<float>(Read(raw,18)));
    o::RawSquidFinder finder(core.pool,core.hash,core.types);o::Sid dais{};
    for (auto sid=finder.Begin({cx-3,cy-3,cx+3,cy+3},1);sid.value && !dais.value;sid=finder.Next()) if (core.pool.Slot(sid)[10]==165) dais=sid; // 앞서 놓은 제단이다.
    if (!dais.value) {
        std::int32_t px{},py{}; // 사제에서 가까운 칸부터 다른 건물·유닛과 겹치지 않는 자리다.
        for (std::int32_t step=0;step<49 && !px;++step) { const auto x=cx+step%7-3,y=cy+step/7-3;auto found=finder.Begin({x-1,y-1,x+1,y+1},1);while (found.value==own) found=finder.Next();if (!found.value) { px=x;py=y; } } // 사제 자신은 겹쳐도 된다.
        if (!px) throw std::logic_error("의식 음악 준비의 빈 자리를 찾지 못했습니다");auto& world=session.World();dais=world.Create(165,0);core.owner.Set(dais,local);world.Pop(dais,static_cast<float>(px),static_cast<float>(py),0);
    }
    core.frame.Set(dais,active ? 25 : 3,0); // 바칠 사제 하나짜리 제단은 3번 프레임에서 시작해 11프레임마다 한 단계씩 나아간다.
    return "test_ritual_music\t"+std::to_string(active)+'\t'+std::to_string(own)+'\t'+std::to_string(dais.value)+"\n";
}
}
