// Client 장기 지형 캐시와 SP 전체 물리를 읽는 검사 실행본 전용 구현이다.
#include "observed-client-globals.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientSpGlobals.h"
#include "o/RawTerrainStamp.h"
#include "o/RawTerrainBitmap.h"
#ifdef LAN_SCENE_GAME_AUX_OWNERS
#include "client/RawSurfaceWorld.h" // 같은 실제 표면의 별도 소유자를 읽는다.
#endif
#include <sstream>
#ifdef LAN_SCENE_GAME_AUX
#include "observed-game-aux.h" // 선택된 검사 실행본만 같은 요청의 보조 전역을 읽는다.
#endif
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
#ifdef LAN_SCENE_SESSION_EVENT
    out<<"netstorm_client_globals\t6\n"; // 같은 요청의 Session 별도 사건이 뒤에 이어진다.
#elif defined(LAN_SCENE_GAME_AUX_OWNERS)
    out<<"netstorm_client_globals\t5\n"; // 별도 표면·finder·진단을 같은 요청에서 읽는다.
#elif defined(LAN_SCENE_GAME_AUX_WIRE)
    out<<"netstorm_client_globals\t4\n"; // 송신 물리까지 같은 요청에 포함된 실행이다.
#elif defined(LAN_SCENE_GAME_AUX_ARRAYS)
    out<<"netstorm_client_globals\t3\n"; // 배열 관측도 같은 요청에 포함된 실행이다.
#elif defined(LAN_SCENE_GAME_AUX)
    out<<"netstorm_client_globals\t2\n"; // 추가 관측이 있는 실행을 기존 판번호와 구별한다.
#else
    out<<"netstorm_client_globals\t1\n";
#endif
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
#ifdef LAN_SCENE_GAME_AUX
    out<<DumpObservedGameAux(*gameplay->GameAux()); // 다른 요청이나 새 시각 없이 같은 기존 소유자를 읽는다.
#endif
#ifdef LAN_SCENE_GAME_AUX_ARRAYS
    out<<DumpObservedGameAuxArrays(*gameplay->GameAux()); // 같은 요청에서 실제 배열을 복제 없이 읽는다.
#endif
#ifdef LAN_SCENE_GAME_AUX_WIRE
    out<<DumpObservedGameAuxWire(*gameplay->GameAux()); // 같은 요청에서 송신 직렬화 전역과 전체 버퍼를 읽는다.
#endif
#ifdef LAN_SCENE_GAME_AUX_OWNERS
    const auto& storage=*client.SurfaceStorage(); auto& aux=*gameplay->GameAux(); const auto& income=aux.ContentIncomeHeader();
    out<<"ownerValues\t"<<storage.containedGumpType<<'\t'<<storage.containedUiEvent<<'\t'<<storage.ContentType()<<'\t'<<gameplay->finder.containedType
       <<'\t'<<static_cast<std::uint32_t>(aux.ResidenceMaximumScan())<<'\t'<<aux.BuildReplayProcessType()<<'\t'<<+income.message<<'\t'<<+income.protocol<<'\t'<<income.length<<'\n'; // 다른 주소를 GameAux 동일 이름으로 합치지 않는다.
#endif
    return out.str();
}
}
