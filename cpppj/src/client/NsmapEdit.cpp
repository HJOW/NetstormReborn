// nsmap 편집 모델의 구현이다. 대본을 조각으로 나눠 고친 곳만 바꾸고 나머지 글자는 그대로 둔다. (2026-12-31 CP-NSMAP-5·6)
#include "client/NsmapEdit.h"
#include "client/ScenarioDocument.h"
#include "o/OriginalText.h"
#include <algorithm>
#include <stdexcept>
#include <utility>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 NsmapEdit의 함수 본문이 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다.
namespace {
constexpr std::string_view kPlaceholder="NsmapTextPlaceholder"; // ScenarioDocument가 따옴표와 위치를 정한 뒤 문구 표시로 바꿀 임시 값이다.
// 문구 표시를 만든다.
std::string Mark(std::string_view id) { return "{t:"+std::string(id)+"}"; }
// 화면에 이름으로 나오는 설정인지 본다.
bool NameSetting(std::string_view key) { const auto lower=o::AsciiLower(key);return lower=="title" || (lower.starts_with("ai") && lower.ends_with("name")); }
// 사용자가 입력한 글자가 대본에서도 같은 글자로 나오게 보호한다.
std::string EscapeName(std::string_view value) {
    std::string result;
    for (const char byte:value) { if (byte=='\r' || byte=='\n') throw std::invalid_argument("이름에는 줄바꿈을 넣을 수 없습니다");if (byte=='`' || byte=='"' || byte=='{') result+='`';result+=byte; } // 대본의 특수문자 세 개만 보호한다.
    if (result.ends_with('`')) throw std::invalid_argument("이름은 ` 문자로 끝날 수 없습니다");return result;
}
// 조각들을 이어 대본으로 만든다.
std::string Join(const std::vector<NsmapToken>& tokens,std::size_t first,std::size_t last) { std::string result;for (auto index=first;index<last;++index) result+=tokens[index].text;return result; } // 범위 안의 조각을 순서대로 붙인다.
// 명령 이름이나 인자로 쓸 수 있는 글자인지 확인한다. 원본 해석기는 빈칸과 '$'에서 인자를 끊는다.
void CheckArgument(std::string_view value) { if (value.empty() || value.find_first_of(" \t\r\n$,{}")!=value.npos) throw std::invalid_argument("버튼 동작의 인자에 쓸 수 없는 문자가 있습니다"); }
}

