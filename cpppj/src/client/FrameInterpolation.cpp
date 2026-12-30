// 8비트 게임 화면을 표시 색으로 확정한 뒤 양방향 블록 이동과 반 픽셀 표본으로 보간한다.
#include "client/FrameInterpolation.h"
#include <algorithm>
#include <array>
#include <cstdlib>
#include <execution>
#include <numeric>
#include <stdexcept>
#if defined(_M_X64) || defined(__SSE2__)
#include <emmintrin.h> // x64의 기본 SIMD로 같은 RGB 절대차를 묶어서 계산한다.
#endif

namespace netstorm::client { // 원본 게임의 RNG·객체·프로세스와 독립인 표시 계산이다.
namespace { // 외부 상태가 없는 색/이동 계산 도우미다.
constexpr int kBlock=8; // 작은 스프라이트와 UI 경계를 구별할 이동 격자의 논리 픽셀 폭이다.
constexpr std::uint32_t kOpaque=0xff000000U; // 최종 GDI/D3D 화면의 불투명 알파다.
// 격자 위치의 양방향 이동량이다. 중간 그림을 만들 때만 사용하고 원본 좌표에는 쓰지 않는다.
struct Flow { int x{},y{}; /* x/y: 이 그림에서 반대 그림으로 가는 논리 픽셀 이동량이다. */ };
// 실제 RGB 세 채널의 절대 차를 더한다. 팔레트 번호끼리의 차는 사용하지 않는다.
unsigned Difference(std::uint32_t first,std::uint32_t second) {
    return static_cast<unsigned>(std::abs(int(first&255)-int(second&255))+std::abs(int((first>>8)&255)-int((second>>8)&255))+std::abs(int((first>>16)&255)-int((second>>16)&255)));
}
// 화면 경계에서 같은 가장자리 픽셀을 사용하며 반대쪽 화면으로 감지 않는다.
std::uint32_t Pixel(std::span<const std::uint32_t> image,int width,int height,int x,int y) {
    return image[static_cast<std::size_t>(std::clamp(y,0,height-1))*width+std::clamp(x,0,width-1)];
}
//8×8의 실제 모든 픽셀로 윤곽 비용을 구한다. 일부 표본만 읽으면 단색 그림의 경계 이동이 모호해진다.
unsigned Cost(std::span<const std::uint32_t> source,std::span<const std::uint32_t> target,int width,int height,int x,int y,Flow flow,unsigned maximum=~0U) {
    unsigned cost=0; // 후보 하나의 RGB 오차 합이다.
#if defined(_M_X64) || defined(__SSE2__)
    if (x>=4 && y>=4 && x+4<=width && y+4<=height && x+flow.x>=4 && y+flow.y>=4 && x+flow.x+4<=width && y+flow.y+4<=height) {
        for (int dy=-4;dy<4;++dy) { // 경계 안의8픽셀 행은 알파 차0을 포함한 같은 BGRA 절대차다.
            const auto* first=source.data()+static_cast<std::size_t>(y+dy)*width+x-4;
            const auto* second=target.data()+static_cast<std::size_t>(y+dy+flow.y)*width+x+flow.x-4;
            const auto sum=_mm_add_epi64(_mm_sad_epu8(_mm_loadu_si128(reinterpret_cast<const __m128i*>(first)),_mm_loadu_si128(reinterpret_cast<const __m128i*>(second))),_mm_sad_epu8(_mm_loadu_si128(reinterpret_cast<const __m128i*>(first+4)),_mm_loadu_si128(reinterpret_cast<const __m128i*>(second+4))));
            cost+=static_cast<unsigned>(_mm_cvtsi128_si64(sum)+_mm_cvtsi128_si64(_mm_srli_si128(sum,8)));
            if (cost>maximum) return cost;
        }
        return cost;
    }
#endif
    for (int dy=-4;dy<4;++dy) { // 블록의 실제 여덟 행을 순서대로 읽는다.
        for (int dx=-4;dx<4;++dx) { // 경계의 한 픽셀 이동도 건너뛰지 않는다.
            cost+=Difference(Pixel(source,width,height,x+dx,y+dy),Pixel(target,width,height,x+dx+flow.x,y+dy+flow.y));
            if (cost>maximum) return cost; // 이미 더 나쁜 후보는 나머지 픽셀을 읽지 않아도 된다.
        }
    }
    return cost;
}
// 단색 조각은 이동 방향을 구별할 수 없으므로 반대 그림의 실제 윤곽이 있는 조각을 우선한다.
bool UniformBlock(std::span<const std::uint32_t> image,int width,int height,int x,int y) {
    const auto center=Pixel(image,width,height,x,y); // 비교할 중심의 실제 RGB다.
    for (int dy=-4;dy<4;++dy) { // 중간에 있는 작은 윤곽도 단색 배경과 구별한다.
        for (int dx=-4;dx<4;++dx) if (Pixel(image,width,height,x+dx,y+dy)!=center) return false; // 모든 실제 열에서 색 변화를 확인한다.
    }
    return true;
}
// 정지 블록은 즉시 반환하고 나머지는31픽셀 범위의 거친 탐색→1픽셀 정밀 탐색을 수행한다.
Flow FindFlow(std::span<const std::uint32_t> source,std::span<const std::uint32_t> target,int width,int height,int x,int y) {
    const auto unchanged=Cost(source,target,width,height,x,y,{});if (!unchanged) return {};
    Flow best{};auto bestCost=unchanged; // 현재 후보와 최초 같은 좌표의 색 오차다.
    for (const int step:{16,8,4,2,1}) { // 큰 카메라 이동부터 작은 투사체/스프라이트 이동까지 같은 경계로 탐색한다.
        const auto center=best; // 한 단계의 후보들은 같은 직전 중심에서 비교한다.
        for (int dy=-1;dy<=1;++dy) { // 현재 중심 주변의 세 행이다.
            for (int dx=-1;dx<=1;++dx) { // 현재 중심 주변의 세 열이다.
                const Flow candidate{center.x+dx*step,center.y+dy*step};const auto cost=Cost(source,target,width,height,x,y,candidate,bestCost);
                if (cost<bestCost || (cost==bestCost && candidate.x*candidate.x+candidate.y*candidate.y<best.x*best.x+best.y*best.y)) { best=candidate;bestCost=cost; }
            }
        }
    }
    // 생성/소실·모양 변화에서 대응 근거가 약하면 위치를 꾸미지 않고 같은 좌표의 색을 보간한다.
    return bestCost*5U<unchanged*4U ? best : Flow{};
}
// 화면 전체가 함께 움직일 때 같은 이동을 블록마다 다시 찾지 않도록 드문 실제 픽셀로 예측한다.
Flow GlobalFlow(std::span<const std::uint32_t> source,std::span<const std::uint32_t> target,int width,int height) {
    const auto cost=[&](Flow flow,unsigned maximum) { // 같은 격자 표본을 모든 후보에서 사용하여 임의 난수를 소비하지 않는다.
        unsigned sum{};
        for (int y=16;y<height;y+=32) { // 화면 전체의 일정한 행 간격이다.
            for (int x=16;x<width;x+=32) { // 작은 그림 하나보다 카메라/배경의 공통 이동이 우선한다.
                sum+=Difference(Pixel(source,width,height,x,y),Pixel(target,width,height,x+flow.x,y+flow.y));
                if (sum>maximum) return sum;
            }
        }
        return sum;
    };
    Flow best{};auto minimum=cost(best,~0U);if (!minimum) return best;
    const auto candidate=[&](Flow flow) { const auto value=cost(flow,minimum);if (value<minimum) { minimum=value;best.x=flow.x;best.y=flow.y; } }; // 같은 비용에서는 기존 짧은 이동을 유지한다. 구조체를 통째로 대입하면 MSVC 19.52가 /O1·/O2에서 아래 4픽셀 간격 탐색의 결과를 잃으므로 축마다 적는다. (2026-12-30 CP1594)
    for (int y=-4;y<=4;++y) for (int x=-4;x<=4;++x) candidate({x,y}); // 작은 프레임 이동은 정확한1픽셀 단위로 탐색한다.
    if (!minimum) return best;
    for (int y=-8;y<=8;++y) for (int x=-8;x<=8;++x) candidate({x*4,y*4}); // 방향키32픽셀 이동을 포함한 큰 카메라 이동 후보다.
    const auto center=best;
    for (int y=-3;y<=3;++y) for (int x=-3;x<=3;++x) candidate({center.x+x,center.y+y}); // 큰 이동 주변을 같은 정수 픽셀로 다듬는다.
    return best;
}
// 두 배 좌표의 반 픽셀 위치를 네 이웃의 색으로 보간한다. 홀수 픽셀 이동도 중간 위치를 가진다.
std::uint32_t HalfPixel(std::span<const std::uint32_t> image,int width,int height,int x2,int y2) {
    x2=std::clamp(x2,0,(width-1)*2);y2=std::clamp(y2,0,(height-1)*2);
    const int x=x2/2,y=y2/2,fx=x2&1,fy=y2&1; // 정수 위치와 반 픽셀 비중이다.
    if (!fx && !fy) return image[static_cast<std::size_t>(y)*width+x]; // 짝수 이동의 정확한 중간은 이웃 네 칸을 읽을 필요가 없다.
    const std::array<std::uint32_t,4> colors{Pixel(image,width,height,x,y),Pixel(image,width,height,x+1,y),Pixel(image,width,height,x,y+1),Pixel(image,width,height,x+1,y+1)};
    const std::array<int,4> weights{(2-fx)*(2-fy),fx*(2-fy),(2-fx)*fy,fx*fy};std::uint32_t result=kOpaque;
    for (unsigned shift:{0U,8U,16U}) { // BGRA 중 실제 색 세 채널을 같은 정수 반올림으로 계산한다.
        unsigned sum=0;for (std::size_t index=0;index<colors.size();++index) sum+=((colors[index]>>shift)&255U)*weights[index]; // 네 이웃을 같은 위치 비중으로 더한다.
        result|=((sum+2U)/4U)<<shift;
    }
    return result;
}
// RGB 평균의 채널 간 올림을 차단하고 알파는 항상 불투명으로 둔다.
std::uint32_t Average(std::uint32_t first,std::uint32_t second) {
    return (((first&0x00fefefeU)>>1)+((second&0x00fefefeU)>>1)+(first&second&0x00010101U))|kOpaque;
}
}
// 저장 용량은 재사용할 수 있지만 이전 장면의 픽셀/치수는 유효하지 않다.
void FrameInterpolation::Reset() { width_=height_=0;history_=false;previous_.clear();current_.clear();midpoint_.clear();previousIndices_.clear();indices_.clear(); }
// 입력 계약을 먼저 검사하여 잘못된 프레임이 기존 유효 이력을 부분 변경하지 않게 한다.
void FrameInterpolation::Push(std::span<const std::uint8_t> pixels,int pitch,int width,int height,std::span<const std::uint32_t,256> palette,FrameOverlay overlay,std::span<const std::uint32_t> composed) {
    if (width<1 || height<1 || width>16384 || height>16384 || pitch<width || pixels.size()<static_cast<std::size_t>(pitch)*height) throw std::invalid_argument("출력 보간의 실제 화면 범위 오류");
    if (overlay.width<0 || overlay.height<0 || overlay.width>16384 || overlay.height>16384 || overlay.indices.size()<static_cast<std::size_t>(overlay.width)*overlay.height || overlay.opacity.size()<static_cast<std::size_t>(overlay.width)*overlay.height) throw std::invalid_argument("출력 보간 커서의 실제 그림 범위 오류");
    if (!composed.empty() && composed.size()!=static_cast<std::size_t>(width)*height) throw std::invalid_argument("RGB 합성 프레임 크기 오류");
    const bool same=width_==width && height_==height && !current_.empty();const auto count=static_cast<std::size_t>(width)*height;
    if (!same) Reset();previous_.swap(current_);previousIndices_.swap(indices_);indices_.resize(count);current_.resize(count);midpoint_.resize(count);width_=width;height_=height;history_=same;
    for (int y=0;y<height;++y) { // 원본의 줄 padding을 제외한 실제 화면만 그 시각의 팔레트로 확정한다.
        for (int x=0;x<width;++x) { const auto index=pixels[static_cast<std::size_t>(y)*pitch+x];indices_[static_cast<std::size_t>(y)*width+x]=index;current_[static_cast<std::size_t>(y)*width+x]=(palette[index]&0x00ffffffU)|kOpaque; } // 각 인덱스를 해당 시각의 실제 색으로 읽는다.
    }
    if (!composed.empty()) std::copy(composed.begin(),composed.end(),current_.begin()); // 같은 논리 픽셀에 대한 표시 색만 대체한다.
    for (int y=0;y<overlay.height;++y) { // 최종 표시 커서는 논리 버퍼와 구별한 복사본 위에만 합성한다.
        const auto targetY=static_cast<std::int64_t>(overlay.y)+y;if (targetY<0 || targetY>=height) continue;
        for (int x=0;x<overlay.width;++x) { // 투명 픽셀과 화면 바깥 조각은 원래 배경을 유지한다.
            const auto targetX=static_cast<std::int64_t>(overlay.x)+x;const auto at=static_cast<std::size_t>(y)*overlay.width+x;if (targetX<0 || targetX>=width || !overlay.opacity[at]) continue;
            current_[static_cast<std::size_t>(targetY)*width+targetX]=(palette[overlay.indices[at]]&0x00ffffffU)|kOpaque;
            indices_[static_cast<std::size_t>(targetY)*width+targetX]=overlay.indices[at]; // 커서가 움직인 경우도 정지 팔레트 효과로 오인하지 않는다.
        }
    }
    method_=Method::Copy; // 아래에서 다른 방법을 쓰면 바꾼다.
    if (!same) { midpoint_=current_;return; }
    if (previous_==current_) { midpoint_=current_;return; } // 정지 화면은 색·윤곽을 재탐색하지 않고 정확한 원본을 유지한다.
    if (previousIndices_==indices_) {
        method_=Method::Average;
        for (std::size_t index=0;index<count;++index) midpoint_[index]=Average(previous_[index],current_[index]); // 인덱스 그림이 같으면 실제 팔레트 효과만 보간하며 가짜 이동을 만들지 않는다.
        return;
    }
    method_=Method::Flow;flows_.clear(); // 격자를 도는 순서대로 이동을 남긴다.
    const auto global=GlobalFlow(previous_,current_,width,height); // 화면 전체의 이동은 후보일 뿐이며 각 실제 블록이 정확히 일치할 때만 사용한다.
    for (int top=0;top<height;top+=kBlock) { // 격자마다 원본 두 그림의 이동을 각각 추정한다.
        for (int left=0;left<width;left+=kBlock) { // 각 행의8픽셀 블록을 실제 크기까지만 방문한다.
            if (Cost(previous_,current_,width,height,left+kBlock/2,top+kBlock/2,{})==0) {
                flows_.push_back({.still=true});
                for (int y=top;y<std::min(top+kBlock,height);++y) std::copy_n(current_.begin()+static_cast<std::size_t>(y)*width+left,std::min(kBlock,width-left),midpoint_.begin()+static_cast<std::size_t>(y)*width+left); // 정지 조각은 반 픽셀 표본을 계산하지 않는다.
                continue;
            }
            const Flow reverse{-global.x,-global.y}; // 같은 전역 이동의 반대 방향이다.
            const bool previousUniform=UniformBlock(previous_,width,height,left+kBlock/2,top+kBlock/2),currentUniform=UniformBlock(current_,width,height,left+kBlock/2,top+kBlock/2);
            auto forward=previousUniform && currentUniform ? Flow{}:Cost(previous_,current_,width,height,left+kBlock/2,top+kBlock/2,global)==0 ? global:FindFlow(previous_,current_,width,height,left+kBlock/2,top+kBlock/2);
            auto backward=previousUniform && currentUniform ? Flow{}:Cost(current_,previous_,width,height,left+kBlock/2,top+kBlock/2,reverse)==0 ? reverse:FindFlow(current_,previous_,width,height,left+kBlock/2,top+kBlock/2); // 단색끼리는 방향 근거가 없고 실제 윤곽만 양방향 탐색한다.
            if (previousUniform && !currentUniform) forward={-backward.x,-backward.y}; // 새로 드러난 단색 배경의 임의 이동 대신 실제 현재 윤곽을 따른다.
            else if (!previousUniform && currentUniform) backward={-forward.x,-forward.y}; // 반대 방향의 가려짐도 같은 기준으로 처리한다.
            flows_.push_back({forward.x,forward.y,backward.x,backward.y,false});
            const int right=std::min(left+kBlock,width),bottom=std::min(top+kBlock,height); // 부분 블록의 실제 끝 좌표다.
            if (((forward.x|forward.y|backward.x|backward.y)&1)==0 && left-forward.x/2>=0 && left-backward.x/2>=0 && right-forward.x/2<=width && right-backward.x/2<=width && top-forward.y/2>=0 && top-backward.y/2>=0 && bottom-forward.y/2<=height && bottom-backward.y/2<=height) {
                for (int y=top;y<bottom;++y) { // 정수 중간 위치는 두 연속 행을 직접 읽으며 같은 색 평균을 낸다.
                    const auto* first=previous_.data()+static_cast<std::size_t>(y-forward.y/2)*width+left-forward.x/2;
                    const auto* second=current_.data()+static_cast<std::size_t>(y-backward.y/2)*width+left-backward.x/2;
                    auto* destination=midpoint_.data()+static_cast<std::size_t>(y)*width+left;
                    for (int x=0;x<right-left;++x) destination[x]=Average(first[x],second[x]); // 경계 밖 읽기 없이 같은 BGRA 평균을 벡터화할 수 있다.
                }
                continue;
            }
            for (int y=top;y<std::min(top+kBlock,height);++y) { // 블록 밖의 작은 끝 조각은 실제 화면 경계에서 자른다.
                for (int x=left;x<std::min(left+kBlock,width);++x) { // 원본 두 위치의 중간을 실제 색으로 표본화한다.
                    midpoint_[static_cast<std::size_t>(y)*width+x]=Average(HalfPixel(previous_,width,height,x*2-forward.x,y*2-forward.y),HalfPixel(current_,width,height,x*2-backward.x,y*2-backward.y));
                }
            }
        }
    }
}
void FrameInterpolation::ScaledMidpoint(std::span<const std::uint32_t> previous,std::span<const std::uint32_t> current,int scale,std::vector<std::uint32_t>& output) const {
    const int width=width_*scale,height=height_*scale;const auto count=static_cast<std::size_t>(width)*height;
    if (scale<2 || scale%2 || !count || current.size()!=count || (method_!=Method::Copy && previous.size()!=count)) throw std::invalid_argument("향상 중간 그림의 크기 오류");
    output.resize(count);if (method_==Method::Copy) { std::copy(current.begin(),current.end(),output.begin());return; }
    const int block=kBlock*scale,half=scale/2;const auto columns=static_cast<std::size_t>((width_+kBlock-1)/kBlock);
    std::vector<int> rows(static_cast<std::size_t>((height_+kBlock-1)/kBlock));std::iota(rows.begin(),rows.end(),0);
    std::for_each(std::execution::par,rows.begin(),rows.end(),[&](int row) { // 격자 행마다 자기 출력 행만 쓴다.
        const int top=row*block,bottom=std::min(top+block,height);
        if (method_==Method::Average) { for (auto at=static_cast<std::size_t>(top)*width;at<static_cast<std::size_t>(bottom)*width;++at) output[at]=Average(previous[at],current[at]);return; } // 팔레트만 바뀐 그림이다.
        for (std::size_t column=0;column<columns;++column) { // 한 행의 격자를 왼쪽부터 처리한다.
            const int left=static_cast<int>(column)*block,length=std::min(block,width-left);const auto& flow=flows_[static_cast<std::size_t>(row)*columns+column];
            const int fx=flow.forwardX*half,fy=flow.forwardY*half,bx=flow.backwardX*half,by=flow.backwardY*half; // 논리 이동의 절반은 짝수 배 그림에서 정수 칸이므로 반 픽셀 표본이 필요 없다.
            const bool inside=left-fx>=0 && left-bx>=0 && left+length-fx<=width && left+length-bx<=width && top-fy>=0 && top-by>=0 && bottom-fy<=height && bottom-by<=height;
            for (int y=top;y<bottom;++y) { // 격자의 각 행을 채운다.
                const auto target=static_cast<std::size_t>(y)*width+left;if (flow.still) { std::copy_n(current.begin()+target,length,output.begin()+target);continue; }
                if (inside) { const auto* first=previous.data()+static_cast<std::size_t>(y-fy)*width+left-fx;const auto* second=current.data()+static_cast<std::size_t>(y-by)*width+left-bx;for (int x=0;x<length;++x) output[target+x]=Average(first[x],second[x]); } // 화면 안이면 두 행을 바로 읽는다.
                else for (int x=0;x<length;++x) output[target+x]=Average(Pixel(previous,width,height,left+x-fx,y-fy),Pixel(current,width,height,left+x-bx,y-by)); // 화면 밖은 가장자리 색을 쓴다.
            }
        }
    });
}
int FrameInterpolation::Width() const { return width_; } // 같은 입력 그림의 가로 크기다.
int FrameInterpolation::Height() const { return height_; } // 같은 입력 그림의 세로 크기다.
std::span<const std::uint32_t> FrameInterpolation::Midpoint() const { return midpoint_; } // 표시 전용 중간 그림을 빌린다.
std::span<const std::uint32_t> FrameInterpolation::Current() const { return current_; } // 그 시각의 원본 색 확정 그림을 빌린다.
bool FrameInterpolation::HasHistory() const { return history_; } // 원본 두 시각의 이력 여부다.
}
