// 장기 Host.RunRegular가 실제 현재 VT의 Dude(450fa0)·Wind(45e8b0) 2VT를 선택하는 공개 관측이다. (2026-12-08 WB04-E1829)
#define main AssetDeletionProbeMain
#include "asset-deletion-probe.cpp"
#undef main
#include "client/GameAssets.h"
#include "client/Sound.h"

namespace {
// 관측 입력으로 슬롯/전역에 미리 쓰는 값이다. kind: b=BYTE, w=WORD, d=DWORD(슬롯 오프셋), a=현재 권한(boss),
// s=표면 spot(at=spot index, value=spot byte), f=경로 contained Form(at=TYPE, value=unused),
// p=공급자(at=providerIndex int32 비트, value=count 0~3), r=거주 구역(value 0=없음,1=같은 owner,2=다른 owner),
// e=Wind 피해자 수(value 0~2, 같은 셀 100,100에 0x501ea0 배치).
struct Poke { char kind; std::uint32_t at; std::uint32_t value; };

std::string PokeText(const std::vector<Poke>& pokes) {
    if (pokes.empty()) return "-";
    std::string text;
    for (const auto& poke : pokes) { if (!text.empty()) text += ';'; text += poke.kind; if (poke.kind!='a' && poke.kind!='e') text += std::to_string(poke.at); text += '='; text += std::to_string(poke.value); }
    return text;
}

void Apply(DeletionProbeScene& s, o::Sid sid, const std::vector<Poke>& pokes, std::vector<o::Sid>& providers, o::Sid residence) {
    for (const auto& poke : pokes) {
        if (poke.kind=='b' || poke.kind=='w' || poke.kind=='d' || poke.kind=='a') {
            auto raw = s.storage->pool.AllocatedBytes(sid);
            if (poke.kind=='b') raw[poke.at] = static_cast<std::uint8_t>(poke.value);
            else if (poke.kind=='w') { raw[poke.at]=static_cast<std::uint8_t>(poke.value); raw[poke.at+1]=static_cast<std::uint8_t>(poke.value>>8); }
            else if (poke.kind=='d') Put(raw, poke.at, poke.value);
            else s.gameplay->Authority()->boss = poke.value!=0;
            continue;
        }
        if (poke.kind=='s') {
            s.storage->spots[poke.at % 65536] = static_cast<std::uint8_t>(poke.value);
            continue;
        }
        if (poke.kind=='f') {
            const auto form = s.storage->pool.Allocate(2);
            auto bytes = s.storage->pool.AllocatedBytes(form);
            std::fill(bytes.begin(), bytes.end(), std::uint8_t{0});
            bytes[10]=6; bytes[11]=4;
            Put16(bytes, 18, static_cast<std::uint16_t>(poke.at));
            Put16(bytes, 4, static_cast<std::uint16_t>(s.storage->pool.Slot(sid)[6]|(s.storage->pool.Slot(sid)[7]<<8)));
            Put16(s.storage->pool.AllocatedBytes(sid), 6, form.value);
            continue;
        }
        if (poke.kind=='p') {
            auto& list = s.storage->sidLists.providers;
            list.entries.resize(3);
            for (std::size_t i=0;i<providers.size() && i<3;++i) list.entries[i]=providers[i].value;
            list.count = poke.value>3?3:poke.value;
            s.storage->GameAux()->DudeProviderIndex() = std::bit_cast<std::int32_t>(poke.at);
            continue;
        }
        if (poke.kind=='r') {
            auto& list = s.storage->sidLists.residences;
            list.entries.resize(50);
            list.count = 0;
            if (poke.value==1 || poke.value==2) {
                const auto owner = poke.value==1 ? s.storage->pool.Slot(sid)[34] : (s.storage->pool.Slot(sid)[34]==1?2:1);
                auto rawRes = s.storage->pool.AllocatedBytes(residence);
                rawRes[34]=owner;
                Put(rawRes,14,std::bit_cast<std::uint32_t>(100.0f));
                Put(rawRes,18,std::bit_cast<std::uint32_t>(100.0f));
                list.entries[0]=residence.value;
                list.count=1;
            }
            continue;
        }
        if (poke.kind=='e') {
            for (std::uint32_t i=0;i<poke.value && i<2;++i) {
                const auto victim = s.Asset(0x501ea0U, 2, 100.0f, 100.0f, 0);
                s.storage->types[s.storage->pool.Slot(victim)[10]].flags2 &= ~0x120000U;
            }
            continue;
        }
        throw std::runtime_error("unknown poke");
    }
}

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
    out<<':'<<s.storage->GameAux()->DudeProviderIndex();
    out<<':'<<s.storage->sidLists.providers.Count()<<':'<<s.storage->sidLists.residences.Count();
    return out.str();
}

