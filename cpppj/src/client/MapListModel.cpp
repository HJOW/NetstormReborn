// 커스텀 맵 목록 창의 계산이다. 세 판본이 shared/editor-map-list의 같은 표본으로 결과를 맞춘다. (2027-01-01 CP1609, CP-MAPLIST-1)
#include "client/MapListModel.h"
#include "client/NsmapDocument.h"
#include <algorithm>
#include <array>
#include <iterator>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 맵 목록 창의 계산과 문구 표가 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 자료와 도우미다: kPhrases, Fold.
namespace {
using Row=std::array<std::string_view,6>; // 영어, 한국어, 일본어, 독일어, 프랑스어, 스페인어 순서다. kNsmapLanguages와 같다.
// MapListText와 같은 순서의 문구다.
constexpr std::array<Row,static_cast<std::size_t>(MapListText::Count)> kPhrases{{
    {{"Load Battle Map","전투 맵 불러오기","戦闘マップを読み込む","Schlachtkarte laden","Charger la carte de bataille","Cargar mapa de batalla"}}, // Title
    {{"Search","검색","検索","Suche","Recherche","Buscar"}}, // Search
    {{"No matching maps","맞는 맵이 없습니다","一致するマップがありません","Keine passenden Karten","Aucune carte trouvée","No hay mapas coincidentes"}}, // Empty
    {{"Create New Map","새 맵 만들기","新しいマップを作成","Neue Karte erstellen","Créer une nouvelle carte","Crear nuevo mapa"}}, // Create
    {{"Cancel","취소","キャンセル","Abbrechen","Annuler","Cancelar"}}, // Cancel
}};
// 비교를 위해 영문 대문자를 소문자로, 밑줄을 공백으로 바꾼다. 그 밖의 바이트는 그대로 둔다.
std::string Fold(std::string_view text) {
    std::string result(text);
    for (auto& value:result) value=value>='A' && value<='Z' ? static_cast<char>(value+32) : value=='_' ? ' ' : value; // 한 글자씩 접는다.
    return result;
}
}
int MapListPageRows(int screenHeight) { return std::clamp((screenHeight-kMapListReserved)/kMapListRowHeight,kMapListMinimumRows,kMapListMaximumRows); }
bool MapListMatches(std::string_view name,std::string_view query) {
    auto key=Fold(query);const auto first=key.find_first_not_of(' ');if (first==key.npos) return true;
    key=key.substr(first,key.find_last_not_of(' ')-first+1);return Fold(name).find(key)!=std::string::npos;
}
MapListView BuildMapListView(std::span<const std::string> names,std::string_view query,int page,int rows) {
    std::vector<std::size_t> found; // 맞는 맵의 원래 번호다.
    for (std::size_t index=0;index<names.size();++index) if (MapListMatches(names[index],query)) found.push_back(index); // 원래 순서를 지킨다.
    MapListView view;view.found=found.size();const auto size=static_cast<std::size_t>(std::max(1,rows));
    view.pages=std::max(1,static_cast<int>((found.size()+size-1)/size));view.page=std::clamp(page,0,view.pages-1);
    const auto begin=std::min(found.size(),static_cast<std::size_t>(view.page)*size),end=std::min(found.size(),begin+size);
    view.rows.assign(found.begin()+static_cast<std::ptrdiff_t>(begin),found.begin()+static_cast<std::ptrdiff_t>(end));return view;
}
std::string_view MapListPhrase(MapListText text,std::string_view language) {
    const auto found=std::find(std::begin(kNsmapLanguages),std::end(kNsmapLanguages),language);
    return kPhrases[static_cast<std::size_t>(text)][found==std::end(kNsmapLanguages) ? 0 : static_cast<std::size_t>(found-std::begin(kNsmapLanguages))];
}
}
