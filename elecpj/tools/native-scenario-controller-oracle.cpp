// 실제 CPP 컨트롤러의 페이지/입력/저장 관측을 창 없는 콘솔 TSV로 기록한다.
#include "client/EditorScenarioController.h"
#include <filesystem>
#include <fstream>
#include <iterator>
#include <map>
#include <set>
#include <stdexcept>
#include <iostream>

namespace { // 입출력 형식과 명시 파일 장치만 제공한다. 기대 결과는 계산하지 않는다.
using namespace netstorm::client; // 실제 CPP 제품 클래스의 공개 API다.
// 문자열/바이트를 코드 페이지와 무관한 ASCII hex로 기록한다.
void Hex(std::ostream& out,std::span<const std::uint8_t> bytes) { constexpr auto digits="0123456789abcdef";for (auto byte:bytes) out<<digits[byte>>4]<<digits[byte&15]; } // 실제 전체 바이트를 순서대로 기록한다.
// UTF-8 문자열은 재해석하지 않고 원시 바이트로 기록한다.
void Hex(std::ostream& out,std::string_view text) { Hex(out,{reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// ASCII hex 인자를 원시 사용자 입력으로 복구한다.
std::string Unhex(std::string_view text) {
    const auto nibble=[](char value)->int { if (value>='0' && value<='9') return value-'0';if (value>='a' && value<='f') return value-'a'+10;throw std::invalid_argument("hex 문법 오류"); }; // ASCII 소문자 hex만 받는다.
    if (text.size()%2) throw std::invalid_argument("hex 길이 오류");std::string result;
    for (std::size_t at=0;at<text.size();at+=2) result.push_back(static_cast<char>(nibble(text[at])*16+nibble(text[at+1]))); // 두 nibble을 한 바이트로 결합한다.
    return result;
}
// 원본 복사 입력과 사용자 저장을 구별하는 명시 메모리 파일 장치다.
struct Memory {
    std::map<std::string,std::vector<std::uint8_t>> work,archive; // 사용자 파일과 읽기 전용 입력이다.
    std::set<std::string> deleted; // 명시 삭제한 파일이다.
    bool korean{},fail{};std::size_t writes{}; // 요청 언어·명시 실패·성공한 쓰기 횟수다.
    EditorScenarioFileHooks Hooks() { // 실제 제품 파일 정책을 그대로 호출하는 필수 장치다.
        EditorScenarioFileHooks hooks;
        hooks.read=[this](auto path)->std::optional<std::vector<std::uint8_t>> { const std::string key(path);if (work.contains(key)) return work.at(key);if (deleted.contains(key)) return {};if (archive.contains(key)) return archive.at(key);return {}; };
        hooks.deleted=[this](auto path) { return deleted.contains(std::string(path)); };
        hooks.write=[this](auto path,auto bytes) { if (fail) throw std::runtime_error("명시 atomic 실패");work[std::string(path)]={bytes.begin(),bytes.end()};++writes; };
        hooks.paths=[this](auto map) { return EditorScenarioPaths{"D/"+std::string(map)+(korean ? ".korean" : ".english"),"D/"+std::string(map)+".english"}; };return hooks;
    }
};
// 실제 컨트롤러의 현재 identity/dirty와 파일 장치의 관측만 기록한다.
void State(std::ostream& out,const EditorScenarioController& controller,Memory& memory,std::string_view phase) {
    out<<"state\t"<<phase<<'\t'<<controller.Dirty()<<'\t';Hex(out,controller.Map());out<<'\t';Hex(out,controller.Path());out<<'\t'<<memory.writes<<'\t';const auto bytes=memory.Hooks().read(controller.Path());if (bytes) Hex(out,*bytes);else out<<'-';out<<'\n';
}
// 초기/마지막 모든 페이지와 고정 필드 요청을 실제 API에서 관측한다.
void Views(std::ostream& out,const EditorScenarioController& controller,std::string_view phase) {
    constexpr std::array<unsigned,13> pages{{0,1,2,3,10,11,12,13,14,15,16,17,18}}; // 제품의 모든 유효 페이지다.
    for (const auto page:pages) { // 페이지 행/사제 표시/활성값을 실제 순서로 기록한다.
        try { const auto rows=controller.Page(page,[](auto owner) { return owner==2 || owner==7; });for (std::size_t at=0;at<rows.size();++at) { const auto& row=rows[at];out<<"page\t"<<phase<<'\t'<<page<<'\t'<<at<<'\t';Hex(out,row.label);out<<'\t'<<row.command<<'\t'<<row.parameter<<'\t'<<row.enabled<<'\n'; } } // 메뉴 행을 임의 정렬하지 않는다.
        catch (const std::exception& error) { out<<"pageerror\t"<<phase<<'\t'<<page<<'\t';Hex(out,error.what());out<<'\n'; }
    }
    std::vector<unsigned> fields;for (unsigned field=0;field<12;++field) fields.push_back(field); // 일반 필드의 고정 ID다.
    for (unsigned owner=1;owner<=8;++owner) for (unsigned index=0;index<15;++index) fields.push_back(owner*32+index); // 각 AI의 같은15필드다.
    for (unsigned index=0;index<15;++index) fields.push_back(0x200+index); // 공통 필드의 독립 ID다.
    fields.insert(fields.end(),{0x1000,12,31,47,0x20f,0xffffffff});
    for (const auto field:fields) { // raw/제목/상한과 거부를 구별한다.
        try { const auto request=controller.Edit(field);out<<"edit\t"<<phase<<'\t'<<field<<'\t';Hex(out,request.key);out<<'\t';Hex(out,request.title);out<<'\t';Hex(out,request.initial);out<<'\t'<<request.maximum<<'\t'<<request.multiline<<'\n'; }
        catch (const std::exception& error) { out<<"editerror\t"<<phase<<'\t'<<field<<'\t';Hex(out,error.what());out<<'\n'; }
    }
}
}
// 사용: 입력복사본 또는 '-' 출력.tsv 동작.tsv 언어모드 owner. 원본은 읽기만 한다.
int wmain(int argc,wchar_t** argv) {
    try {
        if (argc!=6) return 2;Memory memory;const std::wstring mode(argv[4]);memory.korean=mode==L"korean" || mode==L"fallback";
        if (std::wstring_view(argv[1])!=L"-") { std::ifstream input(std::filesystem::path(argv[1]),std::ios::binary);if (!input) throw std::runtime_error("입력 부재");const std::vector<std::uint8_t> bytes{std::istreambuf_iterator<char>(input),{}};(mode==L"archive" ? memory.archive : memory.work)[mode==L"korean" ? "D/MAP.korean" : "D/MAP.english"]=bytes; }
        if (mode==L"deleted") memory.deleted.insert("D/MAP.english");
        auto files=std::make_shared<EditorScenarioFiles>(memory.Hooks());EditorScenarioContext context;context.localOwner=static_cast<unsigned>(std::stoul(argv[5]));context.knownTechnology=[](auto name) { return name=="Priest" || name=="Temple" || name=="sunWalker" || name=="windBattery"; };
        EditorScenarioController controller(files,"MAP",context);std::ofstream out(std::filesystem::path(argv[2]),std::ios::binary);if (!out) throw std::runtime_error("출력 실패");State(out,controller,memory,"initial");Views(out,controller,"initial");
        std::ifstream actions{std::filesystem::path(argv[3])};if (!actions) throw std::runtime_error("검사 동작 입력 부재");std::string line;std::size_t index{};
        while (std::getline(actions,line)) { // 독립 입력 순서대로 실제 편집/파일 장치를 호출한다.
            if (!line.empty() && line.back()=='\r') line.pop_back();const auto first=line.find('\t'),second=line.find('\t',first+1);const auto command=line.substr(0,first),number=line.substr(first+1,second-first-1),value=second==std::string::npos ? std::string{} : Unhex(line.substr(second+1));
            try {
                const auto field=static_cast<unsigned>(std::stoul(number));
                if (command=="apply") controller.Apply(field,value);else if (command=="inherit") controller.Inherit(field);else if (command=="save") controller.Save(field!=0);else if (command=="fail") memory.fail=field!=0;else if (command=="external") memory.work[controller.Path()]={value.begin(),value.end()};else if (command=="erase") { memory.work.erase(controller.Path());memory.deleted.insert(controller.Path()); }else if (command=="page") static_cast<void>(controller.Page(field));else throw std::runtime_error("검사 동작 부재");
                out<<"operation\t"<<index<<"\t-\n";
            } catch (const std::exception& error) { out<<"operation\t"<<index<<'\t';Hex(out,error.what());out<<'\n'; }
            State(out,controller,memory,std::to_string(index++));
        }
        Views(out,controller,"final");if (!out) throw std::runtime_error("기록 실패");return 0;
    } catch (const std::exception& error) { std::cerr<<error.what()<<'\n';return 1; }
}
