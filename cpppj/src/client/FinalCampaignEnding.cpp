// 원본과 다른 11.01 승인 흐름이며 일반 Native 전투 상태는 수정하지 않는다.
#include "client/FinalCampaignEnding.h"
#include "client/MissionGuideInput.h"
#include "o/OriginalText.h"
#include <stdexcept>

namespace netstorm::client { // 실제 성공 안내·입력·표시가 같은 상태를 공유한다.
void FinalCampaignEnding::Arm(FinalEndingContext c,std::string_view section) {
    if (active_ || shown_) return;
    armed_=o::AsciiLower(c.mission)=="finalconfrontation" && c.campaign && !c.demo && !c.testBattle && !c.editor && !c.lan && o::AsciiLower(section)=="badteamdead";
}
bool FinalCampaignEnding::Confirm(const InputEvent& event,const std::function<IndexedImage()>& load) {
    if (!armed_ || shown_ || (event.code&0x03ffffffU)!=kMissionAbortCommand || event.y!=1) return false;
    auto image=load(); // 파일 실패 때 무장/확인 대기를 보존하고 오류를 상위 로그로 전달한다.
    if (!image.width || !image.height || image.indices.size()!=std::size_t(image.width)*image.height) throw std::runtime_error("최종 엔딩 그림 크기 오류");
    image_=std::move(image);armed_=false;active_=shown_=true;return true;
}
bool FinalCampaignEnding::Input(const InputEvent& event) {
    const auto code=event.code&0x03ffffffU;int key=-1; // 명령·확정 본문은 종료 키로 해석하지 않는다.
    if (code==InputCode::kLeftButton) key=0;else if (code==InputCode::kRightButton) key=1;
    else if (code==27 || code==(27U<<16)) key=2;else if (code==13 || code==(13U<<16)) key=3;else if (code==32 || code==(32U<<16)) key=4;
    if (key<0) return false;
    const bool pressed=!(event.code&InputCode::kRelease),fresh=pressed && !down_[key];down_[key]=pressed;
    if (!active_ || !fresh || (event.code&(InputCode::kAlt|InputCode::kControl))) return false;
    active_=false;image_.reset();return true;
}
IndexedImage FinalCampaignEnding::Fit(int width,int height) const {
    if (!active_ || !image_ || width<1 || height<1) throw std::logic_error("최종 엔딩 표시 수명/화면 크기 오류");
    IndexedImage result;result.width=width;result.height=height;result.indices.resize(std::size_t(width)*height);result.opacity.assign(result.indices.size(),255);result.picture=image_->picture; // 늘린 그림도 두 배 그림을 찾을 경로를 잇는다.
    for (int y=0;y<height;++y) { // 원본의 모든 행을 화면 높이에 맞추며 마지막 행도 포함한다.
        const auto sourceY=std::size_t(y)*image_->height/height;
        for (int x=0;x<width;++x) result.indices[std::size_t(y)*width+x]=image_->indices[sourceY*image_->width+std::size_t(x)*image_->width/width]; // 가로도 독립 최근접으로 전체 화면을 채운다.
    }
    return result;
}
void FinalCampaignEnding::Reset() { image_.reset();armed_=active_=shown_=false;down_.fill(false); }
}
