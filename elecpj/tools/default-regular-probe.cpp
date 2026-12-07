// 장기 Host.RunRegular가 실제 현재 VT의 기본/피해/건설/Sprite/Content를 선택하는 공개 관측이다. (2026-12-07 WB04-E1824)
#define main AssetDeletionProbeMain
#include "asset-deletion-probe.cpp"
#undef main
#include "o/ContentFormHost.h" // 실제 Content 부착 공개 API의 완전형이다.

namespace { // 관측 전용 입력과 출력만 보관한다.
// 공통16·Damageable14·Sprite·Content의 실제 +5c 분배 대상이다.
constexpr std::array<std::uint32_t,32> kTables{0x501dd0,0x503360,0x506d98,0x506e50,0x506f08,0x5070c0,0x5092d0,0x509388,0x509b98,0x50c3b0,0x50c9f0,0x50db78,0x50eb98,0x512098,0x512110,0x512188,0x501ea0,0x509930,0x5099e8,0x509aa0,0x50a1e8,0x50a388,0x50b6e8,0x50b7c0,0x50b888,0x50b9b8,0x50bad0,0x50e940,0x50ea08,0x50ead0,0x50cc08,0x512208};

// 실제 풀의 client SID를 확보하고 관측할 현재 VT/TYPE/상태를 명시한다(미지 VT도 함수 포인터로 실행하지 않는다).
o::Sid Parent(DeletionProbeScene& s,std::uint32_t table) {
    const auto sid=s.storage->pool.Allocate(2);
    auto raw=s.storage->pool.AllocatedBytes(sid);
    std::fill(raw.begin(),raw.end(),std::uint8_t{0});
    Put(raw,0,table);raw[10]=70;
    if (table==0x50cc08) raw[10]=s.TypeForVtable(table);
    s.storage->types[raw[10]].flags2|=0x404200U;
    if (table==0x512208) {
        const auto home=s.Asset(0x50eb98U);
        raw[10]=6;Put16(raw,18,71);
        s.storage->ContentForms().Attach(sid,home,0x10U);
    }
    return sid;
}

// 실행 뒤 실제 Host에 남은 Regular만 조회한다. Kill 뒤의 해제된 포인터는 읽지 않는다.
std::string State(DeletionProbeScene& s,o::Sid parent,std::uint32_t event) {
    std::ostringstream out;
    auto* current=s.storage->Processes().Host().FindEvent(parent,event);
    out<<(current?1:0);
    if (current) out<<','<<std::bit_cast<std::uint32_t>(current->Payload())<<','<<current->Count()<<','<<std::bit_cast<std::uint64_t>(current->Time());
    out<<':'<<Hex(s.storage->pool.Slot(parent))<<':'<<s.storage->BaseDestroy().PreDepth()<<','<<s.storage->BaseDestroy().PostDepth();
    return out.str();
}

// 실제 Regular의 count/time과 현재 사건 전역·contained 상태를 바꾼 뒤 같은 공개 RunRegular를 호출한다.
void Observe(c::GameAssets& assets,std::string_view mode,std::uint32_t table,std::uint32_t payloadBits=0x3fa00000U,std::uint32_t event=99,std::uint32_t count=7) {
    DeletionProbeScene s(assets);
    if (mode.ends_with("missing") || mode.ends_with("throw")) {
        // 실제 장기 Client 장치가 없는 별도 저장소를 만들며 첫 결합 guard를 우회하거나 기존 장치를 교체하지 않는다.
        s.storage=c::MakeRawSurfaceStorage(assets,s.gameplay->Authority(),s.gameplay->GameAux());
        s.storage->BindTransmissionDevices({[](auto) {},[](auto) { return false; },[](auto,auto) {}});
        c::RawSurfaceDisplayBindings display;
        display.view=[] { return o::SquidDisplayView{0,0,65536,{0,0,1024,768}}; };
        display.suppressed=[] { return true; };display.invalidate=[](auto,auto) {};
        s.storage->BindDisplayDevices(std::move(display));
        if (mode.ends_with("throw")) {
            c::RawSurfaceResourceDevices devices;
            devices.random=[&s]() -> o::GameRandom& { return s.random->Game(); };
            devices.carrierCheck=[](auto) {};devices.geyserRegistration=[](auto,auto) {};
            devices.damageableRegular=[&s](auto,auto,auto,auto) -> float { s.trace+="damageFail;";throw std::runtime_error("damage boom"); };
            devices.startConstruction=[&s](auto) { s.trace+="constructionFail;";throw std::runtime_error("construction boom"); };
            devices.destroy=[](auto,auto) { return false; };
            s.storage->BindResourceDevices(std::move(devices));
        }
    }
    const auto parent=Parent(s,table);
    auto raw=s.storage->pool.AllocatedBytes(parent);
    auto& aux=*s.storage->GameAux();
    if (mode=="damage_current" || mode=="old_damage") aux.DamageRegularEvent()=123456U;
    if (mode=="construction_current" || mode=="old_construction") aux.ConstructionRegularEvent()=123457U;
    if (mode=="precedence") aux.DamageRegularEvent()=aux.ConstructionRegularEvent();
    if ((mode.starts_with("construction") && mode!="construction_concrete") || mode=="old_construction") raw[40]=1;
    if (mode=="construction_existing" || mode=="construction_dead" || mode=="construction_type_wide" || mode=="construction_cycle") {
        const auto child=s.storage->pool.Allocate(2);auto form=s.storage->pool.AllocatedBytes(child);std::fill(form.begin(),form.end(),std::uint8_t{0});
        Put(form,0,0x512098U);form[10]=30;form[11]=mode=="construction_dead"?2:0;Put16(raw,6,child.value);
        if (mode=="construction_type_wide") aux.ConstructionProcessType()=0x1001eU;
        if (mode=="construction_cycle") { form[10]=29;Put16(form,4,child.value); }
    }
    auto& host=s.storage->Processes().Host();
    auto* process=host.AddRegular(parent,event,std::bit_cast<float>(payloadBits));
    if (!process) throw std::runtime_error("regular allocation failed");
    process->SetInitialCount(count);
    if (mode=="future") process->SetNextTime(10);
    if (mode=="void") raw[11]|=4;
    if (mode=="dead") raw[11]|=2;
    if (mode=="vt_changed") Put(raw,0,0x50cc08U);
    s.trace.clear();
    const auto error=Capture([&] { process->RunFrame(); });
    std::cout<<mode<<'\t'<<table<<'\t'<<payloadBits<<'\t'<<event<<'\t'<<count<<'\t'<<Hex(error)<<'\t'<<Hex(s.trace)<<'\t'<<State(s,parent,event)<<'\n';
}
} // 관측 전용 범위다.

