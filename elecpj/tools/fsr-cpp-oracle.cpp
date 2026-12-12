// 기존 C++ Direct3D FSR 출력기의 고정 입력 결과를 별도 폴더에 기록한다.
// 사용: fsr_cpp_oracle.exe <존재하지 않는 결과 폴더>. 게임과 사용자 설정은 사용하지 않는다.
#include "client/GpuPresenter.h"
#include <array>
#include <cstdint>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <stdexcept>
#include <string>
#include <vector>
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>

namespace { // 합성 입력과 숨은 검사 창만 소유한다.
constexpr int kWidth = 8, kHeight = 6, kOutputWidth = 48, kOutputHeight = 36; // 같은 4:3 입력과 출력이다.

// 화면 반전·채널 순서·윤곽선과 평탄한 중간 색을 구분하는 픽셀이다.
std::uint32_t Pixel(int pattern, int x, int y) {
    int r{}, g{}, b{};
    if (pattern == 0) { r = 127; g = 31; b = 191; }
    else if (pattern == 1) { r = x < 4 ? 240 : 10; g = y < 3 ? 220 : 20; b = (x < 4) == (y < 3) ? 35 : 230; }
    else if (pattern == 2) { r = (x * 31 + y * 11) & 255; g = (x * 7 + y * 43) & 255; b = (x * 23 + y * 17) & 255; }
    else { const bool edge = x >= y + 1; r = edge ? 245 : 15; g = edge ? 100 : 180; b = edge ? 25 : 210; }
    return 0xff000000u | (static_cast<std::uint32_t>(r) << 16) | (static_cast<std::uint32_t>(g) << 8) | static_cast<std::uint32_t>(b);
}

// 결과를 위쪽 행부터 RGBA 바이트로 기록한다.
void WriteRgba(const std::filesystem::path& file, const std::vector<std::uint8_t>& bgra) {
    std::ofstream out(file, std::ios::binary); if (!out) throw std::runtime_error("결과 파일을 만들 수 없습니다");
    // C++ ReadBack의 BGRA 순서를 브라우저 비교용 RGBA 순서로 바꾼다.
    for (std::size_t index = 0; index < bgra.size(); index += 4) { const std::array<char, 4> rgba{static_cast<char>(bgra[index + 2]), static_cast<char>(bgra[index + 1]), static_cast<char>(bgra[index]), static_cast<char>(bgra[index + 3])}; out.write(rgba.data(), rgba.size()); }
    if (!out) throw std::runtime_error("결과 쓰기에 실패했습니다");
}
}

// 새 폴더에 네 장의 실제 C++ FSR 출력을 만든다.
int main(int argc, char** argv) {
    try {
        if (argc != 2) throw std::runtime_error("새 결과 폴더가 필요합니다");
        const std::filesystem::path output = std::filesystem::absolute(argv[1]);
        if (std::filesystem::exists(output) || !std::filesystem::create_directories(output)) throw std::runtime_error("기존 결과 폴더를 사용할 수 없습니다");
        HWND window = CreateWindowExA(0, "STATIC", "fsr-oracle", WS_POPUP, 0, 0, kOutputWidth, kOutputHeight, nullptr, nullptr, GetModuleHandleA(nullptr), nullptr);
        if (!window) throw std::runtime_error("숨은 검사 창 생성 실패");
        std::string error; auto presenter = netstorm::client::GpuPresenter::Create(window, error);
        if (!presenter) { DestroyWindow(window); throw std::runtime_error("C++ GPU 출력기 생성 실패: " + error); }
        std::cout << "adapter " << presenter->AdapterName() << '\n';
        const std::array<const char*, 4> names{"flat", "quadrants", "gradient", "diagonal"};
        // 각 입력을 같은 C++ FSR 1.0 EASU/RCAS 출력기에 전달한다.
        for (int pattern = 0; pattern < static_cast<int>(names.size()); ++pattern) {
            std::vector<std::uint32_t> frame(kWidth * kHeight);
            // 입력은 위쪽 행부터 직접 색상으로 만든다.
            for (int y = 0; y < kHeight; ++y) for (int x = 0; x < kWidth; ++x) frame[static_cast<std::size_t>(y) * kWidth + x] = Pixel(pattern, x, y);
            netstorm::client::GpuPresentOptions options; options.fsr = true;
            if (!presenter->PresentBgra(frame.data(), kWidth, kHeight, {0, 0, kOutputWidth, kOutputHeight}, options)) throw std::runtime_error("C++ FSR 표시 실패: " + presenter->LastError());
            std::vector<std::uint8_t> bgra; int width{}, height{};
            if (!presenter->ReadBack(bgra, width, height) || width != kOutputWidth || height != kOutputHeight || bgra.size() != static_cast<std::size_t>(width * height * 4)) throw std::runtime_error("C++ 출력 읽기 실패");
            WriteRgba(output / (std::string(names[pattern]) + ".rgba"), bgra); std::cout << names[pattern] << ' ' << width << ' ' << height << '\n';
        }
        presenter.reset(); DestroyWindow(window); return 0;
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
