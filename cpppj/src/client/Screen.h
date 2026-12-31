// 원본 Screen.cpp: 팔레트 파일 읽기와 화면 장치(표면·화면 모드·팔레트·잠금·창으로 내보내기).
// 창 모드의 원본8비트 DIB를 유지한다. Windows10/11 호환 전체화면은 원본 DirectDraw와 달리 비율 유지 GDI 출력이다.
// 근거·범위: docs/exe/cpp-screen-reconstruction.md
#pragma once
#include "client/PaletteColors.h"
#include "client/PaletteShade.h"
#include <array>
#include <cstdint>
#include <functional>
#include <memory>
#include <optional>
#include <span>
#include <string>
#include <string_view>
#include <vector>

namespace netstorm::o { class BaseFileSystem; } // 파일 전용 팔레트 입구가 현재 VFS를 빌린다.
// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 PaletteColor, GamePalette, ScreenColor 등 형식이 있다.
namespace netstorm::client {
// 팔레트 색 하나의 RGB 성분이다.
struct PaletteColor { /* red: RGB 색의 빨강 성분(0~255). */ /* green: RGB 색의 초록 성분(0~255). */ /* blue: RGB 색의 파랑 성분(0~255). */ std::uint8_t red{}, green{}, blue{}; };
// 256색 팔레트와 Win32 출력용 색 변환표이다.
class GamePalette {
public:
    // 004a4850 ↔ CD 00424760: 0x308바이트 COL 또는 0x400바이트 BGRX 파일을 읽는다.
    explicit GamePalette(std::span<const std::uint8_t> bytes);
    // 원본 팔레트 번호에 대응하는 RGB 색을 반환한다.
    PaletteColor Color(std::uint8_t index) const;
    // BGRX 파일은 네 번째 바이트를 반환한다. RGB COL은 예약 바이트를 쓰지 않으므로 빈 값을 반환하여 이전 저장값을 보존하게 한다.
    std::optional<std::uint8_t> Reserved(std::uint8_t index) const;
private:
    // colors_: 팔레트 색 또는 색 인덱스 변환 자료.
    std::array<PaletteColor, 256> colors_{};
    std::array<std::uint8_t,256> reserved_{}; // BGRX 파일의 원본 예약 바이트. 색 거리/표시 RGB에는 쓰지 않는다.
    // bgrx_: Win32 출력에 사용할 BGRX 형식 색상 표.
    bool bgrx_{};
};

// 화면 모드 플래그(원본 DAT_005c78d4). 설정 `windowScreenFlags`·`workingFullScreenFlags`의 값이며,
// 모드가 정해지면 `global.dd…` 설정으로도 적힌다.
namespace ScreenMode {
inline constexpr std::uint32_t kFullScreen = 0x01;     // DirectDraw 전체화면(global.ddFullScreen)
inline constexpr std::uint32_t kBackBufferDib = 0x02;  // 그리기 표면이 DIB 섹션(global.ddBackBufferDib)
inline constexpr std::uint32_t kFlipping = 0x04;       // 페이지 플리핑(global.ddFlipping)
inline constexpr std::uint32_t kClouds = 0x08;         // 구름("parallax without clouds" 검사의 짝)
inline constexpr std::uint32_t kParallax = 0x10;       // 구름 시차(global.ddParallax)
inline constexpr std::uint32_t kAnimating = 0x20;      // 구름 움직임
inline constexpr std::uint32_t kSoftwareMouse = 0x40;  // 커서를 직접 그림(global.ddSoftwareMouse)
inline constexpr std::uint32_t kModeSet = 0x80;        // 모드를 정할 때 항상 켜는 비트
// DirectDraw가 없는데 전체화면을 요구하면 원본이 대신 쓰는 값(004a4fe0의 `param_1 = 10`).
inline constexpr std::uint32_t kFallbackWindowed = kBackBufferDib | kClouds;
}
// 원본 FUN_004a13d0 ↔ CD: 화면 모드 조합이 허용되는지. 허용되지 않는 이유마다 원본은 로그를 남긴다.
bool ScreenModeIsLegal(std::uint32_t flags, bool directDrawInstalled);

// Windows RGBQUAD와 같은 순서의 색(파랑·초록·빨강·예약).
struct ScreenColor { /* blue: RGB 색의 파랑 성분(0~255). */ /* green: RGB 색의 초록 성분(0~255). */ /* red: RGB 색의 빨강 성분(0~255). */ /* reserved: 예약영역. */ std::uint8_t blue{}, green{}, red{}, reserved{}; };
// 원본 004a2820 / CD 004246e0: 논리 팔레트(R·G·B·플래그 DWORD 256개)에서 RGB 제곱 거리가 가장 작은 색 번호를 찾는다.
// 사용: byte 범위 RGB의 동률은 먼저 나온 번호를 유지한다. 좌표 차·곱·합은 32비트로 감고, 비교는 signed 거리와 float32 최솟값으로 한다.
// 범위 밖 RGB에서는 저장 반올림으로 정수 거리가 같아도 뒤 번호가 선택될 수 있다. 원본의 비교/저장 순서를 유지한다.
std::uint32_t FindPaletteColor(std::span<const std::uint32_t,256> logical,std::int32_t red,std::int32_t green,std::int32_t blue);
// 화면 좌표의 사각형. right·bottom은 포함하지 않는다(원본 004a1800의 인자).
struct ScreenRect { /* left: 사각형의 왼쪽 경계. */ /* top: 사각형의 위쪽 경계. */ /* right: 사각형의 오른쪽 경계. */ /* bottom: 사각형의 아래쪽 경계. */ int left{}, top{}, right{}, bottom{}; };
// 원본 FUN_00445290: 사각형을 경계 안으로 자른다.
ScreenRect ClipScreenRect(ScreenRect rect, ScreenRect bounds);
// 원본 004a4fe0의 창 위치 계산(설정 `initWindowPos`): 1 왼쪽 위, 2 오른쪽 위, 3 오른쪽 아래, 4 왼쪽 아래, 5 가운데.
// 그 밖의 값이면 지금 위치를 그대로 둔다.
struct ScreenPoint { /* x: X 좌표. */ /* y: Y 좌표. */ int x{}, y{}; };
// Windows10/11 호환 경로의 실제 DIB/비flip 플래그다. 원본 ScreenModeIsLegal 계산은 변경하지 않는다.
std::uint32_t ModernScreenMode(std::uint32_t requested);
// 원본과 다른 호환 출력은4:3·16:9·16:10 등의 논리 비율을 유지하며 남는 영역을 검정으로 둔다.
ScreenRect FitScreenPresentation(int width,int height,int clientWidth,int clientHeight);
// 실제 클라이언트 픽셀을 논리 원본 입력으로 바꾸며 [0,width]/[0,height]를 보존한다.
ScreenPoint MapScreenPresentationPoint(ScreenPoint point,ScreenRect output,int width,int height);
// 같은 전체 표면의 배율/위상으로 dirty 출력 클립만 확장한다.
ScreenRect MapScreenPresentationRect(ScreenRect rect,ScreenRect output,int width,int height);
// 초기 창 위치 설정과 화면·창 크기로 창의 시작 좌표를 정한다.
ScreenPoint InitialWindowPosition(int initWindowPos, int desktopWidth, int desktopHeight,
    int windowWidth, int windowHeight, ScreenPoint current);

// Win32 핸들(HWND·HDC·HMENU 등)을 헤더에서 <windows.h> 없이 넘기기 위한 형식.
using NativeHandle = void*;
class EnhancedAssets;class EnhancedLayer;class EnhancedPicture;class EnhancedResample; // 18차 「향상된 에셋 사용」의 묶음·두 배 표시층·그림·축소기다(client/EnhancedLayer.h).
class MenuTitleLayer; // 메뉴 RGB와 UI 가림의 표시 전용 소유자다.
class TemporalUpscaleInputs; // 16차: FSR 3.1에 줄 움직임·깊이·반응 마스크다(client/TemporalUpscaleInputs.h).
class GpuPresenter; // 7차: 안티앨리어싱/FSR 1.0 후처리용 Direct3D 11 출력기다(client/GpuPresenter.h).
struct IndexedImage; // 표시 전용 커서 그림은 원본 논리 화면과 분리하여 빌린다.

// 원본 표면 객체(0x8c바이트, 생성 004a05a0). 종류 1 = DIB 섹션, 2 = 이미 있는 장치 문맥(창).
// 종류 3·4·5(DirectDraw 주·보조·오프스크린 표면)는 옮기지 않았다.
class ScreenSurface {
public:
    // 화면 표면의 종류로 DIB 섹션과 창 장치 문맥을 구별한다.
    enum class Kind { Dib = 1, DeviceContext = 2 };
    // 원본 FUN_004a05a0. DIB는 referenceDc의 팔레트를 가리키는 8비트 위→아래 DIB 섹션을 만들어 dc에 선택한다.
    ScreenSurface(Kind kind, int width, int height, NativeHandle dc, NativeHandle referenceDc);
    // 원본 FUN_004a0850: 비트맵과 머리 정보를 지운다.
    ~ScreenSurface();
    // 표면의 GDI 자원을 소유하므로 복사 생성을 금지한다.
    ScreenSurface(const ScreenSurface&) = delete;
    // 표면의 GDI 자원을 소유하므로 복사 대입을 금지한다.
    ScreenSurface& operator=(const ScreenSurface&) = delete;
    // 원본 FUN_004a0320: 장치 문맥.
    NativeHandle Dc() const;
    // 원본 FUN_004a08b0 / 004a0950: 픽셀 버퍼(DIB만). 창 표면은 널이다.
    std::uint8_t* Lock();
    // Lock으로 얻은 표면 잠금을 반납한다.
    void Unlock();
    // 원본 FUN_004a0a60의 GDI 경로: source의 [left,right)×[top,bottom)을 (x,y)에 BitBlt 한다.
    void BlitFrom(int x, int y, const ScreenSurface& source, int left, int top, int right, int bottom);
    // 원본 +0x14 폭, +0x10 높이, +0x18 줄 간격(원본은 폭과 같게 둔다).
    int Width() const;
    // 표면의 세로 픽셀 수를 돌려준다.
    int Height() const;
    // 표면 한 줄의 바이트 간격을 돌려준다.
    int Pitch() const;
    const std::uint8_t* Pixels() const; // 호환 전체화면이 잠금 수를 바꾸지 않고 실제 DIB를 출력할 때만 읽는다.
private:
    // kind_: 자료나 동작의 종류를 구별하는 값.
    Kind kind_;
    // width_: 가로 크기.
    // height_: 세로 크기.
    int width_{}, height_{};
    // dc_: GDI 출력에 사용하는 장치 컨텍스트.
    NativeHandle dc_{};
    // bitmap_: GDI 출력에 사용하는 비트맵 핸들.
    NativeHandle bitmap_{};       // +0x84
    // bits_: 비트.
    std::uint8_t* bits_{};        // +0x88
    // locked_: 자원 또는 출력 표면이 잠겨 있는지.
    std::uint8_t* locked_{};      // +0x74
};

// 원본 Screen.cpp의 전역 변수 묶음을 객체 하나로 둔다. 창과 창의 장치 문맥은 ClientMain이 만든다.
class Screen {
    friend class ClientTitleBitmaps; //같은원문전체viewport Present만빌리며새Screen을만들지않는다.
    friend class ClientRendererFrame; //실제 프레임은 현재 flags/논리 크기 저장소를 복사하지 않고 읽는다.
public:
    // 창(DAT_0054dbf4), 창의 장치 문맥(DAT_0054d960), 화면 크기(DAT_00531860·DAT_00531864).
    Screen(NativeHandle window, NativeHandle windowDc, int width, int height,std::uint32_t* paletteLoaded=nullptr); //Client실제DWORD는Screen재생성을넘어유지하며독립화면만local을쓴다.
    // 화면이 만든 창 표면, 장치 문맥, 팔레트를 정리한다.
    ~Screen();
    // 화면 장치를 소유하므로 복사 생성을 금지한다.
    Screen(const Screen&) = delete;
    // 화면 장치를 소유하므로 복사 대입을 금지한다.
    Screen& operator=(const Screen&) = delete;

