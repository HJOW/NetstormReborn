// 장기 Host.RunRegular가 실제 현재 VT의 시각 효과(플레어·마나 볼트·충돌·썬 디스크·장식/가장자리 팜)를 선택하는 공개 관측이다. (2026-12-08 WB04-E1826)
#define main AssetDeletionProbeMain
#include "asset-deletion-probe.cpp"
#undef main
#include "client/RawCameraView.h" // 마나 볼트의 현재 카메라 상태 완전형이다.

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

// 입력을 같은 장면의 슬롯/권한에 그대로 적용한다.
void Apply(DeletionProbeScene& s,o::Sid sid,const std::vector<Poke>& pokes) {
    auto raw=s.storage->pool.AllocatedBytes(sid);
    for (const auto& poke:pokes) {
        if (poke.kind=='b') raw[poke.at]=static_cast<std::uint8_t>(poke.value);
        else if (poke.kind=='w') { raw[poke.at]=static_cast<std::uint8_t>(poke.value);raw[poke.at+1]=static_cast<std::uint8_t>(poke.value>>8); }
        else if (poke.kind=='d') Put(raw,poke.at,poke.value);
        else if (poke.kind=='a') s.gameplay->Authority()->boss=poke.value!=0;
        else throw std::runtime_error("unknown poke");
    }
}

// 실행 사건과 인접 사건의 살아 있는 Regular, 현재 슬롯, 공통 깊이, Kernel 개수, 같은 게임 난수의 다음 값을 문자열로 만든다.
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
    const o::Sid child{static_cast<std::uint16_t>(parent.value+1U)}; // 후속 플레어처럼 직후 확보되는 SID의 Regular도 관측한다.
    for (const auto number:{0U,1U,2U,3U}) {
        o::RegularProcess* current{};
        const auto failure=Capture([&] { current=s.storage->Processes().Host().FindEvent(child,number); });
        out<<'c'<<number<<'='<<(failure.empty()?(current?1:0):-1);
        if (!failure.empty()) out<<','<<Hex(failure);
        else if (current) out<<','<<std::bit_cast<std::uint32_t>(current->Payload())<<','<<current->Count()<<','<<std::bit_cast<std::uint64_t>(current->Time());
        out<<'|';
    }
    out<<Hex(s.storage->pool.Slot(parent))<<':'<<s.storage->BaseDestroy().PreDepth()<<','<<s.storage->BaseDestroy().PostDepth()<<':'<<s.storage->Processes().Kernel().Size()<<':'<<s.random->Game().Next(65536);
    return out.str();
}

// 같은 현재 장치 묶음의 선택 입력이다. 미연결 행은 해당 장치를 결합하지 않는다.
struct Bind { bool flare{true};bool mana{true};bool damageable{true};int pin{1};bool target{false}; };