// 원본 자산을 읽기 전용으로 열고 창 없는 공개 Host 관측을 TSV에 출력한다.
int main(int argc,char** argv) {
    try {
        if (argc!=2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);files.RegisterArchive(std::filesystem::path(argv[1])/"netstorm.tarc");
        c::GameAssets assets(files,o::OriginalEdition::Patch1078);
        for (const auto table:kTables) Observe(assets,"vt",table); // 32개 실제 표를 빠짐없이 선택한다.
        for (const auto table:kTables) Observe(assets,"vt_damage",table,0x3fa00000U,6699); // 14개의 피해 분배와 16개의 공통 비분배를 각각 확인한다.
        for (const auto bits:{0U,0x80000000U,0xbf800000U,0x7f800000U,0x7fc12345U}) Observe(assets,"payload",0x50eb98U,bits); // 종료/유지/재예약과 비트를 대조한다.
        for (const auto mode:{"damage","damage_current","old_damage","damage_missing","damage_throw","precedence","construction","construction_current","old_construction","construction_existing","construction_dead","construction_type_wide","construction_cycle","construction_concrete","construction_missing","construction_throw","future","void","dead","vt_changed"}) { // 현재 전역/실제 조회/Host 관문과 첫 실패를 소비 위치에서 선택한다.
            const std::string_view m=mode;
            std::uint32_t event=99;
            if (m=="damage" || m=="old_damage" || m=="damage_missing" || m=="damage_throw") event=6699;
            if (m=="damage_current") event=123456;
            if (m.starts_with("construction") || m=="old_construction" || m=="precedence") event=m=="construction_current"?123457U:6700U;
            Observe(assets,m,0x509aa0U,0x3fa00000U,event);
        }
        for (const auto count:{0U,0x80000000U,0xffffffffU}) Observe(assets,"content_count",0x512208U,0x3fa00000U,99,count); // Content는 signed 양수만 재부착한다.
        for (const auto table:{0U,0xdeadbeefU}) Observe(assets,"unknown",table); // 미지 표를 공통 성공으로 바꾸지 않는다.
        return 0;
    } catch (const std::exception& error) { std::cerr<<error.what()<<'\n';return 1; }
}
