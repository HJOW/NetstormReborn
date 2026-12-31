// 22차 nsmap 편집 모델의 설정·언어·메시지·버튼 편집을 화면 없이 검사한다. (2026-12-31 CP-NSMAP-5·6)
#include "TestSupport.h"
#include "client/NsmapEdit.h"
#include <algorithm>
#include <stdexcept>

using namespace netstorm::client;

namespace { // 이 파일의 검사 도우미다.
// 검사에 쓰는 작은 문서다. 영어가 기본이고 한국어는 일부만 번역했다.
NsmapDocument Sample() {
    NsmapDocument document;document.fort={0x46,0,2,0};document.scenario="[Header]\ntitle={t:title}\nmyStartMoney=5000 // keep\n[A.]\n{t:a.body1}\n$Button={t:a.button1},DoNothing,0\n$Timeout=30,DoNothing,0\n\n[Failed][GoodTeamDead]\n{t:failed-goodteamdead.body1}\n[END]\n";
    document.texts["english"]={{"title","Map"},{"a.body1","Hello"},{"a.button1","Go!"},{"failed-goodteamdead.body1","Lost"}};document.texts["korean"]={{"title","지도"}};return document;
}
// 동작이 예외로 거부되고 문서가 그대로인지 본다.
template<class Action> bool Refused(NsmapEdit& edit,const Action& action) { const auto before=EncodeNsmap(edit.Document());try { action(); }catch (const std::exception&) { return EncodeNsmap(edit.Document())==before; }return false; }
}

