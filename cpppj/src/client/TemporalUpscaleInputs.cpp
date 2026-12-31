// 완성된 2D 화면에서 FSR 3.1의 움직임·깊이·반응 마스크를 만드는 구현이다.
// 판정 순서와 동률 규칙은 dotnetpj의 TemporalUpscaleInputs.cs와 같아야 한다. 한쪽을 고치면 다른 쪽도 고친다. (2026-12-31 CP1607)
#include "client/TemporalUpscaleInputs.h"
#include <algorithm>
#include <atomic>
#include <cstdlib>
#include <cstring>
#include <execution>
#include <numeric>
#include <stdexcept>
#include <utility>
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <DirectXPackedVector.h>

// 게임 클라이언트의 네임스페이스다. 이 파일은 시간 누적 입력의 계산을 담는다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 상수다: kResetShare.
namespace {
constexpr double kResetShare=0.6; // 설명되지 않는 픽셀의 비율이 이 값을 넘으면 장면이 바뀐 것으로 보고 누적을 버린다.
}
std::uint32_t TemporalUpscaleInputs::PackMotion(int x,int y) {
    using DirectX::PackedVector::XMConvertFloatToHalf; // Windows SDK의 반정밀도 변환이다. ARM64에서도 같은 값을 만든다.
    return std::uint32_t{XMConvertFloatToHalf(static_cast<float>(x))}|(std::uint32_t{XMConvertFloatToHalf(static_cast<float>(y))}<<16);
}
void TemporalUpscaleInputs::Build(std::span<const std::uint32_t> pixels,int width,int height,int cameraX,int cameraY) {
    if (width<=0 || height<=0 || pixels.size()!=static_cast<std::size_t>(width)*static_cast<std::size_t>(height)) throw std::invalid_argument("업스케일 입력의 화면 크기 불일치");
    const bool resized=width!=width_ || height!=height_;
    if (resized) {
        width_=width;height_=height;const auto count=pixels.size();
        previous_.assign(count,0);current_.assign(count,0);motion_.assign(count,0);reactive_.assign(count,0);depth_.assign(count,0.0F);
        rows_.resize(static_cast<std::size_t>((height+kBlockSize-1)/kBlockSize));std::iota(rows_.begin(),rows_.end(),0);
    }
    std::memcpy(current_.data(),pixels.data(),pixels.size_bytes());
    const auto dx=std::int64_t{cameraX}-cameraX_,dy=std::int64_t{cameraY}-cameraY_;cameraX_=cameraX;cameraY_=cameraY;
    const bool jumped=std::abs(dx)>=width || std::abs(dy)>=height; // 화면을 벗어나는 순간 이동은 이어 볼 부분이 없다.
    still_=!resized && std::memcmp(current_.data(),previous_.data(),pixels.size_bytes())==0;
    if (resized || jumped) { // 비교할 이전 화면이 없으면 움직임 없음과 현재 색만 쓰는 상태로 채운다.
        std::fill(motion_.begin(),motion_.end(),0U);std::fill(reactive_.begin(),reactive_.end(),std::uint8_t{255});std::fill(depth_.begin(),depth_.end(),kWorldDepth);
        reset_=true;unmatched_=static_cast<int>(pixels.size());
    } else {
        std::atomic<int> unmatched{};
        std::for_each(std::execution::par,rows_.begin(),rows_.end(),[&](int row) { // 칸 줄은 자기 출력만 쓰므로 여러 스레드가 나눠 처리한다.
            const int top=row*kBlockSize;int count=0;
            for (int left=0;left<width_;left+=kBlockSize) count+=MatchBlock(left,top,std::min(left+kBlockSize,width_),std::min(top+kBlockSize,height_),static_cast<int>(dx),static_cast<int>(dy)); // 한 줄의 칸을 차례로 맞춘다.
            unmatched+=count;
        });
        unmatched_=unmatched;reset_=unmatched_>static_cast<double>(pixels.size())*kResetShare;
    }
    std::swap(previous_,current_);
}
int TemporalUpscaleInputs::MatchBlock(int left,int top,int right,int bottom,int dx,int dy) {
    if (right-left==kBlockSize && (FillMatching(left,top,bottom,dx,dy,kWorldDepth) || FillMatching(left,top,bottom,0,0,kFixedDepth))) return 0;
    const auto set=[&](std::size_t at,std::uint32_t motion,std::uint8_t reactive,float depth) { motion_[at]=motion;reactive_[at]=reactive;depth_[at]=depth; }; // 한 픽셀의 결과를 기록한다.
    const auto camera=PackMotion(dx,dy);int remaining=0;
    for (int y=top;y<bottom;++y) for (int x=left;x<right;++x) { // 배경과 고정 표시를 먼저 정한다. 카메라가 멈췄으면 두 경우가 같다.
        const auto at=static_cast<std::size_t>(y)*width_+x;const auto color=current_[at];
        if (Same(color,x,y,dx,dy)) set(at,camera,0,kWorldDepth);
        else if (Same(color,x,y,0,0)) set(at,0,0,kFixedDepth);
        else { set(at,camera,255,kWorldDepth);++remaining; }
    }
    if (remaining==0) return 0;
    int bestX=0,bestY=0,best=0;
    // 카메라 이동 주변의 작은 이동 가운데 남은 픽셀을 가장 많이 설명하는 것을 고른다. 같으면 짧은 이동이 이긴다.
    for (int oy=-kSearchRadius;oy<=kSearchRadius;++oy) for (int ox=-kSearchRadius;ox<=kSearchRadius;++ox) {
        int count=0;
        for (int y=top;y<bottom;++y) for (int x=left;x<right;++x) { // 이 이동으로 색이 맞는 남은 픽셀을 센다.
            const auto at=static_cast<std::size_t>(y)*width_+x;if (reactive_[at]!=0 && Same(current_[at],x,y,dx+ox,dy+oy)) ++count;
        }
        if (count>best || (count==best && count>0 && ox*ox+oy*oy<bestX*bestX+bestY*bestY)) { best=count;bestX=ox;bestY=oy; }
    }
    if (best*2<remaining || best<4) return remaining; // 우연히 같은 색 몇 점을 이동으로 보지 않도록 남은 픽셀의 절반 이상이 맞아야 한다.
    const auto unit=PackMotion(dx+bestX,dy+bestY);
    for (int y=top;y<bottom;++y) for (int x=left;x<right;++x) { // 고른 이동으로 설명되는 픽셀만 누적에 다시 넣는다.
        const auto at=static_cast<std::size_t>(y)*width_+x;if (reactive_[at]!=0 && Same(current_[at],x,y,dx+bestX,dy+bestY)) { set(at,unit,0,kWorldDepth);--remaining; }
    }
    return remaining;
}
bool TemporalUpscaleInputs::FillMatching(int left,int top,int bottom,int dx,int dy,float depth) {
    if (left+dx<0 || left+dx+kBlockSize>width_ || top+dy<0 || bottom+dy>height_) return false;
    for (int y=top;y<bottom;++y) if (std::memcmp(current_.data()+static_cast<std::size_t>(y)*width_+left,previous_.data()+static_cast<std::size_t>(y+dy)*width_+left+dx,kBlockSize*sizeof(std::uint32_t))!=0) return false; // 한 줄이라도 다르면 픽셀별 처리로 넘긴다.
    const auto motion=PackMotion(dx,dy);
    for (int y=top;y<bottom;++y) { // 확인한 줄을 같은 값으로 채운다.
        const auto at=static_cast<std::ptrdiff_t>(y)*width_+left;
        std::fill_n(motion_.begin()+at,kBlockSize,motion);std::fill_n(reactive_.begin()+at,kBlockSize,std::uint8_t{});std::fill_n(depth_.begin()+at,kBlockSize,depth);
    }
    return true;
}
bool TemporalUpscaleInputs::Same(std::uint32_t color,int x,int y,int mx,int my) const {
    const int px=x+mx,py=y+my;return px>=0 && px<width_ && py>=0 && py<height_ && previous_[static_cast<std::size_t>(py)*width_+px]==color;
}
std::vector<std::uint8_t> TemporalUpscaleInputs::Visualize(std::span<const std::uint32_t> pixels,int moveX,int moveY) const {
    if (pixels.size()!=reactive_.size()) throw std::invalid_argument("업스케일 진단 그림의 화면 크기 불일치");
    std::vector<std::uint8_t> result(pixels.size()*4);const auto camera=PackMotion(moveX,moveY);
    for (std::size_t at=0;at<pixels.size();++at) { // 픽셀마다 어두운 회색 위에 분류 색을 더한다.
        const auto color=pixels[at];const auto gray=static_cast<std::uint8_t>((((color>>16)&255)+((color>>8)&255)*2+(color&255))/8);
        const bool unit=reactive_[at]==0 && depth_[at]==kWorldDepth && motion_[at]!=camera;
        result[at*4]=reactive_[at]!=0 ? 255 : gray;result[at*4+1]=unit ? 255 : gray;
        result[at*4+2]=depth_[at]==kFixedDepth && reactive_[at]==0 ? 200 : gray;result[at*4+3]=255;
    }
    return result;
}
}
