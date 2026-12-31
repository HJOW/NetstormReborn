// 사용자 맵 폴더의 캠페인 안내가 목록에 합쳐지는 규칙을 임시 폴더의 실제 파일로 검사한다. 게임 창은 열지 않는다. (2026-12-31 CP1606 CM-GUIDE-1)
#include "TestSupport.h"
#include "client/TellFileMenus.h"
#include "o/OriginalText.h"
#include "platform/Utf8Path.h"
#include <atomic>
#include <filesystem>
#include <fstream>
#include <map>
#ifndef NOMINMAX
#define NOMINMAX // 표준 min/max를 가리지 않게 한다.
#endif
#include <windows.h>

using namespace netstorm::client;
namespace fs=std::filesystem;

namespace { // 이 파일의 검사 도우미다.
// 임시 사용자 폴더, 메모리의 게임 폴더와 실제 목록 부품 한 벌이다.
struct GuideScene {
    fs::path root; // 한글이 든 임시 CustomMaps 폴더다.
    std::map<std::string,std::string> game; // 게임 폴더의 파일 이름과 내용이다.
    netstorm::o::ConfigInterface config;std::unique_ptr<TellFileMenus> menus; // 실제 설정 등록부와 검사 대상이다.
    GuideScene():config([this](auto path)->std::optional<std::vector<std::uint8_t>> { const auto found=game.find(std::string(path));if (found==game.end()) return {};return std::vector<std::uint8_t>(found->second.begin(),found->second.end()); }) {
        static std::atomic<int> next{};root=fs::temp_directory_path()/netstorm::platform::PathFromUtf8("netstorm-안내-"+std::to_string(GetCurrentProcessId())+"-"+std::to_string(++next));fs::create_directories(root/"D"); // 프로세스와 순번으로 겹치지 않게 한다.
        config.Configuration().Assign("ready=1\nmissionSpec={local.1}\n");
        menus=std::make_unique<TellFileMenus>(config,[this](std::string_view pattern) { // 게임 폴더는 그 언어가 없으면 영어 목록을 준다.
            const auto list=[&](std::string_view language) { std::vector<std::string> result;for (const auto& [path,body]:game) if (path.ends_with(language)) result.push_back(path);return result; };
            auto result=list(pattern.substr(pattern.find_last_of('.')));return result.empty() ? list(".english") : result;
        });
        menus->SetUserGuides(UserGuideFiles(root));
    }
    ~GuideScene() { menus.reset();std::error_code ignored;fs::remove_all(root,ignored); } // 자기가 만든 임시 폴더만 지운다.
    // 사용자 폴더에 BOM이 있는 UTF-8 안내를 쓴다.
    void Put(const std::string& name,const std::string& title) const { std::ofstream(root/"D"/netstorm::platform::PathFromUtf8(name),std::ios::binary)<<"\xEF\xBB\xBFtitle=\""<<title<<"\"\n[Overview]\n"<<title<<"\n"; }
    // 목록을 열어 링크의 이름과 제목을 "이름=제목" 꼴로 이어 돌려준다.
    std::string List(std::string_view language="english") const {
        const auto raw=menus->Inline("d/guide*."+std::string(language),"Tell","{cur.file}.overview"),html=netstorm::o::DecodeDisplayText({reinterpret_cast<const std::uint8_t*>(raw.data()),raw.size()});std::string result;
        for (std::size_t at=0;(at=html.find("cmd:Tell,",at))!=html.npos;) { at+=9;const auto dot=html.find(".overview\">",at),end=html.find("</a>",dot);result+=(result.empty() ? "" : "|")+html.substr(at,dot-at)+"="+html.substr(dot+11,end-dot-11);at=end; } // 링크마다 이름과 제목을 얻는다.
        return result;
    }
};
}