struct Bind { int dude{1}; int attack{1}; int sound{1}; };

void RunDude(c::GameAssets& assets, std::string_view mode, std::uint32_t event, std::uint32_t count, std::uint32_t payloadBits, const std::vector<Poke>& pokes, Bind bind={}) {
    DeletionProbeScene s(assets);
    auto dude = std::make_shared<c::RawSurfaceDudeBindings>();
    if (bind.dude!=4) {
        dude->movementType=[&s](auto type)->std::uint32_t { s.trace+="mt:"+std::to_string(type)+";"; return type+1000U; };
        dude->entrance=[&s](auto target) { s.trace+="ent:"+std::to_string(target.value)+";"; return o::RawPathPoint{51.25f,52.75f}; };
        dude->move=[&s](auto parent, auto point, auto quickly)->bool { s.trace+="mov:"+std::to_string(parent.value)+":"+std::to_string(std::bit_cast<std::uint32_t>(point.x))+":"+std::to_string(std::bit_cast<std::uint32_t>(point.y))+":"+std::to_string(quickly?1:0)+";"; return true; };
    } else {
        dude->movementType=[&s](auto type)->std::uint32_t { s.trace+="mt:"+std::to_string(type)+";"; return type+1000U; };
        dude->entrance=[&s](auto target) { s.trace+="ent:"+std::to_string(target.value)+";"; return o::RawPathPoint{51.25f,52.75f}; };
    }
    if (bind.dude==1 || bind.dude==4) dude->pin=[] { return std::shared_ptr<void>(std::make_shared<int>(1)); };
    if (bind.dude==3) dude->pin=[] { return std::shared_ptr<void>{}; };
    if (bind.dude!=0) s.storage->BindDudeRuntime(dude);
    std::vector<o::Sid> providers;
    for (int i=0;i<3;++i) providers.push_back(s.storage->pool.Allocate(2));
    const auto residence = s.storage->pool.Allocate(2);
    {
        auto rawRes = s.storage->pool.AllocatedBytes(residence);
        std::fill(rawRes.begin(), rawRes.end(), std::uint8_t{0});
        rawRes[10]=70;
    }
    s.storage->spots[100U*256U+100U]=6;
    const auto sid = s.storage->pool.Allocate(2);
    auto raw = s.storage->pool.AllocatedBytes(sid);
    std::fill(raw.begin(), raw.end(), std::uint8_t{0});
    Put(raw,0,0x508cc8U); raw[10]=s.TypeForVtable(0x508cc8U);
    Put(raw,14,0x42c80000U); Put(raw,18,0x42c80000U);
    s.storage->types[raw[10]].flags2|=0x404200U;
    auto* process = s.storage->Processes().Host().AddRegular(sid,event,std::bit_cast<float>(payloadBits));
    if (!process) throw std::runtime_error("regular allocation failed");
    process->SetInitialCount(count);
    Apply(s,sid,pokes,providers,residence);
    s.trace.clear();
    auto error=Capture([&] { process->RunFrame(); });
    std::cout<<mode<<'\t'<<0x508cc8U<<'\t'<<payloadBits<<'\t'<<event<<'\t'<<count<<'\t'<<PokeText(pokes)<<'\t'<<bind.dude<<bind.attack<<bind.sound<<'\t'<<Hex(error)<<'\t'<<Hex(s.trace)<<'\t'<<StateAll(s,sid,event)<<'\n';
}

