// 커스텀 맵 목록 창의 계산을 게임 실행 없이 검사한다. 세 판본이 함께 쓰는 shared/editor-map-list 표본을 기준으로 삼는다. (2027-01-01 CP1609, CP-MAPLIST-1)
#include "TestSupport.h"
#include "client/MapListModel.h"
#include "o/BaseFile.h"
#include "platform/Json.h"
#include <array>
#include <filesystem>

using namespace netstorm::client;
using netstorm::platform::Json;

namespace { // 이 파일의 검사 도우미다.
// 저장소의 공통 표본 파일을 JSON으로 읽는다.
Json Sample(const char* name) {
    for (auto path=std::filesystem::current_path();;path=path.parent_path()) { // 저장소 루트를 위쪽 폴더에서 찾는다.
        const auto file=path/"shared/editor-map-list"/name;
        if (std::filesystem::exists(file)) { const auto bytes=netstorm::o::ReadFileBytes(file);const auto value=Json::Parse({reinterpret_cast<const char*>(bytes.data()),bytes.size()});if (!value) throw std::runtime_error("표본 JSON 오류");return *value; }
        if (path==path.parent_path()) throw std::runtime_error("공통 표본 폴더 없음");
    }
}
}

// 화면 높이별 줄 수와 모든 검색·페이지 표본이 기준 계산과 같다.
TEST_CASE(MapList_SharedCasesMatch) {
    const auto data=Sample("cases.json");std::size_t count{};
    for (const auto& row:data["heights"].Items()) CHECK(MapListPageRows(static_cast<int>(row.Items()[0].AsInt()))==row.Items()[1].AsInt()); // 높이와 답의 쌍이다.
    for (const auto& sample:data["cases"].Items()) { // 표본마다 목록을 거르고 한 페이지를 만든다.
        std::vector<std::string> names;for (const auto& name:data["lists"][sample["list"].AsString()].Items()) names.push_back(name.AsString()); // 표본 목록의 이름이다.
        const auto view=BuildMapListView(names,sample["query"].AsString(),static_cast<int>(sample["page"].AsInt()),static_cast<int>(sample["rows"].AsInt()));const auto& expect=sample["expect"];
        CHECK(view.page==expect["page"].AsInt() && view.pages==expect["pages"].AsInt() && static_cast<std::int64_t>(view.found)==expect["found"].AsInt());
        std::vector<std::size_t> rows;for (const auto& index:expect["rows"].Items()) rows.push_back(static_cast<std::size_t>(index.AsInt())); // 기대하는 원래 번호다.
        CHECK(view.rows==rows);++count;
    }
    CHECK(count>=130);
}
// 모든 페이지를 차례로 넘기면 목록이 빠지거나 겹치지 않고 한 번씩 나온다.
TEST_CASE(MapList_PagesCoverEveryMapOnce) {
    std::vector<std::string> names;for (int index=0;index<552;++index) names.push_back("Map "+std::to_string(index)); // 실제로 확인한 긴 목록의 크기다.
    std::vector<std::size_t> seen;const auto pages=BuildMapListView(names,"",0,25).pages;
    for (int page=0;page<pages;++page) { const auto view=BuildMapListView(names,"",page,25);CHECK(view.page==page);seen.insert(seen.end(),view.rows.begin(),view.rows.end()); } // 첫 페이지부터 끝까지 넘긴다.
    CHECK(seen.size()==names.size());for (std::size_t index=0;index<seen.size();++index) CHECK(seen[index]==index); // 원래 순서 그대로다.
}
// 여섯 언어의 문구가 공통 표와 같고 모르는 언어는 영어다.
TEST_CASE(MapList_TextsMatchSharedTable) {
    const auto texts=Sample("texts.json");const std::array<const char*,5> keys{"title","search","empty","create","cancel"};CHECK(texts.Members().size()==6);
    for (const auto& [language,table]:texts.Members()) for (std::size_t index=0;index<keys.size();++index) CHECK(MapListPhrase(static_cast<MapListText>(index),language)==table[keys[index]].AsString()); // 언어마다 다섯 문구를 견준다.
    CHECK(MapListPhrase(MapListText::Cancel,"portuguese")=="Cancel");
}
