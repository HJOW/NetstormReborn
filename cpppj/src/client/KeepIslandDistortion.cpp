// "Twisted Tide" 적의 모양 계산이다. (2026-12-30 CP1595: 21차 캠페인)
#include "client/KeepIslandDistortion.h"
#include "client/GameAssets.h"
#include "client/KeepIslandWorld.h"
#include <algorithm>
#include <cmath>
#include <stdexcept>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 KeepIslandDistortion 형식의 함수 본문이 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다: Round, Low, High.
namespace {
constexpr double kWaveRow=0.35,kWaveSpeed=5; // 줄마다 어긋나는 위상과 초당 위상 변화다.
constexpr std::uint32_t kTransparent=255; // 변환 그리기가 투명으로 다루는 색 번호다.
constexpr double kUnit=65536; // 배율 1의 16.16 값이다.
int Round(double value) { return static_cast<int>(std::floor(value+0.5)); } // 다른 판본과 같이 0.5를 올린다.
int Low(double value) { return static_cast<int>(std::floor(value)); } // 왼쪽·위 끝의 화소다.
int High(double value) { return static_cast<int>(std::ceil(value)); } // 오른쪽·아래 끝의 화소다.
}
// 색 번호마다 팔레트 색에 적의 색조를 섞어 가장 가까운 색으로 바꾸는 표를 만든다.
ColorMap KeepIslandTintMap(std::span<const std::uint32_t,256> logical,const KeepIslandLook& look) {
    ColorMap map{};
    // 색 번호마다 세 성분을 섞어 같은 팔레트에서 다시 찾는다.
    for (std::uint32_t index=0;index<map.size();++index) {
        const auto blend=[&](std::size_t channel) { return Round(((logical[index]>>(8*channel))&255)*(1-look.mix)+look.tint[channel]*look.mix); };
        const auto found=FindPaletteColor(logical,blend(0),blend(1),blend(2));map[index]=static_cast<std::uint8_t>(index==kTransparent || found==kTransparent ? index : found);
    }
    return map;
}
KeepIslandDistortion::KeepIslandDistortion(const o::SidPool& pool,std::span<const o::RiftTypeRecord> types,std::span<const o::SquidDisplayShape> shapes,const GameAssets& assets,std::function<const KeepIslandLook*(o::Sid)> look,std::function<double()> now)
    :pool_(pool),types_(types),shapes_(shapes),assets_(assets),look_(std::move(look)),now_(std::move(now)) { if (!look_ || !now_) throw std::invalid_argument("Twisted Tide 겉모습 조회 누락"); }
void KeepIslandDistortion::SetPalette(std::span<const std::uint32_t,256> logical) { logical_.emplace();std::copy(logical.begin(),logical.end(),logical_->begin());tints_.clear();merged_.clear(); }
std::optional<SpriteDistortion> KeepIslandDistortion::Of(o::Sid sid) {
    const auto* look=logical_ ? look_(sid) : nullptr;if (!look) return {};const auto& record=types_[pool_.Slot(sid)[KeepIslandSlot::kType]];const double phase=now_()*kWaveSpeed+sid.value;SpriteDistortion shape;
    shape.scaleX=Round(look->scale*kUnit);shape.scaleY=Round(look->scale*look->stretch*kUnit);shape.hotspotX=record.hotspotX;shape.hotspotY=record.hotspotY;shape.flat=look->Flat();
    shape.sway=[wobble=look->wobble,phase](int row) { return Round(wobble*std::sin(phase+row*kWaveRow)); };shape.colors=[this,look](const ColorMap* base)->const ColorMap& { return Colors(*look,base); };return shape;
}
int KeepIslandDistortion::Margin(o::Sid sid) const { const auto* look=look_(sid);if (!look || look->Flat()) return 0;const auto rect=Bounds(sid,*look,0,0);return std::max(rect.right-rect.left,rect.bottom-rect.top); }
void KeepIslandDistortion::Invalidate(const std::function<void(ScreenRect)>& send,int cameraX,int cameraY,const std::vector<o::Sid>& enemies) {
    for (const auto& rect:drawn_) send(rect); // 적이 떠난 자리에 잔상이 남지 않게 지난 자리를 먼저 보낸다.
    drawn_.clear();
    for (const auto sid:enemies) if (const auto* look=look_(sid)) { const auto rect=Bounds(sid,*look,cameraX,cameraY);drawn_.push_back(rect);send(rect); } // 서 있는 적도 물결 때문에 모양이 바뀌므로 매번 보낸다.
}
ScreenRect KeepIslandDistortion::Bounds(o::Sid sid,const KeepIslandLook& look,int cameraX,int cameraY) const {
    const auto raw=pool_.Slot(sid);const auto type=raw[KeepIslandSlot::kType];const auto& record=types_[type];const auto screen=[&](std::size_t at) { return static_cast<std::int16_t>(raw[at]|(raw[at+1]<<8)); };
    const int x=screen(KeepIslandSlot::kScreenX)-cameraX,y=screen(KeepIslandSlot::kScreenY)-cameraY,sway=High(look.wobble)+1;const auto frame=KeepIslandSlot::Word(raw,KeepIslandSlot::kFrame);
    const auto& frames=assets_.Shapes().Blocks()[assets_.Types()[type-o::kFirstAssetTypeNumber].block].frames;const double wide=look.scale,tall=look.scale*look.stretch;ScreenRect bounds{x,y,x+1,y+1};
    // 본체와 있으면 그림자 층의 프레임을 합친다.
    for (const auto index:{static_cast<std::size_t>(frame),static_cast<std::size_t>(frame)+static_cast<std::size_t>(shapes_[type].frameCount)}) {
        if (index>=frames.size() || frames[index].IsSpecial()) continue;const auto& rect=frames[index].rect;
        bounds.left=std::min(bounds.left,Low(x+(rect.left-record.hotspotX)*wide)-sway);bounds.right=std::max(bounds.right,High(x+(rect.right+1-record.hotspotX)*wide)+sway+1);
        bounds.top=std::min(bounds.top,Low(y+(rect.top-record.hotspotY)*tall)-1);bounds.bottom=std::max(bounds.bottom,High(y+(rect.bottom+1-record.hotspotY)*tall)+2);
    }
    return bounds;
}
const ColorMap& KeepIslandDistortion::Colors(const KeepIslandLook& look,const ColorMap* base) {
    auto tint=tints_.find(&look);if (tint==tints_.end()) tint=tints_.emplace(&look,KeepIslandTintMap(*logical_,look)).first;if (!base) return tint->second;
    const auto [merged,fresh]=merged_.try_emplace({&look,*base});if (fresh) for (std::size_t index=0;index<256;++index) merged->second[index]=tint->second[(*base)[index]]; // 소유자 색으로 바꾼 번호를 섞은 색으로 한 번 더 바꾼다.
    return merged->second;
}
}
