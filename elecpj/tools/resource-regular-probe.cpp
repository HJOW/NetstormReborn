// 장기 Host.RunRegular가 실제 현재 VT의 자원·버스트(힐/미티어/그라비테이션·간헐천·너겟·오벨리스크)를 선택하는 공개 관측이다. (2026-12-08 WB04-E1825)
#define main AssetDeletionProbeMain
#include "asset-deletion-probe.cpp"
#undef main

namespace { // 관측 전용 입력과 출력만 보관한다.
// 관측 입력으로 슬롯/전역에 미리 쓰는 값이다. kind: b=BYTE, w=WORD, d=DWORD(슬롯 오프셋), s=spot 칸, a=현재 권한(boss).
struct Poke { char kind; std::uint32_t at; std::uint32_t value; };

// 입력을 `b11=2;d36=5` 형태의 한 칸으로 만든다(없으면 `-`). 웹 검사가 같은 문법으로 읽는다.
std::string PokeText(const std::vector<Poke>& pokes) {
    if (pokes.empty()) return "-";
    std::string text;
    for (const auto& poke : pokes) { if (!text.empty()) text += ';';text+=poke.kind;if (poke.kind!='a') text+=std::to_string(poke.at);text+='=';text+=std::to_string(poke.value); }
    return text;
}

// 입력을 같은 장면의 슬롯/spot/권한에 그대로 적용한다.
void Apply(DeletionProbeScene& s,o::Sid sid,const std::vector<Poke>& pokes) {
    auto raw=s.storage->pool.AllocatedBytes(sid);
    for (const auto& poke:pokes) {
        if (poke.kind=='b') raw[poke.at]=static_cast<std::uint8_t>(poke.value);
        else if (poke.kind=='w') { raw[poke.at]=static_cast<std::uint8_t>(poke.value);raw[poke.at+1]=static_cast<std::uint8_t>(poke.value>>8); }
        else if (poke.kind=='d') Put(raw,poke.at,poke.value);
        else if (poke.kind=='s') s.storage->spots.at(poke.at)=static_cast<std::uint8_t>(poke.value);
        else if (poke.kind=='a') s.gameplay->Authority()->boss=poke.value!=0;
        else throw std::runtime_error("unknown poke");
    }
}

// 실행한 사건과 인접 사건의 살아 있는 Regular, 현재 슬롯, 공통 깊이, 같은 게임 난수의 다음 값을 문자열로 만든다.
std::string StateAll(DeletionProbeScene& s,o::Sid parent,std::uint32_t event) {
    std::ostringstream out;
    std::vector<std::uint32_t> events{event}; // 실행 사건 뒤에 중복 없이 0~3을 덧붙인다.
    for (const auto number:{0U,1U,2U,3U}) if (number!=event) events.push_back(number);
    for (const auto number:events) {
        auto* current=s.storage->Processes().Host().FindEvent(parent,number);
        out<<number<<'='<<(current?1:0);
        if (current) out<<','<<std::bit_cast<std::uint32_t>(current->Payload())<<','<<current->Count()<<','<<std::bit_cast<std::uint64_t>(current->Time());
        out<<'|';
    }
    out<<Hex(s.storage->pool.Slot(parent))<<':'<<s.storage->BaseDestroy().PreDepth()<<','<<s.storage->BaseDestroy().PostDepth()<<':'<<s.random->Game().Next(65536);
    return out.str();
}

// 새 장면에서 현재 VT의 부모를 만들어 같은 공개 RunFrame을 한 번 실행하고 한 행을 출력한다.
void Run(c::GameAssets& assets,std::string_view mode,std::uint32_t table,std::uint32_t event,std::uint32_t count,std::uint32_t payloadBits,const std::vector<Poke>& pokes,bool bindBuried=true) {
    DeletionProbeScene s(assets);
    if (bindBuried) s.storage->BindBuriedResource(std::shared_ptr<o::GameRandom>(s.random,&s.random->Game()),[](auto) -> std::uint32_t { return 0; });
    const auto sid=s.storage->pool.Allocate(2);
    auto raw=s.storage->pool.AllocatedBytes(sid);
    std::fill(raw.begin(),raw.end(),std::uint8_t{0});
    Put(raw,0,table);raw[10]=s.TypeForVtable(table);
    s.storage->types[raw[10]].flags2|=0x404200U; // 기본 Regular 관측과 같은 실제 Host 부착 조건이다.
    auto* process=s.storage->Processes().Host().AddRegular(sid,event,std::bit_cast<float>(payloadBits));
    if (!process) throw std::runtime_error("regular allocation failed: "+std::string(mode)+" "+std::to_string(table));
    process->SetInitialCount(count);
    Apply(s,sid,pokes); // 죽음 상태 등 입력은 부착 뒤에 쓴다(부착 관문이 죽은/해제 부모를 거부한다).
    s.trace.clear();
    const auto error=Capture([&] { process->RunFrame(); });
    std::cout<<mode<<'\t'<<table<<'\t'<<payloadBits<<'\t'<<event<<'\t'<<count<<'\t'<<PokeText(pokes)<<'\t'<<Hex(error)<<'\t'<<Hex(s.trace)<<'\t'<<StateAll(s,sid,event)<<'\n';
}

// 현재 실제 TYPE의 A/B 프레임 구간 수를 읽어 경계 입력을 만든다.
std::uint32_t RunCount(c::GameAssets& assets,std::uint32_t table,char letter) {
    DeletionProbeScene s(assets);
    return static_cast<std::uint32_t>(s.storage->frames[s.TypeForVtable(table)].Run(letter).count);
}
// 현재 TYPE의 비용(float)이다. 간헐천 비율 경계 입력을 만든다.
float TypeCost(c::GameAssets& assets,std::uint32_t table) {
    DeletionProbeScene s(assets);
    return s.storage->types[s.TypeForVtable(table)].cost;
}
} // 관측 전용 범위다.

