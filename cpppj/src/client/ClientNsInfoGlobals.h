// NSInfo가 읽는 실제 현재 전역과 서버 이름 버퍼를 Client 수명에 보관한다.
#pragma once
#include <array>
#include <cstdint>
#include <functional>
#include <span>
#include <string>
#include <string_view>
#include <vector>
// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 ClientNsInfoGlobals 형식이 있다.
namespace netstorm::client {
// NSInfo가 읽는 현재 포인터 토큰, zone 값, 서버 이름 버퍼를 담는 전역 구조체이다.
struct ClientNsInfoGlobals {
    std::uint32_t current{},zone{}; //593150/5467b8의 현재 NSInfo 포인터 토큰과 zone DWORD다.
    std::array<std::uint32_t,40> rosterOrder{}; //005930b0..314f의실제정렬40DWORD이며목록갱신은1..39만쓴다.같은행입력도이표를빌린다.
    std::int32_t serverSelection{}; //54db4c의 BSS0이며 Interpret Options의 curServer가 갱신한다.
    std::int32_t passedDiags{}; //0054db70의 BSS0/현재 passedDiags 옵션이며 메타 요청의 진단 정보 비트를 쓴다.
    std::int32_t rootServerBroadcastPort{}; //0054db54의BSS0/InterpretOptions현재DWORD이며검색은Config문자열을다시파싱하지않고이값을읽는다.
    std::array<char,80> serverName{}; //594970의 실제 공유80BYTE이며 무효 서버 조회는 기존 바이트를 보존한다.
    std::vector<std::string> servers; //532714/71c의 같은 현재 서버 행이며 Root0Fh의 갱신/저장도 이 목록을 사용한다.
    std::uint32_t serverListChecksum{}; //00532724의 현재 바이트 합이며 기존 행 교체는 원문처럼 재계산하지 않는다.
    std::uint8_t nsKind{6},playerKind{37},battleKind{60}; //540421/440/457의 보호10.78 초기 종류 BYTE다.
    std::uint32_t zoneFormat{0x50c894}; //540bac의 실제 초기 형식 문자열 포인터 토큰이다.
    std::uint32_t leaveMenuCommand{0x02000006}; //00542714의현재DWORD다.Leave this Battle행도원문대로이값을읽으며라벨로명령을추측하지않는다.
    std::uint32_t kickoffCommand{0x020000ba}; //005429dc의 같은 현재 명령이며 PlayerInfo 확인 메뉴와 루트 추방 입력이 공유한다.
    std::uint32_t sortOptionsCommand{0x0200012e},setOptionCommand{0x0200012d}; //00542b80/7c의현재정렬/개별설정명령이며생성메뉴와입력이공유한다.
    std::uint32_t excludeTypeCommand{0x020000bb},restoreTypeCommand{0x020000bc}; //005429e0/e4의현재제외추가/제거명령이며확인의TYPE/0도같은값을쓴다.
    void LoadServerNames(std::span<const std::uint8_t> file); // 시작 서버 파일의 현재 행을 읽는다. 보호 파일에 쓰지 않는다.
    std::string_view ResolveServerName(const std::function<std::string(std::string_view)>& translate); //47c430→유효 행58f90/58e70의 현재 이름 출력 경계다.
    void ReadServerFields(std::int32_t index,std::span<char> endpoint,std::span<char> name,std::int32_t* subscriber) const; //00458f90의 유효 인덱스에서만 실제 행 parser를 실행한다. 무효이면 기존 출력도 보존한다.
    void UpsertServer(std::string_view row,bool preserveValue); //00458fe0의 소문자 endpoint 부분검색/기존 값 보존·새 행 추가 시에만 전체 체크섬 갱신이다.
    void SetServerValue(std::int32_t index,std::uint32_t value); //004594a0의 유효 현재 행 값을 signed DWORD 십진 문자열로 교체한다.
    void RecalculateServerChecksum(); //00458de0의 각 unsigned 문자+1 합계를 같은 현재 DWORD에 쓴다.
};
}
