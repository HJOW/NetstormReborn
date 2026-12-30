// o/에서는 client 헤더를 포함하지 않도록 표시 대상과 자산 변환을 클라이언트에 둔다.
#include "client/SquidRenderer.h"
#include <limits>
#include <bit>
#include <stdexcept>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 SquidRenderer 형식의 함수 본문이 있다.
namespace netstorm::client {
// 변경 표의 소유권은 기존 Renderer에 둔다.
SquidRenderer::SquidRenderer(Renderer& renderer):renderer_(renderer) {}
// 원본 displayOff 전역과 같은 전체 변경 상태다.
bool SquidRenderer::Suppressed() const { return renderer_.FullRedrawPending(); }
// 범위를 다시 viewport로 자르면 선택 표식 확장을 잃으므로 그대로 전달한다.
void SquidRenderer::Invalidate(o::SquidDisplayRect rect,std::uint32_t flags) {
    renderer_.Invalidate({rect.left,rect.top,rect.right,rect.bottom},flags);
}
// 실제 SHP의 표시 헤더를 VFX 압축 픽셀 영역과 구분한다.
std::vector<o::SquidDisplayShape> SquidRenderer::Shapes(const GameAssets& assets,o::OriginalEdition edition) {
    if (assets.Types().size()!=o::TypeLoadOrder(edition).size()) throw std::invalid_argument("표시 자산 판본 불일치");
    std::vector<o::SquidDisplayShape> shapes(assets.TypeTable().Types().size());
    // 번호 70부터 원본 타입 로딩 순서와 같은 블록을 연결한다.
    for (std::size_t i=0;i<assets.Types().size();++i) {
        const auto& asset=assets.Types()[i]; auto& shape=shapes.at(o::kFirstAssetTypeNumber+i);
        if (asset.definition.clusters.size()>static_cast<std::size_t>(std::numeric_limits<int>::max()))
            throw std::out_of_range("표시 클러스터 수 범위 오류");
        shape.frameCount=static_cast<int>(asset.definition.clusters.size()); shape.loaded=true;
        // 그림자/abstract 레이어와 공유 프레임도 물리 테이블 순서를 보존한다.
        for (std::size_t frame=0;frame<assets.Shapes().Blocks()[asset.block].frames.size();++frame) {
            const auto m=assets.Shapes().SquidMetrics(asset.block,frame);
            const auto header=assets.Shapes().SquidHeader(asset.block,frame); // 같은 실제36바이트의 마지막 두 WORD가 포구이며 표시 기준점과 다르다.
            const auto muzzleX=std::bit_cast<std::int16_t>(static_cast<std::uint16_t>(header[32]|(std::uint16_t(header[33])<<8))),muzzleY=std::bit_cast<std::int16_t>(static_cast<std::uint16_t>(header[34]|(std::uint16_t(header[35])<<8))); // 비정렬 little endian 포구 WORD다.
            shape.frames.push_back({m.width,m.height,m.hotspotX,m.hotspotY,m.cellWidth,m.cellHeight,m.cellHotspotX,m.cellHotspotY,muzzleX,muzzleY,m.walkStepX,m.walkStepY});
        }
    }
    return shapes;
}
}
