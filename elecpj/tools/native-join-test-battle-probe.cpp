// 실제 Client의 공개 JoinNativeTestBattle과 직접1bh를 창/프레임/소켓 없이 관측한다.
#include "client/NativeJoinTestBattle.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientSubscriberGlobals.h"
#include "client/ClientPacketRecord.h"
#include "client/ClientPacketSources.h"
#include "client/ClientDiagnostics.h"
#include "client/RawSurfaceWorld.h"
#include <chrono>
#include <fstream>
#include <iomanip>
#include <iostream>
#include <sstream>

namespace { // 외부 입력/Source 선택 관측만 제어하며 제품 본문을 대체하지 않는다.
namespace c=netstorm::client;namespace o=netstorm::o; // 실제 제품 타입 별칭이다.
// 전체 원문 BYTE를 고정 hex로 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream out;out<<std::hex<<std::setfill('0');for(const auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // 미사용 물리도 모두 출력한다.
// NUL 포함 현재 좁은 문자열의 실제 UTF-8 BYTE를 출력한다.
std::string Hex(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 한 독립 Client의 장기720BYTE와 이름/주소/Source 실패 관측을 준비한다.
void Run(unsigned id,const std::string& name,const std::filesystem::path& work) {
    const auto root=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path();c::ClientOptions options;options.gameDirectory=root/"originals";options.noAudio=true;options.userData=netstorm::platform::UserDataRoot(work);c::Client client(std::move(options));
    const auto game=client.GameplayGlobals();const auto local=client.LocalStateGlobals();const auto subscribers=game->Subscribers();
    for(unsigned block=0;block<5;++block)for(unsigned word=0;word<36;++word)local->Blocks()[block][word]=0xa0b0c000U+id*1024+block*64+word; // 쓰지 않은 인접 DWORD도 식별하는 명시 입력이다.
    local->State().phase[0]=33;local->State().current[0]=6;game->Server()=true;game->GameServerPort()=0x12345678;subscribers->MySubscriber()=0xfedcba98;
    std::string handle="zsimpson",address="tcp,127.0.0.1:6799,c";
    if(name=="greer")handle="jgreer";if(name=="demarest")handle="kdemarest";if(name=="bratton")handle="tbratton";if(name=="mixed")handle="ZsImPsOn";if(name=="denied")handle="visitor";if(name=="suffix")handle="zsimpsonx";if(name=="empty-name")handle="";if(name=="high-name")handle="\xe9simpson";
    if(name=="empty-address")address="";if(name=="last-address")address=std::string(31,'A');if(name=="long-address")address=std::string(32,'B');if(name=="unterminated")address=std::string(64,'C');
    subscribers->Handle().fill(0);std::copy(handle.begin(),handle.end(),subscribers->Handle().begin());local->TestBattleAddress().fill(0);std::copy(address.begin(),address.end(),local->TestBattleAddress().begin());
    if(name=="pending")local->ZonePending()=1;if(name=="pending-high")local->ZonePending()=0x80000000U;
    if(name=="header")game->GameAux()->BattleStartPeerHeader()={0x97,0xff,3};if(name=="header-large")game->GameAux()->BattleStartPeerHeader()={0x1b,0x81,65535};
    const bool noStorage=name=="denied-no-storage"||name=="allowed-no-storage";if(name=="denied-no-storage") {subscribers->Handle().fill(0);subscribers->Handle()[0]='x';}
    std::vector<o::RiftTypeRecord> types;std::vector<o::RiftTypeFrames> frames;std::vector<o::SquidDisplayShape> shapes;std::shared_ptr<c::RawSurfaceStorage> storage;
    if(!noStorage){storage=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,shapes,nullptr,game->Authority(),game->GameAux());const_cast<std::shared_ptr<c::RawSurfaceStorage>&>(client.SurfaceStorageIfInitialized())=storage;}
    const auto record=client.PacketRecordOwner();if(name=="record"||name=="record-pending"||name=="record-empty")record->Requested()=0x80000000U;if(name=="record-pending")local->ZonePending()=1;if(name=="record-empty")local->TestBattleAddress()[0]=0;
    std::string trace,error;bool failed=false;unsigned selected=0;
    try {
        if(name=="missing-source")c::JoinNativeTestBattle(client,{});
        else c::JoinNativeTestBattle(client,[&] { ++selected;trace+="select:"+std::to_string(local->State().current[0])+":"+std::to_string(local->State().current[31])+";";if(name=="source-mutates") {game->GameServerPort()=7;local->State().next[0]=19;}
            if(name=="menu-missing"||name=="source-mutates")return c::NativeBattleSource{};throw std::runtime_error("observer Source stop"); }); // 실제 Source 선택 지점에서만 중단하며 앞선 현재7 쓰기를 관측한다.
    }catch(const std::out_of_range&) {failed=true;error="range";}catch(const std::exception& ex) {failed=true;error=ex.what();}
    const auto state=local->Blocks(); // 전체 물리는 실제 장기 owner에서 읽고 별도 상태 진행을 하지 않는다.
    const auto file=work/"Diagnostics/00000000.FEDCBA98.c.dat";const bool exists=std::filesystem::is_regular_file(file);std::vector<std::uint8_t> bytes;if(exists){std::ifstream input(file,std::ios::binary);bytes.assign(std::istreambuf_iterator<char>(input),{});}
    std::cout<<"case\t"<<id<<'\t'<<name<<'\t'<<failed<<'\t'<<Hex(error)<<'\t'<<Hex(trace)<<'\t'<<selected<<'\n';
    std::cout<<"state\t"<<Hex({reinterpret_cast<const std::uint8_t*>(state.data()),sizeof(state)})<<'\n'<<"globals\t"<<game->Server()<<'\t'<<local->ZonePending()<<'\t'<<game->GameServerPort()<<'\t'<<subscribers->MySubscriber()<<'\t'<<record->Requested()<<'\n';
    std::cout<<"handle\t"<<Hex(subscribers->Handle())<<"\naddress\t"<<Hex(local->TestBattleAddress())<<"\nwarning\t"<<Hex(std::string_view(client.DiagnosticGlobals().log.buffer.data()))<<"\nrecord\t"<<exists<<'\t'<<Hex(bytes)<<'\n';
}
}
// 자기 out 하위의 고유 사용자 루트만 만들며 실제 게임 실행/Run/화면/외부 서버에 접근하지 않는다.
int main() { try {const auto base=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path()/"elecpj/out/e1776-files"/std::to_string(std::chrono::steady_clock::now().time_since_epoch().count());unsigned id=0;for(const auto name:{"normal","greer","demarest","bratton","mixed","denied","suffix","empty-name","high-name","empty-address","last-address","long-address","unterminated","pending","pending-high","header","header-large","record","record-pending","record-empty","missing-source","menu-missing","source-mutates","denied-no-storage","allowed-no-storage"})Run(id++,name,base/name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
