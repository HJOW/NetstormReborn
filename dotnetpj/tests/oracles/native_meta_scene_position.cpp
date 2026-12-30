// 원본 메타 장면의 한 링 좌표 계산을 독립 관측한다.
#include <array>
#include <bit>
#include <cmath>
#include <cstdint>
#include <iostream>

// 해당 원본 식이 읽는 현재 링 반경과 중심이다.
struct Rings {
    // 두 축의 현재 링 반경이다.
    std::array<double,2> radius{};
    // 두 축의 현재 링 중심 좌표이다.
    std::array<float,2> origin{};
};

// 추출한 원본 식으로 선택된 슬롯의 float 좌표를 반환한다.
std::array<float,2> Position(int capacity,int slot,const Rings& rings,std::size_t ring) {
#include "position_portion.inc"
    return {x,y};
}

// 정원·슬롯·반경·중심의 경계 조합을 각각 관측한다.
int main() {
    // 원본의 양수 정원과 영·음수 경계다.
    const std::array<int,7> capacities{-1,0,1,2,3,39,50};
    const std::array<int,6> slots{-1,0,1,2,7,50};
    const std::array<double,4> radii{-22,0,22,60};
    const std::array<float,3> origins{-1000000.f,0.f,1000000.f};
    int index=0;
    // 관측마다 완전히 독립된 슬롯과 링을 사용한다.
    for (int capacity:capacities) for (int slot:slots) for (double radius:radii) for (float origin:origins) {
        Rings rings{{radius,0},{origin,-origin}};
        const auto p=Position(capacity,slot,rings,0);
        std::cout<<"P"<<index++<<"\t"<<std::bit_cast<std::uint32_t>(p[0])<<","<<std::bit_cast<std::uint32_t>(p[1])<<"\n";
    }
}
