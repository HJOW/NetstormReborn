// 창을 열지 않고 C++의 실제 Config·설정 정규화·파일 인코딩으로 Electron과 교차 검증한다.
#include "client/ClientOptionsFile.h"
#include "client/LongPressRightClick.h"
#include "o/Config.h"
#include <filesystem>
#include <fstream>
#include <iostream>
#include <iterator>
#include <string>
#include <vector>

// read 파일 또는 write 파일 켜짐문자열 시간문자열을 받아 설정 파일을 읽거나 쓴다.
int main(int argc, char** argv) {
    if (argc < 3) return 2;
    const std::filesystem::path path(argv[2]); // 검사 전용 임시 설정 파일이다.
    netstorm::o::ConfigRegistry registry; // 실제 Config 조회와 치환의 소유자다.
    netstorm::o::Config config(registry); // C++ 제품과 같은 설정 파서다.
    if (std::filesystem::exists(path)) {
        std::ifstream input(path, std::ios::binary); // 기존 파일을 바이트 그대로 읽는다.
        const std::vector<std::uint8_t> bytes{std::istreambuf_iterator<char>(input), {}};
        if (!input.eof() && input.fail()) return 3;
        config.LoadBytes(bytes);
    } else config.Assign("mQdsT\r\n");
    if (std::string(argv[1]) == "read") {
        const auto enabled = netstorm::client::ParseLongPressConfigInt(config.Get("longPressRightClick").value_or(""));
        const auto duration = netstorm::client::ParseLongPressConfigInt(config.Get("longPressRightClickMs").value_or(""));
        std::cout << netstorm::client::NormalizeLongPressEnabled(enabled) << ' ' << netstorm::client::NormalizeLongPressMs(duration) << '\n';
        return 0;
    }
    if (std::string(argv[1]) != "write" || argc != 5) return 2;
    config.Set("longPressRightClick", argv[3]); config.Set("longPressRightClickMs", argv[4]);
    const auto bytes = netstorm::client::EncodeClientOptions(config.Text()); // 실제 제품의 옵션 인코딩이다.
    std::ofstream output(path, std::ios::binary | std::ios::trunc); // 호출자가 지정한 임시 파일만 쓴다.
    output.write(reinterpret_cast<const char*>(bytes.data()), static_cast<std::streamsize>(bytes.size()));
    return output ? 0 : 4;
}
