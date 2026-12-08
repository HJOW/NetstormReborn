// 장기 Host.RunRegular가 실제 현재 VT의 의식 4VT(룬·제단·보호막·다이스)와 신전 4VT를 선택하는 공개 관측이다. (2026-12-08 WB04-E1830)
#define main AssetDeletionProbeMain
#include "asset-deletion-probe.cpp"
#undef main
#include "client/GameAssets.h"
#include "o/RawPathAnimation.h"

namespace {
// 관측 입력으로 슬롯/전역에 미리 쓰는 값이다. kind: b=BYTE, w=WORD, d=DWORD(슬롯 오프셋), a=현재 권한(boss),
// f=포함 Form(TYPE=at, 원래 owner WORD=value, 제단 포획 사제), e=다이스 자산(프레임=at, owner 모드=value 0없음/1같은/2다른),
// g=사제 자산(값 0없음/1있음, 보호막 탐색용), l=동맹[idx]=값(at=원래owner+소유자*9), m=ownerMode.fort(값), n=links.mission(값).
struct Poke { char kind; std::uint32_t at; std::uint32_t value; };

std::string PokeText(const std::vector<Poke>& pokes) {
    if (pokes.empty()) return "-";
    std::string text;
    for (const auto& poke : pokes) { if (!text.empty()) text += ';'; text += poke.kind; if (poke.kind!='a' && poke.kind!='g' && poke.kind!='m' && poke.kind!='n') text += std::to_string(poke.at); text += '='; text += std::to_string(poke.value); }
    return text;
}

// 같은 장면의 슬롯/권한/표면/목록에 입력을 그대로 적용한다. 다이스·사제 자산과 포함 Form은 부착 뒤에 만든다.
void Apply(DeletionProbeScene& s, o::Sid sid, const std::vector<Poke>& pokes) {
    for (const auto& poke : pokes) {
        if (poke.kind=='b' || poke.kind=='w' || poke.kind=='d' || poke.kind=='a') {
            auto raw = s.storage->pool.AllocatedBytes(sid);
            if (poke.kind=='b') raw[poke.at] = static_cast<std::uint8_t>(poke.value);
            else if (poke.kind=='w') { raw[poke.at]=static_cast<std::uint8_t>(poke.value); raw[poke.at+1]=static_cast<std::uint8_t>(poke.value>>8); }
            else if (poke.kind=='d') Put(raw, poke.at, poke.value);
            else s.gameplay->Authority()->boss = poke.value!=0;
            continue;
        }
        if (poke.kind=='f') {
            const auto form = s.storage->pool.Allocate(2);
            auto bytes = s.storage->pool.AllocatedBytes(form);
            std::fill(bytes.begin(), bytes.end(), std::uint8_t{0});
            bytes[10]=6; bytes[11]=4;
            Put16(bytes, 12, static_cast<std::uint16_t>(poke.value));
            Put16(bytes, 18, static_cast<std::uint16_t>(poke.at));
            Put16(bytes, 4, static_cast<std::uint16_t>(s.storage->pool.Slot(sid)[6]|(s.storage->pool.Slot(sid)[7]<<8)));
            Put16(s.storage->pool.AllocatedBytes(sid), 6, form.value);
            continue;
        }
        if (poke.kind=='e') {
            if (poke.value==0) continue;
            const auto parentOwner = s.storage->pool.Slot(sid)[34];
            const auto owner = poke.value==1 ? parentOwner : (parentOwner==1 ? 2 : 1);
            const auto dais = s.storage->pool.Allocate(2);
            auto rawDais = s.storage->pool.AllocatedBytes(dais);
            std::fill(rawDais.begin(), rawDais.end(), std::uint8_t{0});
            Put(rawDais, 0, 0x507950U);
            rawDais[10] = static_cast<std::uint8_t>(s.storage->GameAux()->DaisType());
            Put(rawDais, 14, 0x42c80000U);
            Put(rawDais, 18, 0x42c80000U);
            rawDais[34] = owner;
            Put(rawDais, 36, poke.at);
            s.storage->PopAsset(dais, 100.0f, 100.0f, 0);
            continue;
        }
        if (poke.kind=='g') {
            if (poke.value==0) continue;
            const auto priest = s.storage->pool.Allocate(2);
            auto rawPriest = s.storage->pool.AllocatedBytes(priest);
            std::fill(rawPriest.begin(), rawPriest.end(), std::uint8_t{0});
            rawPriest[10] = static_cast<std::uint8_t>(s.storage->GameAux()->PriestType());
            Put(rawPriest, 14, 0x42c80000U);
            Put(rawPriest, 18, 0x42c80000U);
            rawPriest[34] = s.storage->pool.Slot(sid)[34];
            s.storage->PopAsset(priest, 100.0f, 100.0f, 0);
            continue;
        }
        if (poke.kind=='l') {
            s.players->Alliances()[poke.at % 81] = poke.value;
            continue;
        }
        if (poke.kind=='m') {
            s.storage->ownerMode.fort = poke.value!=0;
            continue;
        }
        if (poke.kind=='n') {
            s.storage->links.mission = poke.value!=0;
            continue;
        }
        throw std::runtime_error("unknown poke");
    }
}

// 실행 사건과 인접 사건의 살아 있는 Regular, 현재 슬롯, 공통 깊이, 남은 SID, Kernel 개수, 같은 게임 난수의 다음 값을 문자열로 만든다.
std::string StateAll(DeletionProbeScene& s, o::Sid parent, std::uint32_t event) {
    std::ostringstream out;
    std::vector<std::uint32_t> events{event};
    for (const auto number:{0U,1U,2U,3U}) if (number!=event) events.push_back(number);
    for (const auto number:events) {
        o::RegularProcess* current{};
        const auto failure=Capture([&] { current=s.storage->Processes().Host().FindEvent(parent,number); });
        out<<number<<'='<<(failure.empty()?(current?1:0):-1);
        if (!failure.empty()) out<<','<<Hex(failure);
        else if (current) out<<','<<std::bit_cast<std::uint32_t>(current->Payload())<<','<<current->Count()<<','<<std::bit_cast<std::uint64_t>(current->Time());
        out<<'|';
    }
    out<<Hex(s.storage->pool.Slot(parent))<<':'<<s.storage->BaseDestroy().PreDepth()<<','<<s.storage->BaseDestroy().PostDepth()<<':'<<s.storage->pool.FreeCount()<<':'<<s.storage->Processes().Kernel().Size()<<':'<<s.random->Game().Next(65536);
    return out.str();
}

// 같은 현재 장치 묶음의 선택 입력이다. ritual: 0=미결합, 1=정상, 2=pin 없음, 3=pin 빈 값, 4=본문 없음. flare: 0/1.
// vdev: 0/1. vortex: 0=미결합, 1=정상, 2=pin 없음, 3=pin 빈 값, 4=본문 없음.
struct Bind { int ritual{1}; int flare{1}; int vdev{1}; int vortex{1}; };

// 새 장면에서 현재 VT의 부모를 만들어 같은 공개 RunFrame을 한 번 실행하고 한 행을 출력한다.
void Run(c::GameAssets& assets, std::string_view mode, std::uint32_t table, std::uint32_t event, std::uint32_t count, std::uint32_t payloadBits, const std::vector<Poke>& pokes, Bind bind={}) {
    DeletionProbeScene s(assets);
    const auto bits=[](float value) { return std::to_string(std::bit_cast<std::uint32_t>(value)); };
    auto ritual=std::make_shared<c::RawSurfaceRitualBindings>();
    if (bind.ritual!=4) {
        ritual->progress=[&s](auto sid) { s.trace+="prog:"+std::to_string(sid.value)+";"; };
        ritual->release=[&s](auto sid) { s.trace+="rel:"+std::to_string(sid.value)+";"; };
        ritual->removeAnimation=[&s](auto sid) { s.trace+="remAnim:"+std::to_string(sid.value)+";"; };
        ritual->escapeFrame=[&s](auto sid, auto number) { s.trace+="esc:"+std::to_string(sid.value)+":"+std::to_string(number)+";"; };
        ritual->sacrificeAdvance=[&s](auto sid) -> float { s.trace+="sacAdv:"+std::to_string(sid.value)+";"; return 0.5f; };
        ritual->ritual=[&s](auto sid) { s.trace+="rit:"+std::to_string(sid.value)+";"; };
    }
    if (bind.ritual==1 || bind.ritual==4) ritual->pin=[] { return std::shared_ptr<void>(std::make_shared<int>(1)); };
    if (bind.ritual==3) ritual->pin=[] { return std::shared_ptr<void>{}; };
    if (bind.ritual!=0) s.storage->BindRitualRuntime(ritual);
    if (bind.vdev) {
        c::RawSurfaceVortexDevices devices;
        devices.ascend=[&s](auto sid, auto times) -> bool { s.trace+="asc:"+std::to_string(sid.value)+":"+std::to_string(times)+";"; return (times & 1U)==0; };
        devices.foreignIslands=[&s](auto owner) -> std::uint32_t { s.trace+="foreign:"+std::to_string(owner)+";"; return 2; };
        devices.islandNumber=[&s](auto x, auto y) -> std::uint32_t { s.trace+="island:"+std::to_string(std::bit_cast<std::uint32_t>(x))+":"+std::to_string(std::bit_cast<std::uint32_t>(y))+";"; return 3; };
        s.storage->BindVortexDevices(std::move(devices));
    }
    auto vortex=std::make_shared<c::RawSurfaceVortexBindings>();
    if (bind.vortex!=4) {
        vortex->leavingNotice=[&s](auto owner) { s.trace+="leaveNotice:"+std::to_string(owner)+";"; };
        vortex->leave=[&s](auto sid, auto island) { s.trace+="leave:"+std::to_string(sid.value)+":"+std::to_string(island)+";"; };
        vortex->descend=[&s](auto x, auto y) { s.trace+="descend:"+std::to_string(std::bit_cast<std::uint32_t>(x))+":"+std::to_string(std::bit_cast<std::uint32_t>(y))+";"; };
    }
    if (bind.vortex==1 || bind.vortex==4) vortex->pin=[] { return std::shared_ptr<void>(std::make_shared<int>(1)); };
    if (bind.vortex==3) vortex->pin=[] { return std::shared_ptr<void>{}; };
    if (bind.vortex!=0) s.storage->BindVortexRuntime(vortex);
    if (bind.flare) {
        c::RawSurfaceFlareDevices devices;
        devices.suppression=std::make_shared<double>(0.0);
        devices.sound=[&s,bits](float x, float y, std::string_view name, std::uint32_t flags) { s.trace+="flareSnd:"+bits(x)+","+bits(y)+","+std::string(name)+","+std::to_string(flags)+";"; };
        s.storage->BindFlareDevices(std::move(devices));
    }
    const auto sid=s.storage->pool.Allocate(2);
    auto raw=s.storage->pool.AllocatedBytes(sid);
    std::fill(raw.begin(),raw.end(),std::uint8_t{0});
    Put(raw,0,table);raw[10]=s.TypeForVtable(table);Put(raw,14,0x42c80000U);Put(raw,18,0x42c80000U);
    s.storage->types[raw[10]].flags2|=0x404200U;
    auto* process=s.storage->Processes().Host().AddRegular(sid,event,std::bit_cast<float>(payloadBits));
    if (!process) throw std::runtime_error("regular allocation failed: "+std::string(mode)+" "+std::to_string(table));
    process->SetInitialCount(count);
    Apply(s,sid,pokes);
    s.trace.clear();
    const auto error=Capture([&] { process->RunFrame(); });
    const bool isRitual = table==0x5075d8U || table==0x5076b8U || table==0x507770U || table==0x507950U;
    std::string bindText = isRitual ? (std::to_string(bind.ritual)+std::to_string(bind.flare)) : (std::to_string(bind.vdev)+std::to_string(bind.vortex));
    std::cout<<mode<<'\t'<<table<<'\t'<<payloadBits<<'\t'<<event<<'\t'<<count<<'\t'<<PokeText(pokes)<<'\t'<<bindText<<'\t'<<Hex(error)<<'\t'<<Hex(s.trace)<<'\t'<<StateAll(s,sid,event)<<'\n';
}

// 현재 TYPE의 글자 구간 방향을 읽어 want와 같은(avoid면 다른) 첫 프레임을 찾는다(없으면 -1).
std::int32_t FindDirection(c::GameAssets& assets, std::uint32_t table, int want, bool avoid = false) {
    DeletionProbeScene s(assets);
    const auto type=s.TypeForVtable(table);
    const auto& frames=s.storage->frames[type];
    for (std::uint32_t f=0; f<400; ++f) {
        try {
            const auto dir=o::RawPathAnimation::Direction(frames, static_cast<std::int32_t>(f));
            if ((!avoid && dir==want) || (avoid && dir!=want)) return static_cast<std::int32_t>(f);
        }
        catch (...) {}
    }
    return -1;
}
} // 관측 전용 범위다.

