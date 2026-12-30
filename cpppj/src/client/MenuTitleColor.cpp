// 공개 배포 BMP와 표시용 색/가림 마스크만 처리한다. 원본 GIF/색 번호/게임 상태는 유지한다.
#include "client/MenuTitleColor.h"
#include "client/EnhancedLayer.h"
#include <algorithm>
#include <bit>
#include <stdexcept>

namespace netstorm::client { // 네 판본이 같은 자산/픽셀 중심 규칙을 사용한다.
namespace { // 현재 UI 스레드에만 유효한 Draw 대여다.
thread_local MenuTitleLayer* active{}; // 종료/예외에서 Scope가 복구하는 비소유 포인터다.
}
// 타이틀 BMP 바이트를 검사하고 해독해 표시용 이미지를 만든다.
MenuTitleImage DecodeMenuTitle(std::span<const std::uint8_t> bytes) {
    if (bytes.size()<54 || bytes[0]!='B' || bytes[1]!='M') throw std::runtime_error("타이틀 BMP 머리 오류");
    const auto word=[&](std::size_t at) { return std::uint32_t(bytes[at])|(std::uint32_t(bytes[at+1])<<8); }; // 헤더의 리틀 엔디언 WORD다.
    const auto dword=[&](std::size_t at) { return word(at)|(word(at+2)<<16); }; // 헤더의 리틀 엔디언 DWORD다.
    const auto offset=dword(10),header=dword(14); // 픽셀 시작과 DIB 헤더 길이다.
    const auto width=std::bit_cast<std::int32_t>(dword(18)),signedHeight=std::bit_cast<std::int32_t>(dword(22)); // 상하 방향을 보존하는 치수다.
    if (header<40 || std::uint64_t(14)+header>offset || width<1 || width>4096 || signedHeight==0 || signedHeight<-4096 || signedHeight>4096 || word(26)!=1 || word(28)!=24 || dword(30)!=0) throw std::runtime_error("타이틀은 4096 이하 비압축 24비트 BMP 필요");
    const int height=signedHeight<0 ? -signedHeight:signedHeight;const auto stride=(std::size_t(width)*3+3)&~std::size_t(3); // BMP 행 패딩과 유효 높이다.
    if (offset>bytes.size() || stride*height>bytes.size()-offset) throw std::runtime_error("타이틀 BMP 픽셀 잘림");
    MenuTitleImage image{width,height,std::vector<std::uint32_t>(std::size_t(width)*height)}; // 외부 파일을 참조하지 않는 소유 픽셀이다.
    for (int y=0;y<height;++y) { // bottom-up/top-down을 위에서 아래로 통일한다.
        const auto row=offset+stride*(signedHeight<0 ? y:height-1-y); // 현재 원본 행이다.
        for (int x=0;x<width;++x) { const auto at=row+3*x;image.colors[std::size_t(y)*width+x]=bytes[at]|(std::uint32_t(bytes[at+1])<<8)|(std::uint32_t(bytes[at+2])<<16)|0xff000000U; } // BGR에 불투명 알파를 붙인다.
    }
    return image;
}
void MenuTitleLayer::Bind(std::span<std::uint8_t> pixels,int pitch,int height) {
    if (pitch<=0 || height<=0 || pixels.size()<std::size_t(pitch)*height) throw std::invalid_argument("타이틀 표면 범위 오류");
    if (pixels_!=pixels.data() || pitch_!=pitch || height_!=height) { mask_.clear();colors_.clear(); }
    pixels_=pixels.data();pitch_=pitch;height_=height;
}
bool MenuTitleLayer::Matches(std::span<std::uint8_t> pixels) const { return pixels.data()==pixels_ && pixels.size()==std::size_t(pitch_)*height_; }
std::span<std::uint8_t> MenuTitleLayer::Mask(std::span<std::uint8_t> pixels) { return Matches(pixels) ? std::span<std::uint8_t>(mask_):std::span<std::uint8_t>{}; }
void MenuTitleLayer::Paint(const MenuTitleImage& image,ScreenPoint position,int height,ScreenRect clip) {
    if (!pixels_ || height<=0 || image.width<1 || image.height<1 || image.colors.size()!=std::size_t(image.width)*image.height) throw std::invalid_argument("타이틀 실제 그림/표면 필요");
    if (mask_.empty()) { mask_.resize(std::size_t(pitch_)*height_);colors_.resize(mask_.size()); }
    const int width=std::max(1,(image.width*height+image.height/2)/image.height); // 기존 GIF의 비율 반올림과 같다.
    clip=ClipScreenRect(ClipScreenRect(clip,{0,0,pitch_,height_}),{position.x,position.y,position.x+width,position.y+height});
    for (int y=clip.top;y<clip.bottom;++y) { // 보이는 행만 현재 그림에서 표본화한다.
        const auto sy=(std::int64_t(2)*(y-position.y)+1)*image.height/(2*height); // 픽셀 중심의 원본 행이다.
        for (int x=clip.left;x<clip.right;++x) { const auto sx=(std::int64_t(2)*(x-position.x)+1)*image.width/(2*width),at=std::int64_t(y)*pitch_+x;mask_[at]=255;colors_[at]=image.colors[sy*image.width+sx]; } // 원본 RGB는 다시 양자화하지 않는다.
    }
    const std::span<const std::uint8_t> pixels(pixels_,std::size_t(pitch_)*height_);auto* enhanced=EnhancedLayer::ActiveFor(pixels);if (!enhanced) return; // 두 배 층에는 줄이지 않은 그림을 표시한다. (CP1594)
    if (!image.doubled) image.doubled=std::make_shared<EnhancedPicture>(image.width,image.height,image.colors,std::vector<std::uint32_t>{});
    enhanced->DrawPicture(pixels,*image.doubled,position.x,position.y,width,height,clip);
}
void MenuTitleLayer::Clear(ScreenRect clip) {
    if (mask_.empty()) return;clip=ClipScreenRect(clip,{0,0,pitch_,height_});
    for (int y=clip.top;y<clip.bottom;++y) if (clip.left<clip.right) std::fill(mask_.begin()+std::size_t(y)*pitch_+clip.left,mask_.begin()+std::size_t(y)*pitch_+clip.right,0); // 변경 영역 밖의 이전 프레임은 보존한다.
}
bool MenuTitleLayer::Visible() const { return std::any_of(mask_.begin(),mask_.end(),[](auto value) { return value!=0; }); }
const std::uint32_t* MenuTitleLayer::Color(int y,int x) const { const auto at=std::size_t(y)*pitch_+x;return at<mask_.size() && mask_[at] ? &colors_[at] : nullptr; }
void MenuTitleLayer::Composite(std::span<std::uint32_t> colors,int width,int height) const {
    if (mask_.empty()) return;if (width>pitch_ || height!=height_ || colors.size()!=std::size_t(width)*height) throw std::invalid_argument("타이틀 합성 표면 범위 오류");
    for (int y=0;y<height;++y) for (int x=0;x<width;++x) if (mask_[std::size_t(y)*pitch_+x]) colors[std::size_t(y)*width+x]=colors_[std::size_t(y)*pitch_+x]; // 패딩을 제외하고 보이는 색만 대체한다.
}
MenuTitleScope::MenuTitleScope(MenuTitleLayer& layer):previous_(active) { active=&layer; }
MenuTitleScope::~MenuTitleScope() { active=previous_; }
// 현재 활성화된 타이틀 층을 돌려주며 없으면 nullptr이다.
MenuTitleLayer* ActiveMenuTitle() { return active; }
// 활성 타이틀 층이 있으면 해당 화소 영역의 가림 마스크를 돌려준다.
std::span<std::uint8_t> MenuTitleMask(std::span<std::uint8_t> pixels) { return active ? active->Mask(pixels):std::span<std::uint8_t>{}; }
}
