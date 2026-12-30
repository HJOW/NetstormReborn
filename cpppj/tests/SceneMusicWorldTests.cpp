// 장면 음악이 곡을 고를 때 묻는 두 월드 조회(희생 의식 중, 메타 대기실)와 그 결과로 곡이 이어지는지를 확인한다. 창·음향 장치는 열지 않는다.
#include "OriginalInputs.h"
#include "TestSupport.h"
#include "client/ClientChallengeGlobals.h"
#include "client/GameAssets.h"
#include "client/RawSurfaceWorld.h"
#include "client/SceneMusicWorld.h"
#include "client/SoundSceneMusic.h"
#include "o/BaseFile.h"
#include "o/RawPlayerWorld.h"
#include <bit>
#include <cstdlib>
#include <fstream>
#include <memory>
#include <string>
#include <vector>

// 이 파일 안에서만 쓰는 도우미다: Split, Unsigned, Put, Get.
namespace {
using namespace netstorm::client;
using namespace netstorm::o;
// 구분자로 나눈 칸 목록이다.
std::vector<std::string> Split(const std::string& text,char mark) { std::vector<std::string> result(1);for (const char byte:text) if (byte==mark) result.emplace_back();else result.back()+=byte;return result; } // 글자를 차례로 현재 칸에 붙인다.
std::uint32_t Unsigned(const std::string& text) { return static_cast<std::uint32_t>(std::strtoull(text.c_str(),nullptr,10)); } // 부호 없는 십진수다.
// 비정렬 DWORD를 little endian으로 쓰고 읽는다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value) { for (std::size_t index=0;index<4;++index) bytes[at+index]=static_cast<std::uint8_t>(value>>(index*8U)); } // 낮은 바이트부터 쓴다.
std::uint32_t Get(std::span<const std::uint8_t> bytes,std::size_t at) { std::uint32_t value=0;for (std::size_t index=0;index<4;++index) value|=static_cast<std::uint32_t>(bytes[at+index])<<(index*8U);return value; } // 낮은 바이트부터 합친다.
}

