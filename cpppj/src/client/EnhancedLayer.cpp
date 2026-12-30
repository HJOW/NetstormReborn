// 18차 향상된 에셋의 두 배 표시층과 축소다. 규칙은 dotnetpj의 EnhancedLayer.cs·EnhancedResample.cs와 같다. (2026-12-30 CP1594, CP-ENH-2)
#include "client/EnhancedLayer.h"
#include "client/MenuTitleColor.h"
#include "client/ScreenPresentation.h"
#include <algorithm>
#include <array>
#include <cstring>
#include <execution>
#include <numeric>
#include <stdexcept>

namespace netstorm::client { // 논리 화면을 쓰지 않는 표시 계산이다.
namespace { // 층의 상태 값과 스레드별 활성 층이다.
constexpr std::uint16_t kStale=0x100,kUnknown=0x200; // 논리 화면의 색을 키워 쓸 칸, 곧 다시 그려서 남은 색을 믿을 수 없는 칸이다.
constexpr std::uint32_t kRgb=0xff000000U,kBoundRgb=0xfe000000U; // 확정 색과, 화면 팔레트가 그림의 팔레트와 같을 때만 쓰는 확정 색의 최상위 바이트다.
thread_local EnhancedLayer* active{}; // 화면을 잠근 동안만 열리는 층이다.
// 한 축의 두 배 출력 칸마다 두 배 그림의 표본 번호를 만든다. 출력 칸의 중심이 가리키는 칸을 고른다.
std::vector<int> MapAxis(int length,int source,bool mirror) {
    std::vector<int> result(static_cast<std::size_t>(length)*kEnhancedScale);const auto total=static_cast<std::int64_t>(result.size());
    for (std::int64_t i=0;i<total;++i) { const int at=static_cast<int>((2*i+1)*source/(2*total));result[static_cast<std::size_t>(i)]=mirror ? source-1-at : at; } // 뒤집힌 축은 반대쪽에서 센다.
    return result;
}
// 0부터 count-1까지의 행 번호다. 행을 나눠 병렬로 처리할 때 쓴다.
std::vector<int> Rows(int count) { std::vector<int> rows(static_cast<std::size_t>(count));std::iota(rows.begin(),rows.end(),0);return rows; }
}

void EnhancedLayer::Use(std::shared_ptr<EnhancedAssets> assets) {
    assets_=std::move(assets);
    if (!assets_) { colors_={};known_={};bound_={}; } else std::fill(known_.begin(),known_.end(),kStale); // 새 묶음은 다음에 그리는 칸부터 채운다.
}
EnhancedAssets* EnhancedLayer::Assets() const { return assets_.get(); }
bool EnhancedLayer::Enabled() const { return assets_!=nullptr; }
EnhancedLayer* EnhancedLayer::Enter(std::span<std::uint8_t> pixels,int pitch,int height) {
    auto* previous=active;pixels_=pixels;pitch_=pitch;height_=height;
    if (Enabled() && known_.size()!=pixels.size()) { known_.assign(pixels.size(),kStale);colors_.assign(pixels.size()*kEnhancedScale*kEnhancedScale,0); } // 화면 크기가 바뀌었거나 처음 켰다.
    active=Enabled() ? this : nullptr;return previous;
}
void EnhancedLayer::Exit(EnhancedLayer* previous) { active=previous; }
EnhancedLayer* EnhancedLayer::ActiveFor(std::span<const std::uint8_t> destination) { return active && destination.data()==active->pixels_.data() && destination.size()==active->pixels_.size() ? active : nullptr; }
void EnhancedLayer::Cover(ScreenRect rect) { Mark(rect,kStale); }
void EnhancedLayer::Forget(ScreenRect rect) { Mark(rect,kUnknown); }
void EnhancedLayer::Mark(ScreenRect rect,std::uint16_t state) {
    rect=ClipScreenRect(rect,{0,0,pitch_,height_});if (rect.left>=rect.right) return;
    for (int y=rect.top;y<rect.bottom;++y) std::fill_n(known_.begin()+static_cast<std::ptrdiff_t>(y)*pitch_+rect.left,rect.right-rect.left,state); // 화면 안의 행만 바꾼다.
}
void EnhancedLayer::DrawImage(std::span<const std::uint8_t> destination,const IndexedImage& image,int left,int top,ScreenRect visible,const ColorMap* colors,bool shadow) {
    const auto* shape=assets_->Shapes().Find(image);const auto width=static_cast<std::int64_t>(image.width);
    const int firstRow=std::max(top,visible.top),lastRow=static_cast<int>(std::min<std::int64_t>(top+static_cast<std::int64_t>(image.height),visible.bottom));
    const int firstColumn=std::max(left,visible.left),lastColumn=static_cast<int>(std::min<std::int64_t>(left+width,visible.right));
    for (int row=firstRow;row<lastRow;++row) { // 잘린 실제 그림 영역만 순회한다.
        auto input=static_cast<std::size_t>((std::int64_t(row)-top)*width+(std::int64_t(firstColumn)-left));auto at=static_cast<std::size_t>(row)*pitch_+firstColumn;
        for (int column=firstColumn;column<lastColumn;++column,++input,++at) { // 각 논리 픽셀과 그 2×2칸을 함께 그린다.
            const bool opaque=image.opacity[input]!=0;if (!shape) { if (opaque) known_[at]=kStale;continue; }
            const auto old=destination[at];const auto ink=!opaque ? old : !colors ? image.indices[input] : (*colors)[shadow ? old : image.indices[input]];
            Block(*shape,((std::ptrdiff_t(row)-top)*shape->width+(std::ptrdiff_t(column)-left))*kEnhancedScale,1,shape->width,at,row,column,opaque,old,ink,colors,shadow,false);
        }
    }
}
EnhancedMap EnhancedLayer::Map(const IndexedImage& image,int left,int top,int width,int height,bool mirrorX,bool mirrorY,const ColorMap* colors,bool translated) {
    EnhancedMap map{assets_->Shapes().Find(image),left,top,{},{},colors,translated};
    if (map.shape) { map.columns=MapAxis(width,map.shape->width,mirrorX);map.rows=MapAxis(height,map.shape->height,mirrorY); }
    return map;
}
void EnhancedLayer::DrawMapped(const EnhancedMap& map,int x,int y,bool opaque,std::uint8_t old,std::uint8_t ink) {
    const auto at=static_cast<std::size_t>(y)*pitch_+x;if (!map.shape) { if (opaque) known_[at]=kStale;return; }
    const auto column=static_cast<std::size_t>(x-map.left)*kEnhancedScale,row=static_cast<std::size_t>(y-map.top)*kEnhancedScale;
    const std::ptrdiff_t u=map.columns[column],v=std::ptrdiff_t(map.rows[row])*map.shape->width; // 왼쪽 위 칸의 표본이다.
    Block(*map.shape,v+u,map.columns[column+1]-u,std::ptrdiff_t(map.rows[row+1])*map.shape->width-v,at,y,x,opaque,old,ink,map.colors,map.translated,true);
}
void EnhancedLayer::DrawPicture(std::span<const std::uint8_t> destination,EnhancedPicture& picture,int left,int top,int width,int height,ScreenRect visible) {
    if (!Enabled()) return;
    const auto area=ClipScreenRect(ClipScreenRect(visible,{0,0,pitch_,height_}),{left,top,left+width,top+height});if (area.left>=area.right || area.top>=area.bottom) return;
    const auto colors=picture.Scaled(width*kEnhancedScale,height*kEnhancedScale);const auto tag=picture.Palette().empty() ? kRgb : kBoundRgb;
    if (!picture.Palette().empty()) bound_.assign(picture.Palette().begin(),picture.Palette().end());
    const auto stride=static_cast<std::size_t>(width)*kEnhancedScale,below=static_cast<std::size_t>(pitch_)*kEnhancedScale;
    for (int y=area.top;y<area.bottom;++y) { // 실제로 그린 논리 행마다 두 행을 옮긴다.
        auto at=static_cast<std::size_t>(y)*pitch_+area.left;auto source=static_cast<std::size_t>(y-top)*kEnhancedScale*stride+static_cast<std::size_t>(area.left-left)*kEnhancedScale;
        // 그릴 영역의 논리 화소마다 두 배 그림의 네 화소를 향상 층에 복사한다.
        for (int x=area.left;x<area.right;++x,++at,source+=kEnhancedScale) {
            const auto ink=destination[at];const auto target=(static_cast<std::size_t>(y)*pitch_*kEnhancedScale+x)*kEnhancedScale;
            const auto tagged=[&](std::uint32_t color)->std::uint32_t { return color>>24==0 ? ink : (color&0x00ffffffU)|tag; }; // 투명한 칸은 논리 색 번호를 쓴다.
            colors_[target]=tagged(colors[source]);colors_[target+1]=tagged(colors[source+1]);colors_[target+below]=tagged(colors[source+stride]);colors_[target+below+1]=tagged(colors[source+stride+1]);known_[at]=ink;
        }
    }
}
void EnhancedLayer::DrawCells(std::span<const std::uint8_t> destination,std::span<const std::uint32_t> cells,std::span<const std::int32_t> origin,std::int64_t first,int sourcePitch,ScreenRect target) {
    for (int y=target.top;y<target.bottom;++y) { // 복사한 행만 처리한다.
        auto at=static_cast<std::size_t>(y)*pitch_+target.left;auto from=static_cast<std::size_t>(first+std::int64_t(y-target.top)*sourcePitch);
        auto upper=(static_cast<std::size_t>(y)*pitch_*kEnhancedScale+target.left)*kEnhancedScale;const auto below=static_cast<std::size_t>(pitch_)*kEnhancedScale;
        for (int x=target.left;x<target.right;++x,++at,++from,upper+=kEnhancedScale) { // 원본 한 칸이 표시 네 칸을 만든다.
            const auto cell=cells[static_cast<std::size_t>(origin[from])];colors_[upper]=cell&255U;colors_[upper+1]=cell>>8&255U;colors_[upper+below]=cell>>16&255U;colors_[upper+below+1]=cell>>24;known_[at]=destination[at];
        }
    }
}
void EnhancedLayer::Block(const EnhancedShape& shape,std::ptrdiff_t input,std::ptrdiff_t stepX,std::ptrdiff_t stepY,std::size_t at,int y,int x,bool opaque,std::uint8_t old,std::uint8_t ink,const ColorMap* colors,bool shadow,bool keyed) {
    const auto state=known_[at];const auto* opacity=shape.opacity.data()+input;
    // 두 배 그림의 윤곽은 원본보다 반 픽셀쯤 넓을 수 있다. 바탕을 모르는 칸에는 넓히지 않는다.
    if (!opaque && (state==kUnknown || (opacity[0]|opacity[stepX]|opacity[stepY]|opacity[stepX+stepY])==0)) return;
    const auto target=(static_cast<std::size_t>(y)*pitch_*kEnhancedScale+x)*kEnhancedScale,below=target+static_cast<std::size_t>(pitch_)*kEnhancedScale;
    if (state!=old) colors_[target]=colors_[target+1]=colors_[below]=colors_[below+1]=state==kUnknown && !shadow ? ink : old; // 층이 모르는 바탕은 논리 색으로 채우고 시작한다.
    Paint(shape,input,target,ink,colors,shadow,keyed);Paint(shape,input+stepX,target+1,ink,colors,shadow,keyed);
    Paint(shape,input+stepY,below,ink,colors,shadow,keyed);Paint(shape,input+stepX+stepY,below+1,ink,colors,shadow,keyed);known_[at]=ink;
}
void EnhancedLayer::Paint(const EnhancedShape& shape,std::ptrdiff_t input,std::size_t target,std::uint8_t ink,const ColorMap* colors,bool shadow,bool keyed) {
    const auto cell=static_cast<std::size_t>(input);if (!shape.opacity[cell]) return;const auto source=shape.indices[cell];
    if (shadow) { // 확정 RGB 위의 그림자는 색 변환표를 쓸 수 없으므로 논리 결과 색을 쓴다.
        if (keyed && source==255) return;const auto current=colors_[target];colors_[target]=current>255 ? ink : (*colors)[current];return;
    }
    const auto color=colors ? (*colors)[source] : source;if (!keyed || color!=255) colors_[target]=color;
}
void EnhancedLayer::Scroll(int width,int height,int x,int y,int regionWidth,int regionHeight,int dx,int dy) {
    if (known_.empty()) return;
    // 같은 행 이동을 상태(2바이트)와 두 배 색(4바이트)에 적용한다.
    constexpr int state=sizeof(std::uint16_t),color=kEnhancedScale*static_cast<int>(sizeof(std::uint32_t));
    ScrollScreenPixels({reinterpret_cast<std::uint8_t*>(known_.data()),known_.size()*sizeof(std::uint16_t)},pitch_*state,width*state,height,x*state,y,regionWidth*state,regionHeight,dx*state,dy);
    ScrollScreenPixels({reinterpret_cast<std::uint8_t*>(colors_.data()),colors_.size()*sizeof(std::uint32_t)},pitch_*color,width*color,height*kEnhancedScale,x*color,y*kEnhancedScale,regionWidth*color,regionHeight*kEnhancedScale,dx*color,dy*kEnhancedScale);
}
void EnhancedLayer::Compose(std::span<const std::uint8_t> pixels,int pitch,int width,int height,std::span<const std::uint32_t,256> palette,const MenuTitleLayer* title,std::vector<std::uint32_t>& output) const {
    if (width<1 || height<1 || pitch<width || pixels.size()<static_cast<std::size_t>(pitch)*height) throw std::invalid_argument("향상 출력의 화면 범위 오류");
    output.resize(static_cast<std::size_t>(width)*height*kEnhancedScale*kEnhancedScale);std::array<std::uint32_t,256> table{};std::array<bool,256> match{};
    for (std::size_t i=0;i<table.size();++i) { table[i]=(palette[i]&0x00ffffffU)|kRgb;match[i]=!bound_.empty() && (palette[i]&0x00ffffffU)==bound_[i]; } // 그림과 화면의 팔레트가 같은 번호만 확정 색을 쓴다.
    const bool ready=known_.size()==static_cast<std::size_t>(pitch)*height && pitch==pitch_;const auto rows=Rows(height);const auto stride=static_cast<std::size_t>(width)*kEnhancedScale,below=static_cast<std::size_t>(pitch)*kEnhancedScale;
    std::for_each(std::execution::par,rows.begin(),rows.end(),[&](int y) { // 논리 행 하나가 출력 두 행을 만들며 행끼리는 서로 읽지 않는다.
        const auto base=static_cast<std::size_t>(y)*pitch;auto* upper=output.data()+static_cast<std::size_t>(y)*kEnhancedScale*stride;auto* lower=upper+stride;
        const auto* layer=ready ? colors_.data()+base*kEnhancedScale*kEnhancedScale : nullptr;
        // 논리 화소마다 향상 층이나 팔레트 색을 골라 2x2 출력 화소를 만든다.
        for (int x=0;x<width;++x,upper+=kEnhancedScale,lower+=kEnhancedScale) {
            const auto ink=pixels[base+x];const bool current=ready && known_[base+x]==ink;const auto* cell=current ? layer+static_cast<std::size_t>(x)*kEnhancedScale : nullptr;
            if (const auto* color=title ? title->Color(y,x) : nullptr;color && !(current && cell[0]>255)) { upper[0]=upper[1]=lower[0]=lower[1]=*color|kRgb;continue; } // 두 배 타이틀이 없으면 기존 타이틀 색을 키운다.
            if (!current) { upper[0]=upper[1]=lower[0]=lower[1]=table[ink];continue; } // 층이 모르는 칸은 논리 색을 키운다.
            const auto resolve=[&](std::uint32_t value) { return value<=255 ? table[value] : value>=kRgb ? value : match[ink] ? value|kRgb : table[ink]; }; // 색 번호는 현재 팔레트를 쓰므로 번개·날씨 효과가 그대로 적용된다.
            upper[0]=resolve(cell[0]);upper[1]=resolve(cell[1]);lower[0]=resolve(cell[below]);lower[1]=resolve(cell[below+1]);
        }
    });
}
void EnhancedLayer::DrawCursor(const IndexedImage& image,int left,int top,std::span<const std::uint32_t,256> palette,int width,int height,std::vector<std::uint32_t>& output) const {
    const auto* shape=assets_ ? assets_->Shapes().Find(image) : nullptr;const int columns=static_cast<int>(image.width)*kEnhancedScale,rows=static_cast<int>(image.height)*kEnhancedScale;
    for (int y=std::max(0,-top*kEnhancedScale);y<rows && top*kEnhancedScale+y<height*kEnhancedScale;++y) for (int x=std::max(0,-left*kEnhancedScale);x<columns && left*kEnhancedScale+x<width*kEnhancedScale;++x) { // 화면 안에 남은 칸만 덮는다.
        const auto at=shape ? static_cast<std::size_t>(y)*columns+x : static_cast<std::size_t>(y/kEnhancedScale)*image.width+x/kEnhancedScale; // 두 배 그림이 없으면 원본 칸을 네 번 쓴다.
        if ((shape ? shape->opacity : image.opacity)[at]) output[static_cast<std::size_t>(top*kEnhancedScale+y)*width*kEnhancedScale+left*kEnhancedScale+x]=(palette[(shape ? shape->indices : image.indices)[at]]&0x00ffffffU)|kRgb;
    }
}

EnhancedResample::Weights EnhancedResample::Axis(int source,int target) {
    Weights result(static_cast<std::size_t>(target));
    for (int i=0;i<target;++i) { // 출력 칸 하나의 입력 구간은 [i·source,(i+1)·source)/target이다.
        const auto from=std::int64_t(i)*source,to=from+source;const int first=static_cast<int>(from/target),last=static_cast<int>((to-1)/target);
        std::vector<std::uint32_t> weights(static_cast<std::size_t>(last-first)+1);std::uint32_t used{};std::size_t largest{};
        for (std::size_t k=0;k<weights.size();++k) { // 입력 칸이 구간과 겹치는 길이를 가중치로 쓴다.
            const auto cell=std::int64_t(first)+static_cast<std::int64_t>(k);weights[k]=static_cast<std::uint32_t>((std::min(to,(cell+1)*target)-std::max(from,cell*target))*256/source);used+=weights[k];if (weights[k]>weights[largest]) largest=k;
        }
        weights[largest]+=256-used;result[static_cast<std::size_t>(i)]={first,std::move(weights)}; // 반올림으로 남은 몫은 가장 큰 칸에 준다.
    }
    return result;
}
std::span<const std::uint32_t> EnhancedResample::Reduce(std::span<const std::uint32_t> source,int sourceWidth,int sourceHeight,int width,int height) {
    if (width<1 || height<1 || width>sourceWidth || height>sourceHeight || source.size()!=static_cast<std::size_t>(sourceWidth)*sourceHeight) throw std::invalid_argument("향상 출력 축소 크기 오류");
    if (sourceWidth_!=sourceWidth || sourceHeight_!=sourceHeight || width_!=width || height_!=height) { // 크기가 바뀔 때만 표를 다시 만든다.
        columns_=Axis(sourceWidth,width);rows_=Axis(sourceHeight,height);output_.resize(static_cast<std::size_t>(width)*height);sourceWidth_=sourceWidth;sourceHeight_=sourceHeight;width_=width;height_=height;
    }
    std::for_each(std::execution::par,rows_.begin(),rows_.end(),[&](const auto& row) { // 출력 행끼리는 서로 읽지 않는다.
        auto* target=output_.data()+static_cast<std::size_t>(&row-rows_.data())*width;
        for (const auto& column:columns_) { // 출력 칸이 덮는 입력 칸을 넓이만큼 섞는다.
            std::uint32_t red{},green{},blue{};
            for (std::size_t j=0;j<row.second.size();++j) { const auto* input=source.data()+(static_cast<std::size_t>(row.first)+j)*sourceWidth+column.first; // 걸친 입력 행이다.
                for (std::size_t i=0;i<column.second.size();++i) { const auto weight=row.second[j]*column.second[i],color=input[i];blue+=(color&255U)*weight;green+=(color>>8&255U)*weight;red+=(color>>16&255U)*weight; } // 걸친 입력 열이다.
            }
            *target++=((blue+32768)>>16)|(((green+32768)>>16)<<8)|(((red+32768)>>16)<<16)|kRgb;
        }
    });
    return output_;
}
}
