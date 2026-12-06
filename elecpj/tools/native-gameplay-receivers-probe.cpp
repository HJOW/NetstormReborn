// 공개 CPP Native Gameplay26F 등록/대여·observer·NoWorld 수신을 창·프레임·소켓 없이 관측한다.
#include "client/NativeGameplayPacketReceivers.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientPlayerRecords.h"
#include "client/RawSurfaceWorld.h"
#include "o/RawMissionClientPackets.h"
#include <chrono>
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 실제 제품 본문과 외부 입력/관측만 구별한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 같은 제품 타입의 지역 별칭이다.
// 실제 BYTE 전체를 빈 값 구분이 있는 hex로 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // 원문 순서로 모든 물리를 출력한다.
// 진단 UTF-8 원문을 같은 BYTE 표기로 출력한다.
std::string Hex(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
}
// 실제 Client/장기 표만 구성한다. 원본 자료는 읽기 전용이며 자신만의 사용자 루트에만 기록할 수 있다.
int main() { try {
    const auto root=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path();c::ClientOptions options;options.gameDirectory=root/"originals";options.noAudio=true;options.userData=netstorm::platform::UserDataRoot(root/"elecpj/out/e1796-files"/std::to_string(std::chrono::steady_clock::now().time_since_epoch().count()));c::Client client(std::move(options));
    const auto game=client.GameplayGlobals();auto players=client.PlayerRecords();players->Initialize([](auto,auto){});
    std::vector<o::RiftTypeRecord> types;std::vector<o::RiftTypeFrames> frames;std::vector<o::SquidDisplayShape> shapes;auto storage=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,shapes,nullptr,game->Authority(),game->GameAux());const_cast<std::shared_ptr<c::RawSurfaceStorage>&>(client.SurfaceStorageIfInitialized())=storage;
    storage->BindTransmissionDevices({[](auto){throw std::logic_error("unselected broadcast");},[](auto)->bool{throw std::logic_error("unselected connected");},[](auto,auto){throw std::logic_error("unselected send");}}); // 세 실제 외부 경계는 이번 등록/NoWorld 관측에서 선택되면 실패한다.
    const auto unused=[](auto&&...){throw std::logic_error("unselected dispatch hook");};o::RawPacketDispatch dispatch(o::OriginalEdition::Patch1078,{[]{return 17U;},unused,unused,unused,unused});
    dispatch.Observe(0x32,[](auto){});dispatch.Version(0x32,1,0);dispatch.RequireLength(0x32,32);dispatch.RegisterCanonicalDirect(0x32,0x0044dc20U,unused);const auto previous=dispatch.SnapshotReceiver(0x32); // 기존32h 정체성을 보존하는지 관측한다.
    c::InstallNativeGameplayPacketReceivers(dispatch,game,storage);std::cout<<"preserve\t"<<(previous==dispatch.SnapshotReceiver(0x32))<<'\n';
    constexpr std::array<unsigned,26> kinds{0x2c,0x2d,0x2e,0x30,0x31,0x33,0x34,0x35,0x38,0x39,0x3a,0x3b,0x3c,0x4a,0x4b,0x53,0x5b,0x62,0x65,0x6a,0x70,0x73,0x74,0x7a,0x7e,0x86}; // 독립 입력은 번호만 제공하며 주소와 길이는 실제 등록에서 읽는다.
    for(auto type:kinds){const auto& row=dispatch.Registration(type);const auto fixed=dispatch.SnapshotReceiver(type);c::BindNativeGameplayPacketReceiver(dispatch,type);std::cout<<"row\t"<<type<<'\t'<<fixed->nativeEntry<<'\t'<<row.length<<'\t'<<unsigned(row.version)<<'\t'<<unsigned(row.mismatch)<<'\t'<<bool(row.observer)<<'\t'<<bool(row.packetObserver)<<'\t'<<(fixed==dispatch.SnapshotReceiver(type))<<'\n';} // 전체26행과 같은 F 대여를 관측한다.
    for(auto type:kinds){std::string error;try{dispatch.InvokeDirect(type,1,nullptr,{});}catch(const std::exception& e){error=e.what();}std::cout<<"noWorld\t"<<type<<'\t'<<Hex(error)<<'\n';} // packet보다 현재 Session 부재를 먼저 요구한다.
    std::vector<std::uint8_t> packet;std::string trace,mode;std::optional<std::string> detail;
    storage->BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){trace+=std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";if(mode=="mutate"){packet[4]=2;packet[5]=packet[6]=packet[7]=0;packet[8]=2;packet[13]=2;packet[14]=0;}if(mode=="throw")throw std::runtime_error("observer stop");}); // 현재 물리를 수정하는 정상복귀와 첫 예외를 구별한다.
    for(auto type:kinds){for(const auto name:{"normal","receive","sentinel","mutate","throw","short"}){mode=name;packet.assign(mode=="short"?0:32,0xa5);trace.clear();if(!packet.empty()){packet[4]=3;packet[5]=packet[6]=packet[7]=0;packet[8]=3;packet[13]=3;packet[14]=0;if(mode=="sentinel"||mode=="mutate"||mode=="throw"){std::fill(packet.begin()+4,packet.begin()+8,std::uint8_t{255});packet[8]=packet[13]=packet[14]=255;}}std::string error;try{dispatch.Registration(type).NotifyObserver(packet,mode=="receive"?0:1);}catch(const std::out_of_range&){error="range";}catch(const std::exception& e){error=e.what();}std::cout<<"observer\t"<<type<<'\t'<<mode<<'\t'<<Hex(error)<<'\t'<<Hex(trace)<<'\t'<<Hex(packet)<<'\n';}} // NULL·빈·다섯 mutable 관찰기의 전체 결과를 출력한다.
    for(const auto name:{"version","policy","length","observer","entry","missing","unknown"}){c::InstallNativeGameplayPacketReceivers(dispatch,game,storage);const std::string selected=name;if(selected=="version")dispatch.Version(0x7a,2,0);if(selected=="policy")dispatch.Version(0x7a,1,8);if(selected=="length")dispatch.RequireLength(0x7a,1);if(selected=="observer")dispatch.Observe(0x7a,{});if(selected=="entry")dispatch.RegisterCanonicalDirect(0x7a,123,unused);if(selected=="missing")dispatch.RegisterCanonical(0x7a,{});std::string error;try{c::BindNativeGameplayPacketReceiver(dispatch,selected=="unknown"?1:0x7a);}catch(const std::exception& e){error=e.what();}std::cout<<"reject\t"<<selected<<'\t'<<Hex(error)<<'\n';} // 실제 setter 파손의 대여 거부를 출력한다.
    return 0;
}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
