// 장기 Host.RunRegular가 실제 현재 VT의 다리·아크·애시드·아이스·펜스 5VT를 선택하는 공개 관측이다. (2026-12-08 WB04-E1832)
#define main AssetDeletionProbeMain
#include "asset-deletion-probe.cpp"
#undef main
#include "client/GameAssets.h"

namespace {
// 관측 입력으로 슬롯/전역에 미리 쓰는 값이다. kind: b=BYTE, w=WORD, d=DWORD(슬롯 오프셋), a=현재 권한(boss).
struct Poke { char kind; std::uint32_t at; std::uint32_t value; };

std::string PokeText(const std::vector<Poke>& pokes) {
    if (pokes.empty()) return "-";
    std::string text;
    for (const auto& poke : pokes) { if (!text.empty()) text += ';'; text += poke.kind; if (poke.kind!='a') text += std::to_string(poke.at); text += '=' + std::to_string(poke.value); }
    return text;
}

// 같은 장면의 슬롯/권한에 입력을 그대로 적용한다.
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

// 새 장면에서 현재 VT의 부모를 만들어 같은 공개 RunFrame을 한 번 실행하고 한 행을 출력한다.
void Run(c::GameAssets& assets, std::string_view mode, std::uint32_t table, std::uint32_t event, std::uint32_t count, std::uint32_t payloadBits, const std::vector<Poke>& pokes) {
    DeletionProbeScene s(assets);
    auto attack=std::make_shared<c::RawSurfaceAttackBindings>();
    attack->beam=[&s](auto source, auto target) { s.trace+="beam:"+std::to_string(source.value)+":"+std::to_string(target.value)+";"; };
    attack->damage=[&s](auto target, auto amount, auto owner, auto source) { s.trace+="dmg:"+std::to_string(target.value)+":"+std::to_string(amount)+":"+std::to_string(owner)+":"+std::to_string(source.value)+";"; };
    attack->dissolve=[&s](auto target, auto first, auto second, auto orientation) { s.trace+="dissolve:"+std::to_string(target.value)+":"+std::to_string(first.value)+":"+std::to_string(second.value)+":"+std::to_string(orientation)+";"; };
    attack->mayTarget=[&s](auto source, auto target) { s.trace+="may:"+std::to_string(source.value)+":"+std::to_string(target.value)+";"; return true; };
    attack->pin=[&s]() -> std::shared_ptr<void> { return s.pinAnchor; };
    s.storage->BindAttackRuntime(attack);
    auto playerState = std::make_shared<o::PlayerWorldState>();
    playerState->battleOwner = 1;
    playerState->templateOwner = 1;
    s.storage->BindPlayerRegularState(std::move(playerState));
    const auto sid=s.storage->pool.Allocate(2);
    auto raw=s.storage->pool.AllocatedBytes(sid);
    std::fill(raw.begin(),raw.end(),std::uint8_t{0});
    Put(raw,0,table);raw[10]=s.TypeForVtable(table);Put(raw,14,0x42c80000U);Put(raw,18,0x42c80000U);
    s.storage->types[raw[10]].flags2|=0x404200U;
    s.storage->PopAsset(sid, 100.0f, 100.0f, 0);
    auto* process=s.storage->Processes().Host().AddRegular(sid,event,std::bit_cast<float>(payloadBits));
    if (!process) throw std::runtime_error("regular allocation failed: "+std::string(mode)+" "+std::to_string(table));
    process->SetInitialCount(count);
    Apply(s,sid,pokes);
    s.trace.clear();
    const auto error=Capture([&] { process->RunFrame(); });
    std::cout<<mode<<'\t'<<table<<'\t'<<payloadBits<<'\t'<<event<<'\t'<<count<<'\t'<<PokeText(pokes)<<'\t'<<'-'<<'\t'<<Hex(error)<<'\t'<<Hex(s.trace)<<'\t'<<StateAll(s,sid,event)<<'\n';
}
} // 관측 전용 범위다.

int main(int argc, char** argv) {
    try {
        if (argc!=2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);files.RegisterArchive(std::filesystem::path(argv[1])/"netstorm.tarc");
        c::GameAssets assets(files,o::OriginalEdition::Patch1078);
        constexpr std::uint32_t kOne=0x3f800000U;
        constexpr std::uint32_t kBridge=0x5034c8U,kArc=0x50e668U,kAcid=0x50e738U,kIce=0x50e888U,kFence=0x509470U;
        // 다리: 파괴(권한 on/off)·낙하·그 밖 사건.
        Run(assets,"briDestroy",kBridge,0x2691,0,kOne,{{'a',0,1}});
        Run(assets,"briDestroyNoAuth",kBridge,0x2691,0,kOne,{{'a',0,0}});
        Run(assets,"briFall",kBridge,0x2692,0,kOne,{{'a',0,1}});
        Run(assets,"bri99",kBridge,99,5,kOne,{});
        // 아크: 사건 0(횟수 0/1·중지 비트)·1(프레임/초과)·그 밖 사건, 피해는 빈 장면에서 발생하지 않는다.
        Run(assets,"arc0c0",kArc,0,0,kOne,{});
        Run(assets,"arc0c1",kArc,0,1,kOne,{});
        Run(assets,"arc0stop",kArc,0,1,kOne,{{'b',40,32}});
        Run(assets,"arc1",kArc,1,0,kOne,{});
        Run(assets,"arc1big",kArc,1,999999,kOne,{});
        Run(assets,"arc99",kArc,99,5,kOne,{});
        // 애시드: 사건 0(횟수 무관 공격·중지 비트)·1(프레임/초과)·그 밖 사건, 주기는 payload 그대로다.
        Run(assets,"acid0",kAcid,0,0,kOne,{});
        Run(assets,"acid0stop",kAcid,0,0,kOne,{{'b',40,32}});
        Run(assets,"acid1",kAcid,1,0,kOne,{});
        Run(assets,"acid1big",kAcid,1,999999,kOne,{});
        Run(assets,"acid99",kAcid,99,5,kOne,{});
        // 아이스: 성장 외 사건·성장(미성숙/성숙·권한/중지 비트).
        Run(assets,"ice0",kIce,0,0,kOne,{});
        Run(assets,"iceGrowth",kIce,0x3a6,0,kOne,{});
        Run(assets,"iceMature",kIce,0x3a6,0,kOne,{{'d',36,1000000}});
        Run(assets,"iceMatureNoBoss",kIce,0x3a6,0,kOne,{{'d',36,1000000},{'a',0,0}});
        Run(assets,"iceStop",kIce,0x3a6,0,kOne,{{'b',40,32}});
        // 펜스: 사건 0(방향 프레임·연결)·1(수명)·2(재생성)·3(NaN)·그 밖 사건, 중지 비트는 Damageable로 간다.
        Run(assets,"fence0",kFence,0,0,kOne,{});
        Run(assets,"fence0stop",kFence,0,0,kOne,{{'b',40,32}});
        Run(assets,"fence1",kFence,1,0,kOne,{});
        Run(assets,"fence2",kFence,2,0,kOne,{});
        Run(assets,"fence3",kFence,3,0,kOne,{});
        Run(assets,"fence99",kFence,99,5,kOne,{});
        return 0;
    } catch (const std::exception& error) {
        std::cerr<<error.what()<<'\n';
        return 1;
    }
}
