// 기존 cpppj 정적 라이브러리의 설정 저장/해독을 창 없이 호출하는 호환 검사 도구다.
// 사용: options-oracle.exe write 출력.cfg | read 입력.cfg | resave 입력.cfg 출력.cfg
#include "client/ClientOptionsFile.h"
#include "o/ConfigInterface.h"
#include <array>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <iterator>
#include <stdexcept>
#include <string>
#include <vector>

namespace { // 게임 전역/창/원본 파일을 사용하지 않는 독립 검사 경계다.
// 지정한 검사 파일만 이진 읽기한다. 파일 부재를 빈 설정으로 숨기지 않는다.
std::vector<std::uint8_t> ReadBytes(const std::filesystem::path& file) {
    std::ifstream input(file, std::ios::binary);
    if (!input) throw std::runtime_error("검사 입력을 열 수 없습니다");
    return { std::istreambuf_iterator<char>(input), std::istreambuf_iterator<char>() };
}
// C++ 제품 SaveClientOptions의 실제 writer 출력을 지정한 새 검사 경로에 쓴다.
void Save(netstorm::o::ConfigInterface& config, const std::filesystem::path& file) {
    netstorm::client::SaveClientOptions(config, [&](auto, auto bytes) {
        std::ofstream output(file, std::ios::binary);
        output.write(reinterpret_cast<const char*>(bytes.data()), static_cast<std::streamsize>(bytes.size()));
        if (!output) throw std::runtime_error("검사 출력을 저장할 수 없습니다");
    });
}
// 콘솔 코드 페이지에 영향받지 않도록 UTF-8 값의 원시 바이트를 소문자 hex로 출력한다.
void PrintValue(const netstorm::o::Config& config, std::string_view key) {
    constexpr std::string_view digits = "0123456789abcdef"; // 바이트를 두 자리로 출력하는 표다.
    std::cout << key << '\t';
    if (const auto value = config.GetRaw(key)) {
        for (const unsigned char byte : *value) std::cout << digits[byte >> 4] << digits[byte & 15U]; // 값의 모든 바이트를 순서대로 보존한다.
    }
    std::cout << '\n';
}
}

// write는 C++ 저장, read는 C++ 재해독, resave는 같은 제품 저장 본체로 다시 쓰는 단계다.
int main(int argc, char** argv) {
    try {
        if (argc == 3 && std::string_view(argv[1]) == "write") {
            netstorm::o::ConfigInterface config({});
            config.Startup({});
            config.Set("soundVolume", "3"); config.Set("currentLanguage", "korean");
            config.Set("DoneElectronCompatProbe", "1"); config.Set("UnknownNative", "preserved");
            const std::u8string unicode = u8"H:\\한글\\😀"; // native UTF-8 BOM 폴백도 실제 제품 함수를 거친다.
            config.Set("InstallDir", std::string(unicode.begin(), unicode.end()));
            Save(config, argv[2]); return 0;
        }
        if (argc == 3 && std::string_view(argv[1]) == "read") {
            netstorm::o::ConfigRegistry registry;
            netstorm::o::Config config(registry);
            config.LoadBytes(ReadBytes(argv[2]));
            constexpr std::array<std::string_view, 7> keys = { "soundVolume", "musicVolume", "currentLanguage", "DoneElectronCompatProbe", "DoneElectronWriteProbe", "UnknownNative", "InstallDir" }; // 왕복에 쓰는 알려진 값과 미지 키다.
            for (const auto key : keys) PrintValue(config, key); // 같은 제품 해독기의 현재 값을 기록한다.
            return 0;
        }
        if (argc == 4 && std::string_view(argv[1]) == "resave") {
            netstorm::o::ConfigInterface config({});
            config.Configuration().AppendSection("options.cfg");
            config.Configuration().LoadBytes(ReadBytes(argv[2]));
            config.Configuration().AppendSection("END");
            Save(config, argv[3]); return 0;
        }
        throw std::runtime_error("write <file> | read <file> | resave <input> <output>");
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
