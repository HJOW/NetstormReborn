// 21차 캠페인 적의 겉모습을 실행 중에 일그러뜨린다: 색 섞기, 크기, 세로 늘임, 물결치는 좌우 흔들림. 그림 파일을 새로 만들지 않고 원래 프레임을 띠로 나눠 다시 그린다.
// 사용: 그리기 쪽은 Of(sid)로 이번 프레임의 모양을 받고, 프레임마다 Invalidate(보내기, 카메라, 적 목록)로 지난 자리와 새 자리를 다시 그리게 한다.
// 겉모습 자료는 assets/keep-your-island/stages.json의 tiers[].look이다. (2026-12-30 CP1595: 21차 캠페인)
#pragma once
#include "client/KeepIslandStages.h"
#include "client/SpriteDraw.h"
#include <map>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 KeepIslandDistortion 형식이 있다.
namespace netstorm::client {
ColorMap KeepIslandTintMap(std::span<const std::uint32_t,256> logical,const KeepIslandLook& look); // 모든 색 번호를 색조 쪽으로 섞은 뒤 가장 가까운 색 번호로 바꾸는 표다. 투명 번호가 되는 색은 원래 번호를 남긴다.
// 스테이지 하나의 모양 계산기다. 월드보다 오래 쓰지 않는다.
class KeepIslandDistortion {
public:
    // 같은 월드의 풀·TYPE·셰이프와 그림 파일, 겉모습 조회(적이 아니면 nullptr), 게임 시각을 빌린다.
    KeepIslandDistortion(const o::SidPool& pool,std::span<const o::RiftTypeRecord> types,std::span<const o::SquidDisplayShape> shapes,const GameAssets& assets,std::function<const KeepIslandLook*(o::Sid)> look,std::function<double()> now);
    void SetPalette(std::span<const std::uint32_t,256> logical); // 화면 팔레트가 바뀌면 섞은 색표를 새로 만들게 한다.
    std::optional<SpriteDistortion> Of(o::Sid sid); // 이 객체의 이번 프레임 모양이다. 적이 아니면 빈 값이다. 돌려준 값은 그리는 동안만 쓴다.
    int Margin(o::Sid sid) const; // 원래 상자보다 넘칠 수 있는 화소 수다. 적이 아니면 0이다.
    void Invalidate(const std::function<void(ScreenRect)>& send,int cameraX,int cameraY,const std::vector<o::Sid>& enemies); // 지난 프레임에 그린 자리와 이번에 그릴 자리를 모두 다시 그리게 한다.
private:
    ScreenRect Bounds(o::Sid sid,const KeepIslandLook& look,int cameraX,int cameraY) const; // 본체와 그림자 프레임을 배율과 흔들림만큼 넓힌 화면 사각형이다.
    const ColorMap& Colors(const KeepIslandLook& look,const ColorMap* base); // 섞은 색표를 원래 색표 뒤에 이어 붙인 표다. 같은 입력은 한 번만 만든다.
    const o::SidPool& pool_;std::span<const o::RiftTypeRecord> types_;std::span<const o::SquidDisplayShape> shapes_;const GameAssets& assets_; // 같은 월드의 자료다.
    std::function<const KeepIslandLook*(o::Sid)> look_;std::function<double()> now_; // 겉모습 조회와 게임 시각이다.
    std::optional<std::array<std::uint32_t,256>> logical_; // 현재 논리 팔레트다. 아직 없으면 원래대로 그린다.
    std::map<const KeepIslandLook*,ColorMap> tints_;std::map<std::pair<const KeepIslandLook*,ColorMap>,ColorMap> merged_;std::vector<ScreenRect> drawn_; // 겉모습별 색표, 소유자 색과 합친 표(내용으로 구별), 지난 프레임의 사각형이다.
};
}
