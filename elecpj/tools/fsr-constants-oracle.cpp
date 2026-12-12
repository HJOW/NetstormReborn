// 공식 C++ CPU 상수의 비트를 고정 입력별 TSV로 출력한다. 게임이나 창을 실행하지 않는다.
// 사용: fsr_constants_oracle > 새TSV. 생성 결과와 JS 단정도 계산을 독립적으로 대조한다.
#include "client/FsrConstants.h"
#include <array>
#include <cstdint>
#include <iostream>

// 제품 기본 화면과 확대 12종, 작은 합성 화면·비정수 배율·반올림 경계를 대조한다.
int main() {
    // 각 행은 입력 폭·높이와 출력 폭·높이이며 실제 GPU 장치를 요구하지 않는다.
    constexpr std::array<std::array<int, 4>, 19> cases{{
        {1280,720,1920,1080}, {1280,800,1920,1200}, {1280,960,1920,1440}, {1280,1024,1920,1536},
        {1280,720,2560,1440}, {1280,800,2560,1600}, {1280,960,2560,1920}, {1280,1024,2560,2048},
        {1280,720,3840,2160}, {1280,800,3840,2400}, {1280,960,3840,2880}, {1280,1024,3840,3072},
        {8,6,48,36}, {8,6,96,72}, {1,1,1,1}, {1279,719,3837,2157},
        {853,479,1920,1080}, {1024,768,1280,960}, {16384,8192,32768,16384},
    }};
    // 각 공식 CPU 결과의 uint32를 원래 벡터 순서로 직렬화한다.
    for (const auto& sizes : cases) {
        const auto constants = netstorm::client::ComputeFsrEasuConstants(static_cast<float>(sizes[0]), static_cast<float>(sizes[1]), static_cast<float>(sizes[2]), static_cast<float>(sizes[3])); // 같은 입력으로 공식 헤더를 호출한다.
        std::cout << sizes[0] << '\t' << sizes[1] << '\t' << sizes[2] << '\t' << sizes[3]; // 고정 네 치수 뒤에 16개 비트를 십진수로 출력한다.
        // 벡터와 성분 순서는 C++ 상수 버퍼 및 WebGL uniform4uiv와 같다.
        for (const auto& vector : {constants.con0, constants.con1, constants.con2, constants.con3}) {
            // 값 앞에 탭을 붙여 행 끝 공백 없이 동일한 열을 기록한다.
            for (const auto value : vector) std::cout << '\t' << value;
        }
        std::cout << '\n';
    }
}
