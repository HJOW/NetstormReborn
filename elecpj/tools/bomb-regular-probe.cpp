// 장기 Host.RunRegular가 실제 현재 VT의 주문(Bomb) 정기(41e6a0) 16VT를 선택하는 공개 관측이다. (2026-12-08 WB04-E1828)
#define main AssetDeletionProbeMain
#include "asset-deletion-probe.cpp"
#undef main
#include "client/GameAssets.h" // 자산 casttime을 읽어 경계 입력을 고르는 완전형이다.

namespace { // 관측 전용 입력과 출력만 보관한다.
// 관측 입력으로 슬롯/전역에 미리 쓰는 값이다. kind: b=BYTE, w=WORD, d=DWORD(슬롯 오프셋), a=현재 권한(boss).
struct Poke { char kind; std::uint32_t at; std::uint32_t value; };

// 입력을 `b11=2;d36=5` 형태의 한 칸으로 만든다(없으면 `-`). 웹 검사가 같은 문법으로 읽는다.
std::string PokeText(const std::vector<Poke>& pokes) {
    if (pokes.empty()) return "-";
    std::string text;
    for (const auto& poke : pokes) { if (!text.empty()) text += ';';text+=poke.kind;if (poke.kind!='a') text+=std::to_string(poke.at);text+='=';text+=std::to_string(poke.value); }
    return text;
}

// 같은 장면의 슬롯/권한에 입력을 그대로 적용한다.
void Apply(DeletionProbeScene& s,o::Sid sid,const std::vector<Poke>& pokes) {
    for (const auto& poke:pokes) {
        auto raw=s.storage->pool.AllocatedBytes(sid);
        if (poke.kind=='b') raw[poke.at]=static_cast<std::uint8_t>(poke.value);
        else if (poke.kind=='w') { raw[poke.at]=static_cast<std::uint8_t>(poke.value);raw[poke.at+1]=static_cast<std::uint8_t>(poke.value>>8); }
        else if (poke.kind=='d') Put(raw,poke.at,poke.value);
        else if (poke.kind=='a') s.gameplay->Authority()->boss=poke.value!=0;
        else throw std::runtime_error("unknown poke");
    }
}

// 실행 사건과 인접 사건의 살아 있는 Regular, 현재 슬롯, 뒤따르는 슬롯, 공통 깊이, 남은 SID, 확보한 검색 배열 수, Kernel 개수, 같은 게임 난수의 다음 값을 문자열로 만든다.
std::string StateAll(DeletionProbeScene& s,o::Sid parent,std::uint32_t event) {
    std::ostringstream out;
    std::vector<std::uint32_t> events{event}; // 실행 사건 뒤에 중복 없이 0~3을 덧붙인다.
    for (const auto number:{0U,1U,2U,3U}) if (number!=event) events.push_back(number);
    for (const auto number:events) {
        o::RegularProcess* current{};
        const auto failure=Capture([&] { current=s.storage->Processes().Host().FindEvent(parent,number); }); // 해제된 부모의 조회 실패도 첫 오류로 기록한다.
        out<<number<<'='<<(failure.empty()?(current?1:0):-1);
        if (!failure.empty()) out<<','<<Hex(failure);
        else if (current) out<<','<<std::bit_cast<std::uint32_t>(current->Payload())<<','<<current->Count()<<','<<std::bit_cast<std::uint64_t>(current->Time());
        out<<'|';
    }
    out<<Hex(s.storage->pool.Slot(parent))<<':'<<s.storage->BaseDestroy().PreDepth()<<','<<s.storage->BaseDestroy().PostDepth()<<':'<<s.storage->pool.FreeCount()<<':'<<s.storage->BombSearchReservations()<<':'<<s.storage->Processes().Kernel().Size()<<':'<<s.random->Game().Next(65536);
    return out.str();
}

// 같은 현재 장치 묶음의 선택 입력이다. mode: 0=미결합, 1=정상, 2=pin 없음, 3=pin이 빈 값, 4=본문 없음, 5=대상 검색 예외, 6=효과 수신 예외. targets는 대상 수, stop은 수신 뒤 부모 정지 비트다.
struct Bind { int mode{1};std::uint32_t targets{3};bool stop{false}; };

// 새 장면에서 현재 VT의 부모를 만들어 같은 공개 RunFrame을 한 번 실행하고 한 행을 출력한다.
void Run(c::GameAssets& assets,std::string_view mode,std::uint32_t table,std::uint32_t event,std::uint32_t count,std::uint32_t payloadBits,const std::vector<Poke>& pokes,Bind bind={}) {
    DeletionProbeScene s(assets);
    auto bomb=std::make_shared<c::RawSurfaceBombBindings>();
    if (bind.mode!=4) {
        bomb->notice=[&s](auto sid,auto count,auto event) { s.trace+="notice:"+std::to_string(sid.value)+":"+std::to_string(count)+":"+std::to_string(event)+";"; };
        bomb->targets=[&s,bind](auto parent,auto output) -> std::uint32_t {
            s.trace+="targets:"+std::to_string(parent.value)+":"+std::to_string(output.size())+";";
            if (bind.mode==5) throw std::runtime_error("targets boom");
            for (std::uint32_t index=0;index<bind.targets && index<output.size();++index) output[index]=0x12340000U+index*3U+1U; // 낮은 WORD만 패킷에 복사된다.
            return bind.targets;
        };
        bomb->receive=[&s,bind](auto player,auto connection,auto packet) {
            s.trace+="receive:"+std::to_string(player)+":"+std::to_string(connection)+":"+Hex(packet)+";";
            if (bind.mode==6) throw std::runtime_error("receive boom");
            if (bind.stop) { const auto target=static_cast<std::uint16_t>(packet[4]|(packet[5]<<8));s.storage->pool.AllocatedBytes(o::Sid{target})[11]|=4; } // 수신 효과가 부모를 멈추는 경로다.
        };
    }
    if (bind.mode==1 || bind.mode==4 || bind.mode==5 || bind.mode==6) bomb->pin=[] { return std::shared_ptr<void>(std::make_shared<int>(1)); };
    if (bind.mode==3) bomb->pin=[] { return std::shared_ptr<void>{}; };
    if (bind.mode!=0) s.storage->BindBombRuntime(bomb);
    const auto sid=s.storage->pool.Allocate(2);
    auto raw=s.storage->pool.AllocatedBytes(sid);
    std::fill(raw.begin(),raw.end(),std::uint8_t{0});
    Put(raw,0,table);raw[10]=s.TypeForVtable(table);Put(raw,14,0x42c80000U);Put(raw,18,0x42c80000U); // 기본 좌표(100,100)는 실제 발자국 범위 안이며 입력이 덮어쓸 수 있다.
    s.storage->types[raw[10]].flags2|=0x404200U; // 기본 Regular 관측과 같은 실제 Host 부착 조건이다.
    auto* process=s.storage->Processes().Host().AddRegular(sid,event,std::bit_cast<float>(payloadBits));
    if (!process) throw std::runtime_error("regular allocation failed: "+std::string(mode)+" "+std::to_string(table));
    process->SetInitialCount(count);
    Apply(s,sid,pokes); // 운반체·권한·프레임 등 입력은 부착 뒤에 쓴다.
    s.trace.clear();
    const auto error=Capture([&] { process->RunFrame(); });
    std::cout<<mode<<'\t'<<table<<'\t'<<payloadBits<<'\t'<<event<<'\t'<<count<<'\t'<<PokeText(pokes)<<'\t'<<bind.mode<<','<<bind.targets<<','<<(bind.stop?1:0)<<'\t'<<Hex(error)<<'\t'<<Hex(s.trace)<<'\t'<<StateAll(s,sid,event)<<'\n';
}

// 현재 TYPE의 실제 casttime(TYPE+1b8)을 자산에서 읽는다.
std::int32_t CastOf(c::GameAssets& assets,std::uint32_t table) {
    DeletionProbeScene s(assets);const auto type=s.TypeForVtable(table);
    for (const auto& asset:assets.Types()) if (asset.block+70U==type) return static_cast<std::int32_t>(asset.definition.Number("casttime").value_or(0.0));
    return 0;
}

// 현재 TYPE의 A 글자 구간 {first,count}를 읽는다.
std::array<std::uint32_t,2> RunA(c::GameAssets& assets,std::uint32_t table) {
    DeletionProbeScene s(assets);const auto run=s.storage->frames[s.TypeForVtable(table)].Run('A');
    return {static_cast<std::uint32_t>(run.first),static_cast<std::uint32_t>(run.count)};
}
} // 관측 전용 범위다.