    // 원본 FUN_004a1270("init screen"): 창 표면, 메모리 장치 문맥, 빈 논리 팔레트를 만든다.
    void Init();
    // 원본 FUN_004a4570("init dib section"): 8비트 DIB 표면을 만들고 그리기 창(VFX window)을 그 버퍼로 맞춘다.
    void InitDibSection();
    // 원본 FUN_004a4fe0: 화면 모드를 정한다. 창 모드면 창 모양·위치를 맞추고 팔레트를 적용한다.
    // windowWidth·windowHeight는 클라이언트 영역이 화면 크기가 되는 창 크기(DAT_00542390·DAT_00542394)다.
    bool SetMode(std::uint32_t flags, int windowWidth, int windowHeight, int initWindowPos);
    ScreenRect PresentationRect() const; // Windows10/11 호환 전체화면(또는 7차 GPU 후처리 창)의 현재 실제 클라이언트 출력 범위다.
    // 7차 안티앨리어싱/FSR 1.0: 후처리 출력을 켜거나 끈다. fsr/antiAliasing 중 하나라도 참이면 Direct3D 11 출력기를 만들어(없으면) 이후 Update가 GDI 대신 이 경로로 표시한다.
    // 둘 다 거짓이면 출력기를 없애 기존 GDI 경로로 돌아간다. 출력기를 만들 수 없으면 거짓을 돌려주고 error에 이유를 적으며 GDI 경로를 유지한다.
    bool SetPostProcess(bool fsr, bool antiAliasing, std::string* error = nullptr);
    void SetPresentSize(int width, int height); // 7차: 창 클라이언트 영역(표시)의 목표 크기다. FSR 해상도에서만 논리 크기와 다르며 0이면 논리 크기를 쓴다. SetMode보다 먼저 호출한다.
    bool PostProcessActive() const; // GPU 후처리 출력기가 켜져 있는지다.
    // 18차 「향상된 에셋 사용」: 두 배 표시층에 묶음을 켜거나 nullptr로 끈다. 논리 화면은 바뀌지 않으며 다음 그리기부터 두 배 그림이 채워지므로 호출자가 전체를 다시 그리게 한다. (2026-12-30 CP1594)
    void UseEnhancedAssets(std::shared_ptr<EnhancedAssets> assets);
    EnhancedLayer& Enhanced(); // 두 배 표시층이다. UseEnhancedAssets로 켠 뒤에만 부른다.
    bool EnhancedEnabled() const; // 두 배 표시층이 켜져 있는지다.
    bool EnhancedOutput() const; // 켜져 있고 실제 출력이 논리 화면보다 커서 두 배 그림으로 표시하는지다.
    void EnhancePicture(EnhancedPicture& picture,int left,int top,int width,int height,ScreenRect drawn); // 잠금 안에서 방금 복사한 RGB 그림의 두 배 그림을 표시한다. width·height는 논리 크기, drawn은 복사한 영역이다.
    void EnhanceBlit(int x,int y,std::span<const std::uint32_t> cells,std::span<const std::int32_t> origin,int sourcePitch,ScreenRect sourceRect); // BlitBuffer로 방금 복사한 구름의 두 배 그림을 표시한다. 인자는 같은 복사의 값이다.
    std::string EnhancedTiming() const; // 두 배 출력의 합성 횟수와 중앙값·95백분위 시간이다. 쓴 적이 없으면 빈 문자열이다.
    // 16차 FSR 3.1(2026-12-31 CP1607). 세 함수는 화면마다 Client가 부르고, 나머지는 옵션 메뉴와 진단이 읽는다.
    void SetTemporalUpscale(bool enabled); // FSR 해상도의 확대를 FSR 3.1로 할지 정한다. 거짓이면 FSR 1.0이다. 바뀌면 현재 화면을 바로 다시 표시한다.
    void SetWorldCamera(int x,int y); // 방금 그린 장면의 월드 카메라 픽셀 좌표다. Update보다 먼저 부른다.
    bool TemporalOutput() const; // 지금 화면을 FSR 3.1로 확대할 차례인지다. 「출력 프레임」 향상과 두 배 그림 출력에서는 이전 화면과 맞춰 볼 수 없어 FSR 1.0을 쓴다.
    bool TemporalSettling() const; // 화면이 멈춘 뒤에도 표본을 더 모아야 하는지다. 참이면 바뀐 곳이 없어도 다시 표시한다.
    bool TemporalShown() const; // 마지막 화면을 실제로 FSR 3.1로 표시했는지다.
    const std::string& TemporalFailure() const; // 이 화면에서 FSR 3.1을 쓸 수 없는 이유다. 문제가 없으면 빈 문자열이다.
    std::string TemporalTiming() const; // FSR 3.1 입력을 만든 횟수와 중앙값·95백분위 시간이다. 쓴 적이 없으면 빈 문자열이다.
    MenuTitleLayer& TitleLayer(); // 현재 화면과 수명이 같은 RGB 계층이다.
    std::vector<std::uint32_t> ColorFrame() const; // 논리 팔레트와 RGB 타이틀을 합친 BGRA를 캡처/출력에 공용으로 쓴다.
    bool ReadPresented(std::vector<std::uint8_t>& bgra, int& width, int& height) const; // 마지막으로 GPU가 표시한 클라이언트 영역 전체(BGRA)다. 후처리가 꺼져 있으면 거짓이다.
    const std::string& PostProcessAdapter() const; // 후처리 출력기가 쓰는 그래픽 장치 이름이다(꺼져 있으면 빈 문자열).
    ScreenPoint ToLogicalPoint(ScreenPoint point) const; // 확대/레터박스를 실제 입력과 일치시킨다.
    void SetActive(bool active); // 활성 전체화면에서만 커서를 출력 안에 두고 다른 앱으로 나가면 반납한다.
    void RelayoutFullscreen(); // 디스플레이/DPI 변경 뒤 같은 모니터를 다시 덮고 입력 제한을 갱신한다.
    // 원본 FUN_004a2640: 팔레트의 [start, start+count)를 colors로 바꾼다. colors가 널이면 저장해 둔 팔레트를 쓴다.
    // apply가 참이면 현재 팔레트에 복사하고 DIB 색 표와 논리 팔레트에 반영한다.
    void SetPalette(unsigned start, unsigned count, ScreenColor* colors, bool apply);
    // 원본 FUN_004a4850: 팔레트 파일의 색을 저장 팔레트에 넣고 적용한다.
    void LoadPalette(const GamePalette& palette,o::OriginalEdition edition=o::OriginalEdition::Patch1078,std::uint32_t clear=0);
    void LoadNativePaletteFile(const o::BaseFileSystem& files,std::string_view name,std::uint32_t clear); //10.78만 현재FILE로 같은saved_를 직접 기록하고 후단 끝에 닫는다.
    const std::uint32_t& PaletteLoaded() const; //00555e08 실제DWORD를 같은Screen수명으로빌린다.
    // 마지막 파일 팔레트로 계산한 원본 기본/표시/날씨 색 표다. SetPalette의 일시 번개/모드 적용으로 다시 계산하지 않는다.
    const PaletteColorTable& Colors() const;
    // 파일 팔레트의 GUI 밝음/어두움 변환표다. 번개의 일시 SetPalette와 화면 모드 적용으로 갱신하지 않는다.
    const GumpShadeMaps& ShadeMaps() const;
    std::span<const std::uint32_t,256> LogicalPalette() const; //원문005c7954의실제현재논리RGBX를최초캡처위치에만빌린다.
    void BindColorSortInput(std::function<std::span<const std::uint32_t,256>()> current); //Client의고정초기입력현재조회기를두Screen수명에같이연결한다.
    void BindColorMaps(std::function<GumpShadeMaps()> current); // 초기캐시 이후 같은 Client9표의 밝음/어두움 행을 매조회에서 사용한다.
    // 현재 논리 팔레트에서 RGB 색을 찾는다. SetPalette(apply=false)로 준비한 논리 팔레트도 검색에 반영한다.
    std::uint32_t FindColor(std::int32_t red,std::int32_t green,std::int32_t blue) const;
    // 현재 논리 팔레트에서 날씨 RGB 네 색을 검색하는 계산 도우미다. 파일 로더의 저장 별칭은 Colors().weather를 쓴다.
    std::array<std::uint32_t,4> WeatherTints() const;
    // 원본 FUN_004a14e0 / 004a1550: 그리기 표면 잠금(중첩 횟수를 센다). 처음 잠글 때만 버퍼를 얻는다.
    std::uint8_t* Lock();
    // 그리기 표면의 중첩 잠금을 한 단계 푼다.
    void Unlock();
    // 원본 FUN_004a1580: 그리기 자르기 영역. right·bottom은 포함하지 않는다.
    void SetClip(int left, int top, int right, int bottom);
    ScreenRect Clip() const; //005c7a44..50의 현재 exclusive clip을 바꾸지 않고 읽는다.
    void BlitBuffer(int x,int y,std::span<const std::uint8_t> source,int sourcePitch,ScreenRect sourceRect); //004a1fe0→004a0c10의 잠근 DIB에 원시 인덱스 사각형을 복사한다.
    // 원본 FUN_004a2060: 잠근 그리기 표면의 사각형을 한 색으로 채운다(현재 자르기 영역으로 자른다).
    void FillRect(ScreenRect rect, std::uint8_t color);
    // 원본 FUN_004a4790: 잠그고 채우고 푼다. 화면 모드가 정해지기 전에는 아무것도 하지 않는다.
    void Clear(ScreenRect rect, std::uint8_t color);
    // 원본 FUN_004a1800의 창 모드 경로: 그리기 표면의 사각형을 창으로 복사한다.
    void Update(ScreenRect rect);
    // 동기식 시작 화면처럼 일반 프레임 끝으로 돌아오기 전에 보여야 하는 완성 DIB를 즉시 출력한다.
    void PresentIndependentFrame();
    // 기본/향상 출력만 바꾼다. 논리 프레임/시계와 기존 설정의 커서 숨김 깊이는 유지한다.
    void SetFrameQuality(bool enhanced);
    // 한 논리 프레임 동안의 부분·팔레트 출력을 모아 완성 화면 한 장으로 준비한다.
    void BeginFrameOutput();
    // 모은 출력으로 표시할 완성 화면을 준비하고 성공 여부를 돌려준다.
    bool PrepareFrameOutput();
    // 준비한 중간/현재 BGRA만 표시한다. 게임 갱신·원본 그리기를 다시 실행하지 않는다.
    void PresentFrameOutput(bool midpoint);
    // 장면/해상도/모드 전환에서 과거 화면과 커서의 보간 이력을 버린다.
    void ResetFrameOutput();
    // 하드웨어 커서의 향상 표시를 논리 버퍼 밖에 합성한다. 그림은 현재 커서 소유자가 유지한다.
    void SetFrameOutputCursor(const IndexedImage* image,ScreenPoint position);
    // 현재 모드 기간의 원본 스냅샷·중간 표시·현재 표시 호출 횟수다. 실제 모니터 표시 횟수와 구별한다.
    std::array<std::uint64_t,3> FrameOutputCounts() const;
    // 원본 FUN_004a40d0: 시스템 커서를 보이거나 숨긴다(숨김 횟수를 센다).
    void ShowCursor(bool show);
    void RestoreMovieCursor(); //004a4fc0의 숨김깊이1→ShowCursor(true)를 같은 실제 Screen에 적용한다.
    bool CursorVisible() const; // 소프트웨어 커서도 현재 원본 숨김 깊이를 따른다.

