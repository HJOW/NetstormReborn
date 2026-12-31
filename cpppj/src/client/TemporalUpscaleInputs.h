// 완성된 2D 화면에서 시간 누적형 업스케일러(FSR 3.1)가 요구하는 입력을 만든다.
// 근거와 규칙: docs/dotnet-fsr31-design-2490-20261227.md. dotnetpj의 TemporalUpscaleInputs와 같은 값을 만든다.
#pragma once
#include <cstdint>
#include <span>
#include <vector>

// 게임 클라이언트의 네임스페이스다. 이 파일에는 TemporalUpscaleInputs 형식이 있다.
namespace netstorm::client {
// 연속한 두 화면과 카메라 이동량으로 픽셀별 움직임·깊이·반응 마스크를 만든다.
// 사용법: 표시할 화면마다 Build를 한 번 부르고 같은 크기의 Motion·Reactive·Depth를 업스케일러에 올린다.
// 게임은 완성된 화면 한 장만 만들므로 이전 화면과 직접 맞춰 본다. 같은 자리나 카메라만큼 옮긴 자리에서 색이 같으면 그 이동이 맞고,
// 유닛은 8×8 칸 단위로 가까운 이동을 찾는다. 끝내 설명되지 않는 픽셀은 반응 마스크로 표시해 누적하지 않게 한다. (2026-12-31 CP1607)
class TemporalUpscaleInputs {
public:
    static constexpr int kBlockSize=8; // 유닛 이동을 찾는 정사각 칸의 한 변이다.
    static constexpr int kSearchRadius=4; // 한 프레임에 찾는 유닛 이동의 최대 픽셀이다.
    static constexpr float kFixedDepth=0.25F; // 화면 위에 고정된 메뉴·글자의 깊이다. 0이 가장 가깝다.
    static constexpr float kWorldDepth=0.75F; // 카메라를 따라 움직이는 월드의 깊이다.
    // 새 화면의 입력을 만들고 이 화면을 다음 비교 기준으로 보관한다.
    // pixels는 폭×높이개의 32비트 색(채널 순서는 상관없다), cameraX·cameraY는 월드 카메라의 픽셀 좌표다. 월드가 없는 화면은 항상 같은 값을 준다.
    void Build(std::span<const std::uint32_t> pixels,int width,int height,int cameraX,int cameraY);
    int Width() const { return width_; } // 현재 폭이다.
    int Height() const { return height_; } // 현재 높이다.
    // 현재 픽셀에서 이전 위치까지의 이동이다. 픽셀마다 X(아래 16비트)·Y(위 16비트)의 반정밀도 실수를 담아 R16G16_FLOAT 텍스처로 올린다.
    std::span<const std::uint32_t> Motion() const { return motion_; }
    std::span<const std::uint8_t> Reactive() const { return reactive_; } // 누적하지 말아야 할 정도다. 0은 완전 누적, 255는 현재 색만 쓴다.
    std::span<const float> Depth() const { return depth_; } // 고정 표시와 월드의 앞뒤 관계다.
    bool Reset() const { return reset_; } // 이전 누적을 버려야 하면 참이다. 첫 화면, 크기 변경, 장면 전환에서 선다.
    int UnmatchedPixels() const { return unmatched_; } // 마지막 화면에서 설명되지 않은 픽셀 수다. 진단과 시험이 읽는다.
    bool Still() const { return still_; } // 마지막 화면이 바로 앞 화면과 완전히 같으면 참이다. 정지 화면의 누적이 끝났는지 셀 때 쓴다.
    // 눈으로 볼 진단 그림을 만든다. 회색은 원래 화면, 빨강은 누적하지 않음, 파랑은 고정 표시, 초록은 카메라와 다른 이동이다.
    // pixels는 같은 화면의 BGRA, moveX·moveY는 이번 카메라 이동이고 결과는 RGBA 바이트다.
    std::vector<std::uint8_t> Visualize(std::span<const std::uint32_t> pixels,int moveX,int moveY) const;
    static std::uint32_t PackMotion(int x,int y); // 정수 이동 하나를 Motion의 형식으로 바꾼다.
private:
    int MatchBlock(int left,int top,int right,int bottom,int dx,int dy); // 한 칸의 이동을 정하고 설명되지 않은 픽셀 수를 돌려준다.
    bool FillMatching(int left,int top,int bottom,int dx,int dy,float depth); // 폭이 가득 찬 칸 전체가 준 이동과 같으면 한 번에 기록하고 참을 돌려준다.
    bool Same(std::uint32_t color,int x,int y,int mx,int my) const; // 이전 화면의 옮긴 자리에 같은 색이 있는지 본다. 화면 밖은 다르다고 본다.
    std::vector<std::uint32_t> previous_,current_,motion_; // 앞 화면, 현재 화면, 픽셀별 이동이다.
    std::vector<std::uint8_t> reactive_; // 픽셀별 반응 마스크다.
    std::vector<float> depth_; // 픽셀별 깊이다.
    std::vector<int> rows_; // 여러 스레드가 나눠 처리할 칸 줄 번호다.
    int width_{},height_{},cameraX_{},cameraY_{},unmatched_{}; // 현재 크기, 직전 카메라 좌표, 설명되지 않은 픽셀 수다.
    bool reset_{true},still_{}; // 누적을 버릴지와 앞 화면과 같은지다.
};
}
