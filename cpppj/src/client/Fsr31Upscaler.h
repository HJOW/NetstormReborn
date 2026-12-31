// AMD FidelityFX SDK v1.1.4의 서명된 DLL로 FSR 3.1 시간 누적 업스케일을 실행한다.
// SDK는 DirectX 12용 DLL만 제공하므로 Direct3D 11 출력기(GpuPresenter)와 텍스처·펜스를 공유한다. 설계: docs/cpp-fsr31-1607-20261231.md
#pragma once
#include <array>
#include <cstdint>
#include <filesystem>
#include <memory>
#include <string>

struct ID3D11Device; // 화면 출력기가 쓰는 장치다. 헤더에는 Direct3D 머리 파일을 넣지 않는다.
struct ID3D11DeviceContext; // 같은 장치의 즉시 문맥이다.
struct ID3D11RenderTargetView; // 색 입력을 그릴 대상이다.
struct ID3D11ShaderResourceView; // 확대 결과를 읽는 보기다.

// 게임 클라이언트의 네임스페이스다. 이 파일에는 Fsr31Upscaler 형식이 있다.
namespace netstorm::client {
class TemporalUpscaleInputs;
// FSR 3.1 업스케일러 하나와 그 DirectX 12 장치를 소유한다.
// 사용법: Create로 만들고, 화면마다 NextJitter → ColorTarget에 지터만큼 옮긴 색 그리기 → Dispatch → Output 읽기 순서로 부른다.
// DLL이 없거나 만들기에 실패하면 nullptr과 이유를 돌려주며 호출자는 FSR 1.0을 계속 쓴다. (2026-12-31 CP1607)
class Fsr31Upscaler {
public:
    static constexpr const wchar_t* kLibrary=L"amd_fidelityfx_dx12.dll"; // 실행 파일 옆에 두는 DLL의 이름이다.
    static constexpr int kMaximumRatio=3; // SDK가 정한 가장 큰 확대 배율이다. 이보다 크면 FSR 1.0을 쓴다.
    // 원본과 출력의 크기다. 다르면 업스케일러를 다시 만들어야 한다.
    struct Size { int renderWidth{},renderHeight{},outputWidth{},outputHeight{};bool operator==(const Size&) const=default; };
    // 실행 파일 옆에 DLL이 있고 이 프로세스(x64)에서 쓸 수 있는지 본다. 서명 확인은 배포본을 만들 때 한다.
    static bool Installed();
    // DLL이 있고 기본 그래픽 장치가 DirectX 12 하드웨어 장치인지 본다. 업스케일러는 만들지 않는다. 옵션 항목을 보일지 정할 때 쓴다.
    static bool Probe();
    // 원본에서 출력으로 가는 배율이 가로와 세로 모두 1배 초과 3배 이하인지 본다.
    static bool Fits(const Size& size);
    // 한 바퀴의 지터 개수다. SDK와 같이 8에 폭 배율의 제곱을 곱해 올림한다.
    static int PhaseCount(int renderWidth,int outputWidth);
    // 지터 순서의 한 자리에서 옮길 거리다. SDK와 같은 Halton(2, 3) 순서이며 두 축 모두 -0.5 이상 0.5 미만이다. phase는 1부터 센다.
    static std::array<float,2> JitterAt(int phase);
    // device와 같은 그래픽 카드에 DirectX 12 장치와 업스케일러를 만든다. 실패하면 nullptr이며 error에 이유를 적는다.
    static std::unique_ptr<Fsr31Upscaler> Create(ID3D11Device* device,ID3D11DeviceContext* context,const Size& size,std::string& error);
    // GPU 작업이 끝나기를 기다린 뒤 업스케일러와 공유 자원을 해제한다.
    ~Fsr31Upscaler();
    // 장치를 소유하므로 복사 생성을 금지한다.
    Fsr31Upscaler(const Fsr31Upscaler&)=delete;
    // 장치를 소유하므로 복사 대입을 금지한다.
    Fsr31Upscaler& operator=(const Fsr31Upscaler&)=delete;
    const Size& Dimensions() const; // 만들 때 정한 원본과 출력 크기다.
    // 다음 화면의 표본 위치로 넘어가 그 거리(픽셀)를 돌려준다. 원본은 정수 격자의 그림이라 옮기지 않으면 누적할 새 표본이 없어 격자 무늬가 남는다.
    std::array<float,2> NextJitter();
    ID3D11RenderTargetView* ColorTarget() const; // 원본 크기의 색 입력이다. Dispatch 전에 Direct3D 11로 그린다.
    ID3D11ShaderResourceView* Output() const; // 출력 크기의 확대 결과다. Dispatch가 성공한 뒤 Direct3D 11로 읽는다.
    // 색 입력과 inputs로 확대를 실행한다. milliseconds는 이전 화면부터 흐른 시간, reset은 이전 누적을 버릴지다.
    // 실패하면 거짓과 이유를 돌려준다. 그 화면은 FSR 1.0으로 그리면 되고, 이 객체는 버리고 다시 만들어야 한다.
    bool Dispatch(const TemporalUpscaleInputs& inputs,float milliseconds,bool reset,std::string& error);
    void RemoveDeviceForTest(); // 시험 전용: DirectX 12 장치만 잃은 상태로 만들어 복구 경로를 확인한다.
private:
    Fsr31Upscaler();
    struct Impl;
    std::unique_ptr<Impl> impl_; // DirectX 12 자원을 감춘 내부 구현이다.
};
}
