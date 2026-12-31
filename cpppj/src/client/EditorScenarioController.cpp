// 원문 영어 키를 실제 저장 키로 쓰며 번역된 UI 문구를 설정 키로 사용하지 않는다.
// 2026-12-31 CP-NSMAP-5·6: 설정은 공통 대본에, 제목·이름·메시지는 편집 언어의 문구로 저장한다.
#include "client/EditorScenarioController.h"
#include "o/OriginalText.h"
#include <algorithm>
#include <charconv>
#include <stdexcept>
#include <utility>

namespace netstorm::client { // 파일을 직접 여는 UI 코드와 순수 검증 모델을 분리한다.
namespace { // 페이지/필드 ID와 표시용 값만 정의한다.
constexpr std::array<std::string_view,12> kGeneral{{"title","missionType","missionNumber","tutorialNumber","myStartMoney","myTech","techAllowed","moreGeysers","denySalvage","denyAscend","allowAnyCapture","randGeysers"}}; // 원문 일반 키의 고정 ID0..11이다.
constexpr std::array<std::string_view,15> kAi{{"Name","StartMoney","Tech","Off","Color","AllyList","Enemy","NoTemple","Ability","BridgeDrawRate","StuffRefreshRate","TimeBetweenMoves","GeyserAttachments","MaxInHand","Collectors"}}; // AI owner*32+index의 순서를 고정한다.
constexpr std::uint32_t kInputs=0x100000U; // 마지막 페이지가 만든 입력의 첫 필드 ID다.
constexpr std::uint32_t kList=0x1000000U,kMessage=0x2000000U,kItem=0x3000000U,kCondition=0x4000000U,kButton=0x5000000U; // 메시지 화면의 페이지 종류다. 아래 24비트에 번호를 둔다.
constexpr std::uint32_t kKind=0xff000000U; // 페이지 종류를 가리는 마스크다.
constexpr std::uint32_t kRows=20; // 목록 한 화면의 행 수다. 앞뒤 이동과 추가 행을 더해도 메뉴의 40행 안에 든다.
constexpr std::int32_t kTextBytes=8000; // 본문 입력 창의 전체 바이트 상한이다. 원본의 긴 브리핑도 고칠 수 있게 메시지 본문 버퍼보다 조금 작게 둔다. 한 줄은 따로 1000바이트까지만 받는다.
// 현재 필드 ID를 원문 저장 키로 해석한다.
std::string Key(std::uint32_t field) { if (field<kGeneral.size()) return std::string(kGeneral[field]);if (field>=0x200U && field<0x200U+kAi.size()) return "ai"+std::string(kAi[field-0x200U]);const auto owner=field/32,index=field%32;if (owner>=1 && owner<=8 && index<kAi.size()) return "ai"+std::to_string(owner)+std::string(kAi[index]);throw std::out_of_range("시나리오 UI 필드 ID 범위"); }
// 원문/실효 값을 구별하며 긴/표시 불가 문자열 때문에 패널 전체를 잃지 않는다.
std::string Preview(std::string_view text,std::size_t limit=24) {
    try { const auto bytes=o::EncodeDisplayText(text);std::size_t end{},count{};while (end<bytes.size() && count<limit) { end+=o::DecodeExtendedSequence(bytes,end) ? 4U : 1U;++count; }return o::DecodeDisplayText(std::span<const std::uint8_t>(bytes).first(end))+(end<bytes.size() ? "..." : ""); } // 표시 인코딩 문자 경계에서만 자른다.
    catch (const std::invalid_argument&) { return "?"; }
}
// 서식 제어가 있는 사용자 글자를 메뉴 마크업으로 재해석하지 않고 한 줄 평문으로 만든다.
std::string Safe(std::string value) { std::replace(value.begin(),value.end(),'~',' ');std::replace(value.begin(),value.end(),'\r',' ');std::replace(value.begin(),value.end(),'\n',' ');return value; }
// 본문에서 태그를 빼고 앞부분만 보인다.
std::string Plain(std::string_view text,std::size_t limit) {
    std::string result;bool tag=false;
    for (std::size_t at=0;at<text.size();++at) { // <태그>와 ~[그림] 표시를 건너뛴다.
        const char value=text[at];if (value=='~' && at+1<text.size() && text[at+1]=='[') { const auto close=text.find(']',at);if (close!=text.npos) { at=close;continue; } }
        if (value=='<') tag=true;else if (value=='>' && tag) { tag=false;result+=' '; }else if (!tag) result+=value;
    }
    result=Safe(std::move(result));const auto first=result.find_first_not_of(' ');return first==result.npos ? std::string{} : Preview(std::string_view(result).substr(first),limit);
}
// 실제 TextEntry Draw의1024BYTE 한 줄 저장소를 넘는 줄은 입력 창에 넣지 않는다.
void CheckColumns(std::span<const std::uint8_t> bytes) { std::size_t column{};for (const auto byte:bytes) { if (byte=='\n') column=0;else if (++column>1000) throw std::length_error("한 줄은1000BYTE 이하여야 합니다"); } }
// [ai2priestdead]처럼 AI 번호가 든 이름이면 그 번호를 준다. 아니면 0이다.
std::uint32_t AiOwner(std::string_view name,std::string_view suffix) { return name.size()==suffix.size()+5 && name.starts_with("[ai") && name[3]>='1' && name[3]<='8' && name.substr(4,suffix.size())==suffix ? static_cast<std::uint32_t>(name[3]-'0') : 0U; }
}
EditorScenarioController::EditorScenarioController(EditorMapStore& store,EditorScenarioContext context,std::string language):store_(store),map_(store.Name()),screen_(language),language_(std::move(language)),context_(std::move(context)),edit_(store.Document()),model_(ScenarioDocument::FromUtf8(ExpandNsmap(edit_.Document(),language_)),context_) {} // 열기만으로 저장/AI생성을 하지 않는다.
std::string EditorScenarioController::Say(ScenarioText text) const { return ScenarioPhrase(text,screen_); }
std::string EditorScenarioController::Say(ScenarioText text,std::string_view value) const { return ScenarioPhrase(text,screen_,value); }
void EditorScenarioController::Refresh() { model_=EditorScenarioModel(ScenarioDocument::FromUtf8(ExpandNsmap(edit_.Document(),language_)),context_); }
EditorScenarioRow EditorScenarioController::ActionRow(std::string label,std::function<std::uint32_t()> action) { actions_.push_back(std::move(action));return {std::move(label),kEditorScenarioAction,static_cast<std::uint32_t>(actions_.size()-1)}; }
EditorScenarioRow EditorScenarioController::InputRow(std::string label,Input input) { inputs_.push_back(std::move(input));return {std::move(label),kEditorScenarioEdit,kInputs+static_cast<std::uint32_t>(inputs_.size()-1)}; }
// 각 페이지는40항목 메뉴 상한 안의 유한 목록이다. 새 페이지를 만들면 앞 페이지의 동작과 입력은 버린다.
std::vector<EditorScenarioRow> EditorScenarioController::Page(std::uint32_t page,const std::function<bool(std::uint32_t)>& hasPriest) {
    std::vector<EditorScenarioRow> rows;actions_.clear();inputs_.clear();auto back=0U;const auto number=page&~kKind;
    if (!page) {
        rows.push_back({Say(ScenarioText::PlayerStart),kEditorScenarioPage,1});rows.push_back({Say(ScenarioText::General),kEditorScenarioPage,2});rows.push_back({Say(ScenarioText::Messages),kEditorScenarioPage,kList});
        rows.push_back({Say(ScenarioText::Languages)+" ("+ScenarioLanguageName(language_)+")",kEditorScenarioPage,4});
        rows.push_back({Say(store_.Stored() ? ScenarioText::File : ScenarioText::NotSaved,Safe(map_)+".nsmap"),0,0,false}); // 기존 맵을 처음 저장하면 새 파일이 생긴다는 것을 알린다.
        rows.push_back({Say(ScenarioText::AiCommon),kEditorScenarioPage,10});
        for (std::uint32_t owner=1;owner<=8;++owner) { const bool local=owner==context_.localOwner;rows.push_back({Say(local ? ScenarioText::LocalPlayer : hasPriest && hasPriest(owner) ? ScenarioText::PriestPlaced : ScenarioText::PriestNeeded,std::to_string(owner)),kEditorScenarioPage,10+owner,!local}); } // 일반 TestBattle은 로컬 owner의 AI를 만들지 않는다.
        rows.push_back({Say(Dirty() ? ScenarioText::SaveChanges : ScenarioText::Save),kEditorScenarioSave});rows.push_back({Say(ScenarioText::Discard),kEditorScenarioDiscard});return rows;
    }
    if (page==1 || page==2) {
        for (std::uint32_t field=0;field<kGeneral.size();++field) { if ((page==1)!=(field==4 || field==5 || field==6)) continue;const auto view=model_.Field(kGeneral[field]);rows.push_back({Key(field)+" = "+Safe(Preview(view.effective))+(view.dynamic ? " ["+Say(ScenarioText::Expression)+"]" : ""),kEditorScenarioEdit,field}); } // 실효값은 보기이고 수정 초기값은 raw를 쓴다.
    } else if (page==4) Languages(rows);
    else if (page==10) {
        for (std::uint32_t index=0;index<kAi.size();++index) { const auto id=0x200U+index;const auto field=model_.Field(Key(id));rows.push_back({Key(id)+" = "+Safe(Preview(field.effective)),kEditorScenarioEdit,id}); } // 공통 AllyList/Ability를 명시 편집해야 가산된 공통 관계를 제거할 수 있다.
        rows.push_back({Say(ScenarioText::CommonFirst),0,0,false});
    } else if (page>=11 && page<=18) {
        const auto owner=page-10;const auto view=model_.Ai(owner);
        for (std::uint32_t index=0;index<kAi.size();++index) { const auto& field=view.fields.at(std::string(kAi[index]));const auto id=owner*32+index;rows.push_back({std::string(kAi[index])+" = "+Safe(Preview(field.effective))+(!field.raw || field.raw->empty() ? " ["+Say(ScenarioText::Inherited)+"]" : ""),kEditorScenarioEdit,id}); } // 원문 목록/가산 결과를 자동 대칭화하지 않는다.
        rows.push_back({Say(ScenarioText::AllyHelp),0,0,false});rows.push_back({Say(ScenarioText::KeyHelp),0,0,false});
    } else if ((page&kKind)==kList) MessageList(rows,number);
    else if ((page&kKind)==kMessage) { MessagePage(rows,number>>8,number&0xffU);back=kList+(number>>8)/kRows*kRows; }
    else if ((page&kKind)==kItem) { ItemPage(rows,number>>8,number&0xffU);back=kMessage|(number&~0xffU)|((number&0xffU)/kRows*kRows); }
    else if ((page&kKind)==kCondition) { ConditionPage(rows,number);back=number ? kCondition : kList; }
    else if ((page&kKind)==kButton) { ButtonPage(rows,number);back=kMessage|(number<<8); }
    else throw std::out_of_range("시나리오 페이지 범위");
    rows.push_back({Say(ScenarioText::Back),kEditorScenarioPage,back});return rows;
}
// 편집 언어를 고르고, 기본 언어를 바꾸거나 한 언어의 번역을 지운다.
void EditorScenarioController::Languages(std::vector<EditorScenarioRow>& rows) {
    const auto base=edit_.Document().defaultLanguage;rows.push_back({Say(ScenarioText::EditingLanguage,ScenarioLanguageName(language_)),0,0,false});rows.push_back({Say(ScenarioText::DefaultLanguage,ScenarioLanguageName(base)),0,0,false});
    for (const auto name:kNsmapLanguages) { // 여섯 언어는 문구가 없어도 고를 수 있다. 첫 문구를 쓰면 파일에 언어가 생긴다.
        const std::string language(name);const auto missing=edit_.Missing(language);const auto note=language==base ? Say(ScenarioText::Default) : missing ? Say(ScenarioText::Untranslated,std::to_string(missing)) : std::string{};
        rows.push_back(ActionRow(Say(ScenarioText::EditLanguage,ScenarioLanguageName(language))+(note.empty() ? "" : " ("+note+")"),[this,language] { language_=language;Refresh();return 4U; }));
    }
    if (language_==base) return;const auto language=language_; // 아래 두 동작은 기본 언어에는 뜻이 없다.
    rows.push_back(ActionRow(Say(ScenarioText::MakeDefault,ScenarioLanguageName(language)),[this,language] { edit_.SetDefaultLanguage(language);Refresh();return 4U; }));
    if (edit_.Document().texts.contains(language)) rows.push_back(ActionRow(Say(ScenarioText::RemoveLanguage,ScenarioLanguageName(language)),[this,language] { edit_.RemoveLanguage(language);Refresh();return 4U; }));
}
// 원본 맵이 자주 쓰는 조건은 뜻으로, 나머지는 대본의 이름 그대로 보인다.
std::string EditorScenarioController::Condition(const NsmapMessage& message) const {
    const auto& key=message.key;std::string raw;for (const auto& name:message.sections) raw+='['+name+']'; // 대본에 적힌 모양이다.
    const auto named=[&](std::string label) { return label+" "+raw; };const auto has=[&](std::string_view name) { return key.find(name)!=key.npos; };
    if (key=="[a.]") return named(Say(ScenarioText::Briefing));
    if (key.starts_with("[@") && message.sections.size()==1) return Say(ScenarioText::After,std::string_view(key).substr(2,key.size()-3));
    constexpr std::array<std::pair<std::string_view,ScenarioText>,4> events{{{"priestdead",ScenarioText::PriestDead},{"priestcaptured",ScenarioText::PriestCaptured},{"templehalfdead",ScenarioText::TempleHalf},{"templedead",ScenarioText::TempleDead}}}; // AI마다 있는 네 조건이다.
    for (const auto& [suffix,text]:events) if (const auto owner=AiOwner(key,suffix)) return named(Say(text,std::to_string(owner))); // 구역 이름이 하나일 때만 맞는다.
    if (has("[badteamdead]") || has("[succeeded]")) return named(Say(ScenarioText::Victory));if (has("[goodteamdead]") || has("[failed]")) return named(Say(ScenarioText::Defeat));return raw;
}
// 번역이 없으면 표시를 붙이고, 고칠 문구가 없는 명령은 이름과 인자를 보인다.
std::string EditorScenarioController::ItemLabel(const NsmapMessageItem& item) const {
    if (item.id.empty()) return Safe(item.command+(item.argument.empty() ? "" : " "+item.argument));
    auto result=item.command.empty() ? Say(ScenarioText::Body,Plain(edit_.Text(item.id,language_),32)) : Say(ScenarioText::Button,Safe(Preview(edit_.Text(item.id,language_))))+" ["+Safe(item.argument)+"]";
    if (!edit_.Own(item.id,language_)) result+=" ("+Say(ScenarioText::Untranslated,"1")+")";return result;
}
// 본문의 앞부분을 함께 보여 같은 조건 이름이 많아도 구별되게 한다.
void EditorScenarioController::MessageList(std::vector<EditorScenarioRow>& rows,std::uint32_t first) {
    const auto messages=edit_.Messages();if (first>=messages.size()) first=0;
    if (first) rows.push_back({Say(ScenarioText::Previous),kEditorScenarioPage,kList+(first>=kRows ? first-kRows : 0U)});
    for (auto index=first;index<std::min<std::size_t>(first+kRows,messages.size());++index) { // 한 화면에 보일 메시지만 만든다.
        const auto& message=messages[index];std::size_t missing{};std::string body;
        for (const auto& item:message.items) { if (!item.id.empty() && !edit_.Own(item.id,language_)) ++missing;if (body.empty() && item.command.empty()) body=Plain(item.id.empty() ? std::string{} : edit_.Text(item.id,language_),20); } // 번역이 빠진 문구 수와 첫 본문이다.
        rows.push_back({Safe(Condition(message))+": "+(body.empty() ? Say(ScenarioText::Empty) : body)+(missing ? " ("+Say(ScenarioText::Untranslated,std::to_string(missing))+")" : ""),kEditorScenarioPage,kMessage|(index<<8)});
    }
    if (first+kRows<messages.size()) rows.push_back({Say(ScenarioText::Next),kEditorScenarioPage,kList+first+kRows});rows.push_back({Say(ScenarioText::AddMessage),kEditorScenarioPage,kCondition});
}
// 본문과 버튼을 대본의 순서대로 보인다.
void EditorScenarioController::MessagePage(std::vector<EditorScenarioRow>& rows,std::uint32_t message,std::uint32_t first) {
    const auto messages=edit_.Messages();const auto& target=messages.at(message);rows.push_back({Safe(Condition(target)),0,0,false});const auto page=kMessage|(message<<8);
    if (first>=target.items.size()) first=0;if (first) rows.push_back({Say(ScenarioText::Previous),kEditorScenarioPage,page+(first>=kRows ? first-kRows : 0U)});
    for (auto index=first;index<std::min<std::size_t>(first+kRows,target.items.size()) && index<256;++index) rows.push_back({ItemLabel(target.items[index]),kEditorScenarioPage,kItem|(message<<8)|index}); // 번호가 한 바이트에 드는 줄까지 고칠 수 있다.
    if (first+kRows<target.items.size() && first+kRows<256) rows.push_back({Say(ScenarioText::Next),kEditorScenarioPage,page+first+kRows});
    if (std::none_of(target.items.begin(),target.items.end(),[](const auto& item) { return item.command.empty(); })) rows.push_back(ActionRow(Say(ScenarioText::AddBody),[this,message,page] { edit_.AddBody(message,language_,ScenarioPhrase(ScenarioText::NewBody,language_));Refresh();return page; }));
    rows.push_back({Say(ScenarioText::AddButton),kEditorScenarioPage,kButton+message});
    if (target.key!="[a.]") rows.push_back(ActionRow(Say(ScenarioText::RemoveAll),[this,message] { edit_.RemoveMessage(message);Refresh();return kList+message/kRows*kRows; }));
}
// 다른 언어를 편집할 때는 기본 문구를 함께 보여 준다.
void EditorScenarioController::ItemPage(std::vector<EditorScenarioRow>& rows,std::uint32_t message,std::uint32_t item) {
    const auto messages=edit_.Messages();const auto target=messages.at(message).items.at(item);const auto page=kItem|(message<<8)|item;const auto base=edit_.Document().defaultLanguage;rows.push_back({ItemLabel(target),0,0,false});
    if (!target.id.empty()) {
        const auto id=target.id;Input input;input.request={id,Say(ScenarioText::EditText)+": "+ScenarioLanguageName(language_),edit_.Text(id,language_),target.command.empty() ? kTextBytes : static_cast<std::int32_t>(kNsmapLabelBytes),target.command.empty()};
        input.reason=ScenarioText::Rejected;input.accept=[this,id,page](auto value) { edit_.SetText(id,language_,value);Refresh();return page; };rows.push_back(InputRow(Say(ScenarioText::EditText)+" ("+ScenarioLanguageName(language_)+")",std::move(input)));
        if (language_!=base) {
            rows.push_back({Say(ScenarioText::BaseText,ScenarioLanguageName(base)),0,0,false});const auto text=edit_.Text(id,base);std::size_t shown{};
            for (std::size_t at=0;at<text.size() && shown<8;++shown) { const auto end=std::min(text.find('\n',at),text.size());rows.push_back({"  "+Safe(Preview(std::string_view(text).substr(at,end-at),56)),0,0,false});at=end+1; } // 앞의 여덟 줄이면 무엇을 번역하는지 알 수 있다.
            if (edit_.Own(id,language_)) rows.push_back(ActionRow(Say(ScenarioText::ClearTranslation),[this,id,page] { edit_.SetText(id,language_,{});Refresh();return page; }));
        }
    }
    rows.push_back(ActionRow(Say(ScenarioText::RemoveAll),[this,message,item] { edit_.RemoveItem(message,item);Refresh();return kMessage|(message<<8); }));
}
// 원본 맵이 가장 많이 쓰는 조건만 고르게 한다. 이미 있는 조건은 고를 수 없다.
void EditorScenarioController::ConditionPage(std::vector<EditorScenarioRow>& rows,std::uint32_t owner) {
    const auto messages=edit_.Messages();const auto add=[&](std::string label,std::vector<std::string> sections) { // 같은 조건이 있으면 눌리지 않는 행으로 보인다.
        const auto key=NsmapSectionKey(sections);const bool used=std::any_of(messages.begin(),messages.end(),[&](const auto& message) { return message.key==key; });auto row=ActionRow(std::move(label),[this,sections=std::move(sections)] { return CreateMessage(sections); });row.enabled=!used;rows.push_back(std::move(row));
    };
    if (owner) {
        const auto name="Ai"+std::to_string(owner);const auto value=std::to_string(owner);add(Say(ScenarioText::PriestDead,value),{name+"PriestDead"});add(Say(ScenarioText::PriestCaptured,value),{name+"PriestCaptured"});add(Say(ScenarioText::TempleHalf,value),{name+"TempleHalfDead"});add(Say(ScenarioText::TempleDead,value),{name+"TempleDead"});return;
    }
    add(Say(ScenarioText::Victory),{"Succeeded","BadTeamDead"});add(Say(ScenarioText::Defeat),{"Failed","GoodTeamDead"});
    Input time;time.request={"@",Say(ScenarioText::Seconds),"60",8,false};time.accept=[this](auto value) { std::uint32_t seconds{};const auto parsed=std::from_chars(value.data(),value.data()+value.size(),seconds);if (parsed.ec!=std::errc{} || parsed.ptr!=value.data()+value.size() || !seconds) throw std::invalid_argument("초는 1 이상의 정수여야 합니다");return CreateMessage({"@"+std::to_string(seconds)}); };rows.push_back(InputRow(Say(ScenarioText::Seconds),std::move(time)));
    Input name;name.request={"name",Say(ScenarioText::MessageName),"",40,false};name.accept=[this](auto value) { if (value.empty() || !std::all_of(value.begin(),value.end(),[](char byte) { return (byte>='a' && byte<='z') || (byte>='A' && byte<='Z') || (byte>='0' && byte<='9') || byte=='_'; })) throw std::invalid_argument("메시지 이름은 영문과 숫자만 씁니다");return CreateMessage({std::string(value)}); };rows.push_back(InputRow(Say(ScenarioText::Named),std::move(name)));
    for (std::uint32_t player=2;player<=8;++player) if (player!=context_.localOwner) rows.push_back({"AI "+std::to_string(player)+"...",kEditorScenarioPage,kCondition+player}); // AI마다 네 조건이 있어 다음 화면에서 고른다.
}
// 자주 쓰는 다섯 동작이다. 인자가 필요하면 먼저 입력받는다.
void EditorScenarioController::ButtonPage(std::vector<EditorScenarioRow>& rows,std::uint32_t message) {
    const auto messages=edit_.Messages();const auto& target=messages.at(message);const bool victory=target.key.find("[badteamdead]")!=target.key.npos || target.key.find("[succeeded]")!=target.key.npos;
    rows.push_back(ActionRow(Say(ScenarioText::Continue),[this,message] { return CreateButton(message,ScenarioText::Continue,"DoNothing","0"); }));rows.push_back(ActionRow(Say(ScenarioText::Knowledge),[this,message] { return CreateButton(message,ScenarioText::Knowledge,"ShowTechnology","55"); }));
    rows.push_back(ActionRow(Say(ScenarioText::Leave),[this,message,victory] { return CreateButton(message,ScenarioText::Leave,"MissionAbort",victory ? "1" : "0"); })); // 원본처럼 승리 메시지에서 나갈 때만 1을 쓴다.
    Input next;next.request={"MissionBegin",Say(ScenarioText::MissionName),"",64,false};next.accept=[this,message](auto value) { return CreateButton(message,ScenarioText::NextMission,"MissionBegin",std::string(value)); };rows.push_back(InputRow(Say(ScenarioText::NextMission),std::move(next)));
    rows.push_back({Say(ScenarioText::OpenMessage)+":",0,0,false});std::size_t shown{};
    for (std::size_t index=0;index<messages.size() && shown<kRows;++index) { // 이름 하나로 부를 수 있는 다른 메시지만 고를 수 있다.
        if (index==message || messages[index].sections.size()!=1 || messages[index].sections.front().find_first_of(" @$,")!=std::string::npos) continue;++shown;const auto name=messages[index].sections.front();rows.push_back(ActionRow("  "+Safe(Condition(messages[index])),[this,message,name] { return CreateButton(message,ScenarioText::Continue,"Tell",name); }));
    }
}
// 승리와 패배는 미션을 나가는 버튼, 나머지는 창을 닫는 버튼으로 시작한다.
std::uint32_t EditorScenarioController::CreateMessage(std::vector<std::string> sections) {
    const auto key=NsmapSectionKey(sections);const bool victory=key=="[succeeded][badteamdead]",defeat=key=="[failed][goodteamdead]",end=victory || defeat;
    const auto body=end ? "<h2>"+ScenarioPhrase(victory ? ScenarioText::Victory : ScenarioText::Defeat,language_)+"</h2>" : ScenarioPhrase(ScenarioText::NewBody,language_);
    const auto index=edit_.AddMessage(sections,language_,body,ScenarioPhrase(end ? ScenarioText::Leave : ScenarioText::Continue,language_),end ? "MissionAbort" : "DoNothing",victory ? "1" : "0");Refresh();return kMessage|static_cast<std::uint32_t>(index<<8);
}
std::uint32_t EditorScenarioController::CreateButton(std::uint32_t message,ScenarioText label,std::string command,std::string argument) { edit_.AddButton(message,language_,ScenarioPhrase(label,language_),command,argument);Refresh();return kMessage|(message<<8); }
// 원시 값이 없으면 빈 입력으로 시작한다.
EditorScenarioEditRequest EditorScenarioController::Edit(std::uint32_t field) const {
    EditorScenarioEditRequest result;
    if (field>=kInputs) result=inputs_.at(field-kInputs).request;
    else { result.key=Key(field);result.title=result.key+(result.key.starts_with("ai") ? " / "+Say(ScenarioText::EmptyInherits) : "");result.initial=model_.Document().Raw(result.key).value_or("");if (result.key.ends_with("Name")) result.maximum=30;else if (result.key=="title") result.maximum=240; }
    const auto bytes=o::EncodeDisplayText(result.initial);bool fits=bytes.size()<static_cast<std::size_t>(result.maximum);try { CheckColumns(bytes); }catch (const std::length_error&) { fits=false; }if (!fits) throw std::length_error(Say(ScenarioText::TooLong)); // 기존 긴 대본을 자동 절단하지 않는다.
    return result;
}
// 입력은 UTF-8로 해독된 사용자 문자다. 표시토큰/Config escape는 저장 경계가 각각 처리한다.
std::uint32_t EditorScenarioController::Apply(std::uint32_t field,std::string_view value) {
    try { return Accept(field,value); }
    catch (const std::length_error&) { throw std::length_error(Say(ScenarioText::TooLong)); }
    catch (const std::logic_error&) { throw std::invalid_argument(Say(field>=kInputs ? inputs_.at(field-kInputs).reason : ScenarioText::Invalid)); } // 개발용 설명 대신 화면 언어의 이유를 보인다(2026-12-31 1604).
}
std::uint32_t EditorScenarioController::Accept(std::uint32_t field,std::string_view value) {
    const auto request=Edit(field);const auto bytes=o::EncodeDisplayText(value);if (bytes.size()>=static_cast<std::size_t>(request.maximum)) throw std::length_error("시나리오 입력 BYTE 상한 초과");
    CheckColumns(bytes);
    if (field>=kInputs) { const auto accept=inputs_.at(field-kInputs).accept;return accept(value); }
    if (value==request.initial) return kStay; // 기존 동적 식/escape를 그대로 OK한 경우 새 literal로 바꾸지 않는다.
    auto checked=model_;checked.Set(request.key,value);edit_.SetSetting(request.key,value,language_);Refresh();return kStay; // 기술·색·숫자 같은 값의 검사는 기존 모델이 맡는다.
}
std::uint32_t EditorScenarioController::Act(std::uint32_t action) { const auto run=actions_.at(action);return run(); } // 동작이 페이지를 다시 만들 수 있어 복사한 뒤 실행한다.
void EditorScenarioController::Inherit(std::uint32_t field) { const auto key=Key(field);if (!key.starts_with("ai")) throw std::invalid_argument("AI override만 상속할 수 있습니다");edit_.SetSetting(key,{},language_);Refresh(); } // 가산 공통값을 지우는 의미가 아니다.
void EditorScenarioController::Save() { store_.SaveScenario(edit_.Document());edit_=NsmapEdit(store_.Document()); } // 저장한 지도까지 포함한 문서를 새 기준으로 삼는다.
bool EditorScenarioController::Dirty() const { return edit_.Changed(); }
const std::string& EditorScenarioController::Map() const { return map_; } // 실제 Fort identity 비교용이다.
const NsmapDocument& EditorScenarioController::Document() const { return edit_.Document(); }
const std::string& EditorScenarioController::Language() const { return language_; }
}