TEST_CASE(UserGuides_JoinGameListAndWinByName) { // 두 폴더를 이름순으로 합치고 같은 이름은 사용자 것을 쓴다.
    GuideScene scene;scene.game={{"d/GuideB.english","title=\"Game B\"\n"},{"d/GuideD.english","title=\"Game D\"\n"}};
    CHECK(scene.List()=="GuideB=Game B|GuideD=Game D"); // 사용자 파일이 없으면 전과 같다.
    scene.Put("GuideC.english","나의 캠페인");scene.Put("guideb.ENGLISH","My B");scene.Put("Other.english","Not a guide");
    CHECK(scene.List()=="GuideB=My B|GuideC=나의 캠페인|GuideD=Game D"); // 이미 읽은 게임 폴더의 안내도 바뀐다.
    const auto* object=scene.config.Registry().FindByName("GuideC");CHECK(object && object->GetRaw("path")=="CustomMaps/D/GuideC.english");
    scene.Put("GuideC.english","Edited");fs::remove(scene.root/"D"/"guideb.ENGLISH");
    CHECK(scene.List()=="GuideB=Game B|GuideC=Edited|GuideD=Game D" && scene.config.Registry().FindByName("GuideC")==object); // 고친 것과 지운 것을 다시 열 때 반영하고 등록 주소는 유지한다.
    fs::remove_all(scene.root/"D");CHECK(scene.List()=="GuideB=Game B|GuideD=Game D"); // 폴더가 없어도 게임 폴더의 목록은 나온다.
}

TEST_CASE(UserGuides_LanguageRuleMatchesElectron) { // 고른 언어가 하나라도 있으면 그 언어만, 없으면 영어를 보인다.
    GuideScene scene;scene.game={{"d/GuideB.english","title=\"Game B\"\n"},{"d/GuideG.german","title=\"Deutsch G\"\n"}};scene.Put("GuideA.english","Mine");
    CHECK(scene.List("korean")=="GuideA=Mine|GuideB=Game B"); // 한국어가 어디에도 없다.
    CHECK(scene.List("german")=="GuideG=Deutsch G"); // 게임 폴더에 독일어가 있다.
    scene.Put("GuideA.korean","내 것");CHECK(scene.List("korean")=="GuideA=내 것"); // 사용자 폴더에 한국어가 있다.
    scene.config.Configuration().Set("currentLanguage","english");scene.menus->InvalidateLanguageFiles();
    CHECK(scene.config.Registry().FindByName("GuideA")->GetRaw("title")=="Mine"); // 언어를 바꾸면 같은 폴더의 그 언어 파일로 바뀐다.
}

TEST_CASE(UserGuides_OnlyGuidePatternAndNames) { // 공식 목록과 폴더 밖의 파일에는 손대지 않는다.
    GuideScene scene;scene.Put("Guide1.english","A");scene.Put("offical1.english","B");const UserGuideFiles files(scene.root);
    CHECK(files.Match("D\\Guide*.english")==std::vector<std::string>{"CustomMaps/D/Guide1.english"});
    for (const auto* pattern:{"d/offical*.english","d/*.english","d/guide*.fort","guide*.english","d/guide*.klingon",""}) CHECK(files.Match(pattern).empty()); // 다른 패턴에는 답하지 않는다.
    for (const auto* path:{"d/Guide1.english","CustomMaps/D/offical1.english","CustomMaps/D/guide/../../Guide1.english","CustomMaps/D/Guide9.english","CustomMaps/D/Guide1"}) CHECK(!files.Read(path)); // 안내 이름이 아니거나 없는 파일이다.
    CHECK(files.Read("CustomMaps/D/Guide1.korean").has_value()); // 번역이 없으면 영어를 읽는다.
}

TEST_CASE(UserGuides_ManyCampaignsStayInsideHtmlBody) { // 원본의 80개 한도를 넘어도 목록이 열리고 사용자 캠페인이 남는다.
    GuideScene scene;
    for (int index=0;index<67;++index) scene.game["d/GuideGame"+std::to_string(index)+".english"]="title=\"Original campaign "+std::to_string(index)+"\"\n"; // 원본 배포본의 개수다.
    for (int index=0;index<60;++index) scene.Put("GuideMine"+std::to_string(index)+".english","내 캠페인 "+std::to_string(index)); // 합쳐서 80개를 넘긴다.
    const auto html=scene.menus->Inline("d/guide*.english","Tell","{cur.file}.overview");CHECK(html.size()<=7168 && html.ends_with("</a>"));
    const auto list=scene.List();std::size_t mine{};for (std::size_t at=0;(at=list.find("내 캠페인",at))!=list.npos;++at) ++mine; // 남은 사용자 캠페인을 센다.
    CHECK(mine==60 && list.find("GuideGame0=")!=list.npos && list.find("GuideGame9=")==list.npos); // 게임 폴더의 뒤쪽 줄부터 빠진다.
}