// 설정은 공통 대본에, 이름은 그 언어의 문구로 들어가고 다른 줄은 그대로다.
TEST_CASE(NsmapEdit_SettingsAndNames) {
    NsmapEdit edit(Sample());CHECK(!edit.Changed());edit.SetSetting("myStartMoney","9000","korean");CHECK(edit.Changed());CHECK(edit.Document().scenario.find("myStartMoney=\"9000\" // keep\n")!=std::string::npos);
    edit.SetSetting("title","섬 // \"하나\"","korean");CHECK(edit.Document().texts.at("korean").at("title")=="섬 // `\"하나`\"" && edit.Document().texts.at("english").at("title")=="Map");CHECK(edit.Document().scenario.find("title=\"{t:title}\"\n")!=std::string::npos);
    edit.SetSetting("ai2Name","바람","korean");CHECK(edit.Text("ai2.name","english")=="바람" && edit.Text("ai2.name","korean")=="바람");edit.SetSetting("ai2Name","Wind","english");CHECK(edit.Text("ai2.name","korean")=="바람" && edit.Text("ai2.name","english")=="Wind");
    edit.SetSetting("ai2Name","","korean");CHECK(!edit.Own("ai2.name","english") && !edit.Own("ai2.name","korean"));CHECK(edit.Document().scenario.find("ai2Name=\"\"")!=std::string::npos);
    edit.Accept();CHECK(!edit.Changed());CHECK(Refused(edit,[&] { edit.SetSetting("title","a\nb","english"); }));
}
// 번역을 넣고 지우고, 기본 언어를 바꿔도 빠지는 문구가 없다.
TEST_CASE(NsmapEdit_LanguagesAndTranslations) {
    NsmapEdit edit(Sample());CHECK((edit.Languages()==std::vector<std::string>{"english","korean"}));CHECK(edit.Missing("korean")==3 && edit.Missing("english")==0 && edit.Missing("german")==4);
    edit.SetText("a.body1","korean","안녕\r\n하세요");CHECK(edit.Text("a.body1","korean")=="안녕\n하세요" && edit.Missing("korean")==2);edit.SetText("a.body1","korean","");CHECK(edit.Text("a.body1","korean")=="Hello");
    CHECK(Refused(edit,[&] { edit.SetText("a.body1","english",""); }));CHECK(Refused(edit,[&] { edit.SetText("a.button1","korean","네, 갑니다"); }));CHECK(Refused(edit,[&] { edit.SetText("a.button1","korean","가나다라마바사아자차카타파하가나다라마바"); }));
    CHECK(Refused(edit,[&] { edit.SetText("a.body1","korean","[Header]\nmyStartMoney=1"); }));CHECK(Refused(edit,[&] { edit.SetText("a.body1","korean","$Button=X,MissionAbort,1"); }));CHECK(Refused(edit,[&] { edit.SetText("a.body1","korean","{t:title}"); }));
    CHECK(Refused(edit,[&] { edit.RemoveLanguage("english"); }));edit.SetDefaultLanguage("korean");CHECK(edit.Languages().front()=="korean" && edit.Missing("korean")==0 && edit.Text("title","korean")=="지도" && edit.Text("a.body1","korean")=="Hello");
    edit.RemoveLanguage("english");CHECK(edit.Languages().size()==1 && edit.Text("title","english")=="지도");CHECK(Refused(edit,[&] { edit.SetDefaultLanguage("klingon"); }));
}
// 메시지 목록은 설정과 [END]를 빼고 본문·버튼·시간을 순서대로 보인다.
TEST_CASE(NsmapEdit_ListsMessages) {
    const auto messages=NsmapEdit(Sample()).Messages();CHECK(messages.size()==2 && messages[0].key=="[a.]" && messages[1].key=="[failed][goodteamdead]");const auto& items=messages[0].items;
    CHECK(items.size()==3 && items[0].command.empty() && items[0].id=="a.body1" && items[1].command=="Button" && items[1].id=="a.button1" && items[1].argument=="DoNothing,0" && items[2].command=="Timeout" && items[2].id.empty() && items[2].argument=="30,DoNothing,0");
}
// 승리 메시지를 더하면 [END] 앞에 들어가고, 지우면 처음 대본과 문구로 돌아온다.
TEST_CASE(NsmapEdit_AddsAndRemovesMessages) {
    NsmapEdit edit(Sample());const auto before=EncodeNsmap(edit.Document());const auto index=edit.AddMessage({"Succeeded","BadTeamDead"},"korean","<h2>승리</h2>","나가기","MissionAbort","1");CHECK(index==2);
    CHECK(edit.Document().scenario.ends_with("[Succeeded][BadTeamDead]\n{t:succeeded-badteamdead.body1}\n$Button={t:succeeded-badteamdead.button1},MissionAbort,1\n\n[END]\n"));CHECK(edit.Text("succeeded-badteamdead.body1","english")=="<h2>승리</h2>");
    edit.SetText("succeeded-badteamdead.body1","english","<h2>Victory</h2>");CHECK(edit.Text("succeeded-badteamdead.body1","korean")=="<h2>승리</h2>");
    CHECK(Refused(edit,[&] { edit.AddMessage({"succeeded","badteamdead"},"english","x","y","DoNothing","0"); }));CHECK(Refused(edit,[&] { edit.AddMessage({"Header"},"english","x","y","DoNothing","0"); }));CHECK(Refused(edit,[&] { edit.AddMessage({"a]b"},"english","x","y","DoNothing","0"); }));
    const auto issues=InspectNsmap(edit.Document());CHECK(std::none_of(issues.begin(),issues.end(),[](const auto& issue) { return issue.error; }));
    edit.RemoveMessage(index);CHECK(EncodeNsmap(edit.Document())==before);CHECK(Refused(edit,[&] { edit.RemoveMessage(0); }));
}
// 버튼과 본문을 더하고 지울 때 나머지 줄은 바뀌지 않는다.
TEST_CASE(NsmapEdit_AddsAndRemovesItems) {
    NsmapEdit edit(Sample());const auto before=edit.Document().scenario;edit.AddButton(1,"english","Leave","MissionAbort","0");CHECK(edit.Document().scenario.ends_with("{t:failed-goodteamdead.body1}\n$Button={t:failed-goodteamdead.button1},MissionAbort,0\n[END]\n"));
    edit.RemoveItem(1,1);CHECK(edit.Document().scenario==before && !edit.Own("failed-goodteamdead.button1","english"));edit.RemoveItem(1,0);CHECK(edit.Messages()[1].items.empty());
    edit.AddBody(1,"korean","졌습니다");CHECK(edit.Document().scenario==before && edit.Text("failed-goodteamdead.body1","english")=="졌습니다");CHECK(Refused(edit,[&] { edit.AddBody(1,"korean","또"); }));
    CHECK(Refused(edit,[&] { edit.AddButton(0,"english","Next","MissionBegin","two words"); }));CHECK(Refused(edit,[&] { edit.AddButton(0,"english","a,b","DoNothing","0"); }));
}
