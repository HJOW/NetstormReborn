// 공개 CPP Client67h를 실제 장기 Client/CS/저장소에 실행하고 전체 옵션·TYPE·CS·부분 효과를 관측한다.
#include "client/ClientMetaPacketReceivers.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientChallengeGlobals.h"
#include "client/RawSurfaceWorld.h"
#include "o/RawMissionBattleOptions.h"
#include <bit>
#include <chrono>
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 원문 결과는 재계산하지 않고 입력/관측만 구성한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 같은 공개 제품 타입의 별칭이다.
// 빈 뷰와 실제 BYTE 전체를 구별한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // 모든 물리를 순서대로 출력한다.
// 진단 UTF-8도 같은 BYTE 표기로 보존한다.
std::string Hex(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 독립 입력의 little endian 필드만 쓴다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value,unsigned width=4) { for(unsigned byte=0;byte<width;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(8*byte)); } // 주변 BYTE는 보존한다.
// 한 사례마다 실제 NoWorld Client와 원본 파일을 수정하지 않는 사용자 루트를 소유한다.
void Run(const std::string& name) {
    const auto root=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path();c::ClientOptions config;config.gameDirectory=root/"originals";config.noAudio=true;config.userData=netstorm::platform::UserDataRoot(root/"elecpj/out/e1792-files"/name);c::Client client(std::move(config));client.InitializeNativeAudio();auto game=client.GameplayGlobals();auto local=client.LocalStateGlobals();auto cs=client.ChallengeGlobals();
    std::vector<o::RiftTypeRecord> types(name=="no-types"?0:188);std::vector<o::RiftTypeFrames> frames(types.size(),o::RiftTypeFrames({}));std::vector<o::SquidDisplayShape> shapes(types.size());for(std::size_t at=0;at<types.size();++at)types[at].cost=float(at)-50.0f;auto storage=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,shapes,nullptr,game->Authority(),game->GameAux());const_cast<std::shared_ptr<c::RawSurfaceStorage>&>(client.SurfaceStorageIfInitialized())=storage;
    auto options=std::span(*game->BattleOptionsOwner());o::ResetMissionBattleOptions(o::OriginalEdition::Patch1078,options);game->GameAux()->RefundPercent()=123;game->ManaRadius()=19;game->energy.radiusSquared=361;game->player.battleOwner=1;std::vector<std::uint8_t> input(180);for(std::size_t at=0;at<input.size();++at)input[at]=static_cast<std::uint8_t>(at*7+3);std::copy(options.begin(),options.end(),input.begin()+7);std::span<std::uint8_t> packet=input;unsigned count=87;std::string error,trace;std::optional<std::string> detail;
    if(name.starts_with("count-"))count=static_cast<unsigned>(std::stoul(name.substr(6)));if(name=="too-long"||name=="assert-shrink"||name=="assert-throw")count=88;packet[0]=1;packet[1]=0x67;packet[4]=1;Put(packet,2,7+count,2);Put(packet,5,count,2);
    if(name=="short-header")packet=packet.first(6);if(name=="short-dword")packet=packet.first(12);if(name=="short-byte"){Put(packet,5,7,2);packet=packet.first(13);}if(name=="bad-range")packet[11]=4;if(name=="bad-cost")packet[23]=4;if(name=="bad-refund")packet[22]=6;if(name=="bad-type")game->GameAux()->GeyserType()=188;
    if(name=="range-nan")game->ManaRanges()[3]=std::bit_cast<float>(0x7f801234U);if(name=="range-low")game->ManaRanges()[3]=5;if(name=="range-high")game->ManaRanges()[3]=50;
    storage->ownerMode.battle=name=="saved-battle"||name=="saved-mission";game->world.missionPost=name=="saved-mission";local->SavedGame()=name=="saved-battle"||name=="saved-mission"||name=="saved-fort";
    if(name.starts_with("meta-")){cs->Prepare([]{});auto bytes=cs->Bytes();for(std::size_t at=0;at<bytes.size();++at)bytes[at]=static_cast<std::uint8_t>(at*11+0x35);cs->Battle(1)[0]=1;auto own=cs->Participant(1);own[0x64]=0;Put(own,0xa4,name=="meta-other"?2:1);if(name=="meta-master")own[0x64]=4;if(name=="meta-invalid")cs->Battle(1)[0]=0;if(name=="meta-owner40")game->player.battleOwner=40;if(name=="meta-battle10")packet[4]=10;}
    storage->BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){trace+=std::string(expression)+"|"+std::string(file)+"|"+std::to_string(line)+";";if(name=="assert-shrink")Put(packet,5,4,2);if(name=="assert-throw")throw std::runtime_error("observer assertion stop");});
    try{c::ReceiveClientMetaBattleOptions(client,9,packet);}catch(const std::out_of_range&){error="range";}catch(const std::exception& e){error=e.what();}
    std::vector<std::uint8_t> costs(types.size()*4);for(std::size_t at=0;at<types.size();++at)Put(costs,at*4,std::bit_cast<std::uint32_t>(storage->types[at].cost));std::span<const std::uint8_t> challenge;if(cs->Current())challenge=cs->Bytes();std::cout<<"case\t"<<name<<'\t'<<Hex(error)<<'\t'<<Hex(trace)<<'\t'<<Hex(options)<<'\t'<<std::bit_cast<std::uint32_t>(game->ManaRadius())<<'\t'<<std::bit_cast<std::uint32_t>(game->energy.radiusSquared)<<'\t'<<game->GameAux()->RefundPercent()<<'\t'<<Hex(costs)<<'\t'<<Hex(challenge)<<'\t'<<Hex(packet)<<'\n';
}
}
// 창/Run·소켓·음향 장치를 시작하지 않는 실제 공개 호출만 실행한다.
int main() { try{for(const auto name:{"normal","count-0","count-1","count-2","count-3","count-4","count-5","count-7","count-86","too-long","assert-shrink","assert-throw","short-header","short-dword","short-byte","bad-range","bad-cost","bad-refund","bad-type","no-types","range-nan","range-low","range-high","saved-battle","saved-mission","saved-fort","meta-master","meta-invalid","meta-other","meta-refresh","meta-owner40","meta-battle10"})Run(name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
