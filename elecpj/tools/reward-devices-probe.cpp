// 공개 장기 HP/SP 장치 결합과 같은 보상 상태의 실제 전역 alias를 관측한다.
#include "client/RawSurfaceWorld.h"
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 독립 입력/관측만 구성하며 실제 공개 Storage/보상 상태를 사용한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 실제 제품 타입의 별칭이다.
// 원문 오류/효과를 TSV 한 칸으로 보존한다.
std::string Hex(std::string_view text){if(text.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(unsigned char byte:text)out<<std::setw(2)<<unsigned(byte);return out.str();}
// 첫 실제 예외를 반환하고 이미 선택된 상태는 되돌리지 않는다.
template<class F>std::string Capture(F&& work){try{work();return {};}catch(const std::exception& e){return e.what();}}
//188개 실제 TYPE/빈 프레임/셰이프로 장기 물리만 구성한다.
std::shared_ptr<c::RawSurfaceStorage> Storage(){std::vector<o::RiftTypeRecord> types(188);std::vector<o::RiftTypeFrames> frames;for(unsigned i=0;i<188;++i)frames.emplace_back(std::vector<o::FrameCode>{});std::vector<o::SquidDisplayShape> shapes(188);return std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,shapes);}
// 실제 상태 getter가 읽는 현재 필드를 같은 순서로 출력한다.
std::string Snapshot(const o::SquidRewardState& state){std::ostringstream out;out<<state.FixedSpA()<<','<<state.FixedSpB()<<','<<state.HalfHealthMode()<<','<<state.Percent()<<','<<state.GeyserPool()<<','<<state.PriestQuarterHp()<<','<<state.PriestType()<<','<<state.AltarType()<<','<<state.DaisType()<<','<<state.SilentType()<<','<<state.AliasType()<<','<<state.NuggetType()<<','<<state.debugAsserts.Read();return out.str();}
}
// GUI·게임 Frame·SP 초기화 없이 공개 결합/조회/실제 대여 반환을 실행한다.
int main(){try{
    // 누락/중복·현재 전역 변경·실제 prepared/일반 대여 반납을 독립 사례로 대조한다.
    for(const auto name:{"valid","noNative","noSp","noEditor","noRefresh","noWallet","repeat","borrowed","copy","retry","processesFirst","preparedReturn","generalReturn","checkingRebind"}){
        const auto storage=Storage();std::string effects;const std::string mode=name;o::GameRandom random(0x12345678U);auto sp=std::make_shared<o::ScrambledSpStore>(random,[&]()->std::uint32_t{effects+="seed;";throw std::runtime_error("unexpected SP initialization");},0U);auto editor=std::make_shared<std::uint32_t>(0U);std::uint32_t checking=0x12345678U,another=0x87654321U;storage->BindChecking(o::RawCheckingFlag(checking));if(mode!="noNative")storage->BindTransmissionDevices({[&](auto){effects+="transport;";throw std::runtime_error("unexpected transport");},[&](auto)->bool{effects+="connected;";throw std::runtime_error("unexpected connected");},[&](auto,auto){effects+="send;";throw std::runtime_error("unexpected send");}});
        const auto before=Capture([&]{static_cast<void>(storage->RewardState());});c::RawSurfaceRewardDevices canonical{sp,editor,[&]{effects+="refresh;";throw std::runtime_error("unexpected refresh");},[&](auto,auto){effects+="wallet;";throw std::runtime_error("unexpected wallet");}};auto devices=canonical;std::unique_ptr<c::RawSurfaceStorage::Use> lease;if(mode=="borrowed")lease=storage->AcquirePrepared();if(mode=="processesFirst")static_cast<void>(storage->Processes());if(mode=="noSp"||mode=="retry")devices.sp.reset();if(mode=="noEditor")devices.editor.reset();if(mode=="noRefresh")devices.refreshSp={};if(mode=="noWallet")devices.creditWallet={};
        const auto first=Capture([&]{storage->BindRewardDevices(devices);if(mode=="repeat")storage->BindRewardDevices(devices);}),retry=mode=="retry"?Capture([&]{storage->BindRewardDevices(canonical);}):std::string{};if(mode=="copy"){devices.sp.reset();devices.editor.reset();devices.refreshSp={};devices.creditWallet={};}const auto eager=effects;std::string one,two;o::SquidRewardState* original{};const auto query=Capture([&]{original=&storage->RewardState();one=Snapshot(*original);});
        storage->ownerMode.fort=true;storage->ownerMode.battle=true;*editor=0x80000000U;auto& aux=*storage->GameAux();aux.RefundPercent()=0x80000001U;aux.ResourcePool()=std::bit_cast<std::int32_t>(0x80000123U);aux.PriestQuarterHp()=true;aux.PriestType()=0x80000001U;aux.AltarType()=0x40000002U;aux.DaisType()=0x20000003U;aux.RainBlockerType()=0x10000004U;aux.GrowingRainBlockerType()=0x10005U;aux.NuggetType()=0xf0000006U;checking=0xf123abcdU;if(mode=="checkingRebind")storage->BindChecking(o::RawCheckingFlag(another));if(mode=="preparedReturn"){auto use=storage->AcquirePrepared();use.reset();}if(mode=="generalReturn"){auto use=storage->Acquire();use.reset();}
        bool same{};std::int32_t written{};const auto second=Capture([&]{auto& current=storage->RewardState();same=&current==original;two=Snapshot(current);current.GeyserPool()=std::bit_cast<std::int32_t>(0x87654321U);written=aux.ResourcePool();});lease.reset();std::cout<<"case\t"<<mode<<'\t'<<Hex(before)<<'\t'<<Hex(first)<<'\t'<<Hex(retry)<<'\t'<<Hex(eager)<<'\t'<<Hex(query)<<'\t'<<(one.empty()?"-":one)<<'\t'<<Hex(second)<<'\t'<<(two.empty()?"-":two)<<'\t'<<same<<'\t'<<written<<'\t'<<Hex(effects)<<'\t'<<sp->Initialized()<<'\t'<<random.State()<<'\t'<<storage->UsesNativeTransmissionDevices()<<'\t'<<storage->Borrowed()<<'\n';
    }
    return 0;
}catch(const std::exception& e){std::cerr<<e.what()<<'\n';return 1;}}
