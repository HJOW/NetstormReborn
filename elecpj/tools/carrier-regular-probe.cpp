// 장기 Host.RunRegular가 실제 현재 VT의 운반 효과(Carrier 직접 6VT·클라우드 플로터·사제)를 선택하는 공개 관측이다. (2026-12-08 WB04-E1827)
#define main AssetDeletionProbeMain
#include "asset-deletion-probe.cpp"
#undef main
#include "client/GameAssets.h" // 자산 casttime/프레임 표를 읽어 경계 입력을 고르는 완전형이다.

namespace { // 관측 전용 입력과 출력만 보관한다.
// 관측 입력으로 슬롯/전역에 미리 쓰는 값이다. kind: b=BYTE, w=WORD, d=DWORD(슬롯 오프셋), a=현재 권한(boss),
// f=내용물 Form 추가(at=종류 WORD, value 하위16=조건 WORD·상위16=+12 WORD), e=표면(100,100)의 위험 칸 객체(at=프레임, value=TYPE 번호),
// l=부모를 현재 사제 목록에 등록, g=부모 칸(100,100)의 사제 보호막 생성.
struct Poke { char kind; std::uint32_t at; std::uint32_t value; };

// 입력을 `b11=2;d36=5` 형태의 한 칸으로 만든다(없으면 `-`). 웹 검사가 같은 문법으로 읽는다.
std::string PokeText(const std::vector<Poke>& pokes) {
    if (pokes.empty()) return "-";
    std::string text;
    for (const auto& poke : pokes) { if (!text.empty()) text += ';';text+=poke.kind;if (poke.kind!='a' && poke.kind!='l' && poke.kind!='g') text+=std::to_string(poke.at);text+='=';text+=std::to_string(poke.value); }
    return text;
}

// 같은 장면의 슬롯/권한/내용물/표면에 입력을 그대로 적용한다.
void Apply(DeletionProbeScene& s,o::Sid sid,const std::vector<Poke>& pokes) {
    for (const auto& poke:pokes) {
        auto raw=s.storage->pool.AllocatedBytes(sid);
        if (poke.kind=='b') raw[poke.at]=static_cast<std::uint8_t>(poke.value);
        else if (poke.kind=='w') { raw[poke.at]=static_cast<std::uint8_t>(poke.value);raw[poke.at+1]=static_cast<std::uint8_t>(poke.value>>8); }
        else if (poke.kind=='d') Put(raw,poke.at,poke.value);
        else if (poke.kind=='a') s.gameplay->Authority()->boss=poke.value!=0;
        else if (poke.kind=='f') { // 가장 최근 종속이 머리가 되는 contained 사슬이다.
            const auto form=s.storage->pool.Allocate(2);auto bytes=s.storage->pool.AllocatedBytes(form);std::fill(bytes.begin(),bytes.end(),std::uint8_t{0});
            bytes[10]=6;bytes[11]=4;Put16(bytes,12,static_cast<std::uint16_t>(poke.value>>16));Put16(bytes,18,static_cast<std::uint16_t>(poke.at));Put16(bytes,20,static_cast<std::uint16_t>(poke.value)); // 값의 상위 16비트는 표시 객체가 물려받는 +12 WORD다.
            Put16(bytes,4,static_cast<std::uint16_t>(raw[6]|(raw[7]<<8)));Put16(raw,6,form.value);
        }
        else if (poke.kind=='e') { // 현재 표면 머리에 다리 genus의 위험 후보를 둔다.
            const auto surface=s.storage->pool.Allocate(2);auto bytes=s.storage->pool.AllocatedBytes(surface);std::fill(bytes.begin(),bytes.end(),std::uint8_t{0});
            bytes[10]=static_cast<std::uint8_t>(poke.value);Put(bytes,36,poke.at);s.storage->types[poke.value].flags2|=4U;s.storage->hash.Cell(0,100,100)=surface.value;
        }
        else if (poke.kind=='l') s.storage->sidLists.priests.Append(sid.value);
        else if (poke.kind=='g') { const auto shield=s.Asset(0x507770U,1,100.0F,100.0F,0);s.storage->hash.Bucket(1,100,100)=shield.value; }
        else throw std::runtime_error("unknown poke");
    }
}

// 실행 사건과 인접 사건의 살아 있는 Regular, 현재 슬롯, 뒤따르는 여섯 슬롯, 공통 깊이, 남은 SID, Kernel 개수, 같은 게임 난수의 다음 값을 문자열로 만든다.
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
    for (std::uint32_t step=1;step<=6U;++step) out<<Hex(s.storage->pool.Slot(o::Sid{static_cast<std::uint16_t>(parent.value+step)}))<<'|'; // 내용물/표면/새 표시 객체의 직접 관측이다.
    out<<s.storage->hash.Cell(0,100,100)<<'|'<<Hex(s.storage->pool.Slot(parent))<<':'<<s.storage->BaseDestroy().PreDepth()<<','<<s.storage->BaseDestroy().PostDepth()<<':'<<s.storage->pool.FreeCount()<<':'<<s.storage->Processes().Kernel().Size()<<':'<<s.random->Game().Next(65536);
    return out.str();
}