// 새 장면에서 현재 VT의 부모를 만들어 같은 공개 RunFrame을 한 번 실행하고 한 행을 출력한다.
void Run(c::GameAssets& assets,std::string_view mode,std::uint32_t table,std::uint32_t event,std::uint32_t count,std::uint32_t payloadBits,const std::vector<Poke>& pokes,Bind bind={}) {
    DeletionProbeScene s(assets);
    const auto bits=[](float value) { return std::to_string(std::bit_cast<std::uint32_t>(value)); }; // 위치 인자를 float 비트로 기록한다.
    auto suppression=std::make_shared<double>(0.0);
    if (bind.flare) { c::RawSurfaceFlareDevices devices;devices.suppression=suppression;devices.sound=[&s,bits](float x,float y,std::string_view name,std::uint32_t flags) { s.trace+="flareSnd:"+bits(x)+","+bits(y)+","+std::string(name)+","+std::to_string(flags)+";"; };s.storage->BindFlareDevices(std::move(devices)); }
    auto camera=std::make_shared<c::RawCameraViewState>();camera->worldBits={0x41200000U,0x41a00000U};camera->pixels={37,-12}; // 월드 10/20과 화면 원점(37,-12)이다.
    if (bind.mana) { c::RawSurfaceManaDevices devices;devices.camera=camera;devices.sound=[&s,bits](float x,float y,std::string_view name) { s.trace+="manaSnd:"+bits(x)+","+bits(y)+","+std::string(name)+";"; };s.storage->BindManaDevices(std::move(devices)); }
    auto runtime=std::make_shared<c::RawSurfaceDamageableBindings>();
    runtime->hitPoints=[&s](auto sid,auto amount,auto owner,auto attacker) -> std::int32_t { s.trace+="hp:"+std::to_string(sid.value)+":"+std::to_string(amount)+":"+std::to_string(owner)+":"+std::to_string(attacker)+";";return 0; };
    if (bind.pin==1) runtime->pin=[] { return std::shared_ptr<void>(std::make_shared<int>(1)); };
    if (bind.pin==2) runtime->pin=[] { return std::shared_ptr<void>{}; };
    if (bind.damageable) s.storage->BindDamageableRuntime(runtime);
    if (bind.target) { const auto target=s.Asset(0x501ea0U,1,100.0F,100.0F,1);s.storage->PopAsset(target,100.0F,100.0F,0); } // 마나 볼트의 현재 대상(abstract·같은 소유자)이다.
    const auto sid=s.storage->pool.Allocate(2);
    auto raw=s.storage->pool.AllocatedBytes(sid);
    std::fill(raw.begin(),raw.end(),std::uint8_t{0});
    Put(raw,0,table);raw[10]=s.TypeForVtable(table);Put(raw,14,0x42c80000U);Put(raw,18,0x42c80000U); // 기본 좌표(100,100)는 실제 발자국 범위 안이며 입력이 덮어쓸 수 있다.
    s.storage->types[raw[10]].flags2|=0x404200U; // 기본 Regular 관측과 같은 실제 Host 부착 조건이다.
    auto* process=s.storage->Processes().Host().AddRegular(sid,event,std::bit_cast<float>(payloadBits));
    if (!process) throw std::runtime_error("regular allocation failed: "+std::string(mode)+" "+std::to_string(table));
    process->SetInitialCount(count);
    Apply(s,sid,pokes); // 죽음 상태 등 입력은 부착 뒤에 쓴다.
    s.trace.clear();
    const auto error=Capture([&] { process->RunFrame(); });
    std::cout<<mode<<'\t'<<table<<'\t'<<payloadBits<<'\t'<<event<<'\t'<<count<<'\t'<<PokeText(pokes)<<'\t'<<Hex(error)<<'\t'<<Hex(s.trace)<<'\t'<<StateAll(s,sid,event)<<'\n';
}