// 원본 자산을 읽기 전용으로 열고 창 없는 공개 Host 관측을 TSV에 출력한다.
int main(int argc,char** argv) {
    try {
        if (argc!=2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);files.RegisterArchive(std::filesystem::path(argv[1])/"netstorm.tarc");
        c::GameAssets assets(files,o::OriginalEdition::Patch1078);
        constexpr std::uint32_t kPayload=0x3fa00000U; // 1.25f이며 효과가 읽지 않는 기본 입력이다.
        constexpr std::uint32_t kNan=0x7fc12345U; // 반환/재예약 비트를 구별하는 NaN이다.
        // 힐/미티어: 현재 A 구간 길이−1 미만이면 프레임+1, 이상이면 다음 Regular 부착 뒤 소멸한다.
        for (const auto table:{0x502cf0U,0x502db0U}) {
            const auto a=RunCount(assets,table,'A');const auto limit=a-1U;
            for (const auto frame:{0U,5U}) for (const auto count:{0U,limit-1U,limit,limit+1U,0x80000000U,0xffffffffU})
                Run(assets,"heal",table,0,count,kPayload,{{'d',36,frame}});
            Run(assets,"heal_nan",table,0,0,kNan,{{'d',36,3}});Run(assets,"heal_event",table,5,limit,kPayload,{{'d',36,3}});
        }
        // 그라비테이션: 한계 이상에서 프레임 0이면 종료, 아니면 역방향 프레임(32비트 감김)을 지정한다.
        {
            const auto a=RunCount(assets,0x502c38U,'A');const auto limit=a-1U;
            for (const auto frame:{0U,1U,5U,0xffffffffU}) for (const auto count:{0U,limit-1U,limit,limit+1U,0x80000000U,0xffffffffU})
                Run(assets,"gravity",0x502c38U,0,count,kPayload,{{'d',36,frame}});
            Run(assets,"gravity_nan",0x502c38U,0,0,kNan,{{'d',36,3}});
        }
        // 간헐천: 남은 양/비용 비율 구간과 프레임 경계를 사건0에서, 나머지 사건은 현재 Damageable 부모로 보낸다.
        {
            const auto cost=TypeCost(assets,0x50da88U);
            std::vector<std::uint32_t> quantities{static_cast<std::uint32_t>(cost),static_cast<std::uint32_t>(cost*0.8F),static_cast<std::uint32_t>(cost*0.75F),static_cast<std::uint32_t>(cost*0.6F),static_cast<std::uint32_t>(cost*0.5F),static_cast<std::uint32_t>(cost*0.3F),0U,65535U};
            for (const auto quantity:quantities) for (const auto frame:{0U,15U,16U,17U,31U,32U,33U,47U,48U,0xffffffffU})
                Run(assets,"geyser",0x50da88U,0,3,kPayload,{{'w',12,quantity},{'d',36,frame}});
            Run(assets,"geyser_event",0x50da88U,99,3,kPayload,{{'w',12,static_cast<std::uint32_t>(cost)}});
            Run(assets,"geyser_damage",0x50da88U,6699,3,kPayload,{{'w',12,static_cast<std::uint32_t>(cost)}});
            Run(assets,"geyser_construction",0x50da88U,6700,3,kPayload,{{'w',12,static_cast<std::uint32_t>(cost)},{'b',40,1}});
        }
        // 너겟: 초기 지연·왕복 끝점/중간·소멸·낙하 한계/가속/지면·지도 밖·죽음·피해/건설 사건을 선택한다.
        {
            const auto a=RunCount(assets,0x50dc30U,'A');
            Run(assets,"nugget_wait",0x50dc30U,0,0,kPayload,{});Run(assets,"nugget_wait_nan",0x50dc30U,3,0,kNan,{});
            for (const auto frame:{0U,1U,a-1U,a,0xffffffffU}) { Run(assets,"nugget_shrink",0x50dc30U,0,1,kPayload,{{'d',36,frame}});Run(assets,"nugget_grow",0x50dc30U,1,1,kPayload,{{'d',36,frame}}); }
            Run(assets,"nugget_destroy",0x50dc30U,2,1,kPayload,{{'d',36,1}});
            const std::uint32_t y0=0x42000000U; // 32.0f
            for (const auto count:{1U,9U,10U,11U,100U,101U,0x80000000U}) Run(assets,"nugget_fall",0x50dc30U,3,count,kPayload,{{'d',14,0x41200000U},{'d',18,y0}});
            Run(assets,"nugget_fall_boss",0x50dc30U,3,101,kPayload,{{'d',14,0x41200000U},{'d',18,y0},{'a',0,0}});
            Run(assets,"nugget_fall_dead",0x50dc30U,3,5,kPayload,{{'d',14,0x41200000U},{'d',18,y0},{'b',11,2}});
            Run(assets,"nugget_fall_floor",0x50dc30U,3,5,kPayload,{{'d',14,0x41200000U},{'d',18,0x437d8000U}}); // 253.5f는 바닥 한계 근처다.
            Run(assets,"nugget_fall_clamp",0x50dc30U,3,200,kPayload,{{'d',14,0x41200000U},{'d',18,0x437f0000U},{'a',0,0}}); // 254.0f
            Run(assets,"nugget_fall_nan",0x50dc30U,3,5,kPayload,{{'d',14,0x41200000U},{'d',18,0x7fc00000U}});
            Run(assets,"nugget_fall_range",0x50dc30U,3,5,kPayload,{{'d',14,0x41200000U},{'d',18,0x43960000U}}); // 300.0f는 지도 밖 색인이다.
            Run(assets,"nugget_ground",0x50dc30U,3,5,kPayload,{{'d',14,0},{'d',18,0},{'s',0,2}}); // 지면이 있으면 현재 Damageable 부모로 간다.
            Run(assets,"nugget_event",0x50dc30U,99,5,kPayload,{});Run(assets,"nugget_damage",0x50dc30U,6699,5,kPayload,{});
            Run(assets,"nugget_construction",0x50dc30U,6700,5,kPayload,{{'b',40,1}});
        }
        // 오벨리스크: 사건0은 B 구간 나머지/난수 재예약, 다른 사건은 payload 반환이며 난수 owner가 없으면 첫 선택에서 실패한다.
        {
            const auto b=RunCount(assets,0x50a748U,'B');const auto divisor=b+1U;
            for (const auto count:{0U,1U,b,divisor,divisor+1U,divisor*2U,0x80000000U,0xffffffffU}) Run(assets,"buried",0x50a748U,0,count,kPayload,{});
            Run(assets,"buried_event1",0x50a748U,1,5,kNan,{});Run(assets,"buried_event5",0x50a748U,5,5,kPayload,{});
            Run(assets,"buried_unbound",0x50a748U,0,5,kPayload,{},false);Run(assets,"buried_unbound_event",0x50a748U,1,5,kPayload,{},false);
        }
        return 0;
    } catch (const std::exception& error) { std::cerr<<error.what()<<'\n';return 1; }
}
