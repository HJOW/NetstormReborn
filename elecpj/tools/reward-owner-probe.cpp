// 실제 읽기 전용 GameAssets와 공개 장기 Reward의 비용/현재 HP/가상80/SP 효과를 관측한다.
#include "client/RawSurfaceWorld.h"
#include "client/GameAssets.h"
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 독립 입력만 제공하며 기대 보상이나 가상 개수를 합성하지 않는다.
namespace c=netstorm::client;namespace o=netstorm::o; // 실제 제품 API의 별칭이다.
// 오류/효과/현재 전체 슬롯을 TSV 칸에 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes){if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str();}
std::string Hex(std::string_view text){return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()});} // 원문 문자열의 UTF-8 BYTE다.
// 첫 예외만 기록하며 선행 쓰기와 실제 난수를 되돌리지 않는다.
template<class F>std::string Capture(F&& work){try{work();return {};}catch(const std::exception& e){return e.what();}}
// 현재 슬롯의 입력 DWORD를 little endian으로 쓴다.
void Put(std::span<std::uint8_t> raw,std::size_t at,std::uint32_t value){for(unsigned i=0;i<4;++i)raw[at+i]=static_cast<std::uint8_t>(value>>(8*i));}
// 실제 Native 외부 전송은 이 관측에서 선택되지 않아야 한다.
void Native(c::RawSurfaceStorage& owner){owner.BindTransmissionDevices({[](auto){throw std::runtime_error("unexpected transport");},[](auto)->bool{throw std::runtime_error("unexpected connected");},[](auto,auto){throw std::runtime_error("unexpected send");}});}
}
// GUI/게임 Frame 없이 실제 원본 자산을 읽고 공개 API만 실행한다.
int main(int argc,char** argv){try{
    if(argc!=2)throw std::runtime_error("originals root required");o::BaseFileSystem files(argv[1]);files.RegisterArchive(std::filesystem::path(argv[1])/"netstorm.tarc");c::GameAssets assets(files,o::OriginalEdition::Patch1078);
    // Source와 SP owner의 오류 우선순위 및 실패 뒤 실제 장치 결합 재시도다.
    for(const auto name:{"noSource","noSp","noNative","retry"}){const std::string mode=name;auto actual=c::MakeRawSurfaceStorage(assets);auto owner=mode=="noSource"?std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,actual->types,actual->frames,actual->shapes):actual;o::GameRandom random(0x12345678U);auto sp=std::make_shared<o::ScrambledSpStore>(random,[]{throw std::runtime_error("unexpected seed");return 0U;});auto editor=std::make_shared<std::uint32_t>();if(mode!="noNative")Native(*owner);const auto first=Capture([&]{static_cast<void>(owner->Reward());});const auto bind=Capture([&]{if(mode!="noSp")owner->BindRewardDevices({sp,editor,[]{throw std::runtime_error("unexpected refresh");},[](auto,auto){throw std::runtime_error("unexpected wallet");}});});const auto second=Capture([&]{static_cast<void>(owner->Reward());});std::cout<<"guard\t"<<mode<<'\t'<<Hex(first)<<'\t'<<Hex(bind)<<'\t'<<Hex(second)<<'\t'<<sp->Initialized()<<'\t'<<random.State()<<'\n';}
    // 최초 실제188비용은 getter 전후 현재 TYPE 비용/HP 수정과 독립이다.
    {auto owner=c::MakeRawSurfaceStorage(assets);Native(*owner);o::GameRandom random(0x12345678U);auto sp=std::make_shared<o::ScrambledSpStore>(random,[]{throw std::runtime_error("unexpected seed");return 0U;});owner->BindRewardDevices({sp,std::make_shared<std::uint32_t>(),[]{throw std::runtime_error("unexpected refresh");},[](auto,auto){throw std::runtime_error("unexpected wallet");}});owner->GameAux()->PriestType()=0xffffffffU;
        for(unsigned i=0;i<188;++i){owner->types[i].cost=-123.75f;owner->types[i].maxHitPoints=1234+i;} // 실제 현재 레코드만 바꾼다.
        auto& body=owner->Reward();for(unsigned i=0;i<188;++i)std::cout<<"cost\t"<<i<<'\t'<<body.TypeCostUnits(i)<<'\t'<<body.TypeHitPoints(i)<<'\n'; // 최초 로딩 비용과 현재 HP의 공개 조회다.
        owner->types[100].cost=9999;owner->types[100].maxHitPoints=4321;{auto use=owner->AcquirePrepared();}std::cout<<"identity\t"<<(&body==&owner->Reward())<<'\t'<<(&body.Pool()==&owner->pool)<<'\t'<<(&body.Bookkeeping()==&owner->postPopState)<<'\t'<<body.TypeCostUnits(100)<<'\t'<<body.TypeHitPoints(100)<<'\t'<<sp->Initialized()<<'\t'<<random.State()<<'\n';}
    // 같은 실제 본체로 가상80의 현재 VT/프레임·진단 복귀·SP/지갑/표시의 부분 실패를 대조한다.
    for(const auto name:{"base","count7","dais63","dais64","dais119","dais120","daisN","daisM","daisL","altarNone","unknown","percent","half","quarter","diagnostic","diagnosticThrow","walletThrow","refreshThrow","fixed","editor","preparedReturn"}){
        const std::string mode=name;auto owner=c::MakeRawSurfaceStorage(assets);Native(*owner);std::string trace;o::GameRandom random(0x12345678U);auto sp=std::make_shared<o::ScrambledSpStore>(random,[&]{trace+="seed;";return 0x13579bdfU;});auto editor=std::make_shared<std::uint32_t>();auto& aux=*owner->GameAux();aux.RefundPercent()=37;aux.ResourcePool()=100;aux.PriestType()=0xffffffffU;aux.AltarType()=164;aux.DaisType()=165;owner->BindRewardDevices({sp,editor,[&]{trace+="refresh;";if(mode=="refreshThrow")throw std::runtime_error("refresh stopped");},[&](auto recipient,auto amount){trace+="wallet:"+std::to_string(recipient)+":"+std::to_string(amount)+";";if(mode=="walletThrow")throw std::runtime_error("wallet stopped");}});
        auto& type=owner->types[100];type.cost=-555;type.maxHitPoints=1000;type.flags1=0x10;type.flags2=0;std::vector<o::FrameCode> codes(160);for(auto& code:codes)code.side='A';owner->frames[100]=o::RiftTypeFrames(codes); // 실제 프레임 입력이며 가상 조회는 제품 본체가 수행한다.
        const auto sid=owner->pool.Allocate();auto raw=owner->pool.AllocatedBytes(sid);raw[10]=100;raw[11]=mode=="count7"?0xe4:0xa4;Put(raw,0,0x501dd0);Put(raw,26,150);Put(raw,36,0);
        if(mode.starts_with("dais")){Put(raw,0,0x507950);Put(raw,36,mode=="dais63"?63:mode=="dais64"?64:mode=="dais119"?119:mode=="dais120"?120:0);if(mode=="daisN"||mode=="daisM"||mode=="daisL"){codes[0].side=mode.back();owner->frames[100]=o::RiftTypeFrames(codes);}}
        if(mode=="altarNone")Put(raw,0,0x5076b8);if(mode=="unknown")Put(raw,0,0x12345678);if(mode=="percent")aux.RefundPercent()=0x80000001U;if(mode=="half")owner->ownerMode.battle=true;if(mode=="quarter"){aux.PriestType()=100;aux.PriestQuarterHp()=true;}if(mode=="fixed")owner->ownerMode.fort=true;if(mode=="editor")*editor=0x80000000U;
        std::uint32_t checking{};std::optional<std::string> detail;owner->BindChecking(o::RawCheckingFlag(checking));owner->BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){trace+=std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";type.maxHitPoints=777;aux.PriestType()=100;aux.PriestQuarterHp()=true;if(mode=="diagnosticThrow")throw std::runtime_error("diagnostic stopped");});if(mode=="diagnostic"||mode=="diagnosticThrow"){checking=1;type.flags1=0;}
        auto& body=owner->Reward();const auto eager=trace;if(mode=="preparedReturn"){auto use=owner->AcquirePrepared();}sp->Set(1,std::bit_cast<std::uint32_t>(100.0f));trace.clear();std::int32_t hp{};const auto hpError=Capture([&]{hp=body.TypeHitPoints(100);});o::SquidRewardResult plan{},refund{};const bool salvage=mode=="half"||mode=="quarter";const auto planError=Capture([&]{plan=body.Plan(sid,1,salvage);}),refundError=Capture([&]{refund=body.Refund(sid,1,salvage);});
        std::cout<<"effect\t"<<mode<<'\t'<<Hex(eager)<<'\t'<<(!hpError.empty())<<'\t'<<hp<<'\t'<<(!planError.empty())<<'\t'<<plan.applied<<','<<plan.cost<<','<<plan.refund<<'\t'<<(!refundError.empty())<<'\t'<<refund.applied<<','<<refund.cost<<','<<refund.refund<<'\t'<<body.VirtualCountCalls()<<'\t'<<aux.ResourcePool()<<'\t'<<sp->Get(1)<<'\t'<<random.State()<<'\t'<<Hex(trace)<<'\t'<<Hex(owner->pool.Slot(sid))<<'\n';
    }
    return 0;
}catch(const std::exception& e){std::cerr<<e.what()<<'\n';return 1;}}