// 현재 실제 TYPE의 글자 구간 {first,count}를 읽어 경계 입력을 만든다.
std::array<std::int32_t,2> RunOf(c::GameAssets& assets,std::uint32_t table,char letter) {
    DeletionProbeScene s(assets);
    const auto run=s.storage->frames[s.TypeForVtable(table)].Run(letter);
    return {static_cast<std::int32_t>(run.first),static_cast<std::int32_t>(run.count)};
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
        // 플레어: 방향 A/B 구간의 첫 프레임에서 단계별(처음/절반/마지막 전/끝/초과) 진행과 후속 플레어 생성, 사건 0~3, 미연결 장치를 선택한다.
        {
            const auto a=RunOf(assets,0x5096a0U,'A');const auto b=RunOf(assets,0x5096a0U,'B');
            for (const auto event:{0U,1U,2U,3U}) for (const auto count:{0U,1U,static_cast<std::uint32_t>(a[1]/2),static_cast<std::uint32_t>(a[1]-1),static_cast<std::uint32_t>(a[1]),static_cast<std::uint32_t>(a[1]+1),0x80000000U,0xffffffffU})
                Run(assets,"flareA",0x5096a0U,event,count,kPayload,{{'d',36,static_cast<std::uint32_t>(a[0])}});
            if (b[1]>0) for (const auto count:{0U,static_cast<std::uint32_t>(b[1]/2),static_cast<std::uint32_t>(b[1]-1),static_cast<std::uint32_t>(b[1])})
                { Run(assets,"flareB",0x5096a0U,2,count,kPayload,{{'d',36,static_cast<std::uint32_t>(b[0])}});Run(assets,"flareB_unbound",0x5096a0U,0,count,kPayload,{{'d',36,static_cast<std::uint32_t>(b[0])}},{false,true,true,1,false}); }
            Run(assets,"flare_nan",0x5096a0U,0,0,kNan,{{'d',36,static_cast<std::uint32_t>(a[0])}});
            Run(assets,"flare_frame_bad",0x5096a0U,0,1,kPayload,{{'d',36,0xffffffffU}});
        }
        // 마나 볼트: 첫 단계 소리·B 아닌 사건의 간격·사건1의 대상 없음/있음(대상 옆 화면 위치)·미연결 카메라/음향을 선택한다.
        {
            const auto a=RunOf(assets,0x509810U,'A');
            for (const auto event:{0U,2U}) for (const auto count:{0U,1U,static_cast<std::uint32_t>(a[1]),static_cast<std::uint32_t>(a[1]+1),0x80000000U})
                Run(assets,"mana",0x509810U,event,count,kPayload,{{'d',36,static_cast<std::uint32_t>(a[0])},{'d',14,0x42c80000U},{'d',18,0x42c80000U}});
            Run(assets,"mana_notarget",0x509810U,1,1,kPayload,{{'d',36,static_cast<std::uint32_t>(a[0])},{'b',34,1},{'d',14,0x42c80000U},{'d',18,0x42c80000U}});
            for (const auto word:{0U,1U,5U}) Run(assets,"mana_target",0x509810U,1,2,kPayload,{{'d',36,static_cast<std::uint32_t>(a[0])},{'b',34,1},{'w',12,word},{'d',14,0x42c80000U},{'d',18,0x42c80000U}},{true,true,true,1,true});
            Run(assets,"mana_target_owner",0x509810U,1,2,kPayload,{{'d',36,static_cast<std::uint32_t>(a[0])},{'b',34,2},{'d',14,0x42c80000U},{'d',18,0x42c80000U}},{true,true,true,1,true});
            Run(assets,"mana_unbound_sound",0x509810U,0,0,kPayload,{{'d',36,static_cast<std::uint32_t>(a[0])}},{true,false,true,1,false});
            Run(assets,"mana_unbound_camera",0x509810U,1,2,kPayload,{{'d',36,static_cast<std::uint32_t>(a[0])},{'b',34,1},{'d',14,0x42c80000U},{'d',18,0x42c80000U}},{true,false,true,1,true});
        }
        // 충돌: 글자 구간(사건)과 signed count의 안/밖, 범위 밖 글자를 선택한다.
        {
            for (const auto event:{0U,1U,2U,15U,16U,99U}) {
                const auto run=RunOf(assets,0x509758U,static_cast<char>('A'+(event<16?event:0)));
                for (const auto count:{0U,1U,static_cast<std::uint32_t>(run[1]>0?run[1]-1:0),static_cast<std::uint32_t>(run[1]),0x80000000U,0xffffffffU})
                    Run(assets,"impact",0x509758U,event,count,kPayload,{});
            }
        }
        // 썬 디스크: 현재 프레임/방향 수의 modulo 경계와 감김·NaN payload를 선택한다.
        {
            DeletionProbeScene probe(assets);const auto& type=probe.storage->types[probe.TypeForVtable(0x50b570U)];
            const auto stride=static_cast<std::uint32_t>(type.directions>0?type.frameCount/type.directions:1);
            for (const auto frame:{0U,1U,stride>0?stride-1:0U,stride,stride+1U,0x7ffffffeU,0x7fffffffU,0x80000000U,0xffffffffU}) Run(assets,"disc",0x50b570U,0,0,kPayload,{{'d',36,frame}});
            Run(assets,"disc_nan",0x50b570U,3,9,kNan,{{'d',36,1}});
        }
        // 장식/가장자리 팜: 사건0의 count 한계·서버 권한·현재 HP/최대 HP 한계와 피격 대여, 그 밖의 사건은 현재 Damageable 부모로 선택한다.
        for (const auto table:{0x50a820U,0x50a8e8U}) {
            for (const auto count:{0U,1U,2U,3U,4U,0x80000000U,0xffffffffU}) for (const auto hp:{0U,50U,1000000U}) Run(assets,"decor",table,0,count,kPayload,{{'d',26,hp},{'b',34,1}});
            Run(assets,"decor_nonboss",table,0,3,kPayload,{{'a',0,0}});
            Run(assets,"decor_hit_nonboss",table,0,1,kPayload,{{'d',26,1000000U},{'a',0,0}});
            Run(assets,"decor_event",table,99,5,kPayload,{});Run(assets,"decor_damage",table,6699,5,kPayload,{});Run(assets,"decor_construction",table,6700,5,kPayload,{{'b',40,1}});
            Run(assets,"decor_unbound",table,0,1,kPayload,{{'d',26,1000000U}},{true,true,false,1,false});
            Run(assets,"decor_nopin",table,0,1,kPayload,{{'d',26,1000000U}},{true,true,true,0,false});
            Run(assets,"decor_nohold",table,0,1,kPayload,{{'d',26,1000000U}},{true,true,true,2,false});
        }
        return 0;
    } catch (const std::exception& error) { std::cerr<<error.what()<<'\n';return 1; }
}
