// 원본 Screen.cpp. 원본처럼 Win32 GDI를 직접 부른다(cpppj는 Windows 전용이다).
// 원본: 004a05a0(표면 생성) ↔ CD 00420f10, 004a0850(표면 해제), 004a08b0/004a0950(잠금), 004a0a60(복사) ↔ CD 004213b0,
//       004a1270(화면 초기화), 004a13d0(모드 검사), 004a14e0/004a1550(화면 잠금), 004a1580(자르기), 004a1800(창으로 복사),
//       004a2640(팔레트) ↔ CD 00424500, 004a40d0(커서 표시), 004a4570(DIB 섹션), 004a4fe0(화면 모드) ↔ CD 004220b0,
//       00445290(사각형 자르기).
// 범위: 창 모드(DIB 섹션) 경로와 가장 가까운 색 검색·파일 팔레트의 전체 색 표다. 글꼴·커서는 별도 실제 모듈에 연결했다.
// Windows10/11 호환성: 원본 DirectDraw 전체화면/flip 대신 같은 DIB의 비율 유지 borderless 출력을 사용한다.
#include "client/Screen.h"
#include "client/EnhancedLayer.h" // 18차 「향상된 에셋 사용」의 두 배 표시층과 축소기다.
#include "client/MenuTitleColor.h" // 기본/향상/FSR에 같은 타이틀 RGB를 공급한다.
#include "client/ScreenPresentation.h"
#include "client/FrameInterpolation.h" // 원본 DIB와 분리한 표시 전용 중간 그림을 소유한다.
#include "client/ClientTimeSource.h" // 검사 고정 시각에는 실제 대기를 합성하지 않는다.
#include "client/VFXDraw.h" // 최종 표시용 커서의 색 번호/투명도만 빌린다.
#include "client/Fsr31Upscaler.h" // 16차: 확대 배율의 한계와 정지 화면에서 모을 표본 수다.
#include "client/TemporalUpscaleInputs.h" // 16차: FSR 3.1에 줄 입력을 만든다.
#include "platform/Bitmap.h" // 16차: 진단 그림을 저장한다.
#include "platform/ErrorLog.h" // 출력기를 다시 만든 이유를 남긴다.
#include "client/GpuPresenter.h" // 7차: 선택적 GPU 후처리 출력기다.
#include "client/ScreenPaletteApply.h"
#include "client/PaletteFileRead.h" // 같은 saved_에 현재 파일을 직접 읽고 기존 후단 끝에 닫는다.
#include <algorithm>
#include <bit>
#include <cstdio>
#include <chrono>
#include <cstring>
#include <filesystem>
#include <stdexcept>
#include <utility>
#include <vector>

