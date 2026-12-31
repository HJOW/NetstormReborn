// 시나리오 편집 화면과 nsmap 안내의 여섯 언어 문구다. (2026-12-31 CP-NSMAP-5)
#pragma once
#include <string>
#include <string_view>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 시나리오 화면의 문구 이름과 조회 함수가 있다.
namespace netstorm::client {
// 문구의 이름이다. 순서는 EditorScenarioText.cpp의 표와 같다.
enum class ScenarioText {
    Scenario,PlayerStart,General,Messages,Languages,AiCommon,LocalPlayer,PriestPlaced,PriestNeeded,Save,SaveChanges,Discard,Back,File,NotSaved, // 첫 화면이다.
    EditingLanguage,DefaultLanguage,Untranslated,MakeDefault,RemoveLanguage,EditLanguage,Default, // 언어 화면이다.
    AddMessage,AddButton,AddBody,EditText,ClearTranslation,Remove,RemoveAll,Previous,Next,Body,Button,Empty,BaseText, // 메시지 화면이다.
    Briefing,Victory,Defeat,After,PriestDead,PriestCaptured,TempleHalf,TempleDead,Named,Seconds,MessageName, // 메시지 조건이다.
    Continue,OpenMessage,Knowledge,Leave,NextMission,MissionName, // 버튼 동작이다.
    NewBody,Expression,Inherited,EmptyInherits,CommonFirst,AllyHelp,KeyHelp, // 입력 안내다.
    Rejected,TooLong,Invalid,Merged,Damaged,Newer,SaveFailed,Changed,NameTaken, // 오류와 알림이다.
    Count // 문구 수다.
};
std::string ScenarioPhrase(ScenarioText text,std::string_view language); // 그 언어의 문구다. 모르는 언어는 영어로 준다. 언어 이름은 korean처럼 파일 확장자로 쓴다.
std::string ScenarioPhrase(ScenarioText text,std::string_view language,std::string_view value); // 문구의 {0}을 value로 바꿔 준다.
std::string ScenarioLanguageName(std::string_view language); // 언어를 그 언어로 쓴 이름이다. 모르는 언어는 받은 이름을 그대로 준다.
}