void RunWind(c::GameAssets& assets, std::string_view mode, std::uint32_t event, std::uint32_t count, std::uint32_t payloadBits, const std::vector<Poke>& pokes, Bind bind={}) {
    DeletionProbeScene s(assets);
    c::SoundList names(o::OriginalEdition::Patch1078);
    names.Initialize();
    if (bind.sound!=0) {
        s.storage->BindAttackSound(names, [&s](auto x, auto y, auto token) { s.trace+="snd:"+std::to_string(static_cast<int>(x))+":"+std::to_string(static_cast<int>(y))+":"+std::to_string(token)+";"; });
    }
    auto attack = std::make_shared<c::RawSurfaceAttackBindings>();
    if (bind.attack!=4) {
        attack->mayTarget=[&s](auto a, auto b) { s.trace+="may:"+std::to_string(a.value)+":"+std::to_string(b.value)+";"; return true; };
        attack->damage=[&s](auto target, auto amount, auto owner, auto source) { s.trace+="dmg:"+std::to_string(target.value)+":"+std::to_string(amount)+":"+std::to_string(owner)+":"+std::to_string(source.value)+";"; };
    } else {
        attack->damage=[&s](auto target, auto amount, auto owner, auto source) { s.trace+="dmg:"+std::to_string(target.value)+":"+std::to_string(amount)+":"+std::to_string(owner)+":"+std::to_string(source.value)+";"; };
    }
    attack->beam=[&s](auto a, auto b) { s.trace+="beam;"; };
    attack->dissolve=[&s](auto a, auto b, auto c, auto d) { s.trace+="dissolve;"; };
    if (bind.attack==1 || bind.attack==4) attack->pin=[] { return std::shared_ptr<void>(std::make_shared<int>(1)); };
    if (bind.attack==3) attack->pin=[] { return std::shared_ptr<void>{}; };
    if (bind.attack!=0) s.storage->BindAttackRuntime(attack);
    const auto sid = s.storage->pool.Allocate(2);
    auto raw = s.storage->pool.AllocatedBytes(sid);
    std::fill(raw.begin(), raw.end(), std::uint8_t{0});
    Put(raw,0,0x50a050U); raw[10]=s.TypeForVtable(0x50a050U);
    Put(raw,14,0x42c80000U); Put(raw,18,0x42c80000U);
    s.storage->types[raw[10]].flags2|=0x404200U;
    auto* process = s.storage->Processes().Host().AddRegular(sid,event,std::bit_cast<float>(payloadBits));
    if (!process) throw std::runtime_error("regular allocation failed");
    process->SetInitialCount(count);
    std::vector<o::Sid> dummy;
    const auto noRes = s.storage->pool.Allocate(2);
    Apply(s,sid,pokes,dummy,noRes);
    s.trace.clear();
    auto error=Capture([&] { process->RunFrame(); });
    std::cout<<mode<<'\t'<<0x50a050U<<'\t'<<payloadBits<<'\t'<<event<<'\t'<<count<<'\t'<<PokeText(pokes)<<'\t'<<bind.dude<<bind.attack<<bind.sound<<'\t'<<Hex(error)<<'\t'<<Hex(s.trace)<<'\t'<<StateAll(s,sid,event)<<'\n';
}
} // 관측 전용 범위다.

