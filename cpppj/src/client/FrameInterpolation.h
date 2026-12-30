// 완성된 원본 팔레트 화면 두 장에서 표시 전용 중간 그림을 만든다. 논리 버퍼·팔레트·시계는 수정하지 않는다.
#pragma once
#include <cstdint>
#include <span>
#include <vector>

namespace netstorm::client { // 플랫폼 출력기와 분리한 결정적인 전체 화면 보간이다.
// 원본 논리 버퍼를 건드리지 않고 최종 표시 화면에만 더할 커서 등 인덱스 그림이다.
struct FrameOverlay {
    std::span<const std::uint8_t> indices,opacity; // 같은 크기의 색 번호와0/255 투명도다. Push 호출 동안만 빌린다.
    int width{},height{},x{},y{}; // 그림 크기와 논리 화면 왼쪽 위 위치다.
};
// 같은 장면의 연속 스냅샷을 보관한다. Push 뒤 Midpoint/Current를 순서대로 표시하면 원본 한 구간당 두 표본이다.
class FrameInterpolation {
public:
    // 모드/장면/화면 크기 전환 때 이전 장면과 섞이지 않도록 모든 이력을 버린다.
    void Reset();
    // 8비트 논리 화면과 그 시각의 BGRX 팔레트를 복사한다. 크기 변경·첫 입력은 원본 그림으로 시작한다.
    void Push(std::span<const std::uint8_t> pixels,int pitch,int width,int height,std::span<const std::uint32_t,256> palette,FrameOverlay overlay={},std::span<const std::uint32_t> composed={}); // 선택적 RGB 합성은 커서보다 먼저 적용한다.
    // 현재 스냅샷의 논리 치수다. Reset 직후에는0이다.
    int Width() const;
    // 현재 스냅샷의 논리 세로 크기를 돌려준다.
    int Height() const;
    // 표시 전용 BGRA의 중간/현재 그림이다. 다음 Push/Reset까지 유효하며 외부 쓰기는 허용하지 않는다.
    std::span<const std::uint32_t> Midpoint() const;
    // 표시 전용 BGRA의 현재 그림을 돌려준다.
    std::span<const std::uint32_t> Current() const;
    // 마지막 Push가 찾은 논리 이동을 scale배(짝수) 그림에 적용해 같은 시각의 중간 그림을 만든다. 두 입력은 Push한 두 시각의 scale배 BGRA다. (2026-12-30 CP1594: 향상된 에셋의 두 배 출력용)
    void ScaledMidpoint(std::span<const std::uint32_t> previous,std::span<const std::uint32_t> current,int scale,std::vector<std::uint32_t>& output) const;
    // 서로 다른 두 유효 입력을 이용해 보간할 수 있는지 확인한다. 정지 그림도 유효한 연속 입력이다.
    bool HasHistory() const;
private:
    struct BlockFlow { int forwardX{},forwardY{},backwardX{},backwardY{};bool still{}; }; // 격자 하나의 양방향 이동과 정지 여부다.
    enum class Method { Copy,Average,Flow }; // 중간 그림을 만든 방법이다: 현재 그림 그대로, 같은 위치 평균, 격자 이동.
    Method method_{Method::Copy};std::vector<BlockFlow> flows_; // 마지막 Push의 방법과 격자별 이동이다.
    int width_{},height_{}; // 이력 그림의 논리 가로/세로 크기다.
    bool history_{}; // 같은 크기의 이전 입력이 존재하는지 나타낸다.
    std::vector<std::uint32_t> previous_,current_,midpoint_; // 원본 두 시각과 표시 전용 중간 BGRA를 각각 소유한다.
    std::vector<std::uint8_t> previousIndices_,indices_; // 팔레트만 바뀐 정지 그림을 실제 이동과 구별하는 복사본이다.
};
}
