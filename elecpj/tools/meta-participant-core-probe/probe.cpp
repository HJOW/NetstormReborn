// 실제 Client 참가자 Core 갱신의 144BYTE 전체와 조기 반환을 관측한다.
#include "client/ClientMain.h"
#include "client/ClientMetaPacketReceivers.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientChallengeGlobals.h"
#include "client/ClientCoreDataGlobals.h"
#include <iomanip>
#include <iostream>
// netstorm::client 네임스페이스를 c로 줄여 쓰는 별칭이다.
namespace c=netstorm::client;
// 선택한 DWORD만 x86 순서로 기록한다.
void Put(std::span<std::uint8_t> b,std::size_t at,std::uint32_t v){for(int i=0;i<4;++i)b[at+i]=static_cast<std::uint8_t>(v>>(8*i));}
// 장부의 모든 바이트를 현재 경계에서 기록한다.
void Out(const char* label,c::Client& client){std::cout<<label<<'\t';for(auto byte:client.CoreDataGlobals()->Records())std::cout<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(byte);std::cout<<std::dec<<'\n';}
// 참가자 Core 장부 전체를 16진으로 출력하고, main에서 상태별 갱신 결과를 차례로 관측한다.
int main(){auto root=std::filesystem::current_path();c::ClientOptions opts;opts.gameDirectory=root/"originals";opts.noAudio=true;opts.userData=netstorm::platform::UserDataRoot(root/"extracted/e2602-cpp-user-data");c::Client client(std::move(opts));auto game=client.GameplayGlobals();auto cs=client.ChallengeGlobals();c::RefreshClientMetaParticipantCore(client);Out("unknown",client);cs->Prepare([]{});game->player.playerKnown=1;game->player.battleOwner=1;c::RefreshClientMetaParticipantCore(client);Out("no-battle",client);auto own=cs->Participant(1),peer=cs->Participant(2),other=cs->Participant(3);Put(own,0xa4,5);peer[0x64]=1;Put(peer,0xa4,5);Put(peer,0xa8,2);Put(peer,4,12345);for(int i=0;i<10;++i)peer[0x54+i]=static_cast<std::uint8_t>(i+1);other[0x64]=1;Put(other,0xa4,6);Put(other,0xa8,3);game->world.missionPost=1;c::RefreshClientMetaParticipantCore(client);Out("mission",client);game->world.missionPost=0;c::RefreshClientMetaParticipantCore(client);Out("updated",client);}