    // 현재 화면 모드 플래그.
    std::uint32_t Flags() const;
    // 화면의 가로 픽셀 수를 돌려준다.
    int Width() const;
    // 화면의 세로 픽셀 수를 돌려준다.
    int Height() const;
    // 그리기 표면의 줄 간격(DAT_005c78f0).
    int Pitch() const;
    // 현재 자르기 영역(양 끝 포함 — VFX pane 좌표, DAT_005b5de0~ec).
    ScreenRect Pane() const;
    // 현재 팔레트(DAT_0059afe0).
    std::span<const ScreenColor> Palette() const;
    // 창 테두리의 왼쪽·위쪽 두께(DAT_005c7904·DAT_005c7908). 입력 좌표를 화면 좌표로 바꿀 때 쓴다.
    ScreenPoint BorderOffset() const;
    void Flip(); //004a16d0의 실제 bit4 관문을 공유한다. 호환 DIB는 flip을 요청하지 않는다.
    void Scroll(int x,int y,int width,int height,int dx,int dy); //004a1ad0의 DIB 행 이동을 현재 같은 표면에서 수행한다.
    // 창의 장치 문맥.
    NativeHandle WindowDc() const;
private:
    struct FrameOutputState; // 전체 화면 보간과 표시 통계의 소유자는 이 Screen이다.
    std::unique_ptr<FrameOutputState> frameOutput_; // 기본 모드에는 만들지 않는 표시 전용 이력이다.
    void PresentColorFrame(std::span<const std::uint32_t> pixels); // BGRA 보간을 같은 GDI/GPU 출력 비율로 표시한다.
    void PresentColors(std::span<const std::uint32_t> pixels,int sourceWidth,int sourceHeight,bool fsr,const TemporalUpscaleInputs* temporal=nullptr,float milliseconds=0); // temporal을 주면 FSR 3.1로 확대한다. 논리 화면과 크기가 다른 BGRA도 같은 출력 사각형에 표시한다. fsr은 확대·선명도 보정을 거칠지다.
    void ComposeEnhanced(); // 현재 논리 화면과 두 배 층을 합친다.
    void PresentEnhanced(std::span<const std::uint32_t> pixels); // 합친 두 배 그림을 출력 크기에 맞춰 표시한다.
    void ApplyHardwareCursorVisibility(); // 논리 숨김 깊이와 향상 표시 커서에 맞춰 OS 표시 횟수만 조정한다.
    void ApplySavedPalette(o::OriginalEdition edition,std::uint32_t clear); // 값형/실제파일 입구가 같은 clear·Apply·색 표 후단을 공유한다.
    void WaitPaletteVerticalBlank(); //004a1fb0의GDI자연반환과미복원DirectDraw경계를구별한다.
    void RestoreWindowed(); // 원본과 다른 호환 창의 모양/위치/커서 제한을 전환/종료 때 되돌린다.
    void PresentPaletteClear(); //004a46d0의viewport복사전후같은clip을복구한다.
    void FlipPaletteClear(); //004a16d0의bit4관문을보존하며미복원flip은거부한다.
    std::uint32_t localPaletteLoaded_{}; //Client없는독립Screen만쓰는BSS0입력이다.
    std::uint32_t& paletteLoaded_; //실제Client소유00555e08을빌려화면재생성으로초기화하지않는다.
    // window_: 게임 출력이나 장치 협조 수준에 사용하는 Win32 창 핸들.
    NativeHandle window_{};
    // windowDc_: Win32 창으로 그림을 전송할 장치 컨텍스트.
    NativeHandle windowDc_{};
    // width_: 가로 크기.
    // height_: 세로 크기.
    int width_{}, height_{};
    // memoryDc_: 메모리 비트맵을 선택해 그릴 GDI 장치 컨텍스트.
    NativeHandle memoryDc_{};                     // DAT_005c7928
    // palette_: 그림의 색 인덱스를 실제 출력 색으로 바꿀 팔레트.
    NativeHandle palette_{};                      // DAT_005c795c
    // previousPalette_: 이전 팔레트.
    NativeHandle previousPalette_{};              // DAT_005c7960 / DAT_005c7964
    NativeHandle previousMemoryPalette_{};        // 메모리 DC의 이전 팔레트. 교체/종료 전에 복원하여 선택된 GDI 객체의 삭제 실패를 막는다.
    // menu_: 메뉴.
    NativeHandle menu_{};                         // DAT_005c78e8
    // windowSurface_: 원본 표면 객체(0x8c바이트, 생성 004a05a0). 종류 1 = DIB 섹션, 2 = 이미 있는 장치 문맥(창) (std::unique_ptr<ScreenSurface>).
    std::unique_ptr<ScreenSurface> windowSurface_; // DAT_005c792c
    // dibSurface_: 원본 표면 객체(0x8c바이트, 생성 004a05a0). 종류 1 = DIB 섹션, 2 = 이미 있는 장치 문맥(창) (std::unique_ptr<ScreenSurface>).
    std::unique_ptr<ScreenSurface> dibSurface_;    // DAT_005c7930
    // drawSurface_: 원본 표면 객체(0x8c바이트, 생성 004a05a0). 종류 1 = DIB 섹션, 2 = 이미 있는 장치 문맥(창) (ScreenSurface).
    ScreenSurface* drawSurface_{};                 // DAT_005c7948
    // primarySurface_: 원본 표면 객체(0x8c바이트, 생성 004a05a0). 종류 1 = DIB 섹션, 2 = 이미 있는 장치 문맥(창) (ScreenSurface).
    ScreenSurface* primarySurface_{};              // DAT_005c794c
    // current_: 현재 처리 위치 또는 현재 선택 상태.
    std::array<ScreenColor, 256> current_{};       // DAT_0059afe0
    // saved_: 보존한.
    std::array<ScreenColor, 256> saved_{};         // DAT_005acd28
    std::array<std::uint32_t, 256> logical_{};     // DAT_005c7954: PALETTEENTRY(빨강·초록·파랑·플래그) 256개
    PaletteColorTable colors_;                   // 파일 팔레트 로더가 다시 계산하는 원본 기본/표시/날씨 색 표.
    std::function<std::span<const std::uint32_t,256>()> colorSortInput_; //소유자없는독립Screen만기존현재논리입력fallback이다.
    mutable GumpShadeMaps shadeMaps_;            // 돌 배경 명암 표이며 실제Client는 조회 시 같은 현재9표의 두 행을 빌린다.
    std::function<GumpShadeMaps()> currentColorMaps_; // 실제 Client의 장기9표에서 복사하며 독립 Screen은 기존 고정RGB 계산을 유지한다.
    // flags_: 동작을 선택하는 플래그 비트.
    std::uint32_t flags_{};                        // DAT_005c78d4
    // lockDepth_: 중첩된 잠금 요청의 수.
    int lockDepth_{};                              // DAT_005c7920
    // buffer_: 읽기·쓰기·출력에 재사용하는 버퍼.
    std::uint8_t* buffer_{};                       // DAT_0059af88 / DAT_005c78f8
    // clip_: 출력을 제한하는 클리핑 영역 또는 상태.
    ScreenRect clip_{};                            // DAT_005c7a44~50
    // border_: 화면 가장자리의 출력·좌표 보정 정보.
    ScreenPoint border_{};                         // DAT_005c7904, DAT_005c7908
    // position_: 현재 좌표 또는 저장소의 읽기 위치.
    ScreenPoint position_{};                       // DAT_005c78d8, DAT_005c78dc
    // cursorHidden_: Win32 커서 숨김 상태를 복원할 때 사용하는 표식.
    int cursorHidden_{};                           // DAT_005c7a3c
    ScreenRect windowedBounds_{}; // 호환 전체화면 진입 전의 실제 창 위치/크기다.
    std::intptr_t windowedStyle_{}; // 복귀할 원래 창 스타일이며 Win32 포인터 폭을 유지한다.
    bool windowedSaved_{},active_{},cursorClipped_{}; // 저장된 창/활성 상태와 이 Screen이 소유한 커서 제한이다.
    bool PresentThroughGpu(); // 7차: 현재 완성 프레임을 GPU 후처리 출력기로 표시한다. 실패하면 출력기를 끄고 거짓이다.
    std::unique_ptr<MenuTitleLayer> titleLayer_; // 원본 DIB를 변경하지 않는 선택적 RGB 계층이다.
    std::unique_ptr<EnhancedLayer> enhancedLayer_;EnhancedLayer* outerEnhanced_{}; // 18차 두 배 표시층과, 잠그기 전의 바깥 활성 층이다. 처음 켤 때 만든다.
    std::unique_ptr<EnhancedResample> enhancedResample_; // 1920×1080처럼 두 배보다 작은 출력의 축소기다.
    std::vector<std::uint32_t> enhancedColors_,enhancedPrevious_,enhancedMidpoint_; // 두 배 크기의 현재·이전·중간 BGRA다.
    std::vector<float> enhancedMilliseconds_; // 두 배 출력마다 합성에 걸린 시간이다.
    void PresentTemporal(); // 16차: 현재 완성 화면의 FSR 3.1 입력을 만들고 확대해 표시한다.
    void DumpTemporal(std::span<const std::uint32_t> pixels); // 16차: 환경 변수 NETSTORM_TEMPORAL_DUMP의 폴더에 입력의 진단 그림을 남긴다.
    bool RebuildGpu(); // 표시에 실패한 GPU 출력기를 새로 만든다. 만들 수 없거나 실패가 되풀이되면 거짓이며 호출자는 GDI로 돌아간다.
    std::unique_ptr<TemporalUpscaleInputs> temporalInputs_; // 16차: 연속 화면을 맞춰 보는 계산이다. 처음 쓸 때 만든다.
    std::vector<float> temporalMilliseconds_; // 16차: 화면마다 입력을 만든 시간이다.
    std::int64_t temporalStamp_{}; // 16차: 마지막으로 입력을 만든 시각(steady_clock 눈금)이다.
    int worldCameraX_{},worldCameraY_{},temporalSettle_{},temporalDumped_{},gpuRebuilds_{}; // 16차: 그린 장면의 카메라, 정지 뒤 더 모을 화면 수, 진단 화면 수, 출력기를 다시 만든 연속 횟수다.
    int temporalCameraX_{},temporalCameraY_{};std::int64_t temporalUnmatched_{}; // 16차: 진단 그림이 쓰는 직전 카메라와 설명되지 않은 픽셀의 합이다.
    bool temporalUpscale_{}; // 16차: FSR 3.1을 골랐는지다.
    std::unique_ptr<GpuPresenter> gpu_; // 7차: 후처리 출력기이며 꺼져 있으면 비어 있다(기본).
    int presentWidth_{}, presentHeight_{}; // 7차: 창 클라이언트 영역의 목표 크기이며 0이면 논리 크기다.
    bool gpuFsr_{}, gpuAntiAliasing_{}; // 7차: 현재 켠 후처리 종류다.
};
}