#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <dwmapi.h>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 Screen 형식이 있다.
namespace netstorm::client {
// 두 배 출력 시간을 잴 때 쓰는 시각이다.
using EnhancedClock=std::chrono::steady_clock;
// Screen의 수명 안에서만 유효한 출력 이력이다. 논리 게임 객체/시계는 보유하지 않는다.
struct Screen::FrameOutputState {
    bool enhanced{},deferred{},prepared{}; // 향상 선택·부분 출력 묶음·완성 화면 준비 상태다.
    bool doubled{}; // 준비한 화면에 「향상된 에셋 사용」의 두 배 그림도 있는지다. 출력 프레임 향상과는 다른 옵션이다. (CP1594)
    FrameInterpolation frames; // 원본 두 시각과 그 사이의 표시 전용 BGRA다.
    const IndexedImage* cursor{}; // 현재 Cursor 소유자의 표시용 그림이다. 다음 Prepare 전에 다시 지정한다.
    ScreenPoint cursorPosition{}; // 커서 핫스폿을 뺀 논리 화면 위치다.
    std::array<std::uint64_t,3> counts{}; // 원본 준비·중간 표시·현재 표시의 호출 횟수다.
    std::chrono::steady_clock::time_point immediateSource{}; // 루프 밖 타이틀/팔레트 출력의 직전 실제 시각이다.
};
// 이 파일 안에서만 쓰는 도우미다: DibHeader.
namespace {
// 원본 표면의 복사 방식 기본값(+0x7c = 0xcc0020, SRCCOPY).
constexpr DWORD kCopyRasterOperation = SRCCOPY;
// 원본이 만드는 DIB 머리 정보: BITMAPINFOHEADER + 16비트 팔레트 번호 256개(DIB_PAL_COLORS).
struct DibHeader {
    // header: Win32 비트맵의 크기·형식을 지정하는 헤더.
    BITMAPINFOHEADER header;
    // paletteIndex: 팔레트 인덱스.
    WORD paletteIndex[256];
};
// 논리 팔레트 항목의 플래그(원본이 쓰는 4 = PC_NOCOLLAPSE).
constexpr BYTE kPaletteEntryFlags = PC_NOCOLLAPSE;
// 원본 LOGPALETTE의 버전(0x300)과 항목 수.
constexpr WORD kLogicalPaletteVersion = 0x300;
constexpr WORD kPaletteSize = 0x100;
// 색 검색의 초기 거리 상한이다(00509ce0 / CD 004246e3의 float32 0x4b189680). 모두 이 이상이면 0번을 반환한다.
constexpr float kInitialColorDistance=10000000.0f;
// 파일 팔레트 적용 뒤 채우는 원소별 RGB 색이다. 바람=노랑, 비=파랑, 천둥=빨강, 해=갈색 순서다.
// 원본: 004a4850의 DAT_005b5da8..005b5db4 / CD DAT_00549b40..00549b4c 대입.
constexpr std::array<std::array<std::int32_t,3>,4> kWeatherRgb{{{255,255,22},{22,22,255},{255,22,22},{181,140,111}}};

// 원본 FUN_00445290의 좌표 하나: 값을 [low, high] 안으로 넣는다.
int Clamp(int value, int low, int high) {
    const int limited = std::min(value, high);
    return low > limited ? low : limited;
}
}

// 원본 팔레트 로더는 COL 헤더 내용보다 파일 크기로 포맷을 결정한다.
// COL은 RGB 순서이고 1024바이트 파일은 Windows RGBQUAD의 BGRX 순서다.
GamePalette::GamePalette(std::span<const std::uint8_t> bytes) {
    if (bytes.size() != 0x308 && bytes.size() != 0x400) throw std::runtime_error("Unsupported game palette size");
    bgrx_=bytes.size()==0x400;
    // 256개의 원본 색 번호를 변경하지 않고 변환한다.
    for (std::size_t i = 0; i < colors_.size(); ++i) {
        if (bytes.size() == 0x308) colors_[i] = {bytes[8+i*3], bytes[9+i*3], bytes[10+i*3]};
        else { colors_[i] = {bytes[i*4+2], bytes[i*4+1], bytes[i*4]};reserved_[i]=bytes[i*4+3]; }
    }
}
// 팔레트 내부에는 투명 색을 강제로 지정하지 않는다.
PaletteColor GamePalette::Color(std::uint8_t index) const { return colors_[index]; }
// RGB COL은 원본이 세 채널만 읽으므로 기존 저장 팔레트의 예약 바이트를 유지한다.
std::optional<std::uint8_t> GamePalette::Reserved(std::uint8_t index) const { return bgrx_ ? std::optional{reserved_[index]} : std::nullopt; }

// 실제 x87는 새 정수 거리를 반올림하기 전에 이전 float32 최솟값과 비교한다. 먼저 float로 바꾸면 큰 거리의 동률 처리에서 달라진다.
std::uint32_t FindPaletteColor(std::span<const std::uint32_t,256> logical,std::int32_t red,std::int32_t green,std::int32_t blue) {
    float best=kInitialColorDistance;
    std::uint32_t chosen=0;
    // 256색을 번호 순으로 검색한다. 플래그 바이트는 색 거리에 쓰지 않는다.
    for (std::size_t i=0;i<logical.size();++i) {
        const auto color=logical[i];
        const std::uint32_t dr=(color&255U)-static_cast<std::uint32_t>(red);
        const std::uint32_t dg=((color>>8)&255U)-static_cast<std::uint32_t>(green);
        const std::uint32_t db=((color>>16)&255U)-static_cast<std::uint32_t>(blue);
        const auto distance=std::bit_cast<std::int32_t>(dr*dr+dg*dg+db*db);
        if (static_cast<double>(distance)<static_cast<double>(best)) {
            best=static_cast<float>(distance);chosen=static_cast<std::uint32_t>(i);
        }
    }
    return chosen;
}

// 원본 004a13d0. 원본은 맞지 않는 조건마다 "Illegal screen mode: …" 로그를 남기고 개수를 센다.
bool ScreenModeIsLegal(std::uint32_t flags, bool directDrawInstalled) {
    int problems = 0;
    if (!directDrawInstalled && (flags & ScreenMode::kFullScreen) != 0) ++problems;                        // 설치되지 않은 DirectDraw를 요청
    if ((flags & ScreenMode::kFlipping) != 0 && (flags & ScreenMode::kFullScreen) == 0) ++problems;       // DirectDraw 없이 플리핑
    if ((flags & ScreenMode::kParallax) != 0 && (flags & ScreenMode::kClouds) == 0) ++problems;           // 구름 없이 시차 효과
    if ((flags & ScreenMode::kAnimating) != 0 && (flags & ScreenMode::kClouds) == 0) ++problems;          // 구름 없이 애니메이션
    if ((flags & (ScreenMode::kFullScreen | ScreenMode::kBackBufferDib)) == 0) ++problems;                // DirectDraw도 DIB도 없음
    return problems == 0;
}
// 네 좌표를 각각 경계 안으로 넣는다.
ScreenRect ClipScreenRect(ScreenRect rect, ScreenRect bounds) {
    return {Clamp(rect.left, bounds.left, bounds.right), Clamp(rect.top, bounds.top, bounds.bottom),
            Clamp(rect.right, bounds.left, bounds.right), Clamp(rect.bottom, bounds.top, bounds.bottom)};
}
// 원본의 switch(DAT_0054db40) 그대로다.
ScreenPoint InitialWindowPosition(int initWindowPos, int desktopWidth, int desktopHeight,
    int windowWidth, int windowHeight, ScreenPoint current) {
    switch (initWindowPos) {
    case 1: return {0, 0};
    case 2: return {desktopWidth - windowWidth, 0};
    case 3: return {desktopWidth - windowWidth, desktopHeight - windowHeight};
    case 4: return {0, desktopHeight - windowHeight};
    case 5: return {(desktopWidth - windowWidth) / 2, (desktopHeight - windowHeight) / 2};
    default: return current;
    }
}

// 원본 004a05a0의 종류 1·2.
ScreenSurface::ScreenSurface(Kind kind, int width, int height, NativeHandle dc, NativeHandle referenceDc)
    : kind_(kind), width_(width), height_(height), dc_(dc) {
    if (kind_ != Kind::Dib) return;
    DibHeader info{};
    info.header.biSize = sizeof(BITMAPINFOHEADER);
    info.header.biWidth = width;
    info.header.biHeight = -height; // 위에서 아래로.
    info.header.biPlanes = 1;
    info.header.biBitCount = 8;
    info.header.biClrUsed = kPaletteSize;
    info.header.biClrImportant = kPaletteSize;
    // 색 표는 장치 문맥의 논리 팔레트 번호 0~255다.
    for (WORD i = 0; i < kPaletteSize; ++i) info.paletteIndex[i] = i;
    void* bits = nullptr;
    bitmap_ = CreateDIBSection(static_cast<HDC>(referenceDc), reinterpret_cast<BITMAPINFO*>(&info), DIB_PAL_COLORS, &bits, nullptr, 0);
    bits_ = static_cast<std::uint8_t*>(bits);
    if (!bits_) throw std::runtime_error("dibBuffer"); // 원본 assert.
    // 원본 폭=간격 가정과 달리 Windows10/11의1366폭 등도 실제4BYTE DIB 행 정렬을 사용한다.
    std::fill_n(bits_, static_cast<std::size_t>(Pitch()) * static_cast<std::size_t>(height), std::uint8_t{0});
    if (dc_) SelectObject(static_cast<HDC>(dc_), static_cast<HBITMAP>(bitmap_));
}
// 원본은 비트맵을 지우고 머리 정보 메모리를 푼다(여기서는 머리 정보를 따로 잡아 두지 않는다).
ScreenSurface::~ScreenSurface() {
    if (bitmap_) DeleteObject(static_cast<HBITMAP>(bitmap_));
}
// GDI 표면은 가진 장치 문맥을 그대로 돌려준다.
NativeHandle ScreenSurface::Dc() const { return dc_; }
// DIB는 버퍼를, 창 표면은 널을 돌려준다.
std::uint8_t* ScreenSurface::Lock() {
    locked_ = kind_ == Kind::Dib ? bits_ : nullptr;
    return locked_;
}
// GDI 표면은 풀 것이 없다.
void ScreenSurface::Unlock() { locked_ = nullptr; }
// 폭 = right - left, 높이 = bottom - top.
void ScreenSurface::BlitFrom(int x, int y, const ScreenSurface& source, int left, int top, int right, int bottom) {
    BitBlt(static_cast<HDC>(Dc()), x, y, right - left, bottom - top, static_cast<HDC>(source.Dc()), left, top, kCopyRasterOperation);
}
// 표면의 폭.
int ScreenSurface::Width() const { return width_; }
// 표면의 높이.
int ScreenSurface::Height() const { return height_; }
// 원본4:3 폭에서는 같지만 Windows10/11 호환 와이드 DIB의 실제 줄 간격은 DWORD 정렬이다.
int ScreenSurface::Pitch() const { return kind_==Kind::Dib ? (width_+3)&~3 : width_; }
// 호환 확대 출력은 같은8비트 DIB를 읽고 중첩 잠금/표면 수명을 바꾸지 않는다.
const std::uint8_t* ScreenSurface::Pixels() const { return bits_; }

// 창과 크기만 받아 둔다. 표면은 Init·InitDibSection에서 만든다.
Screen::Screen(NativeHandle window, NativeHandle windowDc, int width, int height,std::uint32_t* paletteLoaded)
    : paletteLoaded_(paletteLoaded?*paletteLoaded:localPaletteLoaded_),window_(window), windowDc_(windowDc), width_(width), height_(height) {}
// 표면을 먼저 없애고 GDI 객체를 푼다.
Screen::~Screen() {
    frameOutput_.reset(); // 향상 커서의 OS 숨김을 종료 복원 뒤에 남기지 않는다.
    flags_&=~ScreenMode::kFullScreen;RestoreWindowed(); // 원본과 다른 borderless 자원/커서 제한을 장치 반납 전에 복원한다.
    flags_&=~ScreenMode::kSoftwareMouse;cursorHidden_=1;ShowCursor(true); // 호환 전체화면 종료 때 하드웨어 커서 표시도 반납한다.
    dibSurface_.reset();
    windowSurface_.reset();
    if (palette_) {
        if (previousPalette_) SelectPalette(static_cast<HDC>(windowDc_), static_cast<HPALETTE>(previousPalette_), FALSE);
        // GDI는 다른 DC에 선택된 팔레트도 삭제하지 못한다. 메모리 DC의 선택도 먼저 되돌린다.
        if (previousMemoryPalette_) SelectPalette(static_cast<HDC>(memoryDc_),static_cast<HPALETTE>(previousMemoryPalette_),FALSE);
        DeleteObject(static_cast<HPALETTE>(palette_));
    }
    if (memoryDc_) DeleteDC(static_cast<HDC>(memoryDc_));
}
// 원본004a1270의 DIB 장치다. Windows10/11 호환 전체화면은 ddraw.dll/독점 디스플레이 모드를 요구하지 않는다.
void Screen::Init() {
    windowSurface_ = std::make_unique<ScreenSurface>(ScreenSurface::Kind::DeviceContext, width_, height_, windowDc_, nullptr);
    memoryDc_ = CreateCompatibleDC(static_cast<HDC>(windowDc_));
    logical_.fill(0);
    // Win32 팔레트를 만들 때 전달하는 버전·색 개수·색 항목의 가변 길이 자료다.
    struct { /* version: 버전. */ WORD version; /* count: 현재 항목 또는 실행 횟수. */ WORD count; /* entries: 현재 등록하거나 읽은 항목 목록. */ PALETTEENTRY entries[256]; } logical{};
    logical.version = kLogicalPaletteVersion;
    logical.count = kPaletteSize;
    palette_ = CreatePalette(reinterpret_cast<LOGPALETTE*>(&logical));
    previousPalette_ = SelectPalette(static_cast<HDC>(windowDc_), static_cast<HPALETTE>(palette_), FALSE);
    previousMemoryPalette_=SelectPalette(static_cast<HDC>(memoryDc_),static_cast<HPALETTE>(palette_),FALSE);
}
// 원본 004a4570.
void Screen::InitDibSection() {
    dibSurface_ = std::make_unique<ScreenSurface>(ScreenSurface::Kind::Dib, width_, height_, memoryDc_, windowDc_);
    flags_ = 0;
    buffer_ = dibSurface_->Lock();
    clip_ = {};
    menu_ = GetMenu(static_cast<HWND>(window_));
}
// 원본 004a4fe0의 창 모드 경로.
bool Screen::SetMode(std::uint32_t flags, int windowWidth, int windowHeight, int initWindowPos) {
    ResetFrameOutput(); // 이전 모드 화면과 새 장면을 보간하지 않는다.
    flags=ModernScreenMode(flags); // 원본과 다른 Windows10/11의 실제 DIB/비flip 모드로 정규화한다.
    lockDepth_ = 0;
    if (flags == flags_) return true;
    if (!ScreenModeIsLegal(flags,true) || !dibSurface_) return false;
    const bool wasFull=(flags_&ScreenMode::kFullScreen)!=0,wasSet=(flags_&ScreenMode::kModeSet)!=0;
    const HWND window=static_cast<HWND>(window_);if (!IsWindow(window)) return false;
    ShowCursor(false);
    saved_ = current_;
    drawSurface_=dibSurface_.get();primarySurface_=windowSurface_.get();flags_=flags;
    if (flags&ScreenMode::kFullScreen) {
        if (!wasFull) {
            RECT bounds{};GetWindowRect(window,&bounds);windowedStyle_=GetWindowLongPtrA(window,GWL_STYLE)&~(WS_MINIMIZE|WS_MAXIMIZE);
            if (wasSet) windowedBounds_={bounds.left,bounds.top,bounds.right,bounds.bottom};
            else { const auto initial=InitialWindowPosition(initWindowPos,GetSystemMetrics(SM_CXSCREEN),GetSystemMetrics(SM_CYSCREEN),windowWidth,windowHeight,position_);windowedBounds_={initial.x,initial.y,initial.x+windowWidth,initial.y+windowHeight}; }
            windowedSaved_=true;
        }
        // 원본 독점8비트 DirectDraw와 달리 현재 모니터의 데스크톱 모드/색 깊이를 그대로 유지한다.
        SetWindowLongPtrA(window,GWL_STYLE,WS_POPUP);SetMenu(window,nullptr);border_={};ShowWindow(window,SW_SHOWNORMAL);RelayoutFullscreen();
    } else if (wasFull && windowedSaved_) RestoreWindowed();
    else {
    LONG style = WS_OVERLAPPEDWINDOW;
    const int targetWidth = presentWidth_ > 0 ? presentWidth_ : width_, targetHeight = presentHeight_ > 0 ? presentHeight_ : height_; // 7차: 창 클라이언트 영역의 목표 크기다(논리 크기와 같으면 기존 동작이다).
    bool borderless = false;
    if (GetSystemMetrics(SM_CXSCREEN) == targetWidth && GetSystemMetrics(SM_CYSCREEN) == targetHeight) {
        // 바탕 화면이 게임 화면과 같은 크기면 테두리 없는 창으로 화면을 덮는다.
        style = static_cast<LONG>(WS_POPUP);
        border_ = {0, 0};
        borderless = true;
    } else {
        border_.x = GetSystemMetrics(SM_CXFRAME);
        border_.y = GetSystemMetrics(SM_CYCAPTION) + GetSystemMetrics(SM_CYFRAME) + (menu_ ? GetSystemMetrics(SM_CYMENU) : 0);
    }
    SetWindowLongPtrA(window, GWL_STYLE, style);
    SetMenu(window, static_cast<HMENU>(menu_));
    position_ = InitialWindowPosition(initWindowPos, GetSystemMetrics(SM_CXSCREEN), GetSystemMetrics(SM_CYSCREEN),
        windowWidth, windowHeight, position_);
    ShowWindow(window,SW_SHOWNORMAL);
    SetWindowPos(window,HWND_NOTOPMOST,position_.x,position_.y,borderless && presentWidth_>0 ? targetWidth : windowWidth,borderless && presentHeight_>0 ? targetHeight : windowHeight,SWP_FRAMECHANGED); // 7차: 표시 크기를 아는 테두리 없는 창은 프레임 두께를 더하지 않고 표시 크기 그대로 만든다(알 수 없으면 기존 크기).
    }
    UpdateWindow(window);
    SetPalette(0, kPaletteSize, nullptr, true);
    cursorHidden_ = 1;
    ShowCursor(true);
    if (!drawSurface_) throw std::runtime_error("drawSurf"); // 원본 assert.
    ShowCursor(true);
    SetActive(GetForegroundWindow()==window);
    return true;
}
// 원본과 다른 호환 전체화면이 소유한 제한/창 스타일만 반납한다.
void Screen::RestoreWindowed() {
    if (cursorClipped_) { ClipCursor(nullptr);cursorClipped_=false; }
    const HWND window=static_cast<HWND>(window_);if (!windowedSaved_ || !IsWindow(window)) return;
    SetWindowLongPtrA(window,GWL_STYLE,windowedStyle_);SetMenu(window,static_cast<HMENU>(menu_));
    SetWindowPos(window,HWND_NOTOPMOST,windowedBounds_.left,windowedBounds_.top,windowedBounds_.right-windowedBounds_.left,windowedBounds_.bottom-windowedBounds_.top,SWP_FRAMECHANGED|SWP_NOACTIVATE);
    windowedSaved_=false;RECT bounds{};POINT origin{};GetWindowRect(window,&bounds);ClientToScreen(window,&origin);border_={origin.x-bounds.left,origin.y-bounds.top};
}
// 크기는 디스플레이/DPI/활성 변경 뒤에도 현재 Win32 클라이언트 영역에서 읽는다.
ScreenRect Screen::PresentationRect() const {
    if (!(flags_&ScreenMode::kFullScreen) && !gpu_) return {0,0,width_,height_};RECT client{};GetClientRect(static_cast<HWND>(window_),&client); // 7차: GPU 후처리 창은 클라이언트 크기가 논리 크기와 다를 수 있어 전체화면처럼 비율대로 맞춘다.
    if (client.right<=0 || client.bottom<=0) return {0,0,width_,height_};return FitScreenPresentation(width_,height_,client.right,client.bottom);
}
// 창 모드의 기존1:1 입력을 유지하며 호환 전체화면만 배율을 되돌린다.
ScreenPoint Screen::ToLogicalPoint(ScreenPoint point) const { return (flags_&ScreenMode::kFullScreen) || gpu_ ? MapScreenPresentationPoint(point,PresentationRect(),width_,height_) : point; } // 7차: GPU 후처리 창도 배율을 되돌린다.
// Win32 커서는 공유 자원이므로 다른 앱으로 전환하기 전에 반드시 제한을 해제한다.
void Screen::SetActive(bool active) {
    active_=active;const HWND window=static_cast<HWND>(window_);
    if (active_ && (flags_&ScreenMode::kFullScreen) && IsWindowVisible(window) && !IsIconic(window)) {
        const auto output=PresentationRect();POINT first{output.left,output.top},last{output.right,output.bottom};ClientToScreen(window,&first);ClientToScreen(window,&last);const RECT clip{first.x,first.y,last.x,last.y};cursorClipped_=ClipCursor(&clip)!=FALSE;
    } else if (cursorClipped_) { ClipCursor(nullptr);cursorClipped_=false; }
}
// 원본 디스플레이 모드 변경과 달리 현재 모니터 전체를 덮고 논리 화면은 다시 만들지 않는다.
void Screen::RelayoutFullscreen() {
    if (!(flags_&ScreenMode::kFullScreen)) return;const HWND window=static_cast<HWND>(window_);MONITORINFO monitor{sizeof(MONITORINFO)};
    if (!GetMonitorInfoA(MonitorFromWindow(window,MONITOR_DEFAULTTONEAREST),&monitor)) throw std::runtime_error("전체화면 모니터 조회 실패");
    SetWindowPos(window,HWND_TOP,monitor.rcMonitor.left,monitor.rcMonitor.top,monitor.rcMonitor.right-monitor.rcMonitor.left,monitor.rcMonitor.bottom-monitor.rcMonitor.top,SWP_FRAMECHANGED|SWP_NOACTIVATE);SetActive(active_);
}
// 원본 004a2640.
void Screen::SetPalette(unsigned start, unsigned count, ScreenColor* colors, bool apply) {
    if (!colors) colors = saved_.data();
    const unsigned end = start + count;
    // 논리 팔레트 항목: 빨강·초록·파랑·플래그 순서.
    for (unsigned i = start; i < end && i < kPaletteSize; ++i) {
        const auto& color = colors[i - start];
        logical_[i] = static_cast<std::uint32_t>(color.red) | (static_cast<std::uint32_t>(color.green) << 8)
            | (static_cast<std::uint32_t>(color.blue) << 16) | (static_cast<std::uint32_t>(kPaletteEntryFlags) << 24);
    }
    // 0번은 검정, 255번은 흰색으로 고정한다(플래그 없음).
    logical_[0] = 0;
    logical_[255] = 0x00ffffff;
    if (start == 0) colors[0] = {};
    // 원본은 colors[255]에 쓴다(start가 0이라고 가정한 코드). 부분 배열을 넘겨도 범위를 넘지 않게 끝 항목에 쓴다.
    if (end == kPaletteSize) colors[kPaletteSize - 1 - start] = {0xff, 0xff, 0xff, 0};
    if (!apply) return;
    if (count == 0) { start = 0; count = kPaletteSize; }
    // 현재 팔레트에 복사한다.
    for (unsigned i = 0; i < count && start + i < kPaletteSize; ++i) current_[start + i] = colors[i];
    // 창 모드: DIB 색 표를 바꾸고 논리 팔레트를 새로 만들어 두 장치 문맥에 고른다.
    SetDIBColorTable(static_cast<HDC>(memoryDc_), start, count, reinterpret_cast<const RGBQUAD*>(colors));
    const HDC windowDc = static_cast<HDC>(windowDc_);
    if (palette_) {
        SelectPalette(windowDc, static_cast<HPALETTE>(previousPalette_), FALSE);
        // 반복 날씨/모드 전환마다 이전 팔레트가 남지 않도록 두 DC 모두에서 선택을 해제한다.
        if (previousMemoryPalette_) SelectPalette(static_cast<HDC>(memoryDc_),static_cast<HPALETTE>(previousMemoryPalette_),FALSE);
        DeleteObject(static_cast<HPALETTE>(palette_));
    }
    // Win32 팔레트를 만들 때 전달하는 버전·색 개수·색 항목의 가변 길이 자료다.
    struct { /* version: 버전. */ WORD version; /* count: 현재 항목 또는 실행 횟수. */ WORD count; /* entries: 현재 등록하거나 읽은 항목 목록. */ PALETTEENTRY entries[256]; } logical{};
    logical.version = kLogicalPaletteVersion;
    logical.count = kPaletteSize;
    // 항목은 메모리 배치가 PALETTEENTRY와 같다.
    for (unsigned i = 0; i < kPaletteSize; ++i) {
        logical.entries[i] = {static_cast<BYTE>(logical_[i]), static_cast<BYTE>(logical_[i] >> 8),
                              static_cast<BYTE>(logical_[i] >> 16), static_cast<BYTE>(logical_[i] >> 24)};
    }
    palette_ = CreatePalette(reinterpret_cast<LOGPALETTE*>(&logical));
    previousPalette_ = SelectPalette(windowDc, static_cast<HPALETTE>(palette_), FALSE);
    SelectPalette(static_cast<HDC>(memoryDc_), static_cast<HPALETTE>(palette_), FALSE);
    RealizePalette(windowDc);
    // 원본8비트 독점 팔레트와 달리 현대 데스크톱은 이미 출력한 RGB 픽셀도 다시 칠해야 번개/날씨가 전체에 적용된다.
    if ((flags_&ScreenMode::kFullScreen) && drawSurface_) Update({0,0,width_,height_});
}
// 원본 004a4850: 파일의 256색을 저장 팔레트(DAT_005acd28)에 RGBQUAD 순서로 읽고 FUN_004a2640(0, 256, 0, 1)로 적용한다.
// clear비영은현재GDI의실제지우기/viewport복사를팔레트적용전에실행한다.기존호출의default0은그대로다.
void Screen::LoadPalette(const GamePalette& palette,o::OriginalEdition edition,std::uint32_t clear) {
    // 색 번호를 그대로 유지한다.
    for (std::size_t i = 0; i < saved_.size(); ++i) {
        const auto color = palette.Color(static_cast<std::uint8_t>(i));
        const auto reserved=palette.Reserved(static_cast<std::uint8_t>(i)).value_or(saved_[i].reserved);
        saved_[i] = {color.blue, color.green, color.red, reserved};
    }
    ApplySavedPalette(edition,clear);
}
// 같은 저장 팔레트에 직접 쓴 뒤 기존 적용·색 표 후단을 File보다 먼저 완료한다.
void Screen::LoadNativePaletteFile(const o::BaseFileSystem& files,std::string_view name,std::uint32_t clear) {
    static_assert(sizeof(ScreenColor)==4); // 원문의 BGRX256칸과 현재 저장소의 실제 폭을 확인한다.
    const std::span<std::uint8_t,1024> saved(reinterpret_cast<std::uint8_t*>(saved_.data()),1024);
    ReadNativePaletteFile(files,name,saved,[this,clear] { ApplySavedPalette(o::OriginalEdition::Patch1078,clear); });
}
// 값형/CD와 현재 FILE 입구는 기존의 같은 Screen 효과·색 소비 순서를 공유한다.
void Screen::ApplySavedPalette(o::OriginalEdition edition,std::uint32_t clear) {
    const ScreenPaletteApplyHooks devices{
        [this] { Lock(); }, //같은현재깊이/표면을사용한다.
        [this] { if ((flags_&ScreenMode::kModeSet)==0) throw std::logic_error("팔레트전환Surface.fillBlt미복원");FillRect({0,0,width_,height_},0); }, //bit80없으면원문별도fillBlt경계를빈성공으로가장하지않는다.
        [this] { Unlock(); }, //중단시이전부분효과를되돌리지않는다.
        [this] { WaitPaletteVerticalBlank(); }, //GDI자연관문뒤에만표시로간다.
        [this] { PresentPaletteClear(); }, //이전clip을viewport복사뒤복구한다.
        [this] { FlipPaletteClear(); } //bit4가없을때만자연생략한다.
    }; //원문loaded1과clear관문뒤의실제필수장치묶음이다.
    ApplyScreenPaletteClear(clear,flags_,paletteLoaded_,devices);
    SetPalette(0, kPaletteSize, nullptr, true);
    colors_=BuildPaletteColorTable(logical_,edition);
    shadeMaps_=currentColorMaps_ ? currentColorMaps_():BuildGumpShadeMaps(colorSortInput_ ? colorSortInput_() : std::span<const std::uint32_t,256>(logical_));
}
// 원본과 다른 Windows10/11 DIB 전체화면은 독점 DirectDraw vblank 대신 현재 GDI/데스크톱 합성을 동기화한다.
void Screen::WaitPaletteVerticalBlank() {
    if ((flags_&ScreenMode::kFullScreen)!=0) { GdiFlush();DwmFlush(); }
}
// 현재구현의viewport는SetMode에서정한0,0,width,height이다.004a46d0은Update가바꾼clip을복구한다.
void Screen::PresentPaletteClear() {
    const auto previous=clip_; //실제현재clip을Update앞에캡처한다.
    Update({0,0,width_,height_});
    clip_=previous;
}
// 원문004a16d0은bit4가0이면자연반환한다.현재GDI의합법모드는이관문을그대로지나간다.
void Screen::FlipPaletteClear() {
    if ((flags_&ScreenMode::kFlipping)!=0) throw std::logic_error("팔레트전환DirectDraw flip장치미복원");
}
// Windows10/11 호환 모드는 원본 독점 DirectDraw flip 대신 DIB를 사용하므로 bit4의 자연 반환을 공유한다.
void Screen::Flip() { FlipPaletteClear(); }
// 원본 DIB 복사를 그대로 사용한다. 호환 전체화면의 실제 창 확대 출력은 다음 Present에서 같은 완성 프레임을 내보낸다.
void Screen::Scroll(int x,int y,int width,int height,int dx,int dy) {
    if (!(flags_&ScreenMode::kBackBufferDib)) throw std::logic_error("화면 이동의 현재 DIB 장치 필요");
    if (!dx && !dy) return;auto* pixels=Lock();
    try { ScrollScreenPixels(std::span<std::uint8_t>(pixels,static_cast<std::size_t>(Pitch())*height_),Pitch(),width_,height_,x,y,width,height,dx,dy);if (EnhancedEnabled()) enhancedLayer_->Scroll(width_,height_,x,y,width,height,dx,dy); }catch (...) { Unlock();throw; }
    Unlock();
}
// 실제paletteLoaded의참조를돌려주며별도bool사본을만들지않는다.
const std::uint32_t& Screen::PaletteLoaded() const { return paletteLoaded_; }
// 원본처럼 파일 읽기가 끝난 뒤 계산된 표를 보존한다. 번개의 부분 적용/복구는 표를 다시 만들지 않는다.
const PaletteColorTable& Screen::Colors() const { return colors_; }
// GUI 어댑터는 마지막 파일에서 만든 표를 참조한다. 원본 paletteDirty 소비 수명은 후속 복원 대상이다.
const GumpShadeMaps& Screen::ShadeMaps() const { if (currentColorMaps_) shadeMaps_=currentColorMaps_();return shadeMaps_; } // 팔레트적용뒤43c010이바꾼현재표도같은Draw에반영한다.
void Screen::BindColorMaps(std::function<GumpShadeMaps()> current) { if (!current) throw std::invalid_argument("Screen 현재9색표 조회기 누락");currentColorMaps_=std::move(current);shadeMaps_=currentColorMaps_(); } // 실제캐시준비뒤와해상도재생성뒤에같은소유자를연결한다.
std::span<const std::uint32_t,256> Screen::LogicalPalette() const { return logical_; } //논리팔레트를현재화면RGB사본으로바꾸지않는다.
void Screen::BindColorSortInput(std::function<std::span<const std::uint32_t,256>()> current) { if (!current) throw std::invalid_argument("Screen 고정ColorSort 입력조회기누락");colorSortInput_=std::move(current); }
// apply와 무관하게 논리 팔레트가 색 검색의 원본이다.
std::uint32_t Screen::FindColor(std::int32_t red,std::int32_t green,std::int32_t blue) const {
    return FindPaletteColor(logical_,red,green,blue);
}
// 팔레트 로더의 노랑·파랑·빨강·갈색 대입 순서다. tint 자체는 장면 음악 감독이 원본 순서로 변경한다.
std::array<std::uint32_t,4> Screen::WeatherTints() const {
    std::array<std::uint32_t,4> result{};
    // 각 원소의 RGB에 가장 가까운 현재 팔레트 번호를 기록한다.
    for (std::size_t i=0;i<result.size();++i) result[i]=FindColor(kWeatherRgb[i][0],kWeatherRgb[i][1],kWeatherRgb[i][2]);
    return result;
}
// 처음 잠글 때만 그리기 표면에서 버퍼를 얻는다.
std::uint8_t* Screen::Lock() {
    if (lockDepth_++ == 0) {
        if (!drawSurface_) throw std::runtime_error("drawSurf"); // 원본 assert.
        buffer_ = drawSurface_->Lock();
        if (enhancedLayer_) outerEnhanced_ = enhancedLayer_->Enter({buffer_, static_cast<std::size_t>(Pitch()) * height_}, Pitch(), height_); // 잠근 동안만 두 배 층에 같은 그리기를 알린다. (CP1594)
    }
    return buffer_;
}
// 마지막 잠금이 풀릴 때 표면을 푼다.
void Screen::Unlock() {
    if (--lockDepth_ == 0) {
        if (enhancedLayer_) { EnhancedLayer::Exit(outerEnhanced_); outerEnhanced_ = nullptr; }
        drawSurface_->Unlock();
        buffer_ = nullptr;
    }
}
// 원본은 right·bottom에서 1을 뺀 값을 VFX pane에 넣는다.
void Screen::SetClip(int left, int top, int right, int bottom) { clip_ = {left, top, right, bottom}; }
// 구름 표시 부모가 실제 네 clip 값을 캡처한 뒤 같은 장치에 복구한다.
ScreenRect Screen::Clip() const { return clip_; }
// 004a0c10의 DIB 경로는 sourceLTRB를 대상 크기로 바꾼 뒤 화면/현재 clip으로 자르고4BYTE/나머지를 앞으로 복사한다.
void Screen::BlitBuffer(int x,int y,std::span<const std::uint8_t> source,int sourcePitch,ScreenRect sourceRect) {
    const auto add=[](int first,int second) { return std::bit_cast<std::int32_t>(std::uint32_t(first)+std::uint32_t(second)); }; // 같은 DWORD 감김 좌표다.
    const auto subtract=[](int first,int second) { return std::bit_cast<std::int32_t>(std::uint32_t(first)-std::uint32_t(second)); }; // signed overflow를 C++ 미정의 동작으로 만들지 않는다.
    const auto clip=ClipScreenRect(clip_,{0,0,width_,height_});const auto target=ClipScreenRect({x,y,add(x,subtract(sourceRect.right,sourceRect.left)),add(y,subtract(sourceRect.bottom,sourceRect.top))},clip);
    if (!buffer_) throw std::logic_error("구름 buffer 복사의 실제 잠금 누락");const auto width=subtract(target.right,target.left),height=subtract(target.bottom,target.top);const auto pitch=Pitch();
    if (width<0 || height<0 || sourcePitch<0) throw std::out_of_range("구름 buffer 복사의 현재 물리 폭");
    const auto first=std::int64_t(add(sourceRect.top,subtract(target.top,y)))*sourcePitch+add(sourceRect.left,subtract(target.left,x)); // 자르기 뒤 원문 source 시작 위치다.
    if (EnhancedEnabled()) enhancedLayer_->Cover(target); // 두 배 그림이 없는 복사는 논리 색을 그대로 쓴다. 있으면 호출자가 바로 뒤에 덧그린다.
    for (int row=0;row<height;++row) { // 행마다 현재 원시 source와 같은 실제 잠긴 DIB를 사용한다.
        const auto sourceRow=first+std::int64_t(row)*sourcePitch,destinationRow=std::int64_t(target.top+row)*pitch+target.left;
        for (int column=0;column<width;) { // Native의 DWORD 앞으로 복사와 마지막0~3BYTE를 같은 순서로 실행한다.
            const auto bytes=width-column>=4 ? 4 : 1;const auto from=sourceRow+column,to=destinationRow+column;
            if (from<0 || std::uint64_t(from)+bytes>source.size() || to<0 || std::uint64_t(to)+bytes>std::uint64_t(pitch)*height_) throw std::out_of_range("구름 buffer 복사의 실제 물리 범위");
            std::array<std::uint8_t,4> word{};std::copy_n(source.data()+from,bytes,word.data());std::copy_n(word.data(),bytes,buffer_+to);column+=bytes; // 겹친 입력도 먼저 해당 DWORD를 읽은 뒤 쓴다.
        }
    }
}
// 원본 004a2060의 "모드가 정해진 뒤" 경로: 줄마다 같은 색 바이트로 채운다.
void Screen::FillRect(ScreenRect rect, std::uint8_t color) {
    rect = ClipScreenRect(rect, clip_);
    if ((flags_ & ScreenMode::kModeSet) == 0 || !buffer_) return;
    if (EnhancedEnabled()) enhancedLayer_->Cover(rect);
    const int pitch = Pitch();
    // 위에서 아래로 한 줄씩 채운다.
    for (int y = rect.top; y < rect.bottom; ++y)
        std::fill_n(buffer_ + static_cast<std::ptrdiff_t>(pitch) * y + rect.left, std::max(rect.right - rect.left, 0), color);
}
// 원본 004a4790. 뒤따르는 FUN_004a1fb0·FUN_004a46d0(내용 미확인)은 옮기지 않았다.
void Screen::Clear(ScreenRect rect, std::uint8_t color) {
    if (flags_ == 0) return;
    Lock();
    FillRect(rect, color);if (titleLayer_) titleLayer_->Clear(rect);
    Unlock();
}
// 원본 004a1800: 화면 사각형으로 자른 뒤 자르기 영역을 화면 전체로 되돌리고 창으로 복사한다.
void Screen::Update(ScreenRect rect) {
    const ScreenRect screen{0, 0, width_, height_};
    rect = ClipScreenRect(rect, screen);
    clip_ = screen;
    if (rect.right<=rect.left || rect.bottom<=rect.top) return;
    if (frameOutput_ && frameOutput_->enhanced) {
        if (frameOutput_->deferred) return; // 부분 출력/팔레트 갱신은 원본 한 프레임 끝에서 합친다.
        if (PrepareFrameOutput()) {
            const auto now=std::chrono::steady_clock::now(); // 원본 시계/게임 시각과 구별한 표시 대기용 시각이다.
            const auto interval=frameOutput_->immediateSource.time_since_epoch().count() ? std::chrono::duration<double>(now-frameOutput_->immediateSource).count():0.0;
            frameOutput_->immediateSource=now;PresentFrameOutput(true);
            const auto deadline=std::chrono::steady_clock::now()+std::chrono::duration<double>(std::clamp(interval*0.5,0.0,0.05)); // 장면 적재의 긴 공백은50ms까지만 기다린다.
            while (!FixedClientTimeEnabled() && std::chrono::steady_clock::now()<deadline) Sleep(1); // 독립 출력도 두 표시를 한 번에 덮지 않되 논리/입력을 재실행하지 않는다.
            PresentFrameOutput(false);return;
        } // 로딩/독립 즉시 출력도 같은 보간 경계를 사용한다.
    }
    if (EnhancedOutput()) { ComposeEnhanced();PresentEnhanced(enhancedColors_);return; } // 18차: 두 배 층이 켜져 있고 출력이 더 크면 두 배 그림을 표시한다.
    if (TemporalOutput()) { PresentTemporal();return; } // 16차: 완성 화면 전체를 FSR 3.1로 확대한다.
    if (titleLayer_ && titleLayer_->Visible() && dibSurface_) { PresentColorFrame(ColorFrame());return; } // 원본 UI 위에 타이틀을 다시 덮지 않고 완성 BGRA를 출력한다.
    if (gpu_ && dibSurface_ && PresentThroughGpu()) return; // 7차: 후처리가 켜져 있으면 변경 영역과 무관하게 완성 프레임 전체를 GPU로 표시한다. 실패하면 아래 GDI 경로로 계속한다.
    if (flags_&ScreenMode::kFullScreen) {
        const HWND window=static_cast<HWND>(window_);
        if (!active_ || IsIconic(window) || !IsWindowVisible(window) || !dibSurface_) return;
        const auto output=PresentationRect();const HDC dc=static_cast<HDC>(windowDc_);
        RECT client{};GetClientRect(window,&client);
        // 원본과 다른 호환 확대의 레터박스만 검정으로 칠한다. 실제 비정수 GDI clip의 표본 위상 차이 때문에 전체 출력만 사용한다.
        const RECT bars[]={{0,0,client.right,output.top},{0,output.bottom,client.right,client.bottom},{0,output.top,output.left,output.bottom},{output.right,output.top,client.right,output.bottom}};
        for (const auto& bar:bars) if (bar.right>bar.left && bar.bottom>bar.top) ::FillRect(dc,&bar,static_cast<HBRUSH>(GetStockObject(BLACK_BRUSH))); // 네 바깥 띠만 갱신한다.
        // 원본과 다른 호환 확대는 실제 표시DC와 메모리DC의 비정수 GDI 표본 차이를 피하도록 CPU 정수 최근접 복사 뒤1:1로 출력한다.
        struct OutputBitmap { BITMAPINFOHEADER header{}; /* header: 실제 DIB 크기/형식이다. */ RGBQUAD colors[256]{}; /* colors: 현재 출력256색이다. */ }; // 호환 출력 머리와 색 표다.
        const int outputWidth=output.right-output.left,outputHeight=output.bottom-output.top,outputPitch=(outputWidth+3)&~3;
        OutputBitmap bitmap;bitmap.header.biSize=sizeof(BITMAPINFOHEADER);bitmap.header.biWidth=outputWidth;bitmap.header.biHeight=-outputHeight;bitmap.header.biPlanes=1;bitmap.header.biBitCount=8;bitmap.header.biCompression=BI_RGB;
        std::memcpy(bitmap.colors,current_.data(),sizeof bitmap.colors);
        std::vector<std::uint8_t> pixels(static_cast<std::size_t>(outputPitch)*outputHeight);
        ScaleScreenPresentation({dibSurface_->Pixels(),static_cast<std::size_t>(dibSurface_->Pitch())*height_},dibSurface_->Pitch(),width_,height_,pixels,outputPitch,outputWidth,outputHeight);
        SetDIBitsToDevice(dc,output.left,output.top,outputWidth,outputHeight,0,0,0,outputHeight,pixels.data(),reinterpret_cast<const BITMAPINFO*>(&bitmap),DIB_RGB_COLORS);return;
    }
    if (primarySurface_ && drawSurface_) primarySurface_->BlitFrom(rect.left, rect.top, *drawSurface_, rect.left, rect.top, rect.right, rect.bottom);
}
// 동기식 타이틀은 Tick 안에서 대기하므로 향상 모드의 일반 프레임 보류를 풀고 같은 전체 화면·보간 출력기를 사용한다.
void Screen::PresentIndependentFrame() {
    if (frameOutput_) frameOutput_->deferred=false; // 다음 일반 루프의 BeginFrameOutput은 원래대로 부분 출력을 다시 모은다.
    PresentPaletteClear();
}
// 모드를 바꿀 때만 이력과 표시 통계를 초기화한다. 원본 커서 숨김 깊이는 건드리지 않는다.
void Screen::SetFrameQuality(bool enhanced) {
    if (!frameOutput_ && !enhanced) return;
    if (!frameOutput_) frameOutput_=std::make_unique<FrameOutputState>();
    if (frameOutput_->enhanced==enhanced) return;
    frameOutput_->enhanced=enhanced;frameOutput_->counts.fill(0);ResetFrameOutput();frameOutput_->deferred=false;ApplyHardwareCursorVisibility();
}
// 다음 원본 프레임의 실제 그리기/팔레트 변경을 표시 전에 모은다.
void Screen::BeginFrameOutput() { if (frameOutput_ && frameOutput_->enhanced) frameOutput_->deferred=true; }
// 현재 DIB·현재 팔레트를 복사하고 표시 커서만 별도 합성한다. 어떤 원본 픽셀도 쓰지 않는다.
bool Screen::PrepareFrameOutput() {
    if (!frameOutput_ || !frameOutput_->enhanced || !dibSurface_) return false;
    auto& output=*frameOutput_;std::array<std::uint32_t,256> palette{};std::memcpy(palette.data(),current_.data(),sizeof palette); // 해당 시각의 실제 BGRX다.
    FrameOverlay overlay; // 하드웨어 커서를 향상 표시할 때만 원본 버퍼 밖에 추가한다.
    if (output.cursor) overlay={output.cursor->indices,output.cursor->opacity,static_cast<int>(output.cursor->width),static_cast<int>(output.cursor->height),output.cursorPosition.x,output.cursorPosition.y};
    output.frames.Push({dibSurface_->Pixels(),static_cast<std::size_t>(dibSurface_->Pitch())*height_},dibSurface_->Pitch(),width_,height_,palette,overlay,titleLayer_ && titleLayer_->Visible() ? ColorFrame():std::vector<std::uint32_t>{});
    output.doubled=EnhancedOutput();
    if (output.doubled) { // 논리 그림에서 찾은 이동을 두 배 그림에도 적용해 중간 그림을 만든다. (CP1594)
        enhancedPrevious_.swap(enhancedColors_);ComposeEnhanced();if (output.cursor) enhancedLayer_->DrawCursor(*output.cursor,output.cursorPosition.x,output.cursorPosition.y,palette,width_,height_,enhancedColors_);
        if (enhancedPrevious_.size()!=enhancedColors_.size()) enhancedPrevious_=enhancedColors_; // 켜거나 크기를 바꾼 직후에는 이전 두 배 그림이 없다.
        output.frames.ScaledMidpoint(enhancedPrevious_,enhancedColors_,kEnhancedScale,enhancedMidpoint_);
    }
    output.deferred=false;output.prepared=true;++output.counts[0];return true;
}
// 중간/현재 표본의 표시만 수행하며 원본 그리기·dirty 소비·입력 처리는 실행하지 않는다.
void Screen::PresentFrameOutput(bool midpoint) {
    if (!frameOutput_ || !frameOutput_->enhanced || !frameOutput_->prepared) return;
    if (frameOutput_->doubled && EnhancedOutput()) PresentEnhanced(midpoint ? enhancedMidpoint_ : enhancedColors_);
    else PresentColorFrame(midpoint ? frameOutput_->frames.Midpoint() : frameOutput_->frames.Current());
    ++frameOutput_->counts[midpoint ? 1 : 2];
    if (!midpoint) frameOutput_->prepared=false;
}
// 장면 재생성은 누적 표시 횟수와 원본 프레임 진행을 초기화하지 않는다.
void Screen::ResetFrameOutput() { if (frameOutput_) { frameOutput_->frames.Reset();frameOutput_->prepared=false;frameOutput_->cursor=nullptr;frameOutput_->immediateSource={}; } }
// 그림과 위치는 다음 완성 화면을 복사할 때만 읽는다.
void Screen::SetFrameOutputCursor(const IndexedImage* image,ScreenPoint position) { if (frameOutput_) { frameOutput_->cursor=image;frameOutput_->cursorPosition=position; } }
// 관측용 사본이며 모니터가 실제 스캔한 횟수와 같다고 주장하지 않는다.
std::array<std::uint64_t,3> Screen::FrameOutputCounts() const { return frameOutput_ ? frameOutput_->counts : std::array<std::uint64_t,3>{}; }
// BGRA를 같은 AA/FSR 또는 픽셀 중심 최근접 GDI 경로로 출력한다. 레터박스·입력 역변환은 기존 사각형을 공유한다.
void Screen::PresentColorFrame(std::span<const std::uint32_t> pixels) {
    PresentColors(pixels,width_,height_,gpuFsr_);
}
// 입력 크기만 다르고 AA/FSR·레터박스·GDI 확대는 논리 크기 출력과 같은 몸체를 쓴다. (CP1594에서 크기 인자를 나눴다)
void Screen::PresentColors(std::span<const std::uint32_t> pixels,int sourceWidth,int sourceHeight,bool fsr,const TemporalUpscaleInputs* temporal,float milliseconds) {
    if (pixels.size()!=static_cast<std::size_t>(sourceWidth)*sourceHeight) throw std::invalid_argument("보간 출력 화면의 실제 색 크기 오류");
    const HWND window=static_cast<HWND>(window_);if (!IsWindowVisible(window) || IsIconic(window)) return;
    const bool covered=(flags_&ScreenMode::kFullScreen) && !active_; // 초점을 잃은 전체화면이다. GDI로는 다른 창 위에 그릴 수 있어 멈추지만, GPU 출력기는 자기 창에만 표시하므로 계속 그린다. 멈추면 다른 모니터를 쓰는 동안 화면이 얼어붙는다. (2026-12-31 CP1607)
    if (covered && !gpu_) return;
    auto output=PresentationRect(); // 기존 논리→표시 비율과 같은 레터박스다.
    if (gpu_) {
        GpuPresentOptions options;options.fsr=fsr;options.antiAliasing=gpuAntiAliasing_;options.temporal=temporal;options.temporalMilliseconds=milliseconds;
        const auto present=[&] { return gpu_->PresentBgra(pixels.data(),sourceWidth,sourceHeight,{output.left,output.top,output.right,output.bottom},options); }; // 출력기를 다시 만든 뒤에도 같은 그림을 쓴다.
        if (present()) { gpuRebuilds_=0;return; }
        if (RebuildGpu() && present()) return;
        std::fprintf(stderr,"보간 GPU 표시 실패로 GDI 출력으로 되돌린다: %s\n",gpu_->LastError().c_str());gpu_.reset();gpuFsr_=gpuAntiAliasing_=false;
        if (covered) return;
        output=PresentationRect(); // GPU가 사라진 뒤의 입력 역변환과 같은 GDI 사각형을 다시 사용한다.
    }
    const int width=output.right-output.left,height=output.bottom-output.top;if (width<=0 || height<=0) return;
    const HDC dc=static_cast<HDC>(windowDc_);RECT client{};GetClientRect(window,&client);
    const RECT bars[]={{0,0,client.right,output.top},{0,output.bottom,client.right,client.bottom},{0,output.top,output.left,output.bottom},{output.right,output.top,client.right,output.bottom}};
    for (const auto& bar:bars) if (bar.right>bar.left && bar.bottom>bar.top) ::FillRect(dc,&bar,static_cast<HBRUSH>(GetStockObject(BLACK_BRUSH))); // 논리 화면 밖의 띠만 지운다.
    std::vector<std::uint32_t> scaled;const std::uint32_t* source=pixels.data(); //1:1에서는 추가 화면 복사를 만들지 않는다.
    if (width!=sourceWidth || height!=sourceHeight) {
        scaled.resize(static_cast<std::size_t>(width)*height);
        for (int y=0;y<height;++y) { // 기존8비트 확대와 같은 픽셀 중심의 최근접 행이다.
            const auto sy=std::min(sourceHeight-1,static_cast<int>((static_cast<std::int64_t>(y)*2+1)*sourceHeight/(static_cast<std::int64_t>(height)*2)));
            for (int x=0;x<width;++x) { // 각 열도 같은 위상으로 표본화하여 부분 출력 이음새를 만들지 않는다.
                const auto sx=std::min(sourceWidth-1,static_cast<int>((static_cast<std::int64_t>(x)*2+1)*sourceWidth/(static_cast<std::int64_t>(width)*2)));
                scaled[static_cast<std::size_t>(y)*width+x]=pixels[static_cast<std::size_t>(sy)*sourceWidth+sx];
            }
        }
        source=scaled.data();
    }
    BITMAPINFO bitmap{};bitmap.bmiHeader.biSize=sizeof(BITMAPINFOHEADER);bitmap.bmiHeader.biWidth=width;bitmap.bmiHeader.biHeight=-height;bitmap.bmiHeader.biPlanes=1;bitmap.bmiHeader.biBitCount=32;bitmap.bmiHeader.biCompression=BI_RGB;
    SetDIBitsToDevice(dc,output.left,output.top,width,height,0,0,0,height,source,&bitmap,DIB_RGB_COLORS);
}
// 18차 「향상된 에셋 사용」의 연결이다. 끄면 두 배 그림의 메모리도 반납한다. (2026-12-30 CP1594)
void Screen::UseEnhancedAssets(std::shared_ptr<EnhancedAssets> assets) {
    if (!assets && !enhancedLayer_) return;
    if (!enhancedLayer_) { enhancedLayer_=std::make_unique<EnhancedLayer>();enhancedResample_=std::make_unique<EnhancedResample>(); }
    const bool enabled=assets!=nullptr;enhancedLayer_->Use(std::move(assets));if (frameOutput_) frameOutput_->doubled=false;
    if (!enabled) { enhancedColors_={};enhancedPrevious_={};enhancedMidpoint_={}; }
}
EnhancedLayer& Screen::Enhanced() { if (!enhancedLayer_) throw std::logic_error("향상된 에셋 표시층이 꺼져 있다");return *enhancedLayer_; }
bool Screen::EnhancedEnabled() const { return enhancedLayer_ && enhancedLayer_->Enabled(); }
bool Screen::EnhancedOutput() const {
    if (!EnhancedEnabled() || !dibSurface_) return false;
    const auto output=PresentationRect();return output.right-output.left>width_ && output.bottom-output.top>height_; // 논리 크기 그대로인 창에서는 원본 출력과 같다.
}
void Screen::EnhancePicture(EnhancedPicture& picture,int left,int top,int width,int height,ScreenRect drawn) {
    if (!buffer_) throw std::logic_error("향상 그림의 화면 잠금 누락");
    Enhanced().DrawPicture({buffer_,static_cast<std::size_t>(Pitch())*height_},picture,left,top,width,height,ClipScreenRect(drawn,clip_));
}
void Screen::EnhanceBlit(int x,int y,std::span<const std::uint32_t> cells,std::span<const std::int32_t> origin,int sourcePitch,ScreenRect sourceRect) {
    if (!buffer_) throw std::logic_error("향상 구름의 화면 잠금 누락");
    const auto target=ClipScreenRect({x,y,x+sourceRect.right-sourceRect.left,y+sourceRect.bottom-sourceRect.top},ClipScreenRect(clip_,{0,0,width_,height_})); // BlitBuffer가 실제로 쓴 영역과 같다.
    if (target.left>=target.right || target.top>=target.bottom) return;
    Enhanced().DrawCells({buffer_,static_cast<std::size_t>(Pitch())*height_},cells,origin,std::int64_t(sourceRect.top+target.top-y)*sourcePitch+sourceRect.left+target.left-x,sourcePitch,target);
}
void Screen::ComposeEnhanced() {
    const auto started=EnhancedClock::now();std::array<std::uint32_t,256> palette{};std::memcpy(palette.data(),current_.data(),sizeof palette); // 그 시각의 화면 팔레트다.
    enhancedLayer_->Compose({dibSurface_->Pixels(),static_cast<std::size_t>(dibSurface_->Pitch())*height_},dibSurface_->Pitch(),width_,height_,palette,titleLayer_ && titleLayer_->Visible() ? titleLayer_.get() : nullptr,enhancedColors_);
    enhancedMilliseconds_.push_back(std::chrono::duration<float,std::milli>(EnhancedClock::now()-started).count());
}
void Screen::PresentEnhanced(std::span<const std::uint32_t> pixels) {
    const auto started=EnhancedClock::now();const auto output=PresentationRect();const int width=output.right-output.left,height=output.bottom-output.top;int sourceWidth=width_*kEnhancedScale,sourceHeight=height_*kEnhancedScale;
    const bool exact=width==sourceWidth && height==sourceHeight; // 2560×1440처럼 정확히 두 배면 만든 그림을 그대로 내보낸다.
    if (!exact && width<=sourceWidth && height<=sourceHeight) { // 1920×1080처럼 작으면 넓이 평균으로 줄이고, 원본 표시보다 흐려지지 않게 FSR의 선명도 보정은 거친다.
        pixels=enhancedResample_->Reduce(pixels,sourceWidth,sourceHeight,width,height);sourceWidth=width;sourceHeight=height;
        if (!enhancedMilliseconds_.empty()) enhancedMilliseconds_.back()+=std::chrono::duration<float,std::milli>(EnhancedClock::now()-started).count();
    }
    PresentColors(pixels,sourceWidth,sourceHeight,gpuFsr_ && !exact);
}
std::string Screen::EnhancedTiming() const {
    if (enhancedMilliseconds_.empty()) return {};
    auto sorted=enhancedMilliseconds_;std::sort(sorted.begin(),sorted.end());const auto at=[&](double rank) { return static_cast<double>(sorted[static_cast<std::size_t>((sorted.size()-1)*rank)]); }; // 순위에 있는 값이다.
    std::array<char,120> text{};std::snprintf(text.data(),text.size(),"향상된 에셋 합성 %zu회 p50=%.2fms p95=%.2fms",sorted.size(),at(0.5),at(0.95));return text.data();
}
// 7차: 현재 완성 논리 프레임(8비트 팔레트 DIB)과 현재 팔레트를 GPU 후처리 출력기에 넘겨 클라이언트 영역에 비율대로 표시한다.
// 창이 숨김/최소화 상태면 그릴 곳이 없으므로 성공으로 본다. 출력기가 실패하면 이유를 진단 출력으로 남기고 출력기를 꺼서 GDI 경로로 복귀한다.
bool Screen::PresentThroughGpu() {
    const HWND window=static_cast<HWND>(window_);
    if (!IsWindowVisible(window) || IsIconic(window)) return true;
    const auto output=PresentationRect();
    std::array<std::uint32_t,256> palette{}; // 현재 팔레트는 RGBQUAD(B,G,R,예약) 순서 256칸이다.
    static_assert(sizeof(ScreenColor)==4);
    std::memcpy(palette.data(),current_.data(),sizeof palette);
    GpuPresentOptions options;options.fsr=gpuFsr_;options.antiAliasing=gpuAntiAliasing_;
    const auto present=[&] { return gpu_->Present(dibSurface_->Pixels(),dibSurface_->Pitch(),width_,height_,palette.data(),{output.left,output.top,output.right,output.bottom},options); }; // 출력기를 다시 만든 뒤에도 같은 그림을 쓴다.
    if (present()) { gpuRebuilds_=0;return true; }
    if (RebuildGpu() && present()) return true;
    std::fprintf(stderr,"GPU 후처리 출력 실패로 GDI 출력으로 되돌린다: %s\n",gpu_->LastError().c_str());
    gpu_.reset();gpuFsr_=gpuAntiAliasing_=false;
    return false;
}
// 그래픽 드라이버가 다시 시작되면 장치를 잃는다. 실패한 화면을 새 출력기로 한 번 더 표시해 이어 가고, 그마저 실패하면 호출자가 GDI로 돌아간다.
// 다시 만든 첫 화면만 되고 다음 화면이 또 실패하는 일이 세 번 잇달으면 더 만들지 않는다. (2026-12-31 CP1607)
bool Screen::RebuildGpu() {
    constexpr int kMaximumRebuilds=3; // 잇달아 다시 만들 수 있는 횟수다. 한 화면이라도 표시하면 처음부터 다시 센다.
    if (++gpuRebuilds_>kMaximumRebuilds) return false;
    platform::ErrorLog::Record(platform::LogLevel::kWarning,"graphics","GPU 출력기를 다시 만든다: "+gpu_->LastError());
    std::string reason;gpu_.reset();gpu_=GpuPresenter::Create(window_,reason); // 한 창에 스왑 체인을 둘 만들 수 없어 먼저 해제한다.
    if (gpu_) return true;
    platform::ErrorLog::Record(platform::LogLevel::kWarning,"graphics","GPU 출력기를 다시 만들 수 없음: "+reason);return false;
}
// 16차 FSR 3.1의 선택·카메라·상태다.
void Screen::SetTemporalUpscale(bool enabled) {
    if (temporalUpscale_==enabled) return;
    temporalUpscale_=enabled;if (gpu_ && gpuFsr_ && drawSurface_ && dibSurface_) Update({0,0,width_,height_});
}
void Screen::SetWorldCamera(int x,int y) { worldCameraX_=x;worldCameraY_=y; }
bool Screen::TemporalOutput() const {
    if (!temporalUpscale_ || !gpu_ || !gpuFsr_ || !dibSurface_ || !gpu_->TemporalFailure().empty() || (frameOutput_ && frameOutput_->enhanced) || EnhancedOutput()) return false;
    const auto output=PresentationRect();return Fsr31Upscaler::Fits({width_,height_,output.right-output.left,output.bottom-output.top});
}
bool Screen::TemporalSettling() const { return temporalSettle_>0 && TemporalOutput(); }
bool Screen::TemporalShown() const { return gpu_ && gpu_->TemporalActive(); }
const std::string& Screen::TemporalFailure() const { static const std::string none;return gpu_ ? gpu_->TemporalFailure() : none; }
std::string Screen::TemporalTiming() const {
    if (temporalMilliseconds_.empty()) return {};
    auto sorted=temporalMilliseconds_;std::sort(sorted.begin(),sorted.end());const auto at=[&](double rank) { return static_cast<double>(sorted[static_cast<std::size_t>(static_cast<double>(sorted.size()-1)*rank)]); }; // 순위에 있는 값이다.
    std::array<char,120> text{};std::snprintf(text.data(),text.size(),"FSR 3.1 입력 %zu회 p50=%.2fms p95=%.2fms",sorted.size(),at(0.5),at(0.95));return text.data();
}
// 정지한 화면도 지터 한 바퀴만큼은 다시 확대해 표본을 다 모은다. 그 뒤에는 그림이 바뀔 때까지 마지막 결과를 그대로 내보내므로 정지 화면이 떨리지 않는다.
void Screen::PresentTemporal() {
    const auto colors=ColorFrame();const auto started=EnhancedClock::now();const auto stamp=started.time_since_epoch().count();
    const auto elapsed=temporalStamp_ ? std::chrono::duration<float,std::milli>(EnhancedClock::duration(stamp-temporalStamp_)).count() : 0.0F;temporalStamp_=stamp; // 이전 화면부터 흐른 실제 시간이다.
    if (!temporalInputs_) temporalInputs_=std::make_unique<TemporalUpscaleInputs>();
    temporalInputs_->Build(colors,width_,height_,worldCameraX_,worldCameraY_);
    temporalMilliseconds_.push_back(std::chrono::duration<float,std::milli>(EnhancedClock::now()-started).count());DumpTemporal(colors);
    if (temporalInputs_->Still() && TemporalShown() && temporalSettle_==0 && gpu_->Repeat()) return;
    PresentColors(colors,width_,height_,true,temporalInputs_.get(),elapsed);
    const auto output=PresentationRect();
    if (!temporalInputs_->Still() || !TemporalShown()) temporalSettle_=Fsr31Upscaler::PhaseCount(width_,output.right-output.left);
    else if (temporalSettle_>0) --temporalSettle_;
}
void Screen::DumpTemporal(std::span<const std::uint32_t> pixels) {
    static const std::string folder=[] { std::array<char,1024> value{};const auto length=GetEnvironmentVariableA("NETSTORM_TEMPORAL_DUMP",value.data(),static_cast<DWORD>(value.size()));return std::string(value.data(),length<value.size() ? length : 0); }(); // 진단을 켰을 때만 폴더 이름이 있다.
    if (folder.empty()) return;
    const int moveX=worldCameraX_-temporalCameraX_,moveY=worldCameraY_-temporalCameraY_;temporalCameraX_=worldCameraX_;temporalCameraY_=worldCameraY_;temporalUnmatched_+=temporalInputs_->UnmatchedPixels();
    if (++temporalDumped_%60!=0) return; // 60화면마다 그림 한 장과 평균 한 줄을 남긴다.
    std::filesystem::create_directories(folder);std::array<char,32> name{};std::snprintf(name.data(),name.size(),"temporal-%05d.bmp",temporalDumped_);
    platform::WriteBitmap(std::filesystem::path(folder)/name.data(),static_cast<std::uint32_t>(width_),static_cast<std::uint32_t>(height_),temporalInputs_->Visualize(pixels,moveX,moveY));
    std::fprintf(stderr,"시간 누적 입력: 화면 %d, 설명 안 된 픽셀 %.2f%%, 카메라 이동 %d,%d, 초기화 %d\n",temporalDumped_,100.0*static_cast<double>(temporalUnmatched_)/60/(static_cast<double>(width_)*height_),moveX,moveY,temporalInputs_->Reset());temporalUnmatched_=0;
}
// 7차: 후처리 출력기를 켜거나 끈다(자세한 계약은 헤더). 같은 설정이면 아무것도 하지 않는다.
bool Screen::SetPostProcess(bool fsr, bool antiAliasing, std::string* error) {
    if (!fsr && !antiAliasing) { // 둘 다 끄면 출력기를 없애고 기존 GDI 경로로 돌아간다. 다음 Update가 창 전체를 다시 그리도록 한다.
        const bool had=gpu_!=nullptr;gpu_.reset();gpuFsr_=gpuAntiAliasing_=false;
        if (had && drawSurface_) InvalidateRect(static_cast<HWND>(window_),nullptr,FALSE);
        return true;
    }
    if (gpu_ && gpuFsr_==fsr && gpuAntiAliasing_==antiAliasing) return true; // 이미 같은 후처리가 켜져 있다.
    if (!gpu_) {
        std::string reason;
        gpu_=GpuPresenter::Create(window_,reason);
        if (!gpu_) { if (error) *error=reason;return false; }
    }
    gpuFsr_=fsr;gpuAntiAliasing_=antiAliasing;
    if (drawSurface_ && dibSurface_) Update({0,0,width_,height_}); // 바뀐 후처리로 현재 프레임을 즉시 다시 표시한다.
    return true;
}
bool Screen::PostProcessActive() const { return gpu_!=nullptr; }
// 실제 Draw에서만 생성하며 원문만 쓰는 화면에는 고해상도 픽셀을 할당하지 않는다.
MenuTitleLayer& Screen::TitleLayer() { if (!titleLayer_) titleLayer_=std::make_unique<MenuTitleLayer>();return *titleLayer_; }
// 팔레트 UI와 RGB 배경의 합성 결과를 한 곳에서 확정한다.
std::vector<std::uint32_t> Screen::ColorFrame() const {
    if (!dibSurface_) return {};std::vector<std::uint32_t> result(static_cast<std::size_t>(width_)*height_);
    std::array<std::uint32_t,256> palette{};
    for (std::size_t index=0;index<palette.size();++index) { const auto color=current_[index];palette[index]=color.blue|(std::uint32_t(color.green)<<8)|(std::uint32_t(color.red)<<16)|0xff000000U; } // FSR 3.1은 화면마다 이 변환을 쓰므로 색 256개를 먼저 만든다. (CP1607)
    for (int y=0;y<height_;++y) { // 행 패딩을 빼고 현재 색을 읽는다.
        const auto* source=dibSurface_->Pixels()+static_cast<std::size_t>(y)*dibSurface_->Pitch();auto* target=result.data()+static_cast<std::size_t>(y)*width_;
        for (int x=0;x<width_;++x) target[x]=palette[source[x]]; // 한 행의 번호를 색으로 바꾼다.
    }
    if (titleLayer_) titleLayer_->Composite(result,width_,height_);return result;
}
void Screen::SetPresentSize(int width, int height) { presentWidth_=width;presentHeight_=height; }
bool Screen::ReadPresented(std::vector<std::uint8_t>& bgra, int& width, int& height) const { return gpu_ && gpu_->ReadBack(bgra,width,height); }
const std::string& Screen::PostProcessAdapter() const { static const std::string none; return gpu_ ? gpu_->AdapterName() : none; }
// 원본 004a40d0: 숨김 횟수에 맞춰 Windows의 커서 표시 횟수를 0(보임) 또는 -1(숨김)로 맞춘다.
void Screen::ShowCursor(bool show) {
    cursorHidden_ += show ? -1 : 1;
    ApplyHardwareCursorVisibility();
}
// 향상은 표시 복사본에 커서를 합성하므로 하드웨어 그림만 숨기고 논리 숨김 깊이는 보존한다.
void Screen::ApplyHardwareCursorVisibility() {
    if ((flags_ & ScreenMode::kSoftwareMouse) == 0 && !(frameOutput_ && frameOutput_->enhanced) && cursorHidden_ < 1) {
        // 보임: 표시 횟수를 1 이상으로 올렸다가 0까지 내린다.
        while (::ShowCursor(TRUE) < 1) {}
        // 정확히 0으로 맞춘다.
        while (::ShowCursor(FALSE) > 0) {}
        return;
    }
    // 숨김: -2 이하로 내렸다가 -1까지 올린다.
    while (::ShowCursor(FALSE) > -2) {}
    // 정확히 -1로 맞춘다.
    while (::ShowCursor(TRUE) < -1) {}
}
// 현재 화면 모드 플래그.
std::uint32_t Screen::Flags() const { return flags_; }
// 원문004a4fc0은 중첩 깊이를1로 둔 뒤 한 번 표시해0으로 맞춘다.
void Screen::RestoreMovieCursor() { cursorHidden_=1;ShowCursor(true); }
// 원문 숨김 깊이는 하드웨어 커서와 현재 소프트웨어 표시 양쪽에 같은 관문을 제공한다.
bool Screen::CursorVisible() const { return cursorHidden_<1; }
// 화면 폭.
int Screen::Width() const { return width_; }
// 화면 높이.
int Screen::Height() const { return height_; }
// 그리기 표면의 줄 간격.
int Screen::Pitch() const { return dibSurface_ ? dibSurface_->Pitch() : width_; }
// 자르기 영역을 양 끝 포함 좌표로 돌려준다.
ScreenRect Screen::Pane() const { return {clip_.left, clip_.top, clip_.right - 1, clip_.bottom - 1}; }
// 현재 팔레트.
std::span<const ScreenColor> Screen::Palette() const { return current_; }
// 창 테두리 두께.
ScreenPoint Screen::BorderOffset() const { return border_; }
// 창의 장치 문맥.
NativeHandle Screen::WindowDc() const { return windowDc_; }
}
