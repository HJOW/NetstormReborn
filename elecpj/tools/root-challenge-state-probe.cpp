// 실제 CPP CCh 생성자/float32 좌표를 링크해 전체BYTE/IEEE 비트를 출력한다. 게임/GUI/소켓 IO는 없다.
#include "root/ChallengeState.h"
#include <array>
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>

namespace { // 원문 물리와 좌표를 정수/hex로만 직렬화한다.
// 실제 BYTE 전체를 ASCII hex로 출력한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream text;for(const auto byte:bytes)text<<std::hex<<std::setw(2)<<std::setfill('0')<<static_cast<unsigned>(byte);return text.str(); }
// 실제 float32 저장 결과의 비트를 출력한다. 소수점 문자열 반올림을 거치지 않는다.
void Point(std::string_view name,std::size_t index,const netstorm::root::ChallengePoint& point) { std::cout<<name<<'\t'<<index<<'\t'<<std::bit_cast<std::uint32_t>(point[0])<<'\t'<<std::bit_cast<std::uint32_t>(point[1])<<'\n'; }
}

// 최초BSS·기존0번 보존·initialized 비영 재사용의 세 독립 사례를 출력한다.
int main() {
    for(unsigned mode=0;mode<3;++mode){ // 각 CCh 입력과 별도 geometry 전역을 독립 구성한다.
        std::array<std::uint8_t,netstorm::root::kRootChallengeBytes> bytes{};for(std::size_t at=0;at<bytes.size();++at)bytes[at]=static_cast<std::uint8_t>(at*37+mode*11); // 미작성 tail DWORD를 드러내는 고정 입력이다.
        netstorm::root::ChallengeGeometry geometry{};geometry.grid[0]={1.25f,-2.5f};geometry.ring[0]={3.5f,-4.75f};
        if(mode==2){geometry.initialized=7;geometry.width=-13;geometry.height=29;geometry.radii={11.5f,12.5f};geometry.origin={13.5f,14.5f};} // 비영 최초 관문은 현재 모든 좌표를 보존한다.
        netstorm::root::ConstructChallengeState(bytes,geometry);std::cout<<"case\t"<<mode<<'\t'<<geometry.initialized<<'\t'<<geometry.width<<'\t'<<geometry.height<<'\n';std::cout<<"bytes\t"<<Hex(bytes)<<'\n';Point("radii",0,geometry.radii);Point("origin",0,geometry.origin);
        for(std::size_t index=0;index<geometry.ring.size();++index)Point("ring",index,geometry.ring[index]); //0번을 포함한 실제 저장 비트 전부를 관측한다.
        for(std::size_t index=0;index<geometry.grid.size();++index)Point("grid",index,geometry.grid[index]); //40개 현재 격자의 전체 float32 비트다.
    }
}