// 같은 현재 장치 묶음의 선택 입력이다. carrier/priest: 0=미결합, 1=정상, 2=pin 없음, 3=pin이 빈 값, 4=본문 없음. hasPath는 현재 경로 존재 여부다. settle은 첫 Regular 뒤 게임 시각을 100 올리고 Kernel을 한 번 실행해 내용물 타이머 만료를 관측한다.
struct Bind { int carrier{1};int priest{1};bool hasPath{false};bool settle{false}; };

// 새 장면에서 현재 VT의 부모를 만들어 같은 공개 RunFrame을 한 번 실행하고 한 행을 출력한다.
void Run(c::GameAssets& assets,std::string_view mode,std::uint32_t table,std::uint32_t event,std::uint32_t count,std::uint32_t payloadBits,const std::vector<Poke>& pokes,Bind bind={}) {
    DeletionProbeScene s(assets);
    const auto bits=[](float value) { return std::to_string(std::bit_cast<std::uint32_t>(value)); }; // 위치 인자를 float 비트로 기록한다.
    auto carrier=std::make_shared<c::RawSurfaceCarrierBindings>();
    if (bind.carrier!=4) {
        carrier->movementType=[&s](auto type) -> std::uint32_t { s.trace+="mv:"+std::to_string(type)+";";return type+1000U; };
        carrier->hasPath=[&s,bind](auto sid,auto type) { s.trace+="hasPath:"+std::to_string(sid.value)+":"+std::to_string(type)+";";return bind.hasPath; };
        carrier->escape=[&s,bits](auto sid,auto delay,auto event) { s.trace+="esc:"+std::to_string(sid.value)+":"+bits(delay)+":"+std::to_string(event)+";"; };
        carrier->falling=[&s](auto sid,auto count) -> float { s.trace+="fall:"+std::to_string(sid.value)+":"+std::to_string(count)+";";return 0.0625F; };
        carrier->setOwner=[&s](auto sid,auto owner) { s.trace+="own:"+std::to_string(sid.value)+":"+std::to_string(owner)+";"; };
    }
    if (bind.carrier==1 || bind.carrier==4) carrier->pin=[] { return std::shared_ptr<void>(std::make_shared<int>(1)); };
    if (bind.carrier==3) carrier->pin=[] { return std::shared_ptr<void>{}; };
    if (bind.carrier!=0) s.storage->BindCarrierRuntime(carrier);
    auto priest=std::make_shared<c::RawSurfacePriestBindings>();
    if (bind.priest!=4) priest->unique=[&s,bits](auto sid,auto event,auto count,auto payload) -> float { s.trace+="uniq:"+std::to_string(sid.value)+":"+std::to_string(event)+":"+std::to_string(count)+":"+bits(payload)+";";return payload+2.0F; };
    if (bind.priest==1 || bind.priest==4) priest->pin=[] { return std::shared_ptr<void>(std::make_shared<int>(1)); };
    if (bind.priest==3) priest->pin=[] { return std::shared_ptr<void>{}; };
    if (bind.priest!=0) s.storage->BindPriestRuntime(priest);
    const auto sid=s.storage->pool.Allocate(2);
    auto raw=s.storage->pool.AllocatedBytes(sid);
    std::fill(raw.begin(),raw.end(),std::uint8_t{0});
    Put(raw,0,table);raw[10]=s.TypeForVtable(table);Put(raw,14,0x42c80000U);Put(raw,18,0x42c80000U); // 기본 좌표(100,100)는 실제 발자국 범위 안이며 입력이 덮어쓸 수 있다.
    s.storage->types[raw[10]].flags2|=0x404200U; // 기본 Regular 관측과 같은 실제 Host 부착 조건이다.
    auto* process=s.storage->Processes().Host().AddRegular(sid,event,std::bit_cast<float>(payloadBits));
    if (!process) throw std::runtime_error("regular allocation failed: "+std::string(mode)+" "+std::to_string(table));
    process->SetInitialCount(count);
    Apply(s,sid,pokes); // 내용물·표면·권한 등 입력은 부착 뒤에 쓴다.
    s.trace.clear();
    auto error=Capture([&] { process->RunFrame(); });
    if (bind.settle) { s.trace+="settle;";s.storage->Processes().State().Now()+=100.0;error+="/"+Capture([&] { s.storage->Processes().Kernel().RunFrame(); }); } // 타이머 만료의 삭제/진단을 같은 Kernel 한 프레임으로 관측한다.
    std::cout<<mode<<'\t'<<table<<'\t'<<payloadBits<<'\t'<<event<<'\t'<<count<<'\t'<<PokeText(pokes)<<'\t'<<bind.carrier<<bind.priest<<(bind.hasPath?1:0)<<(bind.settle?1:0)<<'\t'<<Hex(error)<<'\t'<<Hex(s.trace)<<'\t'<<StateAll(s,sid,event)<<'\n';
}

