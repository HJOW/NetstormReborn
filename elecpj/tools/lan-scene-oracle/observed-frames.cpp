// 같은 Client의 실제 캡처 프레임·난수·State를 시각 기록의 호출 위치와 함께 읽는다.
#include "observed-frames.h"
#include "client/ClientMain.h"
#include "client/ClientRandomGlobals.h"
#include "client/ClientLocalStateGlobals.h"
#include "platform/UserDataRoot.h"
#include <bit>
#include <cstdlib>
#include <cstdio>
#include <fstream>
#include <stdexcept>
#ifdef LAN_SCENE_TITLE_CALLERS
#include "observed-title-callers.h" // 제목 후반의 소수 시각 호출을 첫 입력 관측에서 마감한다.
#endif

#ifdef LAN_SCENE_CRT_CLOCK
#include "observed-crt-clock.h" // 같은 프레임 위치만 별도 CRT 기록기와 공유한다.
#endif
#ifdef LAN_SCENE_STATE_ALLOCATION
#include "observed-state-allocation.h" // 현재 할당 입력에도 같은 프레임 위치만 공유한다.
#endif
#ifdef LAN_SCENE_INCOME_ALLOCATION
#include "observed-income-allocation.h" // 수입 할당에도 같은 프레임 위치만 공유한다.
#endif

