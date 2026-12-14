// Client 장기 지형 캐시와 SP 전체 물리를 읽는 검사 실행본 전용 구현이다.
#include "observed-client-globals.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientSpGlobals.h"
#include "o/RawTerrainStamp.h"
#include "o/RawTerrainBitmap.h"
#include <sstream>
namespace netstorm::observation { // 제품 전역에 쓰지 않는 관측 범위다.
// 정수 배열의 실제 순서와 폭을 십진 TSV 한 행으로 보존한다.
template<class Values> void ArrayRow(std::ostringstream& out,const char* name,const Values& values) {
    out<<name;
    // BYTE도 문자 대신 현재 정수값으로 출력한다.
    for(const auto value:values) out<<'\t'<<+value;
    out<<'\n';
}
// 같은 MCP 요청의 입력 직전 위치에서 현재 저장소만 읽는다.
std::string DumpClientGlobals(const client::Client& client) {
    const auto& gameplay=client.GameplayGlobals(); // 이미 존재하는 실제 Client 소유자다.
    const auto& stamp=gameplay->TerrainStamp(); // 캐시 생성/CRT 소비 없는 접근자다.
    const auto& bitmap=gameplay->TerrainBitmaps(); // 기존255BYTE 분류 저장소다.
    const auto& sp=client.SpGlobals()->Store(); // Get 대신 순수 물리 접근자를 쓴다.
    std::ostringstream out; // 게임 저장소와 별도인 출력 버퍼다.
    out<<"netstorm_client_globals\t1\n";
    out<<"terrainStamp\t"<<stamp.islandType<<'\t'<<stamp.edgeType<<'\t'<<stamp.fringeType<<'\t'<<stamp.noRegion<<'\t'<<+stamp.fringePrefixFlags<<'\n';
    out<<"terrainVariants\t"<<(stamp.variants ? 1:0);
    if(stamp.variants) {
        // 미생성 NULL과 생성 후99개를 서로 다른 상태로 보존한다.
        for(const auto value:*stamp.variants) out<<'\t'<<value;
    }
    out<<'\n';
    out<<"terrainBitmap\t"<<bitmap.initialized<<'\t'<<bitmap.fringeType<<'\n';
    ArrayRow(out,"terrainClassified",bitmap.classified);
    out<<"spPhysical\t"<<sp.Initialized()<<'\t'<<sp.Offset()<<'\t'<<sp.TrackingOffsetCurrent()<<'\t'<<(sp.FirstPoolCurrent()!=nullptr)<<'\n';
    ArrayRow(out,"spPermutation",sp.Permutation());
    ArrayRow(out,"spPools",sp.Pools());
    return out.str();
}
}