// 현재 TYPE 번호를 공개 공장의 첫 일치 VT로 찾는다.
std::uint32_t KindOf(c::GameAssets& assets,std::uint32_t table) { DeletionProbeScene s(assets);return s.TypeForVtable(table); }

// 실제 자산의 첫 casttime>0 TYPE를 찾는다(Carrier 사건 0x493의 기한 계산 입력이다).
std::uint32_t CastKind(c::GameAssets& assets,std::int32_t& cast) {
    for (const auto& asset:assets.Types()) {
        const auto value=asset.definition.Number("casttime").value_or(0.0);
        if (value>0.0) { cast=static_cast<std::int32_t>(value);return asset.block+70U; }
    }
    throw std::runtime_error("casttime>0 asset missing");
}

// 서로 다른 casttime(최소 양수/최대)을 가진 두 실제 TYPE를 고른다(이웃 TYPE와 값이 달라 번호 어긋남을 구별한다).
std::array<std::uint32_t,2> CastExtremes(c::GameAssets& assets,std::array<std::int32_t,2>& casts) {
    std::uint32_t lo=0,hi=0;std::int32_t loCast=0,hiCast=0;
    for (const auto& asset:assets.Types()) {
        const auto value=static_cast<std::int32_t>(asset.definition.Number("casttime").value_or(0.0));
        if (value<=0) continue;
        if (!lo || value<loCast) { lo=asset.block+70U;loCast=value; }
        if (!hi || value>hiCast) { hi=asset.block+70U;hiCast=value; }
    }
    casts={loCast,hiCast};return {lo,hi};
}

// 위험 칸 판정이 선택하는 실제 TYPE의 flags&0x20 프레임과 아닌 프레임을 고른다.
std::array<std::uint32_t,3> EscapeFrames(c::GameAssets& assets) {
    DeletionProbeScene s(assets);
    for (std::uint32_t type=70;type<s.storage->types.size();++type) {
        const auto codes=s.storage->frames[type].Codes();std::int64_t yes=-1,no=-1;
        for (std::size_t frame=0;frame<codes.size();++frame) { if (codes[frame].flags&0x20U) { if (yes<0) yes=static_cast<std::int64_t>(frame); } else if (no<0) no=static_cast<std::int64_t>(frame); }
        if (yes>=0 && no>=0) return {type,static_cast<std::uint32_t>(yes),static_cast<std::uint32_t>(no)};
    }
    throw std::runtime_error("escape frame asset missing");
}
} // 관측 전용 범위다.

