// 메인 메뉴 Edit의 커스텀 맵 목록 창이 빌리는 장치와 자료다. 창 본체는 RawMenuMapList.inc가 기존 입력 창 부품으로 조립한다.
#pragma once
#include "client/MapListModel.h"
#include "client/RawTextEntryContext.h"
#include "o/RawSoloMapList.h"
#include <functional>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 MapListWindowContext, MapListWindowState 형식이 있다.
namespace netstorm::client {
// 창을 여는 쪽이 주는 자료와 동작이다. 문구와 행 글자는 게임 글꼴의 바이트 문자열이다.
struct MapListWindowContext {
    RawTextEntryContext editor; // 검색 칸이 쓰는 시계와 클립보드다.
    std::vector<o::SoloMapRow> rows; // 전체 맵의 표시 행이다. 창이 열려 있는 동안 파일을 다시 읽지 않는다.
    std::string title,search,empty,create,cancel; // 제목, 검색 이름표, 맞는 맵이 없을 때의 글, 두 버튼이다.
    std::function<std::uint32_t(std::string_view)> store; // 고른 맵의 이름을 명령 인자로 쓸 문자열 고리에 넣는다.
    std::function<void()> createMap; // 새 맵 이름 창을 연다. 목록 창은 뒤에 그대로 남는다.
    std::function<void()> closed; // 취소로 닫힌 뒤에 부른다.
};
// 열려 있는 창 하나의 현재 상태다.
struct MapListWindowState {
    MapListWindowContext context; // 창보다 오래 살아야 하는 장치와 행이다.
    std::vector<std::string> names; // 검색에 쓰는 맵 이름이다. rows와 순서가 같다.
    std::string query; // 지금 목록을 거른 검색어다.
    MapListView view; // 지금 보이는 페이지다.
    int rows{}; // 한 페이지의 줄 수다. 창을 연 동안 바뀌지 않는다.
    float listX{},listY{},listWidth{},pagerY{}; // 목록과 페이지 숫자의 창 안 좌표다.
    std::uint32_t menu{},empty{},pager{},previous{},next{}; // 목록 메뉴, 맞는 맵이 없다는 글, 페이지 숫자, 두 화살표 버튼의 토큰이다. 없으면 0이다.
};
}
