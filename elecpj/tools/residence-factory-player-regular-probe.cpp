// 장기 Host.RunRegular가 실제 현재 VT의 거주 1VT·Factory 2VT·Player 1VT를 선택하는 공개 관측이다. (2026-12-08 WB04-E1831)
#define main AssetDeletionProbeMain
#include "asset-deletion-probe.cpp"
#undef main
#include "client/GameAssets.h"
#include "o/RawPathAnimation.h"

namespace {
// 관측 입력으로 슬롯/전역/목록에 미리 쓰는 값이다. kind: b=BYTE, w=WORD, d=DWORD(슬롯 오프셋), a=현재 권한(boss),
// f=포함 Form(TYPE=at, 원래 owner WORD=value), m=ownerMode.fort(값), n=links.mission(값), o=ownerMode.battle(값),
// p=공급원 목록 개수(value), t=신전 자산(value 0없음/1같은 owner/2다른 owner).
struct Poke { char kind; std::uint32_t at; std::uint32_t value; };

std::string PokeText(const std::vector<Poke>& pokes) {
    if (pokes.empty()) return "-";
    std::string text;
    for (const auto& poke : pokes) { if (!text.empty()) text += ';'; text += poke.kind; if (poke.kind!='a') text += std::to_string(poke.at); text += '='; text += std::to_string(poke.value); }
    return text;
}

// 같은 장면의 슬롯/권한/표면/목록에 입력을 그대로 적용한다. 신전 자산과 포함 Form은 부착 뒤에 만든다.
void Apply(DeletionProbeScene& s, o::Sid sid, const std::vector<Poke>& pokes) {
    for (const auto& poke : pokes) {
        if (poke.kind=='b' || poke.kind=='w' || poke.kind=='d' || poke.kind=='a' || poke.kind=='o') {
            auto raw = s.storage->pool.AllocatedBytes(sid);
            if (poke.kind=='b') raw[poke.at] = static_cast<std::uint8_t>(poke.value);
            else if (poke.kind=='w') { raw[poke.at]=static_cast<std::uint8_t>(poke.value); raw[poke.at+1]=static_cast<std::uint8_t>(poke.value>>8); }
            else if (poke.kind=='d') Put(raw, poke.at, poke.value);
            else if (poke.kind=='a') s.gameplay->Authority()->boss = poke.value!=0;
            else s.storage->ownerMode.battle = poke.value!=0;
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
        if (poke.kind=='m') {
            s.storage->ownerMode.fort = poke.value!=0;
            continue;
        }
        if (poke.kind=='n') {
            s.storage->links.mission = poke.value!=0;
            continue;
        }
        if (poke.kind=='p') {
            s.storage->sidLists.providers.SetCount(poke.value);
            continue;
        }
        if (poke.kind=='t') {
            if (poke.value==0) continue;
            const auto parentOwner = s.storage->pool.Slot(sid)[34];
            const auto owner = poke.value==1 ? parentOwner : (parentOwner==1 ? 2 : 1);
            const auto temple = s.storage->pool.Allocate(2);
            auto rawTemple = s.storage->pool.AllocatedBytes(temple);
            std::fill(rawTemple.begin(), rawTemple.end(), std::uint8_t{0});
            Put(rawTemple, 0, 0x50f540U);
            rawTemple[10] = s.storage->pool.Slot(sid)[10];
            rawTemple[34] = owner;
            s.storage->sidLists.temples.Append(temple.value);
            continue;
        }
        throw std::runtime_error("unknown poke");
    }
}

// 실행 사건과 인접 사건의 살아 있는 Regular, 현재 슬롯, 공통 깊이, 남은 SID, Kernel 개수, 같은 게임 난수의 다음 값, Template 첫 BYTE를 문자열로 만든다.
std::string StateAll(DeletionProbeScene& s, o::Sid parent, std::uint32_t event, const std::vector<std::uint8_t>& templateBytes) {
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
    out<<Hex(s.storage->pool.Slot(parent))<<':'<<s.storage->BaseDestroy().PreDepth()<<','<<s.storage->BaseDestroy().PostDepth()<<':'<<s.storage->pool.FreeCount()<<':'<<s.storage->Processes().Kernel().Size()<<':'<<s.random->Game().Next(65536)<<':'<<static_cast<std::uint32_t>(templateBytes.empty()?0:templateBytes[0]);
    return out.str();
}

// 같은 현재 장치 묶음의 선택 입력이다. residence: 0=미결합, 1=정상, 2=pin 없음, 3=pin 빈 값, 4=본문 없음.
// resdev: 0=미결합, 1=지형+테마 켜짐, 2=지형+테마 꺼짐. factory: 0=미결합, 1=정상, 2=pin 없음, 3=pin 빈 값, 4=본문 없음.
// pstate: 0=미결합, 1=결합. pruntime: 0=미결합, 1=정상, 2=pin 없음, 3=pin 빈 값, 4=State 없음, 5=Notify 없음, 6=빈 span.
struct Bind { int residence{1}; int resdev{1}; int factory{1}; int pstate{1}; int pruntime{1}; };

// 새 장면에서 현재 VT의 부모를 만들어 같은 공개 RunFrame을 한 번 실행하고 한 행을 출력한다.
void Run(c::GameAssets& assets, std::string_view mode, std::uint32_t table, std::uint32_t event, std::uint32_t count, std::uint32_t payloadBits, const std::vector<Poke>& pokes, Bind bind={}) {
    DeletionProbeScene s(assets);
    const auto bits=[](float value) { return std::to_string(std::bit_cast<std::uint32_t>(value)); };
    auto residence=std::make_shared<c::RawSurfaceResidenceBindings>();
    if (bind.residence!=4) {
        residence->entrance=[&s](auto source) {
            s.trace+="entr:"+std::to_string(source.value)+";";
            return std::array<float,2>{100.0f, 100.0f};
        };
        residence->spawn=[&s](auto x, auto y, auto owner) {
            s.trace+="spawn:"+std::to_string(std::bit_cast<std::uint32_t>(x))+":"+std::to_string(std::bit_cast<std::uint32_t>(y))+":"+std::to_string(owner)+";";
            return o::Sid{0};
        };
        residence->task=[&s](auto born, auto code, auto delay) {
            s.trace+="task:"+std::to_string(born.value)+":"+std::to_string(code)+":"+std::to_string(std::bit_cast<std::uint32_t>(delay))+";";
        };
    }
    if (bind.residence==1 || bind.residence==4) residence->pin=[&s]() -> std::shared_ptr<void> { return s.pinAnchor; };
    if (bind.residence==3) residence->pin=[] { return std::shared_ptr<void>{}; };
    if (bind.residence!=0) s.storage->BindResidenceRuntime(residence);
    if (bind.resdev!=0) {
        auto terrain=std::shared_ptr<const o::TerrainBitmapState>(s.gameplay, &s.gameplay->TerrainBitmaps());
        const bool enabled = bind.resdev==1;
        s.storage->BindResidenceDevices(std::move(terrain), [enabled]() -> std::uint32_t { return enabled ? 1U : 0U; });
    }
    auto factory=std::make_shared<c::RawSurfaceFactoryBindings>();
    if (bind.factory!=4) {
        factory->begin=[&s,&bits](auto parent, auto value) { s.trace+="begin:"+std::to_string(parent.value)+":"+bits(value)+";"; };
        factory->finish=[&s](auto parent) -> float { s.trace+="finish:"+std::to_string(parent.value)+";"; return -1.0f; };
        factory->flare=[&s](auto parent, auto number, auto code) { s.trace+="flare:"+std::to_string(parent.value)+":"+std::to_string(number)+":"+std::to_string(code)+";"; };
    }
    if (bind.factory==1 || bind.factory==4) factory->pin=[&s]() -> std::shared_ptr<void> { return s.pinAnchor; };
    if (bind.factory==3) factory->pin=[] { return std::shared_ptr<void>{}; };
    if (bind.factory!=0) s.storage->BindFactoryRegularRuntime(factory);
    std::vector<std::uint8_t> templateBytes(8, 0);
    if (bind.pstate!=0) {
        auto state=std::make_shared<o::PlayerWorldState>();
        state->battleOwner = 1;
        state->templateOwner = 1;
        s.storage->BindPlayerRegularState(std::move(state));
    }
    auto player=std::make_shared<c::RawSurfacePlayerBindings>();
    if (bind.pruntime!=0 && bind.pruntime!=4) {
        player->state=[&s,&templateBytes,&bind](auto owner) -> std::span<std::uint8_t> {
            s.trace+="tplRead:"+std::to_string(owner)+";";
            if (bind.pruntime==6) return {};
            return {templateBytes.data(), templateBytes.size()};
        };
    }
    if (bind.pruntime!=0 && bind.pruntime!=5) {
        player->changed=[&s](auto owner) { s.trace+="tplChanged:"+std::to_string(owner)+";"; };
    }
    if (bind.pruntime==1 || bind.pruntime==4 || bind.pruntime==5 || bind.pruntime==6) player->pin=[&s]() -> std::shared_ptr<void> { return s.pinAnchor; };
    if (bind.pruntime==3) player->pin=[] { return std::shared_ptr<void>{}; };
    if (bind.pruntime!=0) s.storage->BindPlayerRegularRuntime(player);
    const auto sid=s.storage->pool.Allocate(2);
    auto raw=s.storage->pool.AllocatedBytes(sid);
    std::fill(raw.begin(),raw.end(),std::uint8_t{0});
    Put(raw,0,table);raw[10]=s.TypeForVtable(table);Put(raw,14,0x42c80000U);Put(raw,18,0x42c80000U);
    s.storage->types[raw[10]].flags2|=0x404200U;
    const bool poppedParent = table==0x50f540U || table==0x509148U || table==0x509210U;
    if (poppedParent) s.storage->PopAsset(sid, 100.0f, 100.0f, 0);
    auto* process=s.storage->Processes().Host().AddRegular(sid,event,std::bit_cast<float>(payloadBits));
    if (!process) throw std::runtime_error("regular allocation failed: "+std::string(mode)+" "+std::to_string(table));
    process->SetInitialCount(count);
    Apply(s,sid,pokes);
    s.trace.clear();
    const auto error=Capture([&] { process->RunFrame(); });
    const bool isResidence = table==0x50f540U;
    const bool isFactory = table==0x509148U || table==0x509210U;
    std::string bindText = isResidence ? (std::to_string(bind.residence)+std::to_string(bind.resdev)) : (isFactory ? std::to_string(bind.factory) : (std::to_string(bind.pstate)+std::to_string(bind.pruntime)));
    std::cout<<mode<<'\t'<<table<<'\t'<<payloadBits<<'\t'<<event<<'\t'<<count<<'\t'<<PokeText(pokes)<<'\t'<<bindText<<'\t'<<Hex(error)<<'\t'<<Hex(s.trace)<<'\t'<<StateAll(s,sid,event,templateBytes)<<'\n';
}
} // 관측 전용 범위다.

int main(int argc, char** argv) {
    try {
        if (argc!=2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);files.RegisterArchive(std::filesystem::path(argv[1])/"netstorm.tarc");
        c::GameAssets assets(files,o::OriginalEdition::Patch1078);
        constexpr std::uint32_t kOne=0x3f800000U;
        constexpr std::uint32_t kRes=0x50f540U,kFac1=0x509148U,kFac2=0x509210U,kPlayer=0x50ee08U;
        // 거주: 사건 0(주민 토글)·1(장식 조사)·2(Fort Dude)·3(지면 테마)·그 밖 사건, 대여 변형.
        Run(assets,"res0",kRes,0,0,kOne,{});
        Run(assets,"res0up",kRes,0,0,kOne,{{'b',12,16}});
        Run(assets,"res1",kRes,1,0,kOne,{});
        Run(assets,"res1nodev",kRes,1,0,kOne,{},{1,0,1,1,1});
        Run(assets,"res2nofort",kRes,2,0,kOne,{});
        Run(assets,"res2empty",kRes,2,0,kOne,{{'m',0,1}});
        Run(assets,"res2spawn",kRes,2,0,kOne,{{'m',0,1},{'p',0,1}});
        Run(assets,"res2norun",kRes,2,0,kOne,{{'m',0,1},{'p',0,1}},{0,1,1,1,1});
        Run(assets,"res3",kRes,3,0,kOne,{});
        Run(assets,"res3theme",kRes,3,0,kOne,{{'t',0,1}});
        Run(assets,"res99",kRes,99,5,kOne,{});
        for (const auto mode:{2,3,4}) Run(assets,"res2bind",kRes,2,0,kOne,{{'m',0,1},{'p',0,1}},{mode,1,1,1,1});
        // Factory: 두 VT 진입, 사건 1·2·3·4·5·그 밖 사건, 대여 변형.
        Run(assets,"fac2",kFac1,2,0,kOne,{});
        Run(assets,"fac2other",kFac2,2,0,kOne,{});
        Run(assets,"fac2l3",kFac1,2,0,kOne,{{'b',11,97}});
        Run(assets,"fac1",kFac1,1,0,kOne,{});
        Run(assets,"fac3",kFac1,3,0,kOne,{});
        Run(assets,"fac3norun",kFac1,3,0,kOne,{},{1,1,0,1,1});
        Run(assets,"fac3c1",kFac1,3,1,kOne,{});
        Run(assets,"fac4c0",kFac1,4,0,kOne,{});
        Run(assets,"fac4c1",kFac1,4,1,kOne,{});
        Run(assets,"fac5",kFac1,5,0,kOne,{});
        Run(assets,"fac5l3",kFac1,5,0,kOne,{{'b',11,97}});
        Run(assets,"fac99",kFac1,99,5,kOne,{});
        for (const auto mode:{2,3,4}) Run(assets,"fac3bind",kFac1,3,0,kOne,{},{1,1,mode,1,1});
        // Player: 사건 0·1·2·그 밖 사건, 소유자/전투/대여 변형.
        Run(assets,"play0c0",kPlayer,0,0,kOne,{});
        Run(assets,"play1c0",kPlayer,1,0,kOne,{{'b',34,1}});
        Run(assets,"play1owner",kPlayer,1,1,kOne,{});
        Run(assets,"play1",kPlayer,1,1,kOne,{{'b',34,1}});
        Run(assets,"play1battle",kPlayer,1,1,kOne,{{'b',34,1},{'o',0,1}});
        Run(assets,"play2",kPlayer,2,1,kOne,{{'b',34,1},{'o',0,1}});
        Run(assets,"play2nobattle",kPlayer,2,1,kOne,{{'b',34,1}});
        Run(assets,"play9",kPlayer,9,1,kOne,{{'b',34,1}});
        Run(assets,"play1nostate",kPlayer,1,1,kOne,{{'b',34,1},{'o',0,1}},{1,1,1,0,1});
        for (const auto mode:{0,2,3,4,5,6}) Run(assets,"play2bind",kPlayer,2,1,kOne,{{'b',34,1},{'o',0,1}},{1,1,1,1,mode});
        return 0;
    } catch (const std::exception& error) {
        std::cerr<<error.what()<<'\n';
        return 1;
    }
}
