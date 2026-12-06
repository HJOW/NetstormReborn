// 공개 CPP Native Login 등록/대여·observer·NoWorld/Player 수신을 창·프레임·소켓 없이 관측한다.
#include "client/NativeLoginPacketReceivers.h"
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
    const auto root=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path();c::ClientOptions options;options.gameDirectory=root/"originals";options.noAudio=true;options.userData=netstorm::platform::UserDataRoot(root/"elecpj/out/e1789-files"/std::to_string(std::chrono::steady_clock::now().time_since_epoch().count()));c::Client client(std::move(options));
    const auto game=client.GameplayGlobals();auto players=client.PlayerRecords();players->Initialize([](auto,auto){});
    std::vector<o::RiftTypeRecord> types;std::vector<o::RiftTypeFrames> frames;std::vector<o::SquidDisplayShape> shapes;auto storage=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,shapes,nullptr,game->Authority(),game->GameAux());const_cast<std::shared_ptr<c::RawSurfaceStorage>&>(client.SurfaceStorageIfInitialized())=storage;
    storage->BindTransmissionDevices({[](auto){throw std::logic_error("unselected broadcast");},[](auto)->bool{throw std::logic_error("unselected connected");},[](auto,auto){throw std::logic_error("unselected send");}}); // 세 실제 외부 경계는 이번 등록/NoWorld 관측에서 선택되면 실패한다.
    const auto unused=[](auto&&...){throw std::logic_error("unselected dispatch hook");};o::RawPacketDispatch dispatch(o::OriginalEdition::Patch1078,{[]{return 17U;},unused,unused,unused,unused});
    dispatch.ObservePacket(0x67,[](auto packet,auto sending){o::ObserveMissionClientPacket(0x67,packet,sending,{});});dispatch.Version(0x67,1,0);dispatch.RequireLength(0x67,0xffff);dispatch.RegisterCanonicalDirect(0x67,0x004b4900U,unused);const auto previous=dispatch.SnapshotReceiver(0x67); // 별도67h의 기존 F 정체성은 설치가 보존해야 한다.
    c::InstallNativeLoginPacketReceivers(client,dispatch);std::cout<<"preserve\t"<<(previous==dispatch.SnapshotReceiver(0x67))<<'\n';
    constexpr std::array<unsigned,15> kinds{0x27,0x63,0x29,0x67,0x2b,0x2a,0x28,0x81,0x84,0x6e,0x72,0x3d,0x78,0x52,0x64}; // 독립 입력은 번호만 제공하고 주소/metadata는 실제 등록에서 읽는다.
    for(auto type:kinds){const auto& row=dispatch.Registration(type);const auto fixed=dispatch.SnapshotReceiver(type);c::BindNativeLoginPacketReceiver(dispatch,type);std::cout<<"row\t"<<type<<'\t'<<fixed->nativeEntry<<'\t'<<row.length<<'\t'<<unsigned(row.version)<<'\t'<<unsigned(row.mismatch)<<'\t'<<bool(row.observer)<<'\t'<<bool(row.packetObserver)<<'\t'<<(fixed==dispatch.SnapshotReceiver(type))<<'\n';} // 실제15행과 같은 F 재대여를 관측한다.
    for(auto type:kinds){if(type==0x52||type==0x64||type==0x67)continue;std::string error;try{dispatch.InvokeDirect(type,1,nullptr,{});}catch(const std::exception& e){error=e.what();}std::cout<<"noWorld\t"<<type<<'\t'<<Hex(error)<<'\n';} // 실제 현재 Session 부재가 packet/연결보다 먼저 선택된다.
    std::vector<std::uint8_t> packet;std::string trace,mode;std::optional<std::string> detail;
    storage->BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){trace+=std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";if(mode=="mutate"){packet[12]=4;packet[13]=10;packet[14]=packet[15]=packet[16]=0;}if(mode=="throw")throw std::runtime_error("observer stop");});
    for(const auto name:{"normal","receive","sentinel","mutate","throw","short","wrap"}){mode=name;packet.assign(mode=="short"?13:23,0xa5);trace.clear();if(packet.size()>=17){packet[12]=3;packet[13]=0x44;packet[14]=0x33;packet[15]=0x22;packet[16]=0x11;}if(mode=="sentinel"||mode=="mutate"||mode=="throw")std::fill(packet.begin()+12,packet.begin()+17,std::uint8_t{0xff});if(mode=="wrap"){packet[12]=254;packet[13]=packet[14]=0xff;}std::string error;try{dispatch.Registration(0x27).NotifyObserver(packet,mode=="receive"?0:1);}catch(const std::out_of_range&){error="range";}catch(const std::exception& e){error=e.what();}std::cout<<"observer\t"<<mode<<'\t'<<Hex(error)<<'\t'<<Hex(trace)<<'\t'<<Hex(packet)<<'\n';} // 실제 방향/진단 변경/예외와 WORD 감김의 전체 BYTE를 관측한다.
    for(const auto sender:{0U,1U,8U}){auto records=players->Records();for(std::size_t at=0;at<records.size();++at)records[at]=static_cast<std::uint8_t>(at*7+3);dispatch.InvokeDirect(0x52,sender,nullptr,{});std::cout<<"leave\t"<<sender<<'\t'<<Hex(records)<<'\n';} // 실제 Player 기록에 쓰는52h는 Session/packet을 요구하지 않는다.
    for(const auto name:{"version","policy","length","observer","entry","missing","unknown"}){c::InstallNativeLoginPacketReceivers(client,dispatch);const std::string selected=name;if(selected=="version")dispatch.Version(0x27,2,0);if(selected=="policy")dispatch.Version(0x27,1,8);if(selected=="length")dispatch.RequireLength(0x27,1);if(selected=="observer")dispatch.Observe(0x27,{});if(selected=="entry")dispatch.RegisterCanonicalDirect(0x27,123,unused);if(selected=="missing")dispatch.RegisterCanonical(0x27,{});std::string error;try{c::BindNativeLoginPacketReceiver(dispatch,selected=="unknown"?1:0x27);}catch(const std::exception& e){error=e.what();}std::cout<<"reject\t"<<selected<<'\t'<<Hex(error)<<'\n';} // 같은 실제 공개 setter의 metadata 파손과 대여 거부를 관측한다.
    return 0;
}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