int main(int argc, char** argv) {
    try {
        if (argc!=2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);files.RegisterArchive(std::filesystem::path(argv[1])/"netstorm.tarc");
        c::GameAssets assets(files,o::OriginalEdition::Patch1078);
        constexpr std::uint32_t kOne=0x3f800000U;
        constexpr std::uint32_t kRune=0x5075d8U,kAltar=0x5076b8U,kForce=0x507770U,kDais=0x507950U;
        constexpr std::array<std::uint32_t,4> kVortex{0x5196f0U,0x5197a8U,0x519860U,0x519918U};
        // 보호막: 사건 1·2(사제 유무)·0·99.
        Run(assets,"force1",kForce,1,0,kOne,{});
        Run(assets,"force1",kForce,1,1,kOne,{});
        Run(assets,"force2none",kForce,2,0,kOne,{});
        Run(assets,"force2found",kForce,2,0,kOne,{{'g',0,1}});
        Run(assets,"force0",kForce,0,0,kOne,{});
        Run(assets,"force99",kForce,99,5,kOne,{});
        // 룬: 0x304(다이스 없음/있음/다른 owner)과 그 밖 사건, 대여 변형.
        Run(assets,"rune304none",kRune,0x304,0,kOne,{});
        Run(assets,"rune304found",kRune,0x304,0,kOne,{{'e',0,1}});
        Run(assets,"rune304other",kRune,0x304,0,kOne,{{'e',0,2}});
        Run(assets,"rune0",kRune,0,0,kOne,{});
        Run(assets,"rune99",kRune,99,5,kOne,{});
        Run(assets,"rune6699",kRune,6699,5,kOne,{});
        for (const auto mode:{0,2,3,4}) Run(assets,"rune304bind",kRune,0x304,0,kOne,{{'e',0,1}},{mode,1,1,1});
        // 다이스: 0x305 프레임별, 0x306, 0x307, 그 밖 사건, 대여 변형.
        for (const auto frame:{0U,1U,63U,64U,119U,120U}) Run(assets,"dais305",kDais,0x305,0,kOne,{{'d',36,frame}});
        Run(assets,"dais306",kDais,0x306,4,kOne,{},{1,1,1,1});
        Run(assets,"dais306bind0",kDais,0x306,4,kOne,{},{0,1,1,1});
        Run(assets,"dais307c0",kDais,0x307,0,kOne,{});
        Run(assets,"dais307c1",kDais,0x307,1,kOne,{});
        Run(assets,"dais307c1bind0",kDais,0x307,1,kOne,{},{0,1,1,1});
        Run(assets,"dais307c5",kDais,0x307,5,kOne,{});
        Run(assets,"dais0",kDais,0,0,kOne,{});
        Run(assets,"dais99",kDais,99,5,kOne,{});
        Run(assets,"dais6699",kDais,6699,5,kOne,{});
        Run(assets,"dais6700",kDais,6700,5,kOne,{});
        Run(assets,"dais306bind2",kDais,0x306,4,kOne,{},{2,1,1,1});
        Run(assets,"dais306bind3",kDais,0x306,4,kOne,{},{3,1,1,1});
        // 제단: 방향 프레임을 찾아 사건 20/22와 21/24 경로를 나눈다.
        const auto altarF14=FindDirection(assets,kAltar,14);
        const auto altarFN=FindDirection(assets,kAltar,14,true);
        auto altarFrame = altarF14>=0 ? static_cast<std::uint32_t>(altarF14) : 0U;
        auto altarOther = altarFN>=0 ? static_cast<std::uint32_t>(altarFN) : 0U;
        Run(assets,"altar20dir",kAltar,20,0,kOne,{{'d',36,altarFrame}});
        Run(assets,"altar20other",kAltar,20,0,kOne,{{'d',36,altarOther}});
        Run(assets,"altar22dir",kAltar,22,0,kOne,{{'d',36,altarFrame}});
        Run(assets,"altar22other",kAltar,22,0,kOne,{{'d',36,altarOther}});
        Run(assets,"altar21boss0",kAltar,21,0,kOne,{{'a',0,0}});
        Run(assets,"altar21nopriest",kAltar,21,0,kOne,{{'a',0,1}});
        Run(assets,"altar21alliance0",kAltar,21,0,kOne,{{'a',0,1},{'f',158,0},{'e',0,1}});
        Run(assets,"altar21release",kAltar,21,0,kOne,{{'a',0,1},{'f',158,0},{'e',0,1},{'l',0,1}});
        Run(assets,"altar21bind2",kAltar,21,0,kOne,{{'a',0,1},{'f',158,0},{'e',0,1}},{2,1,1,1});
        Run(assets,"altar21bind3",kAltar,21,0,kOne,{{'a',0,1},{'f',158,0},{'e',0,1}},{3,1,1,1});
        Run(assets,"altar23",kAltar,23,0,kOne,{});
        Run(assets,"altar24nodais",kAltar,24,0,kOne,{});
        Run(assets,"altar24same",kAltar,24,0,kOne,{{'e',0,1},{'a',0,1}});
        Run(assets,"altar24other",kAltar,24,0,kOne,{{'e',0,1},{'a',0,0}});
        Run(assets,"altar24bind0",kAltar,24,0,kOne,{{'e',0,1},{'a',0,1}},{0,1,1,1});
        Run(assets,"altar24bind4",kAltar,24,0,kOne,{{'e',0,1},{'a',0,1}},{4,1,1,1});
        Run(assets,"altar24noflare",kAltar,24,0,kOne,{{'e',0,1},{'a',0,1}},{1,0,1,1});
        Run(assets,"altar99",kAltar,99,5,kOne,{});
        Run(assets,"altar6699",kAltar,6699,5,kOne,{});
        Run(assets,"altar6700",kAltar,6700,5,kOne,{{'b',40,1}});
        // 신전: 첫 VT 전체, 나머지 VT는 진입·핵심 사건만.
        for (const auto count:{0U,1U}) Run(assets,"vortex0",kVortex[0],0,count,kOne,{});
        Run(assets,"vortex1plain",kVortex[0],1,0,kOne,{});
        Run(assets,"vortex1fort",kVortex[0],1,0,kOne,{{'m',0,1}});
        Run(assets,"vortex2",kVortex[0],2,0,kOne,{{'d',36,0}});
        Run(assets,"vortex2",kVortex[0],2,1,kOne,{{'d',36,0}});
        Run(assets,"vortex2",kVortex[0],2,31,kOne,{{'d',36,0}});
        Run(assets,"vortex2",kVortex[0],2,32,kOne,{{'d',36,0}});
        Run(assets,"vortex2",kVortex[0],2,1,kOne,{{'d',36,1}});
        for (const auto count:{0U,1U,2U,3U,23U,24U}) Run(assets,"vortex3",kVortex[0],3,count,kOne,{});
        Run(assets,"vortex3word",kVortex[0],3,0,kOne,{{'w',12,2}});
        Run(assets,"vortex3suppress",kVortex[0],3,3,kOne,{{'n',0,1}});
        Run(assets,"vortex3bind0",kVortex[0],3,0,kOne,{},{1,1,1,0});
        Run(assets,"vortex3bind4",kVortex[0],3,0,kOne,{},{1,1,1,4});
        for (const auto count:{0U,1U,4U,5U}) Run(assets,"vortex4",kVortex[0],4,count,kOne,{});
        Run(assets,"vortex4bind0",kVortex[0],4,5,kOne,{},{1,1,1,0});
        Run(assets,"vortex4bind4",kVortex[0],4,5,kOne,{},{1,1,1,4});
        Run(assets,"vortex99",kVortex[0],99,5,kOne,{});
        Run(assets,"vortex6699",kVortex[0],6699,5,kOne,{});
        Run(assets,"vortex6700",kVortex[0],6700,5,kOne,{});
        Run(assets,"vortex0nodev",kVortex[0],0,0,kOne,{},{1,1,0,1});
        Run(assets,"vortex2nodev",kVortex[0],2,1,kOne,{{'d',36,0}},{1,1,0,1});
        Run(assets,"vortex3nodev",kVortex[0],3,1,kOne,{},{1,1,0,1});
        for (std::size_t v=1; v<kVortex.size(); ++v) {
            Run(assets,"vortex0",kVortex[v],0,0,kOne,{});
            Run(assets,"vortex3",kVortex[v],3,0,kOne,{});
            Run(assets,"vortex99",kVortex[v],99,5,kOne,{});
        }
        return 0;
    } catch (const std::exception& error) { std::cerr<<error.what()<<'\n';return 1; }
}