NsmapEdit::NsmapEdit(NsmapDocument document):document_(std::move(document)),accepted_(EncodeNsmap(document_)) {}
const NsmapDocument& NsmapEdit::Document() const { return document_; }
bool NsmapEdit::Changed() const { return EncodeNsmap(document_)!=accepted_; }
void NsmapEdit::Accept() { accepted_=EncodeNsmap(document_); }
// 고친 문구만 검사해, 원래 있던 다른 문제 때문에 편집이 막히지 않게 한다.
void NsmapEdit::Commit(NsmapDocument document,const std::set<std::string>& touched) {
    const auto marks=NsmapMarks(document.scenario);const std::set<std::string> used(marks.begin(),marks.end());const auto old=NsmapMarks(document_.scenario);
    for (const auto& id:old) if (!used.contains(id)) for (auto& [language,table]:document.texts) table.erase(id); // 이번 편집으로 자리가 없어진 문구는 모든 언어에서 지운다.
    for (const auto& issue:InspectNsmap(document)) if (issue.error && touched.contains(issue.where)) throw std::invalid_argument("문구를 쓸 수 없습니다: "+issue.code); // 새로 입력한 문구의 문제만 거부한다.
    document_=std::move(document);
}
// 숫자를 늘려 가며 어느 언어에서도 쓰지 않은 이름을 찾는다.
std::string NsmapEdit::NewId(const std::string& prefix) const {
    const auto marks=NsmapMarks(document_.scenario);
    for (int number=1;;++number) { // 지운 문구의 번호는 다시 쓸 수 있다.
        const auto id=prefix+std::to_string(number);if (std::find(marks.begin(),marks.end(),id)==marks.end() && std::none_of(document_.texts.begin(),document_.texts.end(),[&](const auto& entry) { return entry.second.contains(id); })) return id;
    }
}
// 기본 언어에는 항상 문구가 있어야 하므로 두 언어에 같은 글자로 시작한다.
void NsmapEdit::AddText(NsmapDocument& document,const std::string& id,std::string_view language,std::string_view value) const {
    ScenarioDocument::ValidateUtf8(value);const auto text=NormalizeNsmapNewlines(value);document.texts[document.defaultLanguage][id]=text;if (language!=document.defaultLanguage) document.texts[std::string(language)][id]=text;
}
// 이름은 문구로, 나머지는 공통 대본의 값으로 저장한다.
void NsmapEdit::SetSetting(std::string_view key,std::string_view value,std::string_view language) {
    auto next=document_;auto script=ScenarioDocument::FromUtf8(document_.scenario);
    if (!NameSetting(key) || value.empty()) { script.SetLiteral(key,value);next.scenario=script.Text();Commit(std::move(next),{});return; }
    const auto text=EscapeName(value);const auto raw=script.Raw(key).value_or("");const auto marks=NsmapMarks(raw);const bool single=marks.size()==1 && raw==Mark(marks.front());
    const auto lower=o::AsciiLower(key);const auto id=single ? marks.front() : [&] { const std::string base=lower=="title" ? "title" : lower.substr(0,lower.size()-4)+".name";const auto taken=NsmapMarks(document_.scenario);return std::find(taken.begin(),taken.end(),base)==taken.end() && !document_.texts[document_.defaultLanguage].contains(base) ? base : NewId(base+"-"); }();
    script.SetLiteral(key,kPlaceholder);next.scenario=script.Text();next.scenario.replace(next.scenario.find(kPlaceholder),kPlaceholder.size(),Mark(id)); // 원래 따옴표가 없던 값도 따옴표로 감싸 //가 든 이름이 잘리지 않게 한다.
    if (single) next.texts[std::string(language)][id]=text;else AddText(next,id,language,text);
    Commit(std::move(next),{id});
}
// 기본 언어, 정해진 여섯 언어, 그 밖의 언어 순서다.
std::vector<std::string> NsmapEdit::Languages() const {
    std::vector<std::string> result{document_.defaultLanguage};
    for (const auto name:kNsmapLanguages) if (name!=document_.defaultLanguage && document_.texts.contains(std::string(name))) result.emplace_back(name); // 파일에 있는 언어만 넣는다.
    for (const auto& [name,table]:document_.texts) if (std::find(result.begin(),result.end(),name)==result.end()) result.push_back(name); // 게임이 모르는 언어도 보인다.
    return result;
}
// 같은 문구가 여러 곳에 있어도 한 번만 센다.
std::size_t NsmapEdit::Missing(std::string_view language) const {
    const auto marks=NsmapMarks(document_.scenario);const std::set<std::string> used(marks.begin(),marks.end());return static_cast<std::size_t>(std::count_if(used.begin(),used.end(),[&](const auto& id) { return !Own(id,language); }));
}
// 새 기본 언어에 없는 문구만 옛 기본 언어에서 가져온다.
void NsmapEdit::SetDefaultLanguage(std::string_view language) {
    if (std::find(std::begin(kNsmapLanguages),std::end(kNsmapLanguages),language)==std::end(kNsmapLanguages)) throw std::invalid_argument("기본 언어로 쓸 수 없는 언어입니다");
    auto next=document_;auto& table=next.texts[std::string(language)];for (const auto& [id,text]:document_.texts.at(document_.defaultLanguage)) table.emplace(id,text); // 이미 번역한 문구는 바꾸지 않는다.
    next.defaultLanguage=language;Commit(std::move(next),{});
}
void NsmapEdit::RemoveLanguage(std::string_view language) { if (language==document_.defaultLanguage) throw std::invalid_argument("기본 언어는 지울 수 없습니다");document_.texts.erase(std::string(language)); }
const std::string* NsmapEdit::Own(std::string_view id,std::string_view language) const {
    const auto table=document_.texts.find(std::string(language));if (table==document_.texts.end()) return nullptr;const auto text=table->second.find(std::string(id));return text==table->second.end() ? nullptr : &text->second;
}
std::string NsmapEdit::Text(std::string_view id,std::string_view language) const { if (const auto* own=Own(id,language)) return *own;if (const auto* base=Own(id,document_.defaultLanguage)) return *base;return std::string(id); }
// 새로 입력하는 버튼 문구는 원본 버퍼 80바이트 안에 들어야 한다.
void NsmapEdit::SetText(std::string_view id,std::string_view language,std::string_view value) {
    auto next=document_;const std::string key(id);if (!ValidNsmapId(id)) throw std::invalid_argument("문구 ID가 잘못되었습니다");
    if (value.empty()) { if (language==document_.defaultLanguage) throw std::invalid_argument("기본 언어의 문구는 비울 수 없습니다");next.texts[std::string(language)].erase(key);Commit(std::move(next),{});return; }
    ScenarioDocument::ValidateUtf8(value);const auto text=NormalizeNsmapNewlines(value);if (text.find("{t:")!=text.npos) throw std::invalid_argument("문구에 {t: 를 넣을 수 없습니다");
    for (const auto& token:TokenizeNsmapScenario(document_.scenario)) if (token.kind==NsmapPiece::Label && NsmapDisplayBytes(text)>=kNsmapLabelBytes) if (const auto marks=NsmapMarks(token.text);std::find(marks.begin(),marks.end(),key)!=marks.end()) throw std::length_error("버튼 문구가 너무 깁니다"); // 버튼 자리에 쓰는 문구만 길이를 본다.
    next.texts[std::string(language)][key]=text;Commit(std::move(next),{key});
}
// 조각을 앞에서부터 모아 메시지와 줄로 묶는다.
std::vector<NsmapMessage> NsmapEdit::Messages() const {
    const auto tokens=TokenizeNsmapScenario(document_.scenario);std::vector<NsmapMessage> result;bool open=false;
    const auto only=[](const std::string& text) { const auto marks=NsmapMarks(text);return marks.size()==1 && text==Mark(marks.front()) ? marks.front() : std::string{}; }; // 조각 전체가 문구 하나일 때만 고칠 수 있다.
    for (std::size_t index=0;index<tokens.size();++index) { // 설정 구역과 [END]는 메시지가 아니다.
        const auto& token=tokens[index];
        if (token.kind==NsmapPiece::Section) {
            const auto key=NsmapSectionKey(token.sections);open=key!="[header]" && key!="[options]" && key!="[end]";if (open) result.push_back({token.sections,key,{},index,index+1});continue;
        }
        if (!open) continue;auto& message=result.back();message.last=index+1;
        if (token.kind==NsmapPiece::Body) message.items.push_back({{},only(token.text),{},index,index+1});
        else if (token.kind==NsmapPiece::Command) message.items.push_back({token.name,{},{},index,index+1});
        else if (token.kind==NsmapPiece::Label) { message.items.back().id=only(token.text);message.items.back().last=index+1; }
        else if (token.kind==NsmapPiece::Tail) { auto& item=message.items.back();item.argument=token.text;const auto start=item.argument.find_first_not_of(" \t,");item.argument=start==std::string::npos ? "" : item.argument.substr(start);while (!item.argument.empty() && (item.argument.back()==' ' || item.argument.back()=='\t')) item.argument.pop_back();item.last=index+1; } // 앞의 쉼표와 뒤의 공백은 보이지 않게 한다.
    }
    return result;
}
// 새 구역을 넣고 문구를 두 언어에 채운다.
std::size_t NsmapEdit::AddMessage(const std::vector<std::string>& sections,std::string_view language,std::string_view body,std::string_view label,std::string_view command,std::string_view argument) {
    if (sections.empty()) throw std::invalid_argument("메시지 조건이 비었습니다");std::string line;
    for (const auto& name:sections) { if (name.empty() || name.find_first_of("[]{}\r\n$")!=name.npos || o::EncodeOriginalText(name).size()>60) throw std::invalid_argument("메시지 이름에 쓸 수 없는 문자가 있습니다");line+='['+name+']'; } // 원본 구역 이름은 1252 글자만 읽는다.
    const auto key=NsmapSectionKey(sections);if (key=="[header]" || key=="[options]" || key=="[end]") throw std::invalid_argument("설정 구역 이름은 쓸 수 없습니다");
    for (const auto& message:Messages()) if (message.key==key) throw std::invalid_argument("같은 조건의 메시지가 이미 있습니다"); // 원본은 같은 이름 가운데 첫 구역만 쓴다.
    CheckArgument(command);CheckArgument(argument);const auto slug=NsmapSectionSlug(sections);const auto text=NewId(slug+".body"),button=NewId(slug+".button");
    const auto tokens=TokenizeNsmapScenario(document_.scenario);std::size_t at=tokens.size();for (std::size_t index=0;index<tokens.size();++index) if (tokens[index].kind==NsmapPiece::Section && NsmapSectionKey(tokens[index].sections)=="[end]") { at=index;break; } // [END] 뒤는 원본이 읽지 않는 자리로 쓴다.
    auto next=document_;auto before=Join(tokens,0,at);if (!before.empty() && !before.ends_with('\n')) before+='\n';
    next.scenario=before+line+'\n'+Mark(text)+"\n$Button="+Mark(button)+','+std::string(command)+','+std::string(argument)+"\n\n"+Join(tokens,at,tokens.size());
    AddText(next,text,language,body);AddText(next,button,language,label);if (NsmapDisplayBytes(label)>=kNsmapLabelBytes) throw std::length_error("버튼 문구가 너무 깁니다");Commit(std::move(next),{text,button});
    const auto messages=Messages();return static_cast<std::size_t>(std::find_if(messages.begin(),messages.end(),[&](const auto& message) { return message.key==key; })-messages.begin());
}
// 구역 머리부터 다음 구역 앞까지 뺀다.
void NsmapEdit::RemoveMessage(std::size_t message) {
    const auto target=Messages().at(message);if (target.key=="[a.]") throw std::invalid_argument("첫 브리핑은 지울 수 없습니다");
    const auto tokens=TokenizeNsmapScenario(document_.scenario);auto next=document_;next.scenario=Join(tokens,0,target.first)+Join(tokens,target.last,tokens.size());Commit(std::move(next),{});
}
// 구역 머리 바로 다음 줄에 넣는다.
void NsmapEdit::AddBody(std::size_t message,std::string_view language,std::string_view text) {
    const auto target=Messages().at(message);if (std::any_of(target.items.begin(),target.items.end(),[](const auto& item) { return item.command.empty(); })) throw std::invalid_argument("본문이 이미 있습니다");
    const auto tokens=TokenizeNsmapScenario(document_.scenario);const auto id=NewId(NsmapSectionSlug(target.sections)+".body");auto next=document_;auto head=Join(tokens,0,target.first+1);if (!head.ends_with('\n')) head+='\n';
    next.scenario=head+Mark(id)+'\n'+Join(tokens,target.first+1,tokens.size());AddText(next,id,language,text);Commit(std::move(next),{id});
}
// 메시지의 마지막 내용 다음 줄에 넣고, 뒤의 빈 줄은 그대로 둔다.
void NsmapEdit::AddButton(std::size_t message,std::string_view language,std::string_view label,std::string_view command,std::string_view argument) {
    CheckArgument(command);CheckArgument(argument);if (NsmapDisplayBytes(label)>=kNsmapLabelBytes) throw std::length_error("버튼 문구가 너무 깁니다");
    const auto target=Messages().at(message);const auto tokens=TokenizeNsmapScenario(document_.scenario);const auto id=NewId(NsmapSectionSlug(target.sections)+".button");auto next=document_;
    auto content=Join(tokens,target.first,target.last);const auto end=content.find_last_not_of(" \t\n")+1;auto rest=content.substr(end);content.resize(end);if (rest.empty()) rest="\n";
    next.scenario=Join(tokens,0,target.first)+content+"\n$Button="+Mark(id)+','+std::string(command)+','+std::string(argument)+rest+Join(tokens,target.last,tokens.size());AddText(next,id,language,label);Commit(std::move(next),{id});
}
// 줄이 비게 되면 그 줄바꿈도 함께 지운다.
void NsmapEdit::RemoveItem(std::size_t message,std::size_t item) {
    const auto target=Messages().at(message).items.at(item);const auto tokens=TokenizeNsmapScenario(document_.scenario);auto before=Join(tokens,0,target.first),after=Join(tokens,target.last,tokens.size());
    const auto line=before.find_last_not_of(" \t");if ((line==std::string::npos || before[line]=='\n') && after.starts_with('\n')) after.erase(0,1); // 앞이 줄의 시작이고 뒤가 바로 줄 끝일 때만이다.
    auto next=document_;next.scenario=before+after;Commit(std::move(next),{});
}
}