namespace netstorm::client { // 이 검사 실행본의 시각 관측과 같은 순서/수명을 사용한다.
std::uint64_t RecordObservedFrameBoundary(std::uint32_t phase); // 실제 경계를 기록하고 전체 호출 순번을 반환한다.
#ifdef LAN_SCENE_SOCKETS
void SetObservedSocketFrame(std::uint32_t frame,std::uint32_t phase); // Winsock 헤더 없이 같은 실제 프레임의 읽기 위치만 공유한다.
#endif
namespace { // 자동 파일은 명시 격리된 사용자 Diagnostics에만 생성한다.
// 기존 파일을 덮지 않고 정상 종료에서 마감 표지를 쓰는 이 프로세스의 관측 owner다.
class FrameTable {
    std::ofstream file_; // 현재 실행의 원시 double 비트/난수/State를 담는 UTF-8 TSV다.
#ifdef LAN_SCENE_DEADLINES
    std::ofstream deadlines_; // 선택한 검사에서만 같은 경계의 실제 기한 비트를 별도 보존한다.
#endif
public:
    // 실제 사용자 경로의 우연한 사용과 이전 관측 덮어쓰기를 거부한다.
    FrameTable() {
        const auto* isolated=std::getenv("NETSTORM_USER_DATA"); // 수집기가 지정한 격리 루트의 존재를 확인한다.
        if (!isolated || !*isolated) throw std::runtime_error("프레임 관측에는 사용자 데이터 격리가 필요합니다");
        const auto user=platform::UserDataRoot::Resolve(); // 같은 제품 경로 정책을 빌린다.
        platform::UserDataRoot::EnsureDirectory(user.Diagnostics());
        const auto output=user.Diagnostics()/L"lan-scene-frames.tsv"; // 이 호출이 소유한 새 관측 파일이다.
        if (std::filesystem::exists(output)) throw std::runtime_error("기존 프레임 관측은 덮어쓰지 않습니다");
        file_.exceptions(std::ios::badbit|std::ios::failbit);file_.open(output,std::ios::binary);file_<<"netstorm_frame_table\t1\n";
#ifdef LAN_SCENE_DEADLINES
        const auto deadlineOutput=user.Diagnostics()/L"lan-scene-deadlines.tsv"; // 이 실행의 새 격리 파일만 연다.
        if (std::filesystem::exists(deadlineOutput)) throw std::runtime_error("기존 기한 관측은 덮어쓰지 않습니다");
        deadlines_.exceptions(std::ios::badbit|std::ios::failbit);deadlines_.open(deadlineOutput,std::ios::binary);deadlines_<<"netstorm_frame_deadlines\t1\n";
#endif
    }
    // 불완전 종료를 완성 자료로 오인하지 않게 마지막 표지를 기록한다.
    ~FrameTable() { try { file_<<"end\n";file_.close();
#ifdef LAN_SCENE_DEADLINES
        deadlines_<<"end\n";deadlines_.close();
#endif
    } catch (...) { std::fputs("LAN 프레임 표 마감 실패\n",stderr); } }
    // getter만 호출하고 프레임 전진·State 확정·난수 소비는 하지 않는다.
    void Record(const Client& client,std::uint32_t phase) {
        const auto& time=client.Time();const auto& random=*client.RandomGlobals();const auto local=client.LocalStateGlobals(); // 현재 장기 owner의 같은 물리다.
        const auto offset=RecordObservedFrameBoundary(phase); // 이 읽기 경계를 시각 기록의 정확한 위치에 연결한다.
#ifdef LAN_SCENE_SOCKETS
        SetObservedSocketFrame(time.number,phase); // 같은 캡처/입력/종료 위치이며 시계·게임 결과를 수정하지 않는다.
#endif
#ifdef LAN_SCENE_CRT_CLOCK
        SetObservedCrtClockFrame(time.number,phase); // 추가 시각/게임 상태 쓰기 없이 현재 위치만 공유한다.
#endif
#ifdef LAN_SCENE_STATE_ALLOCATION
        SetObservedStateAllocationFrame(time.number,phase); // 실제 입력을 초기화하거나 시계를 읽지 않는다.
#endif
#ifdef LAN_SCENE_INCOME_ALLOCATION
        SetObservedIncomeAllocationFrame(time.number,phase); // 현재 관측 위치만 기록 장치에 알린다.
#endif
        const auto state=local->State(); // 다섯 블록의 복제 대신 실제 현재 블록 참조를 읽는다.
        file_<<phase<<'\t'<<offset<<'\t'<<time.number<<'\t'<<std::bit_cast<std::uint64_t>(time.game)<<'\t'<<std::bit_cast<std::uint64_t>(time.wall)<<'\t'<<std::bit_cast<std::uint64_t>(time.delta)<<'\t'<<random.Game().State()<<'\t'<<random.CrtState()<<'\t'<<local->GameTicks()<<'\t'<<state.current[0]<<'\t'<<state.phase[0]<<'\n';
#ifdef LAN_SCENE_DEADLINES
        const auto ambient=local->AmbientSound(); // 실제 State와 주변음이 공유하는 참조를 복사 없이 읽는다.
        deadlines_<<phase<<'\t'<<offset<<'\t'<<time.number<<'\t'<<std::bit_cast<std::uint64_t>(local->ActivityEnd())<<'\t'<<std::bit_cast<std::uint64_t>(local->ReconnectSaveEnd())<<'\t'<<std::bit_cast<std::uint64_t>(local->CaptureEnd())<<'\t'<<std::bit_cast<std::uint32_t>(ambient.kind)<<'\t'<<std::bit_cast<std::uint32_t>(ambient.forced)<<'\n';
#endif
    }
};
}
// 하나의 실제 프레임 시작과 종료를 명시 순서대로 기록하며 게임 결과는 변경하지 않는다.
void RecordObservedClientFrame(const Client& client,std::uint32_t phase) { static FrameTable table;table.Record(client,phase);
#ifdef LAN_SCENE_TITLE_CALLERS
    const auto local=client.LocalStateGlobals();const auto wall=client.Time().wall; // 이미 고정된 벽시각과 같은 Client 기한만 읽는다.
    const bool deadlinesDue=local->ActivityEnd()!=0.0&&local->ReconnectSaveEnd()!=0.0&&local->ActivityEnd()<=wall&&local->ReconnectSaveEnd()<=wall;
    ObserveClientCallersBoundary(local->State().phase[0],phase,client.Time().number,deadlinesDue); // 추가 시계 조회나 상태 쓰기 없이 선택 경계를 전달한다.
#endif
}
}
