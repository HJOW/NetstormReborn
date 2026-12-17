// 실제 화면의 RGBA 입력을 cpppj FSR 출력기로 확대해 별도 RGBA 파일에 기록한다.
// 사용: fsr_image_oracle <입력> <입력 폭> <입력 높이> <출력 폭> <출력 높이> <새 출력> [fsr|aa|fsr-aa]
// 마지막 인자는 적용할 후처리이며 생략하면 FSR이다. aa 계열은 2026-12-17 E2759의 안티앨리어싱 대조에 추가했다.
#include "client/GpuPresenter.h"
#include <algorithm>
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

namespace { // 입력과 출력의 크기 검증을 한곳에 모은다.
// 검사 도구의 이미지 치수를 양의 정수 및 안전한 GPU 크기로 제한한다.
int Dimension(const char* value) {
    std::size_t used{}; const auto result = std::stoi(value, &used);
    if (used != std::string(value).size() || result < 1 || result > 8192) throw std::runtime_error("잘못된 이미지 치수");
    return result;
}
}

// 숨은 창에서 실제 C++ FSR 출력을 읽으며 기존 출력 파일은 덮어쓰지 않는다.
int main(int argc, char** argv) {
    try {
        if (argc != 7 && argc != 8) throw std::runtime_error("입력, 네 치수, 새 출력 파일이 필요합니다");
        const std::string mode = argc == 8 ? argv[7] : "fsr"; // 선택 인자가 없으면 기존 FSR 대조다.
        if (mode != "fsr" && mode != "aa" && mode != "fsr-aa") throw std::runtime_error("후처리 모드는 fsr, aa, fsr-aa 중 하나입니다");
        const auto input = std::filesystem::absolute(argv[1]);
        const int sourceWidth = Dimension(argv[2]), sourceHeight = Dimension(argv[3]);
        const int outputWidth = Dimension(argv[4]), outputHeight = Dimension(argv[5]);
        const auto output = std::filesystem::absolute(argv[6]);
        if (std::filesystem::exists(output)) throw std::runtime_error("기존 출력 파일은 사용할 수 없습니다");
        const auto inputSize = static_cast<std::size_t>(sourceWidth) * sourceHeight * 4;
        if (std::filesystem::file_size(input) != inputSize) throw std::runtime_error("입력 바이트 수가 치수와 다릅니다");
        std::vector<std::uint8_t> rgba(inputSize);
        std::ifstream in(input, std::ios::binary);
        if (!in.read(reinterpret_cast<char*>(rgba.data()), static_cast<std::streamsize>(rgba.size()))) throw std::runtime_error("입력 읽기 실패");
        std::vector<std::uint32_t> frame(inputSize / 4);
        // RGBA 바이트를 출력기가 받는 0xAARRGGBB 픽셀로 바꾼다.
        for (std::size_t i = 0; i < frame.size(); ++i) frame[i] = (static_cast<std::uint32_t>(rgba[i * 4 + 3]) << 24) | (static_cast<std::uint32_t>(rgba[i * 4]) << 16) | (static_cast<std::uint32_t>(rgba[i * 4 + 1]) << 8) | rgba[i * 4 + 2];
        HWND window = CreateWindowExA(0, "STATIC", "fsr-image-oracle", WS_POPUP, 0, 0, outputWidth, outputHeight, nullptr, nullptr, GetModuleHandleA(nullptr), nullptr);
        if (!window) throw std::runtime_error("숨은 검사 창 생성 실패");
        std::string error; auto presenter = netstorm::client::GpuPresenter::Create(window, error);
        if (!presenter) { DestroyWindow(window); throw std::runtime_error("C++ GPU 출력기 생성 실패: " + error); }
        netstorm::client::GpuPresentOptions options; options.fsr = mode != "aa"; options.antiAliasing = mode != "fsr";
        if (!presenter->PresentBgra(frame.data(), sourceWidth, sourceHeight, {0, 0, outputWidth, outputHeight}, options)) throw std::runtime_error("C++ FSR 표시 실패: " + presenter->LastError());
        std::vector<std::uint8_t> bgra; int width{}, height{};
        if (!presenter->ReadBack(bgra, width, height) || width != outputWidth || height != outputHeight || bgra.size() != static_cast<std::size_t>(width) * height * 4) throw std::runtime_error("C++ 출력 읽기 실패");
        // ReadBack의 BGRA를 비교에 사용할 RGBA 순서로 바꾼다.
        for (std::size_t i = 0; i < bgra.size(); i += 4) std::swap(bgra[i], bgra[i + 2]);
        std::ofstream out(output, std::ios::binary);
        if (!out.write(reinterpret_cast<const char*>(bgra.data()), static_cast<std::streamsize>(bgra.size()))) throw std::runtime_error("출력 쓰기 실패");
        std::cout << "adapter " << presenter->AdapterName() << "\nsize " << width << ' ' << height << '\n';
        presenter.reset(); DestroyWindow(window); return 0;
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
