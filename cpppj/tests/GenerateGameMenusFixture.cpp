// 원본 x86 행을 보존하면서 C++ 호환 메뉴 관측을 별도 출력 파일에 만든다.
#include "GameMenusTests.cpp"
#include <fstream>
#include <iostream>

// 입력 fixture와 다른 출력 경로를 받아 원본 행과 C++ 관측 384행을 기록한다.
int main(int argc,char** argv) {
    if (argc!=3 || std::string_view(argv[1])==argv[2]) return 2;
    std::ifstream input(argv[1],std::ios::binary);std::ofstream output(argv[2],std::ios::binary);
    if (!input || !output) return 2;
    const auto rows=LoadFixture(argv[1]).rows;output << "# name\tinput\toutput\n";
    std::size_t options{};std::size_t generated{}; // 원본 정밀도 쌍 중 첫 행과 생성 건수다.
    for (const auto& row:rows) { // 기존 C++ 관측은 재생성하고 원본 행은 그대로 옮긴다.
        if (row[0].starts_with("cpp-")) continue;
        output << row[0] << '\t' << row[1] << '\t' << row[2] << '\n';
        if (!row[1].starts_with("3,")) continue;
        if ((options++ % 2)!=0) continue;
        for (std::uint32_t variant=0;variant<2;++variant) { // 두 언어 및 호환 화면 크기를 교차한다.
            const auto fields=Split(row[1],',');std::string values;
            const auto index=generated%7;const std::array<std::uint32_t,7> languages{0,7,5,3,2,4,1}; // 제품이 인식하는 현재 언어다.
            for (std::size_t i=0;i<fields.size();++i) { // 일부 입력은 추가 화면비 체크도 직접 행사한다.
                if (i) values+=',';
                if (generated<8 && i==11) values+="1280";
                else if (generated<8 && i==12) values+=std::to_string(kCompatibilityScreenResolutions[generated/2][1]);
                else values+=fields[i];
            }
            CompatibilityMenuScene scene(values,languages[index]);const auto trace=scene.Run();values[0]='4';
            output << "cpp-" << generated++ << '\t' << values << ',' << languages[index] << '\t' << trace << '\n';
        }
    }
    if (!output || options!=384 || generated!=384 || netstorm::test::FailureCount()) return 1;
    std::cout << "원본 918행 보존, C++ 확장 " << generated << "행 생성\n";return 0;
}
