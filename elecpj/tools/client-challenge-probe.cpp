// 창/게임/소켓 없이 실제 CPP ClientChallengeGlobals의 공개 생성/재사용/현재 포인터를 관측한다.
#include "client/ClientChallengeGlobals.h"
#include <algorithm>
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // JS 기대값을 계산하지 않고 실제 CPP 결과의 BYTE/float 비트만 출력한다.
// 같은 실제 버퍼의 모든 BYTE를 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // 물리 순서 그대로 직렬화한다.
// 한 실제 float32 점의 저장 비트를 출력한다.
void Point(const char* name,std::size_t index,const netstorm::o::ChallengePoint& point) { std::cout<<name<<'\t'<<index<<'\t'<<std::bit_cast<std::uint32_t>(point[0])<<'\t'<<std::bit_cast<std::uint32_t>(point[1])<<'\n'; }
// 같은 Client를 여러 번 준비하고 진단 callback 뒤 현재 포인터를 바꾸는 독립 입력도 제공한다.
void Run(unsigned mode) {
    netstorm::client::ClientChallengeGlobals owner;auto& geometry=owner.Geometry();geometry.grid[0]={1.25F,-2.5F};geometry.ring[0]={3.5F,-4.75F};unsigned calls{},error{};std::span<std::uint8_t> other;
    if(mode==2){geometry.initialized=7;geometry.width=17;geometry.height=29;geometry.firstRadius=11.5F;geometry.secondRadius=12.5F;geometry.originX=13.5F;geometry.originY=14.5F;}
    try {
        owner.Prepare([&]{++calls;});
        if(mode==1){std::fill(owner.Bytes().begin(),owner.Bytes().end(),std::uint8_t{0xa5});geometry.grid[3][1]=123.25F;geometry.ring[2][0]=-77.5F;owner.Prepare([&]{++calls;});}
        if(mode==3){std::fill(owner.Bytes().begin(),owner.Bytes().end(),std::uint8_t{0xa5});geometry.initialized=0;owner.Prepare([&]{++calls;});}
        if(mode==4){const auto first=owner.Current();owner.Current()=0;owner.Prepare([&]{++calls;});other=owner.Bytes();std::fill(other.begin(),other.end(),std::uint8_t{0xa5});geometry.initialized=0;owner.Prepare([&]{++calls;owner.Current()=first;});}
        if(mode==5){owner.Current()=99;geometry.initialized=0;owner.Prepare([&]{++calls;});}
    }catch(const std::logic_error&){error=1;}
    std::cout<<"case\t"<<mode<<'\t'<<owner.Current()<<'\t'<<calls<<'\t'<<error<<'\t'<<geometry.initialized<<'\t'<<geometry.width<<'\t'<<geometry.height<<'\n';
    if(!error)std::cout<<"bytes\t"<<Hex(owner.Bytes())<<'\n';if(!other.empty())std::cout<<"other\t"<<Hex(other)<<'\n';
    Point("radii",0,{geometry.firstRadius,geometry.secondRadius});Point("origin",0,{geometry.originX,geometry.originY});
    for(std::size_t index=0;index<geometry.ring.size();++index)Point("ring",index,geometry.ring[index]); // 실제 링0..8을 순서대로 출력한다.
    for(std::size_t index=0;index<geometry.grid.size();++index)Point("grid",index,geometry.grid[index]); // 미작성 grid0도 그대로 출력한다.
}
}
// 각 독립 입력에서 같은 제품 클래스의 public 본문만 실행한다.
int main() { try{for(unsigned mode=0;mode<6;++mode)Run(mode);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} } // 각 모드가 끝나면 실제 C++ 소유자도 반납한다.