int main(int argc, char** argv) {
    try {
        if (argc!=2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]); files.RegisterArchive(std::filesystem::path(argv[1])/"netstorm.tarc");
        c::GameAssets assets(files, o::OriginalEdition::Patch1078);
        constexpr std::uint32_t kOne=0x3f800000U, kNan=0x7fc12345U;
        constexpr std::uint32_t kPoll=6699U;
        // Dude: poll·free·마스크·지면·경로·task 분배와 각 사건을 선택한다.
        RunDude(assets,"dude_poll",kPoll,0,kOne,{}, {1,1,1});
        RunDude(assets,"dude_poll_type",kPoll,0,kOne,{{'b',10,71}}, {1,1,1});
        for (const auto count:{0U,1U,4U,5U,10U,11U,100U,101U,0xffffffffU}) {
            RunDude(assets,"dude_5101",0x5101U,count,kOne,{{'r',0,1},{'p',0,3}}, {1,1,1});
            RunDude(assets,"dude_5102",0x5102U,count,kOne,{{'r',0,1},{'p',0,3}}, {1,1,1});
            RunDude(assets,"dude_5103",0x5103U,count,kOne,{{'r',0,1}}, {1,1,1});
            RunDude(assets,"dude_5104",0x5104U,count,kOne,{{'r',0,1}}, {1,1,1});
            RunDude(assets,"dude_5105",0x5105U,count,kOne,{}, {1,1,1});
            RunDude(assets,"dude_5106",0x5106U,count,kOne,{}, {1,1,1});
            RunDude(assets,"dude_5107",0x5107U,count,kOne,{}, {1,1,1});
        }
        // 지면: spot 0(낙하)과 표면(성공), 경로 유무, task WORD.
        RunDude(assets,"dude_space_fall",0x5102U,1,kOne,{{'s',100U*256U+100U,0},{'r',0,1},{'p',0,3}}, {1,1,1});
        RunDude(assets,"dude_space_ok",0x5102U,1,kOne,{{'s',100U*256U+100U,6},{'r',0,1},{'p',0,3}}, {1,1,1});
        RunDude(assets,"dude_path_wait",0x5102U,1,kOne,{{'r',0,1},{'p',0,3},{'f',24,1}}, {1,1,1});
        RunDude(assets,"dude_path_5107",0x5107U,1,kOne,{{'r',0,1},{'p',0,3},{'f',24,1}}, {1,1,1});
        RunDude(assets,"dude_free",0x5102U,1,kOne,{{'b',11,1},{'r',0,1}}, {1,1,1});
        RunDude(assets,"dude_mask",99U,1,kOne,{{'r',0,1}}, {1,1,1});
        RunDude(assets,"dude_nores",0x5103U,1,kOne,{{'r',0,0}}, {1,1,1});
        RunDude(assets,"dude_provider_empty",0x5101U,0,kOne,{{'r',0,1},{'p',0,0}}, {1,1,1});
        for (const auto mode:{0,2,3,4}) RunDude(assets,"dude_bind",0x5102U,1,kOne,{{'r',0,1},{'p',0,3}}, {mode,1,1});
        RunDude(assets,"dude_provider_wrap",0x5101U,0,kOne,{{'r',0,1},{'p',0xffffffffU,3}}, {1,1,1});
        RunDude(assets,"dude_fall_run0",0x5105U,5,kOne,{{'b',10,200}}, {1,1,1});
        RunDude(assets,"dude_event_unknown",0x5199U,1,kOne,{{'r',0,1}}, {1,1,1});
        // Wind: event 0 공격/삭제/소리와 그 밖 Damageable 위임을 선택한다.
        for (const auto count:{0U,1U,39U,40U,79U,80U,81U,120U}) {
            RunWind(assets,"wind_attack",0U,count,kOne,{}, {1,1,1});
            RunWind(assets,"wind_attack_victims",0U,count,kOne,{{'e',0,2}}, {1,1,1});
        }
        RunWind(assets,"wind_nonboss_80",0U,80,kOne,{{'a',0,0}}, {1,1,1});
        RunWind(assets,"wind_boss_80",0U,80,kOne,{{'a',0,1}}, {1,1,1});
        RunWind(assets,"wind_boss_120",0U,120,kOne,{{'a',0,1}}, {1,1,1});
        RunWind(assets,"wind_period_assert",0U,10,0x3f000000U,{}, {1,1,1});
        for (const auto event:{1U,99U,6699U,6700U}) RunWind(assets,"wind_damageable",event,5,kOne,{}, {1,1,1});
        for (const auto mode:{0,2,3,4}) RunWind(assets,"wind_bind_attack",0U,10,kOne,{{'e',0,1}}, {1,mode,1});
        RunWind(assets,"wind_no_sound",0U,40,kOne,{}, {1,1,0});
        RunWind(assets,"wind_type_range",0U,10,kOne,{{'b',10,200}}, {1,1,1});
        RunWind(assets,"wind_free",0U,10,kOne,{{'b',11,1}}, {1,1,1});
        return 0;
    } catch (const std::exception& error) { std::cerr<<error.what()<<'\n'; return 1; }
}
