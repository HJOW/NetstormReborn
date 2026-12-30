// 원본 버퍼 불변·색/위치 중간값·장면 수명을 실제 표시 보간 본체로 검증한다.
#include "TestSupport.h"
#include "client/FrameInterpolation.h"
#include <algorithm>
#include <array>
#include <stdexcept>
#include <vector>
#include <limits>

namespace { // 게임/Win32 장치 없이 독립적으로 만든 원본 화면 입력이다.
using netstorm::client::FrameInterpolation; // 실제 제품과 같은 표시 본체다.
// 인덱스1은 빨강,2는 파랑이며 나머지는 회색인 독립 BGRX 팔레트다.
std::array<std::uint32_t,256> Palette() {
    std::array<std::uint32_t,256> palette{}; // 입력 화면과 별도로 소유한256색 표다.
    for (std::size_t index=0;index<palette.size();++index) palette[index]=static_cast<std::uint32_t>(index)*0x010101U; // 채널별 같은 밝기의 회색이다.
    palette[1]=0x00ff0000U;palette[2]=0x000000ffU;return palette;
}
}

// 줄 padding·원본 픽셀·팔레트를 수정하지 않으며 첫 그림과 정지 그림은 바이트 그대로 표시한다.
TEST_CASE(FrameInterpolation_OriginalImmutableAndStatic) {
    FrameInterpolation frames;const auto palette=Palette();const std::vector<std::uint8_t> source{1,2,99,99,2,1,88,88}; //2×2 화면의 두 padding BYTE도 원본에 속한다.
    const auto original=source;frames.Push(source,4,2,2,palette);
    CHECK(!frames.HasHistory() && frames.Width()==2 && frames.Height()==2);
    CHECK(frames.Current()[0]==0xffff0000U && frames.Current()[1]==0xff0000ffU);
    CHECK(std::equal(frames.Current().begin(),frames.Current().end(),frames.Midpoint().begin()));
    frames.Push(source,4,2,2,palette);CHECK(frames.HasHistory());
    CHECK(std::equal(frames.Current().begin(),frames.Current().end(),frames.Midpoint().begin()) && source==original && palette==Palette());
}

// 프레임 번호가 같아도 실제 표시 팔레트가 달라지면 색 중간값을 만든다.8비트 인덱스 평균은 허용하지 않는다.
TEST_CASE(FrameInterpolation_PaletteAndShapeColorMidpoint) {
    FrameInterpolation frames;auto palette=Palette();const std::vector<std::uint8_t> source(16*16,1); // 고정 그림에 걸리는 전체 팔레트 효과다.
    frames.Push(source,16,16,16,palette);palette[1]=0x000000ffU;frames.Push(source,16,16,16,palette);
    CHECK(frames.Current()[100]==0xff0000ffU && frames.Midpoint()[100]==0xff7f007fU);
    const std::vector<std::uint8_t> other(16*16,255);frames.Push(other,16,16,16,palette); // 그림 모양/색 전환도 같은 최종 화면 경계를 지난다.
    CHECK(frames.Current()[100]==0xffffffffU && frames.Midpoint()[100]==0xff7f7fffU);
}

// 같은 복잡한 윤곽의 팔레트 순환은 색 변화이며 화면 이동 후보가 있어도 위치를 바꾸지 않는다.
TEST_CASE(FrameInterpolation_PaletteCycleKeepsTexturedGeometry) {
    FrameInterpolation frames;auto before=Palette(),after=before;std::vector<std::uint8_t> source(35*19); // 실제와 같은 여러 색 인덱스의 정지 그림이다.
    for (std::size_t index=0;index<source.size();++index) source[index]=static_cast<std::uint8_t>(3+index%200); // 팔레트 변화로 이웃 색이 일치할 수 있는 윤곽이다.
    for (std::size_t index=3;index<203;++index) after[index]=before[index+1]; // 순환 팔레트를 한 칸 옮긴다.
    frames.Push(source,35,35,19,before);frames.Push(source,35,35,19,after);
    for (std::size_t index=0;index<source.size();++index) { // 모든 위치에서 해당 색의 정확한 중간값을 확인한다.
        const auto color=static_cast<std::uint32_t>(source[index]);CHECK(frames.Midpoint()[index]==(0xff000000U|color*0x010101U));
    }
}

// 움직이는8×8 그림의 중간 위치를 확인한다. 원본 두 그림을 겹쳐 반투명 잔상만 만드는 것으로 통과할 수 없다.
TEST_CASE(FrameInterpolation_MovingSpriteHasMiddlePosition) {
    FrameInterpolation frames;const auto palette=Palette();std::vector<std::uint8_t> first(32*24),second(32*24); // 검정 배경의 이동 전/후 독립 그림이다.
    for (int y=8;y<16;++y) { // 같은 높이의 그림을 정확히4픽셀 옮긴다.
        for (int x=8;x<16;++x) { first[y*32+x]=1;second[y*32+x+4]=1; } // 원본 두 그림의 기하를 직접 구성한다.
    }
    frames.Push(first,32,32,24,palette);frames.Push(second,32,32,24,palette);
    CHECK(frames.Midpoint()[12*32+8]==0xff000000U);
    CHECK(frames.Midpoint()[12*32+10]==0xffff0000U && frames.Midpoint()[12*32+17]==0xffff0000U);
    CHECK(frames.Midpoint()[12*32+19]==0xff000000U && frames.Current()[12*32+19]==0xffff0000U);
}