// 원본 두 함수의 관측 984행과 반환값·하위 호출 순서·프레임·메타 기록 교체가 같다. dotnetpj가 쓰는 것과 같은 자료다.
TEST_CASE(SceneMusicWorld_Matches984OriginalObservations) {
    std::ifstream input(NETSTORM_SCENE_WORLD_FIXTURE);CHECK(input.good());std::string line;int rows=0,wrong=0;
    SidPool pool(OriginalEdition::Patch1078,24000,false);const auto priestSid=pool.Allocate(2),altarSid=pool.Allocate(2);CHECK(priestSid.value==5 && altarSid.value==6);
    while (std::getline(input,line)) { // 관측 한 행마다 새 입력으로 판정을 한 번 부른다.
        if (line.empty() || line[0]=='#') continue;if (line.back()=='\r') line.pop_back();
        const auto row=Split(line,'\t'),values=Split(row.at(2),',');const auto owner=Unsigned(values.at(0)),priest=Unsigned(values.at(1)),altar=Unsigned(values.at(2)),count=Unsigned(values.at(4)),mutate=Unsigned(values.at(5)),known=Unsigned(values.at(7));
        for (const auto sid:{priestSid,altarSid}) { auto raw=pool.AllocatedBytes(sid);std::fill(raw.begin(),raw.end(),std::uint8_t{}); } // 앞 행의 바이트를 지운다.
        Put(pool.AllocatedBytes(priestSid),14,0x42210000U);Put(pool.AllocatedBytes(priestSid),18,0x42250000U);Put(pool.AllocatedBytes(altarSid),36,static_cast<std::uint32_t>(std::strtoll(values.at(3).c_str(),nullptr,10)));
        ClientChallengeGlobals challenge;CHECK(challenge.Prepare([] {}));const auto first=challenge.Current();const bool waiting=row.at(1)=="waiting";Put(challenge.Participant(waiting ? owner : 0),0xa4,Unsigned(values.at(8)));
        std::string events;const auto note=[&events](std::string text) { events+=(events.empty() ? "" : "|")+text; };bool result=false;
        if (waiting) result=SceneWaitingRoom(Unsigned(values.at(6))!=0,known,[&] { note("local");if (mutate) { challenge.Current()=0;static_cast<void>(challenge.Prepare([] {}));Put(challenge.Participant(owner),0xa4,0x80000000U); }return owner; },challenge);
        else {
            SceneMusicWorldHooks hooks;hooks.priest=[&](auto player) { note("priest:"+std::to_string(player));return priest; };
            hooks.altar=[&](float x,float y) { note("altar:"+std::to_string(std::bit_cast<std::uint32_t>(x))+","+std::to_string(std::bit_cast<std::uint32_t>(y))+",3,4194304");return Sid{static_cast<std::uint16_t>(altar)}; };
            hooks.count=[&](Sid sid) { note("count:"+std::to_string(0x16000000U+sid.value*50U));if (mutate) Put(pool.AllocatedBytes(sid),36,0);return count; };
            result=SceneSacrificing(pool,owner,hooks);
        }
        if (result!=(Unsigned(row.at(3))!=0) || (events.empty() ? "-" : events)!=row.at(4) || Get(pool.Slot(altarSid),36)!=Unsigned(row.at(5)) || (challenge.Current()==first ? "A" : "B")!=row.at(6)) { if (++wrong<4) std::fprintf(stderr,"%s\n",line.c_str()); }
        ++rows;
    }
    CHECK(rows==984 && wrong==0);
}
// 실제 자산의 저장소에서 사제 3칸 안의 제단만 찾고, 의식 프레임에 들어섰을 때만 참이다. 죽은 사제·다른 소유자·먼 제단은 거짓이다.
TEST_CASE(SceneMusicWorld_ReadsTheRealStorage) {
    BaseFileSystem files(::netstorm::test::PatchRoot());files.RegisterArchives();GameAssets assets(files,OriginalEdition::Patch1078);const auto storage=MakeRawSurfaceStorage(assets);
    constexpr std::uint8_t kPriest=158,kDais=165;CHECK(storage->types[kDais].flags2&0x400000U);
    const auto priest=storage->pool.Allocate(1),dais=storage->pool.Allocate(1);CHECK(!SceneSacrificing(*storage,1));
    const auto place=[&](Sid sid,std::uint8_t type,float x,float y,int level) { auto raw=storage->pool.AllocatedBytes(sid);std::fill(raw.begin(),raw.end(),std::uint8_t{});raw[10]=type;Put(raw,14,std::bit_cast<std::uint32_t>(x));Put(raw,18,std::bit_cast<std::uint32_t>(y));storage->hash.Bucket(level,x,y)=sid.value; }; // 슬롯을 비우고 종류와 좌표만 정해 공간 해시에 올린다.
    place(priest,kPriest,40.25F,41.25F,1);storage->pool.AllocatedBytes(priest)[34]=1;storage->sidLists.priests.entries.resize(std::max<std::size_t>(storage->sidLists.priests.entries.size(),1));storage->sidLists.priests.entries[0]=priest.value;storage->sidLists.priests.count=1;
    CHECK(!SceneSacrificing(*storage,1)); // 사제만 있다.
    place(dais,kDais,44.5F,43.5F,2);Put(storage->pool.AllocatedBytes(dais),0,0x507950U);bool idle=false,active=false;
    for (std::uint32_t frame=0;frame<74;++frame) { Put(storage->pool.AllocatedBytes(dais),36,frame);const bool now=SceneSacrificing(*storage,1);idle=idle || !now;active=active || now;CHECK(!SceneSacrificing(*storage,2)); } // 의식 전후의 프레임을 모두 넣어 본다.
    CHECK(idle && active);
    std::uint32_t during=0;while (Put(storage->pool.AllocatedBytes(dais),36,during),!SceneSacrificing(*storage,1)) ++during; // 의식 중인 첫 프레임을 찾는다.
    storage->pool.AllocatedBytes(priest)[11]=2;CHECK(!SceneSacrificing(*storage,1));storage->pool.AllocatedBytes(priest)[11]=0;CHECK(SceneSacrificing(*storage,1));
    storage->hash.Bucket(2,44.5F,43.5F)=0;Put(storage->pool.AllocatedBytes(dais),14,std::bit_cast<std::uint32_t>(60.5F));storage->hash.Bucket(2,60.5F,43.5F)=dais.value;CHECK(!SceneSacrificing(*storage,1)); // 제단이 멀다.
}
// 메타 기록이 아직 없으면 예외 없이 거짓이다. 자리를 잡은 뒤에만 참이다.
TEST_CASE(SceneMusicWorld_WaitingRoomNeedsASeat) {
    ClientChallengeGlobals challenge;PlayerWorldState player;player.playerKnown=1;player.battleOwner=3;CHECK(!SceneWaitingRoom(true,player,challenge));
    CHECK(challenge.Prepare([] {}));CHECK(!SceneWaitingRoom(true,player,challenge));Put(challenge.Participant(3),0xa4,7);CHECK(SceneWaitingRoom(true,player,challenge) && !SceneWaitingRoom(false,player,challenge));player.playerKnown=0;CHECK(!SceneWaitingRoom(true,player,challenge));
}
// 의식이 이어지는 동안은 곡 기한이 지나도 희생 곡이 그대로고, 끝나면 다음 원소 곡으로 넘어간다. 대기실 곡도 자리를 떠나면 메뉴 곡으로 돌아간다.
TEST_CASE(SceneMusicWorld_MusicLastsAsLongAsTheScene) {
    SceneMusicState state;GameRandom random{1U};double wall=0;std::string name="wind22.mus";bool sacrifice=true,waiting=true;std::uint32_t asked=0,battle=1;
    SceneMusicHooks hooks;hooks.wallSeconds=[&] { return wall; };hooks.currentName=[&] { return std::string_view(name); };hooks.select=[&](std::string_view next) { name=next; };hooks.duration=[] { return 140.0; };
    hooks.sacrificing=[](std::uint32_t) { return false; };hooks.waitingRoom=[] { return false; };hooks.refresh=[] {};hooks.ascendancyPalette=[] { return false; };hooks.loadPalette=[](std::string_view) {};hooks.thunderFlash=[] {};hooks.weatherSound=[](std::string_view) {};
    SceneMusic music(state,random,hooks);state.currentBattle=[&] { return battle; };state.currentPlayersReady=[] { return 1U; };state.currentLocalPlayer=[] { return 4U; };state.currentSacrificing=[&](std::uint32_t player) { asked=player;return sacrifice; };state.currentWaitingRoom=[&] { return waiting; };
    music.Request("sacrifice.mus");CHECK(name=="sacrifice.mus" && state.songEnd==140);
    for (wall=100;wall<400;wall+=0.5) { music.Frame();CHECK(name=="sacrifice.mus"); } // 곡 하나의 길이를 훨씬 넘긴다.
    CHECK(asked==4);sacrifice=false;music.Frame();CHECK(name!="sacrifice.mus" && name!="ser22.mus" && state.songEnd==wall+140);
    battle=0;music.Request("anticipation.mus");const double began=wall;while (wall<began+300) { wall+=0.5;music.Frame();CHECK(name=="anticipation.mus"); } // 대기하는 동안이다.
    waiting=false;music.Frame();CHECK(name=="ser22.mus");
}
