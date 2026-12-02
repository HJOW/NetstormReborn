// 같은 cpppj EditorScenarioModel의 필드/AI600BYTE/수정 결과를 콘솔·창·게임 없이 TSV hex로 관측한다.
// 사용: 입력.english 출력.tsv owner startingSp refreshRate [키hex 값hex [staged]]
#include "client/EditorScenarioModel.h"
#include "o/Config.h"
#include <bit>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <iterator>
#include <stdexcept>

namespace { // 출력 서식만 구현하며 기대값이나 게임 상태를 만들지 않는다.
using namespace netstorm::client; // 실제 순수 문서/모델의 공개 API다.
// 바이트를 콘솔 코드 페이지와 무관한 ASCII hex로 쓴다.
void Hex(std::ostream& output,std::span<const std::uint8_t> bytes) {
    constexpr std::string_view digits="0123456789abcdef"; // 한 바이트의 두 nibble 표다.
    for (const auto byte:bytes) output<<digits[byte>>4]<<digits[byte&15]; // 실제 전체 바이트를 순서대로 출력한다.
}
// UTF-8 문자열도 해석/재부호화 없이 현재 원시 바이트로 출력한다.
void Hex(std::ostream& output,std::string_view text) { Hex(output,{reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 없는 raw와 명시 빈 문자열을 서로 다른 TSV 값으로 남긴다.
void Optional(std::ostream& output,const std::optional<std::string>& value) { if (value) Hex(output,*value);else output<<'-'; }
// 원문 필드의 raw/공통/effective/출처/동적 여부를 그대로 기록한다.
void Field(std::ostream& output,const ScenarioFieldView& field) { Optional(output,field.raw);output<<'\t';Optional(output,field.commonRaw);output<<'\t';Hex(output,field.effective);output<<'\t'<<static_cast<int>(field.origin)<<'\t'<<field.dynamic<<'\n'; }
// 셸 문자 이스케이프 대신 인자 hex를 실제 UTF-8 입력으로 복구한다.
std::string Unhex(std::wstring_view input) {
    if (input.size()%2) throw std::invalid_argument("검사 hex 길이가 홀수입니다");
    const auto nibble=[](wchar_t value) { // ASCII hex만 허용하며 실패를0으로 숨기지 않는다.
        if (value>=L'0' && value<=L'9') return value-L'0';if (value>=L'a' && value<=L'f') return value-L'a'+10;if (value>=L'A' && value<=L'F') return value-L'A'+10;throw std::invalid_argument("검사 hex 문법 오류");
    };
    std::string output;output.reserve(input.size()/2);
    for (std::size_t at=0;at<input.size();at+=2) output.push_back(static_cast<char>(nibble(input[at])*16+nibble(input[at+1]))); // 두 nibble을 같은 원시 바이트로 합친다.
    return output;
}
}

// Unicode 작업 경로는 Windows wide 인자로 받고 입력 파일을 수정하지 않는다.
int wmain(int argc,wchar_t** argv) {
    try {
        if (argc!=6 && argc!=8 && argc!=9) return 2;
        std::ifstream input(std::filesystem::path(argv[1]),std::ios::binary);if (!input) throw std::runtime_error("시나리오 검사 입력 부재");
        const std::vector<std::uint8_t> bytes{std::istreambuf_iterator<char>(input),std::istreambuf_iterator<char>()};
        std::ofstream output(std::filesystem::path(argv[2]),std::ios::binary);if (!output) throw std::runtime_error("시나리오 검사 출력 부재");
        EditorScenarioContext context;context.localOwner=static_cast<std::uint32_t>(std::stoul(argv[3]));context.startingSp=std::stoi(argv[4]);context.stuffRefreshRate=std::stoi(argv[5]);
        context.knownTechnology=[](auto name) { return name=="sunWalker" || name=="windBattery" || name=="Priest" || name=="Temple"; }; // 검증 입력이 명시한 실제 타입 경계의 작은 고정 표다.
        if (argc==9 && std::wstring_view(argv[8])==L"staged") context.resolve=[](const ScenarioDocument& document,std::string_view key) {
            netstorm::o::ConfigRegistry registry;netstorm::o::Config external(registry,"external"),mission(registry,"mission");external.Assign("money=7000\ntech=all\n");mission.Assign(document.Text());return mission.Get("mission."+std::string(key)).value_or(""); // 명시 staged 문맥만 추가하며 파일/환경은 읽지 않는다.
        };
        EditorScenarioModel model(ScenarioDocument::FromBytes(bytes),context);
        if (argc>=8 && std::wstring_view(argv[6])!=L"-") {
            const auto key=Unhex(argv[6]),value=Unhex(argv[7]);
            try {
                bool changed{}; // 같은 모델에서 선택한 실제 수정의 반환값이다.
                if (key=="@briefing") changed=model.SetBriefing(value);
                else if (key.starts_with("@inherit:")) { const auto separator=key.find(':',9);if (separator==std::string::npos) throw std::invalid_argument("검사 상속 명령 오류");changed=model.InheritAi(static_cast<std::uint32_t>(std::stoul(key.substr(9,separator-9))),key.substr(separator+1)); }
                else changed=model.Set(key,value);
                output<<"operation\t"<<changed<<"\t-\n";
            } catch (const std::exception& error) { output<<"operation\t0\t";Hex(output,error.what());output<<'\n'; }
        }
        const auto player=model.Player();output<<"player\t"<<player.owner<<'\t'<<std::bit_cast<std::uint32_t>(player.startingMoney)<<'\n';
        constexpr std::array<std::string_view,12> keys{{"title","missionType","missionNumber","tutorialNumber","myStartMoney","myTech","techAllowed","moreGeysers","denySalvage","denyAscend","allowAnyCapture","randGeysers"}}; // 제품 모델이 지원하는 일반 키다.
        for (const auto key:keys) { output<<"field\t"<<key<<'\t';Field(output,model.Field(key)); } // 실제 모델을 각 키에서 다시 조회한다.
        for (std::uint32_t owner=1;owner<=8;++owner) { // 로컬 owner와 별개로 원문 여덟 AI 뷰를 관측한다.
            const auto ai=model.Ai(owner);output<<"ai\t"<<owner<<'\t'<<ai.allyMask<<'\t'<<ai.abilityMask<<'\t';Hex(output,ai.settings);output<<'\n';
            for (const auto& [suffix,field]:ai.fields) { output<<"aifield\t"<<owner<<'\t'<<suffix<<'\t';Field(output,field); } // C++ map의 실제 정렬 순서다.
            for (const auto& diagnostic:ai.diagnostics) { output<<"diagnostic\t"<<owner<<'\t';Hex(output,diagnostic);output<<'\n'; } // 기존 미등록 능력 진단도 생략하지 않는다.
        }
        output<<"document\t"<<model.Document().Changed()<<'\t';Hex(output,model.Document().Serialize());output<<'\n';if (!output) throw std::runtime_error("시나리오 검사 출력 실패");return 0;
    } catch (const std::exception& error) { std::cerr<<error.what()<<'\n';return 1; }
}