// 원본 자산을 읽기 전용으로 열고 창 없는 공개 Host 관측을 TSV에 출력한다.
int main(int argc,char** argv) {
    try {
        if (argc!=2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);files.RegisterArchive(std::filesystem::path(argv[1])/"netstorm.tarc");
        c::GameAssets assets(files,o::OriginalEdition::Patch1078);
        constexpr std::uint32_t kOne=0x3f800000U,kNan=0x7fc12345U; // 1.0f와 반환/재예약 비트를 구별하는 NaN이다.
        constexpr std::array<std::uint32_t,16> kBombs{0x503188U,0x5026a0U,0x502778U,0x502840U,0x502908U,0x502b70U,0x5029d0U,0x502aa8U,0x5030c0U,0x502448U,0x502370U,0x502510U,0x5025d8U,0x502e68U,0x502f30U,0x502ff8U};
        // 열여섯 VT 모두: 초기화(운반체 없음/있음)·진행 프레임·시전 임계 경계의 발사/미발사를 선택한다.
        for (const auto table:kBombs) {
            const auto cast=static_cast<std::uint32_t>(CastOf(assets,table));const auto run=RunA(assets,table);
            Run(assets,"init",table,0,0,kOne,{{'a',0,1}});
            Run(assets,"init_carrier",table,0,0,kOne,{{'a',0,1},{'w',12,7}});
            Run(assets,"init_nonboss",table,0,0,kOne,{{'a',0,0},{'w',12,7}});
            Run(assets,"anim",table,0,1,kOne,{{'a',0,0},{'d',36,run[0]}});
            Run(assets,"cast_edge",table,0,cast,kOne,{{'a',0,1}});
            Run(assets,"fire_nonboss",table,0,cast+1U,kOne,{{'a',0,0}});
            Run(assets,"cast_fire",table,0,cast+1U,kOne,{{'a',0,1}});
            Run(assets,"cast_stop",table,0,cast+1U,kOne,{{'a',0,1}},{1,3,true});
        }
        // 대표 VT: 시전 임계 비교(곱·부호·NaN)와 대상 수/패킷/방송/수신/해제를 세밀히 선택한다.
        {
            constexpr std::uint32_t table=0x502370U;const auto cast=static_cast<std::uint32_t>(CastOf(assets,table));const auto run=RunA(assets,table);
            for (const auto count:{0U,1U,cast,cast+1U,cast*2U,0x7fffffffU,0x80000000U,0xffffffffU}) for (const auto payload:{kOne,0x3f000000U,0x40000000U,0xbf800000U,0x80000000U,0U,kNan,0x7f800000U})
                Run(assets,"cast_cmp",table,0,count,payload,{{'a',0,1}});
            for (const auto targets:{0U,1U,2U,100U,101U}) Run(assets,"targets",table,0,cast+1U,kOne,{{'a',0,1}},{1,targets,false});
            Run(assets,"packet_parent",table,0,cast+1U,kOne,{{'a',0,1},{'w',12,0x1234}});
            for (const auto mode:{0,2,3,4,5,6}) Run(assets,"bind",table,0,cast+1U,kOne,{{'a',0,1}},{mode,3,false});
            Run(assets,"bind_init",table,0,0,kOne,{{'a',0,1},{'w',12,7}},{0,3,false});
            Run(assets,"bind_init_nobody",table,0,0,kOne,{{'a',0,1},{'w',12,7}},{4,3,false});
            Run(assets,"bind_init_nopin",table,0,0,kOne,{{'a',0,1},{'w',12,7}},{2,3,false});
            for (const auto frame:{run[0],run[0]+run[1]-1U,run[0]+run[1],0xffffffffU}) Run(assets,"anim_frame",table,0,1,kOne,{{'a',0,0},{'d',36,frame}});
            Run(assets,"anim_nan",table,0,1,kNan,{{'a',0,0}});
            Run(assets,"event_ignored",table,99,0,kOne,{{'a',0,1}});
            Run(assets,"type_range",table,0,0,kOne,{{'a',0,0},{'b',10,200}});
            Run(assets,"stopped_state",table,0,cast+1U,kOne,{{'a',0,1},{'b',11,4}});
            Run(assets,"target_edge",table,0,cast+1U,kOne,{{'a',0,1}},{1,3,true});
        }
        return 0;
    } catch (const std::exception& error) { std::cerr<<error.what()<<'\n';return 1; }
}