// 원본 자산을 읽기 전용으로 열고 창 없는 공개 Host 관측을 TSV에 출력한다.
int main(int argc,char** argv) {
    try {
        if (argc!=2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);files.RegisterArchive(std::filesystem::path(argv[1])/"netstorm.tarc");
        c::GameAssets assets(files,o::OriginalEdition::Patch1078);
        constexpr std::uint32_t kPayload=0x3fa00000U; // 1.25f이며 효과가 읽지 않는 기본 입력이다.
        constexpr std::uint32_t kQuarter=0x3e800000U; // 0.25f이며 표시 기한 1.5/0.25=6 이내의 여러 횟수를 통과시킨다.
        constexpr std::uint32_t kNan=0x7fc12345U; // 반환/재예약 비트를 구별하는 NaN이다.
        constexpr std::uint32_t kShow=0x491U,kEscape=0x492U,kCast=0x493U,kFall=0x5105U; // Carrier 직접 사건 번호다.
        const std::uint32_t nugget=KindOf(assets,0x50dc30U),spell=KindOf(assets,0x502370U),priestKind=KindOf(assets,0x50f210U),denied=KindOf(assets,0x501ea0U); // 내용물 허용/거부 종류다.
        std::int32_t cast{};const auto castKind=CastKind(assets,cast);const auto limit=static_cast<std::uint32_t>(cast*10); // 시전 기한 횟수다.
        const auto escape=EscapeFrames(assets); // {TYPE, 위험 프레임, 안전 프레임}
        constexpr std::array<std::uint32_t,6> kCarriers{0x503d80U,0x503e50U,0x503f20U,0x503ff0U,0x5040c0U,0x50e568U};
        // 시전 기한: 내용물 없음·시전 종류·0 종류·범위 밖 종류와 기한 경계 횟수를 선택한다.
        for (const auto count:{0U,limit-1U,limit,limit+1U,0x80000000U,0xffffffffU}) Run(assets,"cast",0x503d80U,kCast,count,kPayload,{{'f',castKind,1}});
        {
            std::array<std::int32_t,2> casts{};const auto kinds=CastExtremes(assets,casts); // 가장 짧은/긴 시전 시간의 종류다.
            for (std::size_t index=0;index<2;++index) { const auto edge=static_cast<std::uint32_t>(casts[index]*10);for (const auto count:{edge-1U,edge,edge+1U}) Run(assets,"cast_kind",0x503d80U,kCast,count,kPayload,{{'f',kinds[index],1}}); }
        }
        Run(assets,"cast_none",0x503d80U,kCast,1,kPayload,{});
        Run(assets,"cast_zero",0x503d80U,kCast,1,kPayload,{{'f',0,1}});
        Run(assets,"cast_range",0x503d80U,kCast,1,kPayload,{{'f',188,1}});
        Run(assets,"cast_mask",0x503d80U,kCast,limit+1U,kPayload,{{'f',castKind,2}});
        // 내용물 교대 표시: 내용물 조건/허용 종류/횟수 홀짝/기한/좌표 clamp/사제 소유자 지정과 오류를 선택한다.
        for (const auto count:{0U,1U,2U,3U}) {
            Run(assets,"show_a",0x503d80U,kShow,count,kQuarter,{{'f',nugget,0x20}});
            Run(assets,"show_b",0x503d80U,kShow,count,kQuarter,{{'f',nugget,1}});
            Run(assets,"show_ab",0x503d80U,kShow,count,kQuarter,{{'f',nugget,0x20},{'f',spell,1}});
            Run(assets,"show_priest",0x503d80U,kShow,count,kQuarter,{{'f',priestKind,0x20}});
        }
        for (const auto count:{1U,2U,3U}) { // 새 표시 객체가 내용물의 +12 WORD를 물려받는지 선택한다.
            Run(assets,"show_word",0x503d80U,kShow,count,kQuarter,{{'f',nugget,0x20U|(0x1234U<<16)}});
            Run(assets,"show_word_b",0x503d80U,kShow,count,kQuarter,{{'f',nugget,1U|(0x5678U<<16)}});
        }
        Run(assets,"show_none",0x503d80U,kShow,1,kQuarter,{});
        Run(assets,"show_denied",0x503d80U,kShow,1,kQuarter,{{'f',denied,0x20}});
        Run(assets,"show_range",0x503d80U,kShow,1,kQuarter,{{'f',188,0x20}});
        Run(assets,"show_late",0x503d80U,kShow,2,kPayload,{{'f',nugget,0x20}});
        for (const auto payload:{0U,0x80000000U,0x3f800000U,0xbf800000U,kNan}) Run(assets,"show_payload",0x503d80U,kShow,1,payload,{{'f',nugget,0x20}});
        for (const auto x:{0x3f000000U,0x43960000U,0xffc00000U}) Run(assets,"show_edge",0x503d80U,kShow,1,kQuarter,{{'f',nugget,0x20},{'d',14,x},{'d',18,x}});
        Run(assets,"show_unowned",0x503d80U,kShow,1,kQuarter,{{'f',priestKind,0x20}},{0,1,false});
        Run(assets,"show_nopin",0x503d80U,kShow,1,kQuarter,{{'f',priestKind,0x20}},{2,1,false});
        Run(assets,"show_nohold",0x503d80U,kShow,1,kQuarter,{{'f',priestKind,0x20}},{3,1,false});
        Run(assets,"show_nobody",0x503d80U,kShow,1,kQuarter,{{'f',priestKind,0x20}},{4,1,false});
        // 내용물 타이머: 첫 정기로 만든 표시 객체의 만료 시각(기한 payload)을 시각 +100 뒤 Kernel 한 프레임으로 관측한다.
        for (const auto count:{1U,3U}) for (const auto payload:{kQuarter,0x3f800000U,0x3e000000U}) {
            Run(assets,"show_timer",0x503d80U,kShow,count,payload,{{'f',nugget,0x20}},{1,1,false,true});
            Run(assets,"show_timer_b",0x503d80U,kShow,count+1U,payload,{{'f',nugget,1}},{1,1,false,true});
        }
        Run(assets,"show_timer_ab",0x503d80U,kShow,1,kQuarter,{{'f',nugget,0x20},{'f',spell,1}},{1,1,false,true});
        Run(assets,"show_timer_nan",0x503d80U,kShow,1,kNan,{{'f',nugget,0x20}},{1,1,false,true});
        // 회피: 권한·위험 칸 프레임·경로 유무·미결합/미완성 후단과 칸 오류를 선택한다.
        for (const auto boss:{0U,1U}) for (const auto path:{false,true}) {
            Run(assets,"escape_yes",0x503d80U,kEscape,0,kPayload,{{'a',0,boss},{'e',escape[1],escape[0]}},{1,1,path});
            Run(assets,"escape_no",0x503d80U,kEscape,0,kPayload,{{'a',0,boss},{'e',escape[2],escape[0]}},{1,1,path});
        }
        Run(assets,"escape_empty",0x503d80U,kEscape,0,kPayload,{{'a',0,1}});
        Run(assets,"escape_frame",0x503d80U,kEscape,0,kPayload,{{'a',0,1},{'e',0xffffffU,escape[0]}});
        for (const auto x:{0xbf800000U,0x43800000U,0x7fc00000U}) Run(assets,"escape_edge",0x503d80U,kEscape,0,kPayload,{{'a',0,1},{'e',escape[1],escape[0]},{'d',14,x}});
        for (const auto mode:{0,2,3,4}) Run(assets,"escape_bind",0x503d80U,kEscape,0,kPayload,{{'a',0,1},{'e',escape[1],escape[0]}},{mode,1,false});
        // 낙하: 개수 경계와 미결합/미완성 후단을 선택한다.
        for (const auto count:{0U,1U,100U,101U,0xffffffffU}) Run(assets,"fall",0x503d80U,kFall,count,kPayload,{});
        for (const auto mode:{0,2,3,4}) Run(assets,"fall_bind",0x503d80U,kFall,3,kPayload,{},{mode,1,false});
        // 그 밖의 사건은 현재 Damageable 부모로 넘어간다(경계 사건 번호와 건설 재시도 포함).
        for (const auto event:{0U,99U,1168U,1172U,6699U,6700U,0x80000000U,0xffffffffU}) Run(assets,"carrier_event",0x503d80U,event,5,kPayload,{{'b',40,1}});
        // 나머지 다섯 직접 VT도 같은 장기 본문으로 선택한다.
        for (const auto table:{0x503e50U,0x503f20U,0x503ff0U,0x5040c0U,0x50e568U}) {
            Run(assets,"vt_cast",table,kCast,limit+1U,kPayload,{{'f',castKind,1}});
            Run(assets,"vt_cast_in",table,kCast,0,kPayload,{{'f',castKind,1}});
            Run(assets,"vt_show",table,kShow,1,kQuarter,{{'f',nugget,0x20}});
            Run(assets,"vt_escape",table,kEscape,0,kPayload,{{'a',0,1},{'e',escape[1],escape[0]}});
            Run(assets,"vt_fall",table,kFall,7,kPayload,{});
            Run(assets,"vt_damage",table,6699U,5,kPayload,{});
        }
        // 클라우드 플로터: 사건3은 현재 프레임만 진행하고 나머지는 같은 Carrier 부모로 간다.
        {
            const auto run=[&] { DeletionProbeScene s(assets);const auto& frames=s.storage->frames[s.TypeForVtable(0x504198U)];return std::array<std::uint32_t,2>{static_cast<std::uint32_t>(frames.Run('A').first),static_cast<std::uint32_t>(frames.Run('A').count)}; }();
            for (const auto frame:{run[0],run[0]+1U,run[0]+run[1]-1U,run[0]+run[1],0xffffffffU}) for (const auto count:{0U,5U})
                Run(assets,"cloud_frame",0x504198U,3,count,kPayload,{{'d',36,frame}});
            Run(assets,"cloud_nan",0x504198U,3,0,kNan,{{'d',36,run[0]}});
            for (const auto event:{0U,2U,4U,kShow,kCast,6699U}) Run(assets,"cloud_event",0x504198U,event,1,kQuarter,{{'f',nugget,0x20},{'f',castKind,1}});
            Run(assets,"cloud_escape",0x504198U,kEscape,0,kPayload,{{'a',0,1},{'e',escape[1],escape[0]}});
            for (const auto mode:{0,3}) Run(assets,"cloud_fall",0x504198U,kFall,3,kPayload,{},{mode,1,false});
            Run(assets,"cloud_fall",0x504198U,kFall,3,kPayload,{});
        }
        // 사제: 601 삭제 요청(개수 0은 3.0)·602~605 고유 후단·그 밖의 사건은 Carrier 부모로 선택한다.
        for (const auto count:{0U,1U,0x80000000U,0xffffffffU}) {
            Run(assets,"priest_destroy",0x50f210U,601,count,kPayload,{});
            Run(assets,"priest_destroy_listed",0x50f210U,601,count,kPayload,{{'l',0,1},{'g',0,1}});
        }
        for (const auto event:{602U,603U,604U,605U}) {
            Run(assets,"priest_unique",0x50f210U,event,7,kPayload,{});
            for (const auto mode:{0,2,3,4}) Run(assets,"priest_unique_bind",0x50f210U,event,7,kPayload,{},{1,mode,false});
        }
        Run(assets,"priest_unique_nan",0x50f210U,603,1,kNan,{});
        for (const auto event:{0U,99U,600U,606U,kShow,kCast,kEscape,6699U,6700U,0x80000000U}) Run(assets,"priest_event",0x50f210U,event,limit+1U,kQuarter,{{'f',castKind,1},{'f',nugget,0x20},{'a',0,1},{'e',escape[1],escape[0]}});
        for (const auto mode:{0,3}) Run(assets,"priest_fall",0x50f210U,kFall,3,kPayload,{},{mode,1,false});
        Run(assets,"priest_fall",0x50f210U,kFall,3,kPayload,{});
        return 0;
    } catch (const std::exception& error) { std::cerr<<error.what()<<'\n';return 1; }
}
