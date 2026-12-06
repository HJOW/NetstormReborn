// CPP 장기 GameAux의 실제 ProcessForm 머리/선언DWORD와 Storage 대여 사이 수명을 창 없이 관측한다.
#include "client/RawSurfaceWorld.h"
#include "o/RawGameAuxState.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 독립 입력과 관측만 정의하며 실제 owner/reset/대여는 제품 API다.
namespace c=netstorm::client;namespace o=netstorm::o; // 공개 제품 타입의 지역 별칭이다.
// 같은 열 순서로 실제 현재 두BYTE 뷰 열 개를 빌린다.
auto Headers(o::RawGameAuxState& owner){return std::array{owner.GunProcessHeader(),owner.FlyerProcessHeader(),owner.SunAviaryHeader(),owner.WindAviaryHeader(),owner.RainAviaryHeader(),owner.BombTimerHeader(),owner.DaisProcessHeader(),owner.ConstructionHeader(),owner.FireAnimationHeader(),owner.RotateAnimationHeader()};}
// 현재 전체 머리와 같은 원래 주소/서로 다른 주소를 출력한다.
void Print(std::string_view name,o::RawGameAuxState& owner,const std::array<std::span<std::uint8_t,2>,10>& original){const auto headers=Headers(owner);std::ostringstream image;image<<std::hex<<std::setfill('0');bool same=true,distinct=true;for(std::size_t index=0;index<headers.size();++index){same=same&&headers[index].data()==original[index].data();for(std::size_t other=0;other<index;++other)distinct=distinct&&headers[index].data()!=headers[other].data();for(auto byte:headers[index])image<<std::setw(2)<<unsigned(byte);}const auto& path=owner.PathPacketHeader();std::cout<<"snapshot\t"<<name<<'\t'<<image.str()<<'\t'<<owner.BombTimerInitialLength()<<'\t'<<unsigned(path.packetId)<<'\t'<<unsigned(path.packetFlags)<<'\t'<<path.packetLength<<'\t'<<same<<'\t'<<distinct<<'\n';} // 모든 현재 BYTE/DWORD와 주소 정체성을 비교 가능한 값으로 기록한다.
}
// 실제 같은 GameAux를 Storage에 빌려 주며 World/Kernel/파일/소켓을 만들지 않는다.
int main(){try{const auto owner=std::make_shared<o::RawGameAuxState>();const auto original=Headers(*owner);Print("initial",*owner,original);for(std::size_t index=0;index<original.size();++index){original[index][0]=static_cast<std::uint8_t>(0x80+index);original[index][1]=static_cast<std::uint8_t>(0xf0+index);} // 각 독립 머리에 서로 다른 현재 BYTE를 쓴다.
    owner->BombTimerInitialLength()=0x87654321U;owner->PathPacketHeader()={0xee,0xff,0xfedcba98U};owner->ResetForGeneralWorld();Print("reset",*owner,original);
    std::vector<o::RiftTypeRecord> types(188);std::vector<o::RiftTypeFrames> frames;for(unsigned index=0;index<188;++index)frames.emplace_back(std::vector<o::FrameCode>{});std::vector<o::SquidDisplayShape> shapes(188);c::RawSurfaceStorage storage(o::OriginalEdition::Patch1078,types,frames,shapes,nullptr,{},owner);std::cout<<"owner\t"<<(storage.GameAux()==owner)<<'\n'; // 동일 장기 owner 주소만 결합하고 별도 상태 사본을 만들지 않는다.
    {const auto use=storage.AcquirePrepared();Print("prepared",*storage.GameAux(),original);}Print("preparedReleased",*owner,original);
    {const auto use=storage.Acquire();Print("general",*storage.GameAux(),original);}Print("generalReleased",*owner,original);
    o::RawGameAuxState other;Print("independent",other,original);
    for(const auto value:{0U,1U,65535U,65536U,0x80000000U,0xffffffffU}){owner->BombTimerInitialLength()=value;std::cout<<"length\t"<<value<<'\t'<<owner->BombTimerInitialLength()<<'\n';} // 최소4/WORD 좁히기 전 DWORD 경계값을 조회한다.
    return 0;
}catch(const std::exception& e){std::cerr<<e.what()<<'\n';return 1;}}