// 모든 픽셀이 움직이는 카메라/영상에도 같은 경계를 적용하며 중간 시각의 정확한 회색을 확인한다.
TEST_CASE(FrameInterpolation_FullFrameTranslation) {
    FrameInterpolation frames;const auto palette=Palette();std::vector<std::uint8_t> first(32*16),second(32*16); // 가로 이동을 구별할 단조 회색 화면이다.
    for (int y=0;y<16;++y) { // 모든 행을 같은2픽셀 이동으로 구성한다.
        // 첫 프레임은 회색 기울기로, 둘째 프레임은 그 기울기를 2픽셀 오른쪽으로 옮긴 값으로 채운다.
        for (int x=0;x<32;++x) { first[y*32+x]=static_cast<std::uint8_t>(20+x*5);second[y*32+x]=static_cast<std::uint8_t>(20+std::max(x-2,0)*5); }
    }
    frames.Push(first,32,32,16,palette);frames.Push(second,32,32,16,palette);
    CHECK(frames.Midpoint()[8*32+16]==(0xff000000U|95U*0x010101U));
    CHECK(frames.Current()[8*32+16]==(0xff000000U|90U*0x010101U));
}

// 생성/삭제·재시작·크기 전환은 기존 화면의 포인터나 이전 장면을 보존하지 않는다.
TEST_CASE(FrameInterpolation_ResetResizeAndInvalidInput) {
    FrameInterpolation frames;const auto palette=Palette();const std::vector<std::uint8_t> source(8*8,1); // 최초 장면의 독립 소유 입력이다.
    frames.Push(source,8,8,8,palette);frames.Push(source,8,8,8,palette);
    bool refused=false;try { frames.Push(source,7,8,8,palette); }catch (const std::invalid_argument&) { refused=true; }
    CHECK(refused && frames.HasHistory() && frames.Width()==8 && frames.Current()[0]==0xffff0000U);
    frames.Reset();CHECK(!frames.HasHistory() && frames.Width()==0 && frames.Midpoint().empty());
    frames.Push(source,8,8,8,palette);CHECK(!frames.HasHistory());
    const std::vector<std::uint8_t> resized(4*4,2);frames.Push(resized,4,4,4,palette);
    CHECK(!frames.HasHistory() && frames.Width()==4 && frames.Current()[0]==0xff0000ffU && frames.Midpoint()[0]==0xff0000ffU);
}

// 커서 복사본의 투명도·잘린 위치·이동도 보간하며 원본 DIB와 커서 자산에는 쓰지 않는다.
TEST_CASE(FrameInterpolation_OverlayAndClippingPreserveOriginal) {
    FrameInterpolation frames;const auto palette=Palette();const std::vector<std::uint8_t> background(32*24),cursor(8*8,1),opacity(8*8,255); // 화면과 커서는 별도 원본 자산이다.
    auto mask=opacity;mask[0]=0;
    frames.Push(background,32,32,24,palette,{cursor,mask,8,8,8,8});
    frames.Push(background,32,32,24,palette,{cursor,mask,8,8,12,8});
    CHECK(frames.Current()[8*32+12]==0xff000000U && frames.Current()[9*32+12]==0xffff0000U);
    CHECK(frames.Midpoint()[12*32+10]==0xffff0000U && frames.Midpoint()[12*32+8]==0xff000000U);
    CHECK(std::all_of(background.begin(),background.end(),[](auto pixel) { return pixel==0; }) && mask[0]==0 && cursor==std::vector<std::uint8_t>(64,1));
    frames.Push(background,32,32,24,palette,{cursor,opacity,8,8,-4,-4});CHECK(frames.Current()[0]==0xffff0000U && frames.Current()[4]==0xff000000U);
    frames.Push(background,32,32,24,palette,{cursor,opacity,8,8,std::numeric_limits<int>::max(),std::numeric_limits<int>::max()});
    CHECK(std::all_of(frames.Current().begin(),frames.Current().end(),[](auto pixel) { return pixel==0xff000000U; }));
}

// 홀수 이동은 반 픽셀을 만들고 작은 화면의 부분 블록·반대 방향 이동도 같은 경계를 지난다.
TEST_CASE(FrameInterpolation_OddMotionAndPartialBlocks) {
    FrameInterpolation frames;const auto palette=Palette();std::vector<std::uint8_t> first(35*19),second(35*19); //8의 배수가 아닌 가로/세로다.
    for (int y=0;y<19;++y) { // 모든 실제 행의 회색 기울기를 한 픽셀 움직인다.
        // 한 행에 회색 기울기를 채우고 다음 장면은 1픽셀 옮긴 값을 채운다.
        for (int x=0;x<35;++x) { first[y*35+x]=static_cast<std::uint8_t>(20+x*4);second[y*35+x]=static_cast<std::uint8_t>(20+std::max(x-1,0)*4); }
    }
    frames.Push(first,35,35,19,palette);frames.Push(second,35,35,19,palette);
    CHECK(frames.Midpoint()[9*35+16]==(0xff000000U|82U*0x010101U));
    frames.Push(first,35,35,19,palette);CHECK(frames.Midpoint()[9*35+16]==(0xff000000U|82U*0x010101U));
    CHECK(frames.Current().size()==35*19 && frames.Midpoint().back()!=0);
}
