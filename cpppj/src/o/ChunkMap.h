// 원본 ChunkMap.cpp: 월드를 청크(16 × 16칸) 격자로 나눈 지도. 청크마다 어느 섬(영역)에 속하는지를 담는다.
// 섬 목록(Islandlist.cpp)의 등록 부분도 함께 둔다. 전투의 플레이어별 섬 배치(FUN_00432050의 뒤쪽)는 옮기지 않았다.
#pragma once
#include <array>
#include <cstdint>
#include <span>
#include <vector>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 ChunkEntry, ChunkRect, IslandInfo 등 형식이 있다.
namespace netstorm::o {
// 섬이 없는 청크의 섬 번호(원본 DAT_0050c038 = 0x7f).
inline constexpr std::uint8_t kNoIsland = 0x7f;
// 청크 지도의 최대 크기와 한 청크의 칸 수.
inline constexpr int kChunkMapSide = 16;
inline constexpr int kCellsPerChunk = 16;

// 청크 하나의 항목(원본 12바이트).
struct ChunkEntry {
    std::uint8_t island{kNoIsland};        // +0: 섬 목록의 번호.
    char side{};                           // +1: 영역 패턴 칸의 방향 글자(회전 반영).
    std::array<std::uint8_t, 6> record{};  // +2: `Territory` 레코드 6바이트.
    std::int32_t ordinal{};                // +8: 영역 안에서 몇 번째 칸인가.
};

// 청크 좌표의 사각형. right·bottom은 포함하지 않는다.
struct ChunkRect { /* left: 사각형의 왼쪽 경계. */ /* top: 사각형의 위쪽 경계. */ /* right: 사각형의 오른쪽 경계. */ /* bottom: 사각형의 아래쪽 경계. */ int left{}, top{}, right{}, bottom{}; };
// 원본 FUN_00431fc0: 영역을 놓을 수 있는 범위의 기본값 (1,1)~(15,15).
ChunkRect DefaultChunkRect();

// 원본 섬 목록(DAT_00568b60)의 항목 가운데 영역 배치에 쓰는 필드.
struct IslandInfo {
    int owner{};        // +0xc, +0x11: 소유 플레이어.
    int territory{};    // +0x10: 영역 번호(0~19).
};
// 청크 배치에 사용하는 섬의 소유자·영역 목록이다.
class IslandList {
public:
    // 원본 FUN_0046ee60: 끝에 더하고 그 번호를 돌려준다.
    int Add(int owner, int territory);
    // 원본 FUN_0046ee30: 그 번호의 섬이 있는가.
    bool Exists(int island) const;
    // 원본 FUN_0046f200의 일반 경로: 그 섬이 owner의 territory번 영역인가.
    bool Matches(int island, int owner, int territory) const;
    // 현재 월드의 섬 배치와 소유권 자료 목록을 돌려준다.
    const std::vector<IslandInfo>& Islands() const;
private:
    // islands_: 현재 섬의 배치·소유권 자료.
    std::vector<IslandInfo> islands_;
};

// 월드를 청크 격자로 나누어 섬·영역 소속을 조회하는 지도이다.
class ChunkMap {
public:
    // 가로·세로 청크 수(원본 +4, +8). 미션 맵은 16 × 16이다.
    ChunkMap(int xLength = kChunkMapSide, int yLength = kChunkMapSide);
    void Reset(); // 00432360: 현재 mode를 보관하고1로 둔 뒤 현재 폭/높이의 지정12BYTE 셀만 지우고 mode를 복원한다.
    std::uint32_t& Mode(); // cleanup/prefix는 같은 원문 첫DWORD에 Reset과 별도로1을 쓴다.
    const std::uint32_t& Mode() const; // 실제 현재 mode를 사본 없이 읽는다.
    std::span<ChunkEntry,kChunkMapSide*kChunkMapSide> Entries(); // 현재 폭/높이 밖을 포함한 실제 고정256×12BYTE 물리다.
    std::span<const ChunkEntry,kChunkMapSide*kChunkMapSide> Entries() const; // 읽기 전용 consumer도 같은 고정 물리를 빌린다.
    // 원본 FUN_00432180: 범위를 벗어난 좌표는 원본처럼 가장자리로 당긴다(원본은 그 전에 assert 한다).
    ChunkEntry& At(int x, int y);
    // 좌표의 청크 항목을 읽기 전용으로 돌려준다. 범위 밖 좌표는 가장자리로 당긴다.
    const ChunkEntry& At(int x, int y) const;
    // 원본 FUN_00432300: 그 청크에 섬이 있는가.
    bool HasIsland(int x, int y) const;
    // 원본 FUN_00432210: 그 섬이 차지한 청크를 모두 감싸는 사각형.
    ChunkRect Bounds(int island) const;
    // 청크 지도의 가로 길이를 청크 수로 돌려준다.
    int XLength() const;
    // 청크 지도의 세로 길이를 청크 수로 돌려준다.
    int YLength() const;
private:
    std::uint32_t mode_{1}; // 원문 생성자004323c0이 지정하는 첫DWORD이며 bool로 정규화하지 않는다.
    // xLength_: X 길이.
    // yLength_: Y 길이.
    int xLength_{}, yLength_{};
    // entries_: 현재 등록하거나 읽은 항목 목록.
    std::array<ChunkEntry, kChunkMapSide * kChunkMapSide> entries_{};
};
}
