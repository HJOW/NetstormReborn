// 커스텀 맵 목록 창의 검색과 페이지 계산, 화면 문구다. 화면과 파일을 다루지 않는다.
#pragma once
#include <cstddef>
#include <cstdint>
#include <span>
#include <string>
#include <string_view>
#include <vector>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 MapListView, MapListText와 그 계산 함수가 있다.
namespace netstorm::client {
inline constexpr int kMapListRowHeight=17; // 메뉴 한 줄의 픽셀 높이다.
inline constexpr int kMapListMinimumRows=10; // 화면이 낮아도 보이는 최소 줄 수다.
inline constexpr int kMapListMaximumRows=25; // 화면이 높아도 넘지 않는 최대 줄 수다.
inline constexpr int kMapListReserved=200; // 목록 말고 제목·검색 칸·버튼이 쓰도록 남기는 화면 높이다.
// 검색으로 거른 목록의 한 페이지다.
struct MapListView {
    int page{}; // 0부터 세는 현재 페이지다. 범위 안으로 맞춘 값이다.
    int pages{1}; // 전체 페이지 수다. 맞는 맵이 없어도 1이다.
    std::size_t found{}; // 검색에 맞는 맵의 수다.
    std::vector<std::size_t> rows; // 이 페이지에 보일 맵의 원래 목록 번호다.
};
// 창에 나오는 문구의 이름이다. 순서는 MapListModel.cpp의 표와 같다.
enum class MapListText { Title,Search,Empty,Create,Cancel,Count };
int MapListPageRows(int screenHeight); // 논리 화면 높이에 맞는 한 페이지의 줄 수를 준다.
bool MapListMatches(std::string_view name,std::string_view query); // 이름에 검색어가 들어 있는지다. 영문 대소문자를 구별하지 않고 밑줄과 공백을 같게 보며, 검색어 앞뒤의 공백은 무시한다. 빈 검색어는 모두 맞는다.
MapListView BuildMapListView(std::span<const std::string> names,std::string_view query,int page,int rows); // 목록을 거르고 page번째 페이지를 만든다. page가 범위를 벗어나면 가까운 끝으로 맞춘다.
std::string_view MapListPhrase(MapListText text,std::string_view language); // 그 언어의 문구(UTF-8)다. 언어는 korean 같은 파일 확장자이며 모르는 언어는 영어로 준다.
}
