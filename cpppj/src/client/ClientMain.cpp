// 원본 소스: ClientMain.cpp (클라이언트 폴더) — 프로그램 진입점과 메인 루프. 원본처럼 Win32를 직접 부른다.
// 원본: FUN_00438dc0(WinMain) ↔ CD FUN_00485b20, FUN_00436550(창 프로시저), FUN_00436450(프레임) ↔ CD FUN_00486df0,
//       FUN_00436260(로딩 화면), FUN_00436020·FUN_00436190(키·글자 사건), FUN_00435220(설정 해석) ↔ CD FUN_00484ac0,
//       FUN_00435b30(메시지 처리), FUN_00452e00(입력 폴링).
// 범위: 창 만들기, 설정 읽기, 화면 장치, 메시지·입력 큐, 프레임 제한과 내보내기까지.
//       Renderer·원본 글꼴/커서·메뉴와 저장 미션의 기본 지형/객체·선택/이동을 연결했다. 건설/전투는 후속이다.
#include "client/ClientMain.h"
#include "client/SceneMusicWorld.h" // 장면 음악이 묻는 희생 의식·대기실 조회다.
#include "client/EnhancedLayer.h" // 18차 「향상된 에셋 사용」의 묶음과 두 배 표시층이다.
#include "client/MenuTitleColor.h" // 실제 Draw에만 RGB 타이틀 계층을 대여한다.
#include "client/FrameRateOption.h" // 원본 논리 주기와 기본/향상 출력 모드를 구별한다.
#include "client/ClientTimeSource.h" // OS 밀리초는 단일 공급원에서 읽는다(기본 timeGetTime, 검사 전용 고정 시각 모드). 2026-11-09 추가.
#include "client/ClientCursorStateCleanup.h" // Content 삭제의447390은 같은 원문 커서 취소 leaf만 호출한다.
#include "client/CurrentAllocationBytes.h" // 원문 수입 예약의 미작성 다섯째 BYTE를 기존 호스트 입력으로 보존한다.
#include "client/ClientConstructionGlobals.h" // Native 건설 상태를 Session 재생성보다 오래 보유한다.
#include "client/RawUserSelection.h" // 공통 삭제의004d5440도 같은 실제 UI 기억점에 쓴다.
#include "o/RawAiWallet.h" // 현재 Player/brain의 지갑은 조기 반환 뒤 실제 전체 owner를 빌린다.
#include "client/ClientPacketRecord.h" //메타/일반 전송이 같은 실제 기록 FILE/프레임을 공유한다.
#include "client/FontFaceEncoding.h" //Config 내부UTF-8 글꼴 이름을 원문 GDI A의 현재 ACP로 옮긴다.
#include "client/ConfigFileRead.h" //실제10.78 Config만 현재 FILE/키와40380 부모를 사용한다.
#include "client/TypeFileRead.h"
#include "client/XlatFileRead.h" // 실제 Xlat만 현재 FILE/설치/정규화·닫기 위치를 사용한다.
#include "client/NativeShapeFile.h" // 실제10.78 SHP는 이름선택뒤직접읽기전용map/view다.
#include "client/ClientTitleBitmaps.h" // 실제State42와WM_PAINT가같은bitmap owner를사용한다.
#include "client/ConfigurationCommandInput.h" //같은 raw highPriority와 WinMain의 실제 OS 등급 비교를 사용한다.
#include "client/ScreenModeTransition.h" //원문00435ba0의 현재 모드/실패 복구/공유 갱신 부모다.
#include "client/IntroMenu.h" // 시작 시 실제 파일 존재만으로 Intro 표시값을 정한다.
#include "client/ConstructionHistoryKey.h" //최초 map mode 뒤 최근 건설 위치 다섯 칸을 한 번 초기화한다.
#include "client/SavedCameraKey.h" //원문 최초 저장 위치10칸 초기화를 최근 위치5칸보다 먼저 실행한다.
#include "client/ScreenResolutions.h" //해상도 변경이 허용 목록(원본 3개+호환 추가)을 공유한다.
#include "client/LanguageOptions.h" //원문 언어 이름/OS 영어 변형과 용어표 재조회 순서를 공유한다.
#include "client/LanguageRequest.h" //SetLanguage는같은현재언어/설정/입력큐와공유카운터를사용한다.
#include "client/KoreanResources.h" // 한국어 번역표와 일반/굵은 외부 글꼴 파일 탐색이다.
#include "client/KoreanFontSettings.h" // 한국어 family는 JSON에서 생성한 공통 상수로만 지정한다.
#include "client/DisplayTextInput.h" // IME/MCP 확정 문자와 기존 BYTE 큐를 안전하게 연결한다.
#include "client/EmbeddedBitmapFont.h" // 시작 로딩도 외부 갈무리11의 실제 비트맵을 사용한다.
#include "client/Fsr31Upscaler.h" //16차: FSR 3.1을 쓸 수 있는 장치인지 확인한다.
#include "client/GpuPresenter.h" //7차: 후처리 장치 가용성 확인이다.
#include "platform/PortableStartup.h" //6차: 실행 파일 폴더로 클론 데이터(lang, fonts) 위치를 찾는다.
#include "o/RawXlat.h" //시작 때 함께 읽은 세 언어의 번역을 선택 변경 뒤에도 보존한다.
#include "client/ProductPresentation.h"
#include "client/RawCampaignSession.h" //Sleep 뒤의 실제 프레임말 Player 결과 소비에 장기 Session을 빌린다.
#include "client/ClientDiagnostics.h"
#include "client/ClientBuildReplay.h" // 현재 재생 전역을 메뉴/Session 생성 전에 구성한다.
#include "client/ClientOptionsFile.h"
#include "client/ClientOptionsDisk.h"
#include "client/ClientLanRecovery.h" // 실제 Native 저장/reader/반납 세대를 같은 Client에 둔다.
#include "client/ResetAllSettings.h" // 15차: 확인된 설정 초기화는 사용자 홈의 명시 파일만 변경한다.
#include "client/StartupFiles.h"
#include "platform/Utf8Path.h"
#include "platform/LegacyRegistryValue.h" // Config의 {&경로}를 같은 프로세스의 실제 레지스트리 기본값 조회에 연결한다.
#include "platform/ErrorLog.h" // 7차/M7.5: 원문 assertion과 처리되지 않은 예외를 사용자 홈 logs의 공통 로그에 남긴다.
#include "platform/ScopedNewHandler.h" // 실제 Run 범위에서만 원문 new_handler를 등록하고 정상/예외 복귀에 이전 값을 복원한다.
#include "client/CdDirectory.h"
#include "client/ClientBridgeDecay.h"
#include "client/GifScreenshot.h"
#include "client/ClientCaptureSequence.h"
#include "o/RawColorSortPrimary.h"
#include "client/ClientAudio.h"
#include "client/PaletteFlash.h"
#include "client/ThunderProcess.h"
#include "client/RawProcessHostStorage.h"
#include "client/RawChatChannels.h"
#include "client/FortTypeConversionStorage.h"
#include "client/ClientRandomGlobals.h"
#include "client/ClientSpGlobals.h"
#include "client/ClientKencloudGlobals.h"
#include "client/ClientRendererFrame.h"
#include "client/ClientSubscriberGlobals.h"
#include "client/ClientColorSortInput.h"
#include "client/OwnerColorTableState.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientCdGlobals.h"
#include "client/ClientConnectionActivityGlobals.h"
#include "o/RawGeyserAiRegistration.h" //World없는자원후처리도실제현재Player의NULL brain관문을실행한다.
#include "client/ClientUserSelectionCleanup.h" //공통ProcessForm삭제도기존현재Client선택정리부모를사용한다.
#include "client/ClientConnectionGlobals.h"
#include "client/ClientPacketSources.h" //현재선택노드의실제TCP/내부/Editor장치를송신반환까지보유한다.
#include "o/PacketRegistrationTable.h" //현재observer표의실제판본/수명을Client가보유한다.
#include "client/ClientFortGlobals.h"
#include "client/ClientCoreDataGlobals.h"
#include "client/ClientPlayerRecords.h"
#include "client/ClientPlayerRuntime.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientNsInfoGlobals.h"
#include "client/RootServerListDisk.h" //Root0Fh가 갱신한 같은 사용자 서버 목록을 다음 시작 때 우선 읽는다.
#include "client/ClientChallengeGlobals.h" // 메타 CS는 같은 Client가 현재 포인터/실제 기록/좌표를 소유한다.
#include "client/ClientChatWindowGlobals.h"
#include "client/ClientHtmlWindowGlobals.h"
#include "client/ClientChatManagerGlobals.h"
#include "client/ClientChatRuntime.h"
#include "client/HudChatGeometry.h" //프레임말 입력줄 요청의 원문 소비 순서다.
#include "client/ClientStaticStrings.h"
#include "client/ClientDotCommandGlobals.h"
#include "client/RawSurfaceWorld.h"
#include "client/UberGump.h"
#include "o/OriginalText.h"
#include "o/RawFortBadgesGlobals.h"
#include "platform/Bitmap.h"
#include <algorithm>
#include <array>
#include <bit>
#include <cstring>
#include <cstdlib>
#include <cstdio>
#include <cerrno>
#include <fstream>
#include <iostream>
#include <limits> // GDI 문자열 길이의 signed int 범위를 검사한다.
#include <chrono> // 출력/게임 정지와 독립인 길게 누르기 실제 경과 시간이다.
#include <sstream>
#include <stdexcept>
#include <vector>

#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <imm.h> // 실제 ANSI 창에서 UTF-16 조합 결과를 가져오는 Windows10/11 호환 장치다.
#include <dwmapi.h>
#include <mmsystem.h>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 FrameTimerResolution, Client 형식이 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다: LoadingBitmapLine, LoadingLanguageFont.
namespace {
// 번역표의 UTF-8 로딩 문구를 시스템 ANSI 코드 페이지를 거치지 않고 GDI W 문자열로 바꾼다.
std::wstring LoadingTextWide(std::string_view text) {
    if (text.empty()) return {};if (text.size()>static_cast<std::size_t>(std::numeric_limits<int>::max())) throw std::length_error("로딩 문구 Win32 길이 범위");
    const auto count=MultiByteToWideChar(CP_UTF8,MB_ERR_INVALID_CHARS,text.data(),static_cast<int>(text.size()),nullptr,0); // 실제 UTF-16 코드 단위 수다.
    if (!count) throw std::invalid_argument("로딩 문구 UTF-8 형식");std::wstring result(static_cast<std::size_t>(count),L'\0');
    if (MultiByteToWideChar(CP_UTF8,MB_ERR_INVALID_CHARS,text.data(),static_cast<int>(text.size()),result.data(),count)!=count) throw std::runtime_error("로딩 문구 UTF-16 변환 실패");return result;
}
// 로딩 한 줄의 외부 비트맵 측정과 불투명 픽셀 사각형이다. GDI 폰트를 선택하기 전에 완성한다.
struct LoadingBitmapLine {
    SIZE size{}; // 원래 strike를 정수 확대한 줄의 폭/높이다.
    std::vector<RECT> ink; // 투명 배경 위에 흰색으로 채울 실제 원본 잉크다.
};
// GDI가 등록하지 못하는 갈무리11 비트맵도 같은 측정 폭과 정수 픽셀로 로딩 문구를 만든다.
std::optional<LoadingBitmapLine> MakeLoadingBitmapLine(const EmbeddedBitmapFont& font,std::wstring_view text,int requestedHeight) {
    LoadingBitmapLine result;
    for (const auto character:text) { // 번역문 순서대로 같은 외부 cmap/strike를 조회하며 없는 문자는 전체 GDI 경로에 맡긴다.
        const auto glyph=font.Glyph(static_cast<std::uint32_t>(character));if (!glyph) return {};
        const int scale=std::clamp((requestedHeight+glyph->ppem/2)/glyph->ppem,1,16); // 원본 비트맵의 획을 유지하는 가까운 정수 배율이다.
        for (int row=0;row<glyph->height;++row) { // 실제 잉크 행만 방문한다.
            for (int column=0;column<glyph->width;++column) { // 같은 원본 비트를 보간 없이 복제한다.
                if (!glyph->pixels[static_cast<std::size_t>(row)*glyph->width+column]) continue;
                const int left=result.size.cx+(glyph->bearingX+column)*scale,top=(glyph->ppem-glyph->bearingY+row)*scale;
                result.ink.push_back({left,top,left+scale,top+scale});
            }
        }
        result.size.cx+=glyph->advance*scale;result.size.cy=std::max<LONG>(result.size.cy,glyph->ppem*scale);
    }
    return result;
}
// 측정 때 보존한 같은 원본 잉크를 출력 위치만 옮겨 그린다. Stock brush는 Windows가 소유한다.
void PaintLoadingBitmapLine(HDC dc,int x,int y,const LoadingBitmapLine& line) {
    for (const auto& ink:line.ink) { const RECT rectangle{x+ink.left,y+ink.top,x+ink.right,y+ink.bottom};FillRect(dc,&rectangle,static_cast<HBRUSH>(GetStockObject(WHITE_BRUSH))); } // 글리프의 투명 칸에는 배경을 덮지 않는다.
}
// 로딩에서만 빌린 외부 일본어 GDI 글꼴과 private 등록을 같은 그리기 범위에서 반납한다.
struct LoadingLanguageFont {
    std::filesystem::path file; // 등록한 배포 fonts 파일이며 누락이면 비어 있다.
    HFONT font{}; // 로딩 출력에만 선택할 Noto Sans JP 폰트다.
    bool registered{}; // 자신이 성공시킨 AddFontResourceEx와만 짝을 맞춘다.
    ~LoadingLanguageFont() { if (font) DeleteObject(font);if (registered) RemoveFontResourceExW(file.c_str(),FR_PRIVATE,nullptr); } // 호출자는 소멸 전에 원래 DC 폰트를 복원한다.
};
// 고정 검사 게임 시계와도 독립인 단조 벽시계 초다.
double LongPressNow() { return std::chrono::duration<double>(std::chrono::steady_clock::now().time_since_epoch()).count(); }
// 밀린 창 메시지도 실제 발생 시각으로 비교한다. DWORD 차이는 시스템 시각의 32비트 감김을 보존한다.
double LongPressMessageNow() { return LongPressNow()-static_cast<DWORD>(GetTickCount()-static_cast<DWORD>(GetMessageTime()))/1000.0; }
// 누락한 기본값을 파일에 쓰지 않고 현재 정수 설정만 빌린다.
std::optional<int> LongPressConfig(o::ConfigInterface& config,std::string_view key) {
    std::string value;config.ReadString(key,value);return ParseLongPressConfigInt(value);
}
// 새 품질 키는 정수 앞부분을 읽지 않고 정확한0/1만 인정하고 저장한다.
int ReadFrameQuality(o::ConfigInterface& config) {
    std::string value;config.ReadString(kFrameQualityConfigKey,value); // 원본 치환은 유지하되1.5·1bad를 향상으로 읽지 않는다.
    const int quality=value=="1" ? 1 : 0; // 누락·무효 값은 기본이며 옛 숫자 상한은 향상으로 이행하지 않는다.
    if (value!=std::to_string(quality)) config.Configuration().Set(kFrameQualityConfigKey,std::to_string(quality)); // 재진입 변경 알림 없이 현재 저장본도 정규화한다.
    return quality;
}
// 원본 창 클래스 스타일 0x23: CS_VREDRAW | CS_HREDRAW | CS_OWNDC.
constexpr UINT kWindowClassStyle = CS_VREDRAW | CS_HREDRAW | CS_OWNDC;
// 원본이 CreateWindowExA에 넘기는 처음 창 크기(0x1c4 × 0x1d7). 곧 화면 크기에 맞춰 바뀐다.
constexpr int kInitialWindowWidth = 0x1c4;
constexpr int kInitialWindowHeight = 0x1d7;
// 원본 실행 파일의 리소스 번호: 큰 아이콘, 작은 아이콘, 로딩 그림.
constexpr WORD kIconResource = 0x66;
constexpr WORD kSmallIconResource = 0x90;
constexpr WORD kLoadingBitmapResource = 0x93;
// 로딩 화면 글꼴: Arial 20포인트(원본 CreateFontA 인자).
constexpr int kLoadingFontPoints = 20;
// 로딩 화면의 글(원본 PTR_s_Loading_00531934, PTR_s_Please_Wait_00531938).
constexpr const char* kLoadingText = "Loading";
constexpr const char* kPleaseWaitText = "Please Wait";
// 로딩 글의 오른쪽·아래 여백(원본 -10, -0x14).
constexpr int kLoadingMarginX = 10;
constexpr int kLoadingMarginY = 0x14;
// 원본 메뉴 명령 번호: 끝내기.
constexpr WORD kMenuExit = 0x9c41;
// 원본 실행 파일 버전(FUN_00441790에 넘기는 10, 0x4e). CD판은 10.72다.
constexpr int kMajorVersion = 10;
constexpr int kPatchMinorVersion = 78;
constexpr int kCdMinorVersion = 72;
// 원본 시작 표시 파일은 d/ 밖, 게임 폴더에 둔다(00436dd0·00436df0·00436e40).
constexpr const char* kFullScreenStateFile = "fullscreenStateFile.dat";
// 언어 이름/번호 표는 LanguageOptions의 보호 PE 순서와 정확 비교를 공유한다.

// 창 프로시저가 찾는 단 하나의 클라이언트(원본은 전역 변수를 쓴다).
Client* g_client = nullptr;

// 원문435f50은 회복 불가능한 메모리 실패를 안내한 뒤 종료0으로 끝낸다.
void ClientAllocationFailureHandler() {
    platform::ErrorLog::RecordFatal("메모리 할당 실패","원문 435f50: 회복 불가능한 메모리 부족으로 정리 후 종료합니다"); // 7차: 종료 직전 원인을 먼저 남긴다.
    std::set_new_handler(nullptr); // 실패 정리의 추가 할당에서 같은 오류창/정리를 재귀 실행하지 않는 현대 호스트 경계다.
    try { if (g_client) g_client->HandleAllocationFailure(); }catch (...) {} // 정리 중 추가 실패도 원문의 치명적 종료 목적을 유지한다.
    std::_Exit(0);
}

// 정적 창 프로시저: 클라이언트가 있으면 넘기고, 없으면 기본 처리한다.
// 7차: 창 프로시저에서 잡은 예외다. Win32 호출 경계를 예외가 넘지 않게 하고 메시지 펌프가 같은 예외를 다시 던진다.
std::exception_ptr g_windowException;
// 메시지 펌프가 DispatchMessage 뒤에 호출해 창 프로시저에서 잡은 예외를 원래 호출 흐름으로 되돌린다.
void RethrowWindowException() {
    if (g_windowException) { const auto error = std::exchange(g_windowException, nullptr); std::rethrow_exception(error); }
}
// 게임 창의 메시지 프로시저이며 Client에 전달하고 예외는 보관해 루프에서 다시 던진다.
LRESULT CALLBACK WindowProcedure(HWND window, UINT message, WPARAM wParam, LPARAM lParam) {
    if (g_client) {
        try { return static_cast<LRESULT>(g_client->HandleMessage(window, message, wParam, lParam)); }
        catch (...) { // 첫 예외만 보관하고 로그에 남긴다(이후 같은 펌프 안의 연쇄 예외는 기록만 한다).
            platform::ErrorLog::RecordException("창 메시지 처리 중 예외(message=0x" + std::to_string(message) + ")", std::current_exception());
            if (!g_windowException) g_windowException = std::current_exception();
            return 0;
        }
    }
    return DefWindowProcA(window, message, wParam, lParam);
}

// 환경 변수를 읽는다(설정의 `{_이름}` 조회와 IDENTITY·USER).
std::optional<std::string> Environment(std::string_view name) {
    const char* value = std::getenv(std::string(name).c_str());
    if (!value) return std::nullopt;
    return std::string(value);
}

// 지금 눌린 보조 키를 사건 코드 비트로 바꾼다(원본 FUN_00436020의 GetKeyState 세 번).
std::uint32_t ModifierBits() {
    std::uint32_t bits = 0;
    if ((GetKeyState(VK_SHIFT) & 0x8000) != 0) bits |= InputCode::kShift;
    if ((GetKeyState(VK_CONTROL) & 0x8000) != 0) bits |= InputCode::kControl;
    if ((GetKeyState(VK_MENU) & 0x8000) != 0) bits |= InputCode::kAlt;
    return bits;
}

// 원본과 다른 Windows10/11 호환 출력은 DPI 가상 좌표 대신 실제 모니터 픽셀과 입력을 사용한다.
void EnableModernScreenDpi() {
    using SetAwareness=BOOL(WINAPI*)(HANDLE); // Windows10의 DPI 컨텍스트 진입 API이며 구버전에서는 조회만 실패한다.
    const auto user=GetModuleHandleW(L"user32.dll");const auto set=reinterpret_cast<SetAwareness>(GetProcAddress(user,"SetProcessDpiAwarenessContext"));
    if (set && set(reinterpret_cast<HANDLE>(-4))) return; // PER_MONITOR_AWARE_V2: 모니터별 실제 픽셀이다.
    SetProcessDPIAware(); // 초기 Windows10/이미 설정된 프로세스의 시스템 DPI 호환 관문이다.
}
}

// 원본: FUN_00435220 @ 00435220 (패치판 10.78) [신뢰도 A] ↔ CD판 FUN_00484ac0 @ 00484ac0 (string/strong)
//   DAT_005318d8 = 0x4b; FUN_00441270("maxFPS", &DAT_005318d8);
//   _DAT_005318e0 = 0.0; if (0 < DAT_005318d8) _DAT_005318e0 = 1.0 / (double)DAT_005318d8;
// 이 간격은 FUN_00436450 의 바쁜 대기(`벽시계 - 직전 그리기 시각 < 간격`)에서 쓰인다.
// 후순위 F2: Sleep(1)이 약 1ms로 깨도록 Windows 타이머 해상도를 1ms로 요청하는 RAII다. 생성자가 올리고 소멸자가 되돌린다.
struct FrameTimerResolution {
    // Windows 타이머 해상도를 1ms로 올려 짧은 Sleep이 정확히 깨게 한다.
    FrameTimerResolution() { timeBeginPeriod(1); }
    // 객체가 사라질 때 올려 둔 타이머 해상도를 되돌린다.
    ~FrameTimerResolution() { timeEndPeriod(1); }
};
// 최대 FPS에 해당하는 프레임 간격(초)을 돌려주며 0 이하면 제한 없음으로 0이다.
double FrameIntervalSeconds(int maxFps) {
    if (maxFps > 0) {
        return 1.0 / static_cast<double>(maxFps);
    }
    return 0.0;
}

// 새 계산 API: 원본 00436450의 대기를 1ms 눈금 기준으로 표시한다. 양수 나눗셈 올림을 사용한다.
std::uint32_t QuantizedFrameMilliseconds(int maxFps) {
    return maxFps > 0 ? (1000u + static_cast<std::uint32_t>(maxFps) - 1u) / static_cast<std::uint32_t>(maxFps) : 0u;
}

// 원본00558ed0의 정적100기록을 Client 수명으로 소유하며 읽기는 항상 현재 월드까지 내려간다.
struct Client::ChatState {
    std::array<std::uint8_t,RawChatChannels::kBytes> records{}; // 원본의0초기화된 단일4800바이트이며 미션 교체로 재초기화하지 않는다.
    std::optional<RawChatChannels> channels; // PATCH 몸체만 구성한다. 미확정 CD 동작을 PATCH로 대신하지 않는다.
    // 현재 subscriber를 복사하지 않고 Client의 실제 설치 경로를 매 Add 첫 비교 때 조회한다.
    ChatState(Client& client,o::OriginalEdition edition) {
        if (edition==o::OriginalEdition::Patch1078)
            channels.emplace(edition,records,[&client] { return client.CurrentSubscriber(); });
    }
};
// 파일 시스템·설정·전역 Chat 저장소만 만든다. 창과 화면은 Run에서 원본 순서대로 만든다.
Client::Client(ClientOptions options)
    : options_(std::move(options)), files_(options_.gameDirectory,{},options_.startupFileNames),
      configuration_([this](std::string_view path) { return ReadLocalizedGameFile(path); },files_.FileNameOwner(),options_.edition==o::OriginalEdition::Patch1078 ? MakeConfigFileSearchHooks([this] { return options_.gameDirectory; }):o::FileSpecQueryHooks{},options_.edition==o::OriginalEdition::Patch1078 ? MakeConfigFileReadHooks(files_,[this](auto name) { return ResolveKoreanBuiltinFile(name); }):o::ConfigFileLoadHooks{}), // Config파일만명시Native장치를쓰고공유Fort/Editor Reader와CD는기존계약을유지한다.
      fortBadges_(std::make_shared<o::RawFortBadgesGlobals>()),
      fortTypeConversion_(std::make_shared<FortTypeConversionStorage>()),
      subscriberGlobals_(std::make_shared<ClientSubscriberGlobals>()),
      randomGlobals_(std::make_shared<ClientRandomGlobals>()),
      spGlobals_(std::make_shared<ClientSpGlobals>(randomGlobals_,ClientCurrentUnixSeconds)),
      kencloudGlobals_(std::make_shared<ClientKencloudGlobals>()),
      colorSortInput_(std::make_shared<ClientColorSortInput>()),
      localStateGlobals_(std::make_shared<ClientLocalStateGlobals>()),
      cdGlobals_(std::make_shared<ClientCdGlobals>()),
      connectionActivityGlobals_(std::make_shared<ClientConnectionActivityGlobals>()),
      connectionGlobals_(std::make_shared<ClientConnectionGlobals>(localStateGlobals_)),
      fortGlobals_(std::make_shared<ClientFortGlobals>()),
      coreDataGlobals_(std::make_shared<ClientCoreDataGlobals>()),
      playerRecords_(std::make_shared<ClientPlayerRecords>(options_.edition)),
      gameplayGlobals_(std::make_shared<ClientGameplayGlobals>(subscriberGlobals_)),
      constructionGlobals_(std::make_shared<ClientConstructionGlobals>()),
      htmlWindowGlobals_(std::make_shared<ClientHtmlWindowGlobals>()),
      chatWindowGlobals_(std::make_shared<ClientChatWindowGlobals>()),
      nsInfoGlobals_(std::make_shared<ClientNsInfoGlobals>()),
      challengeGlobals_(std::make_shared<ClientChallengeGlobals>()),
      chatManagerGlobals_(std::make_shared<ClientChatManagerGlobals>()),
      staticStrings_(std::make_shared<ClientStaticStrings>(files_.FileNameOwner())),
      dotCommandGlobals_(std::make_shared<ClientDotCommandGlobals>()),
      chat_(std::make_unique<ChatState>(*this,options_.edition)),kernel_(std::make_shared<o::Kernel>(options_.edition==o::OriginalEdition::Patch1078 ? o::kProcessCapacity:o::kCdProcessCapacity)),trace_(std::make_unique<ClientTraceGlobals>()) { // 실제장기Kernel도원문의PATCH39999/CD3999상한을사용한다.
    if (options_.edition==o::OriginalEdition::Patch1078) files_.DeferPrimaryArchiveRegistration();else files_.RegisterArchives(); // 원본10.78은441790의setup탐색뒤에등록한다. 독립조회는첫TAFF접근까지예약하고10.72기존초기화는유지한다.
    htmlWindowGlobals_->text.extendedText=true; // 클론의UTF8/BOM/IME표시토큰을모든UI언어에서보존한다. 번역선택과원문독립파서의기본false는별개다(K1).
    rendererFrame_=std::make_unique<ClientRendererFrame>(*this); //생성은 BSS0 owner/참조만 준비하며 아직 화면/파일/난수를 사용하지 않는다.
    const auto packetDelays=connectionGlobals_->PacketDelays();packetDelays->wall=[clock=time_] { return clock->wall; };packetDelays->random=[random=randomGlobals_] { return random->Crt().Next(); }; //OS Capture가 갱신하는 같은0055b4d8 프레임 벽시각/CRT owner를 보유하며 enqueue마다 시각 사본이나 새 난수 스트림을 만들지 않는다.
    captureSequence_=std::make_unique<ClientCaptureSequence>(*this); //원문BSS0처럼파일/화면 없이 장기 상태만 준비한다.
    trace_->buildReplay=std::make_shared<ClientBuildReplayGlobals>(); // Native BSS 재생 전역의 같은 주소를 첫 메뉴와 모든 Session에 공유한다.
    playerRecords_->BindCoreData(coreDataGlobals_); // 같은 Native Player base가 바뀌면 실제 Core의 빌린 현재 Player 슬롯도 즉시 갱신한다.
    configuration_.Registry().environment = Environment;
    configuration_.Registry().registryValue=[this](std::string_view path) { // 최초 Config 로드부터 같은 현재 OS 기본값을 조회하며 별도 설정 사본을 만들지 않는다.
        return platform::ReadLegacyRegistryValue(path,[this] { // 잘못된 HKEY의 원문 진단은 복귀 뒤 실제 조회를 계속하며 초기 자산 준비를 요구하지 않는다.
            const auto file=options_.edition==o::OriginalEdition::Patch1078 ? "\\Ns\\O\\Winutil.cpp":"\\Ns\\o\\winUtil.cpp"; // 두 판본 PE의 실제 원문 진단 파일 이름이다.
            const auto line=options_.edition==o::OriginalEdition::Patch1078 ? 0x2dbU:0x2d9U; // 10.78/CD10.72의 keyValue 진단 줄 번호다.
            if (surfaceStorage_) surfaceStorage_->AssertDisplay("keyValue",file,line);else { platform::ErrorLog::RecordAssertion("keyValue",file,line);std::clog<<"원본 표시 진단: "<<file<<':'<<line<<" keyValue\n"; } // M7.5: 초기 registry 진단도 같은 중앙 장치에 기록한다. // 초기 Config는 아직 없는 SurfaceStorage를 요구하지 않고 현재 중앙 장치의 기존 복귀 로그 경계를 사용한다.
        });
    };
    if (options_.userData) { // 5차: 설정은 사용자 홈 Saves의 options.cfg를 먼저 읽고, 없을 때만 설치 폴더의 옛 d\options.cfg를 읽는다(기존 설정 이관, 설치 폴더는 쓰지 않는다).
        configuration_.SetUserFileOverride([this](std::string_view path) -> std::optional<std::vector<std::uint8_t>> {
            const auto cut = path.find_last_of("\\/"); // 원문 FileSpec 결과의 마지막 경로 요소만 비교한다.
            if (o::AsciiLower(cut == std::string_view::npos ? path : path.substr(cut + 1)) != "options.cfg") return std::nullopt; // 다른 설정 파일은 설치 폴더에서만 읽는다.
            const auto userFile = options_.userData->OptionsFile();
            std::error_code error; // 존재 확인 실패를 예외로 만들지 않기 위한 코드다.
            if (!std::filesystem::is_regular_file(userFile, error)) return std::nullopt; // 사용자 파일이 없으면 설치 폴더의 옛 설정으로 이어진다.
            try { return o::ReadFileBytes(userFile); } catch (const std::exception&) { return std::nullopt; } // 읽기 실패한 사용자 파일은 이번 시작에서만 건너뛰며 지우거나 덮어쓰지 않는다.
        });
    }
    if (g_client) throw std::logic_error("Only one client may exist");
    // 원본00558dd0의 Set 직후 동기 시점에 현재 복원된 설정 전역을 갱신한다.
    configuration_.onChanged = [this] { configuration_.ReadInt("cs",gameplayGlobals_->GameAux()->SquidTransmission().compress);if (languageOptionsReady_) InterpretLanguageOptions();configuration_.ReadInt("highPriorityValue",highPriority_);InterpretCursorOptions();configuration_.ReadInt("inputLineOff",chatWindowGlobals_->inputLineOff);InterpretFortFileOptions();configuration_.ReadInt("tracelevel",trace_->log.level);InterpretMonitorOptions();InterpretScriptMenuOptions();kencloudGlobals_->ReadOptions(configuration_);rendererFrame_->ReadOptions();InterpretMainMenuOptions();InterpretNetworkOptions();InterpretOwnerColorOptions();InterpretFsrOptions();ApplyPresentationOptions(); }; //같은 설정 변경에서 기존 옵션과 게임 포트·해상도별 FSR의 현재값을 동기 반영한다.
    g_client = this;
}
// 월드/소리 프로세스→음악·음향→화면→GDI/창 순서로 참조 대상보다 사용자를 먼저 정리한다.
Client::~Client() {
    if (screen_) if (const auto timing=screen_->TemporalTiming();!timing.empty()) std::clog<<timing<<'\n'; // 16차 FSR 3.1을 썼으면 입력을 만든 시간을 남긴다.
    if (screen_) if (const auto timing=screen_->EnhancedTiming();!timing.empty()) std::clog<<timing<<'\n'; // 18차 두 배 출력을 썼으면 합성 시간을 남긴다.
    if (menu_) menu_->DisposeMods(); // 실제 연결/UI/시계 장치보다 먼저 마지막 사건과 VM을 반납한다.
    DisposeLanRecovery(); // MOD 종료 사건 뒤에 저장 게시/늦은 callback을 닫는다.
    nativeStartupComplete_=0; // 호스트 최종 소멸의 부분 반납 뒤 합성 WM_DESTROY가 종료된 메뉴를 다시 정리하지 않게 한다.
    configuration_.onChanged = {}; // 부분 반납 중인 Client를 콜백으로 다시 읽지 않게 먼저 해제한다.
    connectionGlobals_->ShutdownDevices(); //최종App경계에서actual Node/Source순환을먼저끊는다.NativeState7/19의부분정리로대체하지않는다.
    menu_.reset();
    constructionGlobals_->ReleaseDevices(); //실제 Session/Host 정리 뒤 죽은 Client 장치를 다시 선택하지 않도록 함수 집합만 반납한다.
    nativePacketTable_.reset(); //실제Source/queue/Session반납뒤dataowner를해제하며Kernel/시계/표시자식보다늦게끌고가지않는다.
    titleBitmaps_.reset(); //실패로남은host픽셀도Screen/창반납전에회수하며원문정상free8/깊이감소를합성하지않는다.
    rendererFrame_.reset(); //현재 Frame의 표시 작업 배열/Pool 대여를 화면·원문 물리 소유자보다 먼저 반납한다.
    captureSequence_.reset(); //미완료 수집도 메모리를 반납하며 Stop/파일/새 안내를 강제로 실행하지 않는다.
    ClearThunderFlashes();
    audio_.reset(); // 월드의 반복 소리를 멈춘 뒤 음악 스레드를 합류하고 장치를 닫는다.
    disabledAudio_.reset(); // noAudio 이름표도 같은 월드 프로세스 해제 이후에 없앤다.
    kencloudGlobals_->BindRenderer(nullptr);renderer_.reset(); fonts_.reset(); cursor_.reset(); // 실제 장치 반납 전에 현재 opaque32 연결도 해제한다.
    screen_.reset();
    if (loadingFont_) DeleteObject(static_cast<HFONT>(loadingFont_));
    if (loadingBitmap_) DeleteObject(static_cast<HBITMAP>(loadingBitmap_));
    if (window_ && IsWindow(static_cast<HWND>(window_))) DestroyWindow(static_cast<HWND>(window_));
    if (resources_) FreeLibrary(static_cast<HMODULE>(resources_));
    UnregisterClassA(kWindowClassName, static_cast<HINSTANCE>(instance_));
    g_client = nullptr;
}

// 원본 WinMain. 옮기지 않은 단계는 원본 순서의 자리에 주석으로 남긴다.
int Client::Run() {
    const platform::ScopedNewHandler allocationHandler(options_.edition==o::OriginalEdition::Patch1078 ? ClientAllocationFailureHandler:std::get_new_handler()); // 등록 이전 Client 생성자와 CLI/malloc 전체의 실패를 포괄한다고 주장하지 않는다.
    if (options_.edition==o::OriginalEdition::Patch1078) staticStrings_->Initialize(10240); // 보호PE00438fe0의 실제0x2800→004b92b0이며 첫 경로/설정 해석보다 앞선다.
    // [원본] CreateMutexA("TitanicNetStormMutex"): 먼저 뜬 실행인지 기록한다(네트워크용). 원본 게임과 같이 띄울 때
    //        서로 영향을 주지 않도록 아직 만들지 않는다.
    // [원본] 명령줄이 "window"면 전체화면 설정을 무시한다 → options_.forceWindow.
    // [원본] FUN_00435cd0: 명령줄이 있으면 그것을, 없으면 실행 파일 위치를 게임 폴더로 삼는다 → options_.gameDirectory.
    // [원본] CD-ROM에서 직접 실행하면 안내 창을 띄우고 끝낸다 — 옮기지 않았다.
    instance_ = GetModuleHandleA(nullptr);
    EnableModernScreenDpi(); // 원본에 없던 현대 Windows DPI 처리이며 첫 HWND 생성 전에만 실행한다.
    // 아이콘·커서·로딩 그림은 원본 실행 파일의 리소스다. 게임 폴더에 원본 실행 파일이 있으면 자료로 열어 쓴다.
    for (const char* name : {"Netstorm.exe", "NETSTORM.EXE"}) {
        const auto path = options_.gameDirectory / name;
        if (!resources_ && std::filesystem::exists(path))
            resources_ = LoadLibraryExW(path.c_str(), nullptr, LOAD_LIBRARY_AS_DATAFILE | LOAD_LIBRARY_AS_IMAGE_RESOURCE);
    }
    // 원본 실행 파일이 없으면 같은 ID로 넣어 둔 제품 자체 리소스를 쓴다. (2026-12-27 CP1584: 원본 폴더 없이 만든 배포판에서도 아이콘·커서가 같게)
    const HMODULE resources = static_cast<HMODULE>(resources_ ? resources_ : instance_);

    WNDCLASSEXA windowClass{};
    windowClass.cbSize = sizeof windowClass;
    windowClass.style = kWindowClassStyle;
    windowClass.lpfnWndProc = WindowProcedure;
    windowClass.hInstance = static_cast<HINSTANCE>(instance_);
    windowClass.hIcon = resources ? LoadIconA(resources, MAKEINTRESOURCEA(kIconResource)) : LoadIconA(nullptr, IDI_APPLICATION);
    windowClass.hIconSm = resources
        ? static_cast<HICON>(LoadImageA(resources, MAKEINTRESOURCEA(kSmallIconResource), IMAGE_ICON, 16, 16, 0)) : nullptr;
    windowClass.hCursor = LoadCursorA(nullptr, IDC_ARROW);
    windowClass.hbrBackground = nullptr;
    windowClass.lpszClassName = kWindowClassName;
    if (!RegisterClassExA(&windowClass)) return 0;

    // "init window": 바탕 화면이 게임 화면과 같은 크기면 테두리 없는 창, 아니면 일반 창.
    DWORD style = WS_OVERLAPPEDWINDOW;
    if (GetSystemMetrics(SM_CXSCREEN) == screenWidth_ && GetSystemMetrics(SM_CYSCREEN) == screenHeight_) style = WS_POPUP;
    const HWND window = CreateWindowExA(0, kWindowClassName, "", style, CW_USEDEFAULT, CW_USEDEFAULT,
        kInitialWindowWidth, kInitialWindowHeight, nullptr, nullptr, static_cast<HINSTANCE>(instance_), nullptr);
    if (!window) return 0;
    window_ = window;
    // Windows 터치/펜이 같은 누름을 자체 우클릭으로 다시 합성하지 않게 게임 창에서만 끈다.
    if (!SetPropW(window,L"MicrosoftTabletPenServiceProperty",reinterpret_cast<HANDLE>(static_cast<std::uintptr_t>(1)))) throw std::runtime_error("Windows 길게 누르기 창 속성 설정 실패");
    RECT windowRect{}, clientRect{};
    GetWindowRect(window, &windowRect);
    if (options_.edition==o::OriginalEdition::Patch1078) spGlobals_->Store().Initialize(); //004391ed의 실제 공통 SP 초기화이며 옵션/화면/구름/Session보다 먼저 같은 장기 SP를 구성한다.
    GetClientRect(window, &clientRect);
    // 클라이언트 영역이 화면 크기가 되는 창 크기.
    windowWidth_ = ((clientRect.left - clientRect.right) - windowRect.left) + windowRect.right + screenWidth_;
    windowHeight_ = ((clientRect.top - clientRect.bottom) - windowRect.top) + windowRect.bottom + screenHeight_;
    MoveWindow(window, 0, 0, windowWidth_, windowWidth_, FALSE); // 원본은 높이 자리에도 폭을 넣는다.
    windowDc_ = GetDC(window);
    if (resources) loadingBitmap_ = LoadImageA(resources, MAKEINTRESOURCEA(kLoadingBitmapResource), IMAGE_BITMAP, 0, 0, LR_CREATEDIBSECTION);
    // 원본 EXE가 없는 데이터 전용 설치에서도 같은 147번 두루마리를 자체 리소스에서 읽는다. 원본이 제공한 그림이 있으면 우선 사용한다.
    if (!loadingBitmap_) loadingBitmap_ = LoadImageA(static_cast<HINSTANCE>(instance_), MAKEINTRESOURCEA(kLoadingBitmapResource), IMAGE_BITMAP, 0, 0, LR_CREATEDIBSECTION);
    loadingFont_ = CreateFontA(-MulDiv(kLoadingFontPoints, GetDeviceCaps(static_cast<HDC>(windowDc_), LOGPIXELSY), 72),
        0, 0, 0, FW_NORMAL, 0, 0, 0, DEFAULT_CHARSET, OUT_TT_ONLY_PRECIS, 0, 0, FF_SWISS, "Arial");
    // [원본] 레지스트리의 InstallMax·DiagResults는 여기서 읽지 않는다. CDDir 재귀와 다른 시작 CD 결과만 원문 위치에 기록한다.
    if (options_.edition==o::OriginalEdition::Patch1078) cdGlobals_->InitializeStartup(MakeWindowsCdPresenceHooks(&staticStrings_->FileNames())); //004392ed: 옵션/파일 해석 전에 같은 Client 캐시/경로 고리를 사용하고 별도0054db6c에 결과를 저장한다.

    // "init parse options"(FUN_004359f0): 설정을 시작 순서로 읽고 해석한다.
    if (!PumpMessages()) return 0;
    LoadNativeConfiguration(options_.settings,true);
    SaveOptions(); // 원본 FUN_004359f0 → FUN_00441d10(0): 설정 해석 전에 한 번 저장한다.
    InterpretOptions();
    if (!PumpMessages()) return 0;
    InitializeNativeTranslations(); //00438dc0의004dea00은 첫 번역된 창 제목보다 앞이며 언어 선택마다 다시 읽지 않는다.
    // [원본] 가상 메모리가 부족하면 경고 창을 띄운다 — 옮기지 않았다.
    SetWindowTextA(window, Translate(kWindowTitle).c_str());

    // "init screen" → "init palette": fortPal 이름을 GamePalSpec에 넣은 경로의 팔레트.
    screen_ = std::make_unique<Screen>(window_, windowDc_, screenWidth_, screenHeight_,&paletteLoaded_);
    screen_->SetPresentSize(presentWidth_, presentHeight_); // 7차: 창 클라이언트 영역의 목표 크기(FSR 해상도에서만 논리 크기와 다르다)를 먼저 알린다.
    screen_->Init();
    const auto palettePath = configuration_.PathSpec("GamePalSpec", configuration_.PathSpec("fortPal"));
    if (options_.edition==o::OriginalEdition::Patch1078) screen_->LoadNativePaletteFile(files_,palettePath,1); // 원문38dc0의첫4a4850도현재FILE/키/반납과clear1을사용하며9표캡처보다앞선다.
    else screen_->LoadPalette(GamePalette(files_.Read(palettePath)),options_.edition); // CD호스트의기존값형입구는별도판본으로유지한다.
    if (options_.edition==o::OriginalEdition::Patch1078) registeredMessages_.message=RegisterWindowMessageA("NETSTORMOOGABOOGA"); //00438dc0의 팔레트 뒤 원문 위치다. 서버 시작 통지도 같은 ID로 받는다.
    // [원본] 설치 검사(GameInstalledTest)·zacket·프로토콜 검사는 이 자리에서 하지 않는다.
    constexpr std::uint32_t clockEpoch=0x32c85780U; // 00461090이 time32에서 감산하는 원본 기준 초다.
    auto clockOrigin=ClientMilliseconds();std::uint32_t clockBase{}; // 고정 시각 대조는 기존0 기준·원점·최초 프레임 순서를 유지한다.
    if (!FixedClientTimeEnabled()) {
        const auto previousSecond=ClientUnixSeconds(); // 원본은 UTC 초가 바뀐 뒤 밀리초 원점과 time32 기준 초를 함께 잡는다.
        while (ClientUnixSeconds()==previousSecond) ::Sleep(1); // 바쁜 대기 대신 OS에 양보하고 같은 초 경계 정렬을 보존한다.
        clockOrigin=ClientMilliseconds();clockBase=static_cast<std::uint32_t>(ClientUnixSeconds())-clockEpoch;
    }
    *clock_ = o::GameClock(clockOrigin,clockBase); // 원본의 epoch 밀리초는 Wall/Game 두 계산의 DWORD 감김에 함께 들어간다.
    if (!FixedClientTimeEnabled()) *time_=clock_->Capture(ClientMilliseconds()); // 실제 InitFullTime의 최초 캡처로 첫 프레임 delta에 epoch 전체가 들어가지 않게 한다. 검사 모드의 frame 번호는 유지한다.
    if (options_.edition==o::OriginalEdition::Patch1078) clock_->BindSynchronizationTicks(localStateGlobals_->GameTicks(),localStateGlobals_); // 같은 실제0055b4ac와 owner를 보유하여 외부 공유 시계가 Client보다 오래 남아도 주소 대여를 유지한다.
    InitializeClientPlayerRecords(*this); // PATCH0043952c/CD00406200의 실제 판본별 Player 초기화이며 첫 메뉴 전에 같은 장기 기록을 구성한다.
    //00439537의초기ColorSort입력위치다.이캡처만으로미연결43b430검색/색띠전체를성공시킨것은아니다.
    colorSortInput_->CaptureWithPrimary(screen_->LogicalPalette());
    screen_->BindColorSortInput([owner=colorSortInput_] { return owner->Logical(); });
    // "init dib section"
    screen_->InitDibSection();
    if (!PumpMessages()) return 0;
    // "init fonts"(004a3ce0): 슬롯 표를 만들고 원본의 0번 글꼴을 캐시/GDI로 준비한다.
    std::string fontFace;
    configuration_.ReadString("fontFaceName", fontFace);
    fonts_ = std::make_unique<FontStore>(files_, FontFaceFromUtf8(fontFace));
    if (options_.userData) fonts_->SetUserCacheDirectory(options_.userData->Cache()); // 5차: 글꼴 캐시를 설치 폴더가 아닌 사용자 Cache에 둔다.
    ApplyExtendedFontForLanguage(); // 한국어/대체 출력은 공통 설정의 일반·굵은 글꼴, 일본어는 기존 Noto Sans JP를 사용한다.
    fonts_->Get();
    // "init screen mode": startInFullScreen이면 workingFullScreenFlags, 아니면 windowScreenFlags.
    std::uint32_t flags = static_cast<std::uint32_t>(configuration_.GetInt("workingFullScreenFlags"));
    if (configuration_.GetInt("startInFullScreen") == 0 || options_.forceWindow) flags = 0;
    // 원본과 다른 호환 DIB는 독점 DirectDraw 복구 표식을 만들지 않으며 남은 옛 표식 때문에 다음 실행을 창 모드로 강제하지 않는다.
    ClearFullScreenState();
    bool modeSet = false;
    if (flags != 0) {
        modeSet = screen_->SetMode(flags, windowWidth_, windowHeight_, initWindowPos_);
    }
    if (!modeSet) {
        flags = static_cast<std::uint32_t>(configuration_.GetInt("windowScreenFlags"));
        if (!screen_->SetMode(flags, windowWidth_, windowHeight_, initWindowPos_))
            throw std::runtime_error("init screen mode completely failed"); // 원본 로그 + assert.
    }
    // 원본 004a4fe0의 끝: 정해진 실제 모드를 설정에 적는다. --window는 시작 시에만 적용하고 저장된 사용자 선택을 바꾸지 않는다.
    const auto mode = screen_->Flags();
    PublishScreenMode();screenModeInitialized_=1; //원문004a4fe0의 끝에서 성공을 기록하며 Screen 재생성으로0복제하지 않는다.
    ApplyPresentationOptions(); // 7차: 설정의 안티앨리어싱/FSR과 FSR 표시 해상도에 맞춰 GPU 후처리 출력을 켠다(기본은 꺼짐이라 기존 GDI 경로 그대로다).
    InitializeNativeAudio(); // 원본 init sound의 기존 위치에서 같은 본체를 실행한다.
    // "init kernel"(FUN_00471930): Kernel은 멤버로 이미 만들어져 있다.
    gameplayGlobals_->WorldCells()=256; //00438dc0/004395df의 실제 kernel 뒤 명시00531928 store다. Session 생성에서 다시 쓰지 않는다.
    // "init renderer": 화면 장치와 같은 크기의 변경 표·프레임 캐시를 만든다.
    renderer_ = std::make_unique<Renderer>(screenWidth_, screenHeight_,options_.edition);
    kencloudGlobals_->BindRenderer(renderer_.get()); // Native renderer 존재 관문은 실제 현재 장치와 같은 수명을 사용한다.
    InitializeNativeRendererView();
    cursor_ = std::make_unique<Cursor>(resources_ ? resources_ : instance_, window_); // 원본 EXE가 없으면 제품에 넣은 같은 커서 18개다.
    if ((mode & ScreenMode::kSoftwareMouse) != 0) cursor_->BuildSoftware(screen_->Palette());
    screen_->ShowCursor(true);
    if (!PumpMessages()) return 0;
    // 초기 메뉴가 준비되기 전 현재 창에 원본147/Arial20 로딩을 확정 출력한다. 표시 여부가 WM_PAINT 예약만의 타이밍에 의존하지 않게 하며 별도 대기시간은 두지 않는다.
    InvalidateRect(window,nullptr,FALSE);UpdateWindow(window);GdiFlush();DwmFlush(); // 유효한 WM_PAINT 갱신을 실행한 뒤 Windows 합성 화면의 다음 표시까지 완료하여 빠른 메뉴 교체가 로딩을 덮지 않게 한다.
    // "init types"(FUN_0049ebb0): 타입·그림·타입 표.
    GameAssets::TypeDefinitionRead readType; // 원문49c160의 현재 FILE/키 정책은10.78의 실제 시작에서만 명시 사용한다.
    GameAssets::ShapeDatabaseRead readShapes; // 실제 자산 수명까지 같은 view/핸들 owner를 인계한다.
    if (options_.edition==o::OriginalEdition::Patch1078) { readType=[this](auto name) { return ReadNativeTypeDefinition(files_,name); };readShapes=[this] { return LoadNativeShapeDatabase(files_,options_.gameDirectory); }; } // 단가는 기존 TYPE의 cost를 사용하며 클론 일반 파일이 아카이브보다 먼저 선택된다.
    assets_ = std::make_unique<GameAssets>(files_, options_.edition, palettePath,std::move(readType),std::move(readShapes));
    if (options_.edition==o::OriginalEdition::Patch1078) {
        const auto cache=options_.userData ? options_.userData->Cache():platform::UserDataRoot::Resolve().Cache(); // 새 자동생성cache도 설치 경로에 쓰지 않는다.
        platform::UserDataRoot::EnsureDirectory(cache);
        colorSortInput_->InitializeCache(files_,cache/L"!color.dat",screen_->Colors().basic[1],[this] { // 원문43c4e0의소유자두표→43be30→FILE9표순서다.
            colorSortInput_->OwnerTables()->Initialize(colorSortInput_->Primary(),assets_->TypeTable().Types().size(),static_cast<std::uint32_t>(assets_->Find("bridge").block+o::kFirstAssetTypeNumber),kencloudGlobals_->WorldRedraw());
        }); // 호스트는TYPE크기확정직후·첫UI/World앞에서같은부모를설치한다.
    } else static_cast<void>(colorSortInput_->Rebuild(screen_->Colors().basic[1])); // CD호스트는기존값형계산을유지하며10.78파일부모를판본확인없이호출하지않는다.
    screen_->BindColorMaps([owner=colorSortInput_] { const auto& maps=owner->Maps();return GumpShadeMaps{maps[4],maps[6]}; }); // 실제cache의두행을화면명암에도사용한다.
    surfaceStorage_=MakeRawSurfaceStorage(*assets_,gameplayGlobals_->Authority(),gameplayGlobals_->GameAux()); // init squid/hash/spot의 실제 장기 물리를 메뉴보다 먼저 확보한다.
    surfaceStorage_->BindChecking(o::RawCheckingFlag{gameplayGlobals_->AiDebug().Checking()}); // 같은ClientDWORD를Editor/Session대여전부터빌리며새World에서0으로복제하지않는다.
    surfaceStorage_->BindDisplayDiagnostics(gameplayGlobals_->AiDebug().AssertionDetail(),[detail=&gameplayGlobals_->AiDebug().AssertionDetail()](std::string_view expression,std::string_view file,std::uint32_t line) { LogClientDisplayAssertion(*detail,expression,file,line); }); // 기존 Client 수명 상세 대여를 유지하고 TYPE/프레임 상세도 같은 오류 파일에 기록한다.
    surfaceStorage_->BindGraphTrace([this](auto level,auto text) { WriteDiagnosticLog(level,text); }); // Graph의 원문 로그도 현재 Client 필터/들여쓰기/FILE 수명을 직접 사용한다.
    if (options_.edition==o::OriginalEdition::Patch1078) surfaceStorage_->EnablePatchDestroyDiagnostics(); // 실제 첫 Editor/Session 전부터 원문 공통 삭제의 정상 복귀 진단을 같은 Client에 연결한다.
    if (options_.edition==o::OriginalEdition::Patch1078) surfaceStorage_->BindPostPopDevices({[this](auto owner,auto object,auto added) {
        if (surfaceStorage_->ownerMode.challenge || std::bit_cast<std::int32_t>(owner)<1) return;const auto rows=playerRecords_->Records();const auto at=std::size_t(owner)*180U+0xb0;if (at>rows.size() || 4>rows.size()-at) throw std::out_of_range("공통AI통지의현재Player물리범위");
        std::uint32_t brain{};for (std::size_t byte=0;byte<4;++byte) brain|=std::uint32_t(rows[at+byte])<<(byte*8); //4166e0은현재brain비영일때만실제큰AI몸체를호출한다.
        if (brain) { auto& session=gameplayGlobals_->RequireSession();const auto runtimePin=gameplayGlobals_->PinCurrentRuntime(session);session.NotifyAiObject(owner,object,added); } //실제선택된AI호출동안전체현재World를보유하며대기중이전World를고정하지않는다.
    },[this] { return gameplayGlobals_->player.battleOwner; },[this] {
        const auto& selection=gameplayGlobals_->selection;if (!selection.mouseType) return;const auto found=surfaceStorage_->Connections().FindTypeAt(std::bit_cast<float>(selection.remembered[0]),std::bit_cast<float>(selection.remembered[1]),selection.mouseType);
        if (!found.value || (selection.selected && selection.selected!=found.value)) return;auto& session=gameplayGlobals_->RequireSession();const auto runtimePin=gameplayGlobals_->PinCurrentRuntime(session);session.RecheckCurrentSelection(); //da650의실제Select필요위치만현재UI/전체World를보유하며미선택은원문그대로자연반환한다.
    }}); //World없는메뉴도같은현재Player/기억선택을읽으며0상수/AI성공을주입하지않는다.
    if (options_.edition==o::OriginalEdition::Patch1078) surfaceStorage_->BindTransmissionDevices({[this](auto packet) {
        const auto registry=connectionGlobals_; //실제장기표만보유하고지난Session/새전송을만들지않는다.
        for (std::uint32_t owner=1;owner<9;++owner) { //4e2e30의Player→현재NULL연결→현재로컬제외순서뒤같은버퍼로대상별가상+4를부른다.
            const auto players=playerRecords_->Records();const auto offset=std::size_t(owner)*180U+0x50;if (offset>=players.size()) throw std::out_of_range("Squid방송의현재Player물리범위");if (!(players[offset]&1U)) continue;
            const auto token=registry->Cleanup().transceivers[owner];if (!token || owner==gameplayGlobals_->player.battleOwner) continue;const auto source=registry->PacketSources()->Resolve(registry->Node(token));if (!source) throw std::logic_error("Squid방송의선택된실제Source수명미공개");registry->SendDirect(token,packet); //방송에서이미선택한가상+4이며4e2dc0관문을추가반복하지않는다.
        }
    },[this](auto target) { if (target<=0 || target>=9) return false;const auto players=playerRecords_->Records();const auto offset=std::size_t(target)*180U+0x50;if (offset>=players.size()) throw std::out_of_range("Squid대상의현재Player물리범위");return (players[offset]&1U)!=0; },[this](auto target,auto packet) {
        const auto registry=connectionGlobals_;const auto token=registry->Cleanup().transceivers[static_cast<std::size_t>(target)];std::optional<NativeBattleSource> source; //직전48f4b0이통과한1..8의현재노드만보유하고새Source를만들지않는다.
        if (token) { source=registry->PacketSources()->Resolve(registry->Node(token));if (!source) throw std::logic_error("Squid대상송신의실제Source수명미공개"); } //NULL연결은Source요구없이기존4e2dc0에서자연반환한다.
        static_cast<void>(registry->SendMutableNative(target,packet,playerRecords_->Records(),[owner=surfaceStorage_](auto expression,auto file,auto line) { owner->AssertDisplay(expression,file,line); })); //선택된실제backend의observer와큐만한번실행하며수신/성공값을합성하지않는다.
    }}); //실제Client장치만첫Factory/Host/World전에고정하며observer표는기존실제전송owner가유지한다.
    if (options_.edition==o::OriginalEdition::Patch1078) surfaceStorage_->BindPlayerRegularState(std::shared_ptr<o::PlayerWorldState>(gameplayGlobals_,&gameplayGlobals_->player)); // Native 장치 뒤/첫 메뉴 전에 같은 두owner 주소만 연결하고 값/Player배열은 초기화하지 않는다.
    if (options_.edition==o::OriginalEdition::Patch1078) surfaceStorage_->BindResourceDevices({[this]()->o::GameRandom& { return randomGlobals_->Game(); },[this](auto sid) {
        auto& session=gameplayGlobals_->RequireSession();const auto runtimePin=gameplayGlobals_->PinCurrentRuntime(session);session.CheckCarrierPostPop(sid); //원문cc가실제선택된위치만현재전체owner를요구한다.
    },[this](auto sid,auto event,auto count,auto payload) {
        auto& session=gameplayGlobals_->RequireSession();const auto runtimePin=gameplayGlobals_->PinCurrentRuntime(session);return session.HandleDamageableResourceRegular(sid,event,count,payload); //실제 피해 사건이 선택된 하위에서만 같은 현재 전체 Runtime을 보유한다.
    },[this](auto sid) {
        auto& session=gameplayGlobals_->RequireSession();const auto runtimePin=gameplayGlobals_->PinCurrentRuntime(session);session.StartResourceConstruction(sid); //현재 Form 관문을 통과한 건설 재시도만 같은 부모에 전달한다.
    },[this](auto sid,auto flags) {
        auto& session=gameplayGlobals_->RequireSession();const auto runtimePin=gameplayGlobals_->PinCurrentRuntime(session);return session.DestroyResourceObject(sid,flags); //선택된 실제 가상 삭제의 수락/거부와 부분 효과를 보존한다.
    },[this](auto sid,auto operation) { o::RawGeyserAiRegistration registration(options_.edition,playerRecords_->Records());registration.BindPatch([this](auto token,auto number,auto value) { auto& session=gameplayGlobals_->RequireSession();const auto runtimePin=gameplayGlobals_->PinCurrentRuntime(session);session.NotifyGeyserAi(token,number,value); });registration.Register(sid.value,operation); },[this](auto sid,auto event,auto count,auto payload) {
        auto& session=gameplayGlobals_->RequireSession();const auto runtimePin=gameplayGlobals_->PinCurrentRuntime(session);return session.HandleCarrierResourceRegular(sid,event,count,payload); // 비3 사건의 실제 Carrier 본체만 현재 전체 Runtime 안에서 호출한다.
    }}); // 실제 Player/자연 사건 관문 뒤에만 큰 하위를 선택하며 없는 Runtime을 성공으로 합성하지 않는다.
    if (options_.edition==o::OriginalEdition::Patch1078) surfaceStorage_->BindProcessDevices({[this] { return gameplayGlobals_->selection.selected; },[this] {
        if (gameplayGlobals_->Borrowed()) { auto& session=gameplayGlobals_->RequireSession();const auto runtimeOwner=gameplayGlobals_->PinCurrentRuntime(session);ClearClientUserSelection(*this); }else ClearClientUserSelection(*this); //실제선택효과가현재Session을필요로하면전체owner를보유하고빈선택은기존자연반환을사용한다.
    }}); //가짜선택0/가짜World/새대여없이실제현재장치만첫Host앞에연결한다.
    if (options_.edition==o::OriginalEdition::Patch1078) surfaceStorage_->BindFlareDevices({std::shared_ptr<const double>(localStateGlobals_,&localStateGlobals_->LoginEnd()),[this](auto x,auto y,auto name,auto flags) { WorldAudio().Sounds().PlayNameAt(x,y,name,flags); }}); // 같은005c85f0과 실제 위치 소리를 첫 효과 앞에 보존한다.
    if (options_.edition==o::OriginalEdition::Patch1078) surfaceStorage_->BindManaDevices({std::shared_ptr<const RawCameraViewState>(gameplayGlobals_,&gameplayGlobals_->Camera().Snapshot()),[this](auto x,auto y,auto name) { WorldAudio().Sounds().PlayNameAt(x,y,name,0); }}); // 같은0059a900 snapshot과 실제 소리만 첫 미션 전에 빌린다.
    if (options_.edition==o::OriginalEdition::Patch1078) {
        const auto wallet=std::make_shared<o::RawAiWallet>([current=gameplayGlobals_] { return current->RequireSession().BorrowAiWalletMemory(); },[records=playerRecords_]() -> std::span<const std::uint8_t> { return records->Records(); },o::AiWalletReads{[storage=surfaceStorage_.get()] { return storage->ownerMode.challenge; },[this] { return menu_ ? menu_->NativeMissionDemo()!=0:false; }}); // NULL brain은 Session 없이 원문처럼 반환하고 실제 비영 본체만 현재 Runtime을 요구한다.
        surfaceStorage_->BindRewardDevices({std::shared_ptr<o::ScrambledSpStore>(spGlobals_,&spGlobals_->Store()),std::shared_ptr<const std::uint32_t>(gameplayGlobals_,&gameplayGlobals_->world.editor),[this] { if (!menu_) throw std::logic_error("SP 표시의 실제 현재 메뉴 장치 미연결");menu_->RefreshStormPower(); },[wallet](auto owner,auto amount) { wallet->Credit(owner,amount); }}); // aliasing owner가 실제 SP/editor/Player 물리를 보존하며 seed나 값은 쓰지 않는다.
    }
    if (options_.edition==o::OriginalEdition::Patch1078) surfaceStorage_->BindDeletionDevices({[this](auto x,auto y,auto type) { RawUserSelection selection(surfaceStorage_->pool,surfaceStorage_->types,gameplayGlobals_->selection.SelectionState(),{});selection.Remember(x,y,type); },[this](auto) { WorldAudio().Sounds().PlayByName("unitLost.wav",0,0,0,1,0); }}); // 기억점은 현재 TYPE 관문을 실행하며 소리는 같은 전역 Player를 사용한다.
    if (options_.edition==o::OriginalEdition::Patch1078) surfaceStorage_->BindDamageableDevices({std::shared_ptr<o::ContainedFinderState>(gameplayGlobals_,&gameplayGlobals_->finder),std::shared_ptr<const std::uint32_t>(gameplayGlobals_,&gameplayGlobals_->FortKeepGenus()),
        [this](auto sid) { auto& current=gameplayGlobals_->RequireSession();const auto pin=gameplayGlobals_->PinCurrentRuntime(current);current.EmitDamageableCollapse(sid); },
        [this](auto sid) { auto& current=gameplayGlobals_->RequireSession();const auto pin=gameplayGlobals_->PinCurrentRuntime(current);current.EmitDamageableExplosion(sid); },
        [this](const o::DamageableSoundEvent& event) { auto& sounds=WorldAudio().Sounds();if (event.sound==o::DamageableSound::PriestFree) sounds.PlayByName("priestFree.wav",0,0,0,1,0);else sounds.PlayNameAt(event.x,event.y,event.sound==o::DamageableSound::Collapse ? "collapse.wav":"explosion.wav",0); },
        [this](auto x,auto y,auto type,auto word) { auto& current=gameplayGlobals_->RequireSession();const auto pin=gameplayGlobals_->PinCurrentRuntime(current);current.SpawnReleasedPriest(x,y,type,word); },
        [this](auto sid,auto index,auto random) { auto& current=gameplayGlobals_->RequireSession();const auto pin=gameplayGlobals_->PinCurrentRuntime(current);current.DropDamageableDude(sid,index,random); },
        [this](auto x,auto y,auto flags,auto owner) { auto& current=gameplayGlobals_->RequireSession();const auto pin=gameplayGlobals_->PinCurrentRuntime(current);current.DropDamageableIsland(x,y,flags,owner); }}); // 자연 관문은 장기 몸체가 처리하며 실제 큰 효과만 선택 위치에서 현재 전체 owner를 요구한다.
    if (options_.edition==o::OriginalEdition::Patch1078) surfaceStorage_->BindDaisFinish([this](auto sid) {
        auto& current=gameplayGlobals_->RequireSession();const auto pin=gameplayGlobals_->PinCurrentRuntime(current);current.FinishDaisSacrificeForDeletion(sid);
    }); // 실제 제단24가 선택될 때만 같은 전체 Runtime을 보유하고 기존449b30 전체 본문을 호출한다.
    surfaceStorage_->BindSavedGame(localStateGlobals_->SavedGame()); //현재저장게임관문도World없는받침prefix와같은주소를빌린다.
    if (options_.edition==o::OriginalEdition::Patch1078) {
        o::ContentLifetimeHooks content;
        content.cancelCursor=[this] {
            if (gameplayGlobals_->Borrowed()) { auto& session=gameplayGlobals_->RequireSession();const auto pin=gameplayGlobals_->PinCurrentRuntime(session);session.CancelCursorForState(); }
            else CancelClientCursorForState(*this,*surfaceStorage_); // 실제 Session 밖에서도 같은 현재 전역/Project/dirty를 사용한다.
        };
        content.localNotice=[this](auto code) { Input().PushCommand(code,0,0); };
        content.sound=[this](auto x,auto y) { WorldAudio().Sounds().PlayNameAt(x,y,"guy.wav",0); };
        content.remoteNotice=[this](auto player) {
            const auto header=gameplayGlobals_->GameAux()->ContentIncomeHeader();std::array<std::uint8_t,8> packet;CurrentAllocationBytes(packet); //40abe0은4BYTE만 쓰며 스택 예약의 나머지는 초기화하지 않는다.
            packet[0]=static_cast<std::uint8_t>(header.protocol&0x7fU);packet[1]=header.message;packet[2]=static_cast<std::uint8_t>(header.length);packet[3]=static_cast<std::uint8_t>(header.length>>8); // 실제df230은 최소 길이 보정 없이 현재 WORD를 쓴다.
            const auto registry=connectionGlobals_;std::optional<NativeBattleSource> source;
            if (player<registry->Cleanup().transceivers.size()) { const auto token=registry->Cleanup().transceivers[player];if (token) { source=registry->PacketSources()->Resolve(registry->Node(token));if (!source) throw std::logic_error("Content 수입의 실제 Source 수명 미공개"); } }
            static_cast<void>(registry->SendMutableNative(std::bit_cast<std::int32_t>(player),packet,playerRecords_->Records(),[storage=surfaceStorage_](auto expression,auto file,auto line) { storage->AssertDisplay(expression,file,line); })); // 기존4e2dc0의 현재 Player/NULL/observer/실제 송신을 그대로 선택한다.
        };
        surfaceStorage_->BindContentDevices({std::shared_ptr<const std::uint32_t>(gameplayGlobals_,&gameplayGlobals_->cursor.preview),std::shared_ptr<const std::uint32_t>(gameplayGlobals_,&gameplayGlobals_->player.battleOwner),std::shared_ptr<const std::uint32_t>(gameplayGlobals_,&gameplayGlobals_->finder.containedType),std::move(content)}); // 값을 복사/초기화하지 않고 실제 현재 주소만 공유한다.
    }
    surfaceStorage_->BindContentCommand([this](auto code,auto x,auto y) { Input().PushCommand(code,std::bit_cast<std::int32_t>(x),std::bit_cast<std::int32_t>(y)); }); //실제내용물UI통지는같은입력큐에예약한다.
    rendererFrame_->BindSurfaceDisplay(); //첫World전자체Renderer/카메라의현재getter만설치하며그리기/카메라/게임진행은실행하지않는다.
    if (options_.edition==o::OriginalEdition::Patch1078) {
        constructionGlobals_->Bind(surfaceStorage_,gameplayGlobals_,trace_->buildReplay);constructionGlobals_->BindDevices(MakeClientConstructionDevices(*this));constructionGlobals_->BindBacking(spGlobals_,playerRecords_,gameplayGlobals_->BattleOptionsOwner());constructionGlobals_->BindRandom(randomGlobals_); //최초메뉴전같은난수owner만결합하며초기화/소비는하지않는다.
        surfaceStorage_->BindCarrierReplenishment([owner=std::weak_ptr<ClientConstructionGlobals>(constructionGlobals_)] { const auto current=owner.lock();if (!current) throw std::logic_error("장기 Carrier의 실제 건설 owner 반납 뒤 보충 호출");current->ReplenishNuggets(); }); //강한Storage역참조순환없이선택호출끝까지실제장기owner를보유한다.
        surfaceStorage_->BindBuriedResource(std::shared_ptr<o::GameRandom>(randomGlobals_,&randomGlobals_->Game()),[owner=std::weak_ptr<ClientConstructionGlobals>(constructionGlobals_)](auto value) { const auto current=owner.lock();if (!current) throw std::logic_error("장기 오벨리스크의 실제 보상 owner 반납 뒤 선택");return current->GemReward().Choose(value); }); //같은난수와선택호출의실제보상owner수명만유지하며Storage순환은만들지않는다.
        constructionGlobals_->BindRegionContext(kencloudGlobals_); //현재실제redrawowner만결합하고섬/Player/캐시/난수는초기화하지않는다.
        surfaceStorage_->BindFenceAlliances([owner=std::weak_ptr<ClientPlayerRecords>(playerRecords_)](auto row,auto column) { const auto current=owner.lock();if (!current) throw std::logic_error("장기 펜스의 실제 Player 반납 뒤 동맹 선택");if (row>=9 || column>=9) throw std::out_of_range("장기 펜스의 현재 동맹 행/열 범위");return current->Alliances()[row*9+column]; }); //실제동맹BSS를선택호출동안만pin하고Player배열을초기화하지않는다.
        surfaceStorage_->BindPlayerRecords(playerRecords_); // 삭제의 주소 소비 시점마다 같은 실제 Player owner/base를 읽으며 초기화하지 않는다.
        surfaceStorage_->BindResidenceDevices(std::shared_ptr<const o::TerrainBitmapState>(gameplayGlobals_,&gameplayGlobals_->TerrainBitmaps()),[owner=std::weak_ptr<ClientConstructionGlobals>(constructionGlobals_)] { const auto current=owner.lock();if (!current) throw std::logic_error("거주 구역의 실제 장기 설정 owner 반납");return current->CurrentThemeMode(); }); // 첫 메뉴 전 현재 지형/설정 주소만 연결한다.
        surfaceStorage_->BindVortexDevices(MakeClientVortexDevices(constructionGlobals_)); // 첫 메뉴 전에 같은 장기 상승/섬 getter만 연결한다.
        surfaceStorage_->BindRegionLifecycle(
            [owner=std::weak_ptr<ClientConstructionGlobals>(constructionGlobals_)](auto sid,auto player) { const auto current=owner.lock();if (!current) throw std::logic_error("장기 신전 owner 반납 뒤 가상74 선택");current->VortexOwner().Set(sid,player); },
            [owner=std::weak_ptr<ClientConstructionGlobals>(constructionGlobals_)](auto sid,auto flags) { const auto current=owner.lock();if (!current) throw std::logic_error("장기 신전 owner 반납 뒤 삭제 선택");current->VortexPre().PreDestroy(sid,flags); },
            [owner=std::weak_ptr<ClientConstructionGlobals>(constructionGlobals_)](auto x,auto y) { const auto current=owner.lock();if (!current) throw std::logic_error("장기 영역 owner 반납 뒤 갱신 선택");current->Regions().UpdateNative(x,y); }); //Storage→owner는약하게빌려참조순환없이실제선택호출만pin한다.
    } //첫메뉴/Session전에실제장치/backing만보유하며SP/Player/World를초기화하지않는다.
    if (options_.edition==o::OriginalEdition::Patch1078) surfaceStorage_->BindAttackSound(WorldAudio().Names(),[this](auto x,auto y,auto token) { WorldAudio().Sounds().PlayOnceAt(x,y,token,0,0); }); // 첫 메뉴/Session 전에 실제 소리 토큰과 같은 Client 장치를 결합한다.
    surfaceStorage_->BindGraphClock([this] { return clock_->GameSeconds(ClientMilliseconds()); }); // 삭제 Graph의 두 시각 읽기도 같은 현재 Client 시계를 쓴다.
    surfaceStorage_->BindAllocationDiagnostics([this] { DumpObjectDiagnostics(); },[this](std::string_view name) { if (name!="BridgesKilled" || !menu_) throw std::logic_error("CD SID 회수의 현재 Tell UI 미연결");menu_->ShowSidRecoveryNotice(); }); //CD 소진의 객체/상세/대화상자는 기존 Client 부모를 공유한다.
    surfaceStorage_->Processes().BindDevices(kernel_,time_); // 첫 메뉴/World보다 먼저 실제 같은 Kernel/현재 프레임을 장기 Host에 연결한다.
    BindClientKernelDiagnostics(kernel_,surfaceStorage_,gameplayGlobals_,options_.userData ? options_.userData->Diagnostics() : options_.gameDirectory,options_.userData.has_value()); // 소진은 요약만 쓰고 빈 슬롯 단언은 같은 현재 Client 장치에 정상 복귀한다.
    // 원문469fc0/469f60은 소비 시점의00594fbc를 읽는다. 실제 물리 설치 뒤·최초 음악 Start 앞에서 같은 owner를 고정 수명으로 빌린다.
    // 근거: docs/exe/cpp-scene-current-battle-20261101.md. cleanup의 음악 Start 뒤 battle0 쓰기 순서는 그대로 유지한다.
    if (options_.edition==o::OriginalEdition::Patch1078) WorldAudio().BindCurrentBattle([storage=surfaceStorage_] { return storage->ownerMode.battle ? 1U : 0U; });
    // 희생 의식과 메타 대기실의 음악은 그 상황이 끝날 때까지 이어진다. 곡 기한이 지날 때 같은 현재 월드에 묻는다. (2026-12-30 CP1600: CM-AUD-1)
    if (options_.edition==o::OriginalEdition::Patch1078) WorldAudio().BindCurrentWorld([game=gameplayGlobals_] { return game->player.playerKnown; },[game=gameplayGlobals_] { return game->player.battleOwner; },
        [storage=surfaceStorage_](std::uint32_t player) { return SceneSacrificing(*storage,player); },[storage=surfaceStorage_,game=gameplayGlobals_,challenge=challengeGlobals_] { return SceneWaitingRoom(storage->ownerMode.challenge,game->player,*challenge); });
    LoadClientRootServerList(*this); // 원문 설치 자료 순서를 유지하되 자동 저장된 사용자 홈 파일을 먼저 읽는다.
    if (!PumpMessages()) return 0;
    // [원본] 송수신기, squid 목록(120000), 좌표 해시, spot 배열, 영상, Guide, 그래프,
    //        전체 명령 표, 연락처, HTTP 서버는 남으며 인트로 감지와 지도 모드의 실제 부모는 아래에 연결한다.
    // 원본 00438dc0 "loadContactList" 다음의 FUN_00469fc0: 전투 밖이므로 메뉴 곡 ser22.mus로 시작한다.
    if (options_.edition==o::OriginalEdition::Patch1078) InitializeClientIssueCommands(*this); //004397f5의 네 초기 등록은 뒤 map mode의 format/back/front보다 먼저 실행한다.
    if (options_.edition==o::OriginalEdition::Patch1078) DetectIntroAvailability(); // 원문 detect intro는 issueCommand 뒤·최초 메인 버튼 생성 전에 한 번 실행한다.
    if (audio_) audio_->StartScene(false);
    if (options_.edition==o::OriginalEdition::Patch1078) InitializeClientChatManager(*this); //00439840의 실제 map mode 시작이며 메뉴/Session 생성보다 먼저 같은 현재 manager/명령표를 구성한다.
    fortBadges_->ResetCounts(); // 원본0043984a는 Chat 시작 다음의 같은 장부 count reset이며 매 Session 생성 때 반복하지 않는다.
    if (options_.edition==o::OriginalEdition::Patch1078) connectionGlobals_->PacketDelays()->ResetDefault(); //439863의 최초 지도 모드에서 원문00543600을 선택하며 기존 연결 큐를 재설정하지 않는다.
    if (options_.edition==o::OriginalEdition::Patch1078) RequestInitialTitleBitmap(localStateGlobals_->State().next); //439859의원문startup42/next+8c0.호스트/CD메뉴캐시로대체하지않는다.
    nativeStartupComplete_=1; // 원문00439919의 초기화 완료는 첫10칸 카메라 위치 복사보다 먼저 기록한다.
    if (options_.edition==o::OriginalEdition::Patch1078) InitializeSavedCameraPositions(gameplayGlobals_->Camera().SavedPositions()); //00439928의 최초10칸 쓰기이며 일반 미션/Renderer 재시작에서는 반복하지 않는다.
    if (options_.edition==o::OriginalEdition::Patch1078) InitializeConstructionHistory(gameplayGlobals_->Camera().ConstructionHistory()); //원문0043994c의 최초5칸 쓰기다. 새 미션/Session/Renderer마다 반복하지 않는다.
    // 현재 UberGump는 단일 플레이 메뉴/브리핑과 저장 미션의 지형·선택·이동 월드를 연결한다.
    if (ready) ready(*this);
    else { menu_ = std::make_unique<UberGump>(*this); if (!options_.mission.empty()) menu_->StartMission(options_.mission); }

    if (options_.edition==o::OriginalEdition::Patch1078) gameplayGlobals_->cursor.recorder=1; //495860의 장기 기록기 식별자를 UI 초기화 뒤/첫 프레임 전에 설치한다. 실제 FILE은 원문처럼 기록 시작 때 연다.

    // 메인 루프(docs/exe/main-loop.md 2절). 옮기지 않은 단계는 순서의 자리에 적는다.
    while (true) {
        // 0. 창이 활성이면 설정한 우선순위로, 아니면 보통으로.
        const int wanted = (surfaceStorage_->ownerMode.challenge || !active_) ? 0 : highPriority_; //원문은 challenge/비활성 때0이며 그 외 raw 요청을 그대로 비교한다. MP 양성 분기는 정적 연결만 한다.
        const int current = GetThreadPriority(GetCurrentThread());
        const auto priority=PlanNativeThreadPriority(wanted,current);
        if (priority.change) SetNativeThreadPriority(priority.priority); //원문처럼 GetCurrentThread를 다시 조회하고 OS BOOL 반환은 검사하지 않는다.
        screen_->BeginFrameOutput(); // 향상은 이번 원본 프레임의 팔레트/부분 출력을 완성 화면까지 모은다.
        // 1. 시각 고정(FUN_00460e90). 검사 전용 고정 시각 모드에서는 먼저 가상 시계를 한 프레임 전진한다(기본 OS 시계에서는 아무것도 하지 않는다, 2026-11-09 추가).
        AdvanceFixedClientTime();
        *time_ = clock_->Capture(ClientMilliseconds());
        if (options_.edition==o::OriginalEdition::Patch1078) surfaceStorage_->SoundState().frame=static_cast<std::uint32_t>(time_->number); // NoWorld를 포함한 모든 호출자는 같은 현재 하위DWORD 프레임을 읽는다.
        if (menu_) { try { menu_->Tick(); }catch (const TitleBitmapQuit&) { return 0; } } //시작435b30의실제WM_QUIT만정상종료로연결한다.파일/표시예외는숨기지않는다.
        // 3. 재생 중인 효과음 수를 다시 센다(FUN_004a8e60). 2는 위 실제 상태 전환 부분이다.
        if (audio_) audio_->CountPlaying();
        if (menu_) menu_->PollMissionPackets(); //4의 원문 위치에서 로컬 미션/Editor 큐를 진행한다. 외부 송수신기/5~6의 시간 동기화·주기 내보내기는 별도 MP 복원 범위다.
        // 7. 쌓인 창 메시지를 모두 처리한다. WM_QUIT이면 끝낸다.
        MSG message;
        // 큐가 빌 때까지 꺼내 창 프로시저로 보낸다.
        while (PeekMessageA(&message, nullptr, 0, 0, PM_REMOVE | PM_NOYIELD)) {
            if (message.message == WM_QUIT) return static_cast<int>(message.wParam);
            TranslateMessage(&message);
            DispatchMessageA(&message);
            RethrowWindowException(); // 7차: 창 프로시저에서 잡은 예외를 메인 루프의 같은 위치로 되돌린다.
        }
        // 8. 원본 튜토리얼 안내(FUN_00463f70)의 현재 프레임을 입력보다 먼저 실행한다.
        if (menu_) menu_->MissionFrame();
        // 9. 입력·명령 처리(FUN_004d62b0). 0이 아니면 종료 절차다.
        if (beforeInput) {
            if (inputHookError) { try { beforeInput(*this); } catch (const std::exception& error) { inputHookError(error.what()); } } // 4차 MCP: 잘못된 입력 도구 호출은 응답 오류로 돌리고 게임은 계속한다.
            else beforeInput(*this);
        }
        if (menu_) menu_->ModsBeforeInput(); // 사람/MCP 입력 뒤 원래 입력 소비 직전만 모드 예약을 확정한다.
        if ((input && input(*this)) || (!input && menu_ && menu_->Input())) {
            screen_->SetMode(ScreenMode::kFallbackWindowed, windowWidth_, windowHeight_, initWindowPos_);
            SendMessageA(window, WM_CLOSE, 0, 0);
            continue;
        }
        // 10. 원본439abe는 실제 Moviegump가 소유하는54dc58의 양수만 검사한다. 게임 시계 정지와 구별하며 영상 중에도 아래 idle은 실행한다.
        if (movieUpdatePauseDepth_<=0) {
            // 원본439ad3의 설정 저장은439b13의 가상 소멸/OnExit 예약보다 먼저다.
            if (configuration_.Configuration().changed) SaveOptions();
            if (menu_) menu_->PollConnectionHealth(); //439ad8의 실제 연결 감시/서버 이전과439ae3 타이머는 입력 뒤·Ambient/Wind 앞이다.
            UpdateAmbientSound(); //00439aeb는 같은 난수를 소비하는 Wind 바로 앞이며 noAudio/게임 정지로 생략하지 않는다.
            surfaceStorage_->UpdateAmbientWind(randomGlobals_->Game()); //00439af0의 Movie 잠금 없는 가지이며 게임 시계 정지/메뉴 여부와 무관하게 같은 난수를 소비한다.
            UpdateMonitorTime(); //00439af5는 Wind 뒤이며 게임 시계 정지/장치 없는 음향과 무관하다.
            RunClientBridgeDecay(*this); //00422bc0은 메뉴에서도 실행하며 위치 소리469f60보다 먼저 현재 다리 수명/파괴를 처리한다.
            if (audio_ && !(menu_ && menu_->FinalEndingActive())) audio_->SceneFrame(); // 엔딩 동안 결과 곡을 날씨/다음 전투 곡으로 교체하지 않는다. 469f60은 미니맵/Gump/Kernel보다 앞이다.
            if (menu_) menu_->RefreshMinimap(); //481320은 게임 시계 정지와 무관하다.
            if (menu_) menu_->CleanupGumps(); //439b13→4662b0: 이 단계가 예약한 입력은 다음 Input에서만 소비한다.
            if (menu_) menu_->IdleGumps(); //439b18→464170: 정리 뒤·Kernel 앞의 같은 표 한 번이다.
            if (menu_) menu_->PrepareKernelFrame(); // 같은 실제 시각/연결/AI 입력을 준비하며 Kernel은 호출하지 않는다.
            kernel_->RunFrame();
            if (menu_) menu_->FinishKernelFrame(); // 모든 원문 프로세스가 같은 슬롯 순회를 끝낸 뒤 표시를 수집한다.
            if (menu_) menu_->PollBattleResources(); //439b34의486bc0은 Kernel 뒤/실제 주기 저장 앞이며 게임 정지 중에도 현재 게임시각 관문을 사용한다.
            if (surfaceStorage_->ownerMode.battle) gameplayGlobals_->RequireSession().PollReconnectSave(); //00439b39의 주기 저장은 Kernel 뒤/시간 안내 앞이며 게임 정지 중에도 실제 wall을 사용한다.
            if (menu_) menu_->PollBattleCompletion(); //439b3e의44ac30은주기저장뒤시간안내앞이며내부의실제battle/mission/State관문을사용한다.
            if (menu_ && surfaceStorage_->ownerMode.battle && gameplayGlobals_->ShowGameTime()) menu_->ShowGameTimeMessage(); //00439b43..64는영상갱신잠금없는가지에서만현재전투/표시값을읽는다.
        } else if (menu_) menu_->IdleGumps(); //439b69: 영상 갱신 잠금 중에도 Idle만 계속 실행한다.
        if (menu_) menu_->Frame(); // 합성/그리기 경계는 양쪽 가지 모두 유지하며 State Tick과 합치지 않는다.
        // 11. 프레임 제한 + 그리기.
        Frame();
        if (trace_->heapTrace) WriteDiagnosticLog(29,"allocated = "+std::to_string(std::bit_cast<std::int32_t>(trace_->heapAllocated))+"\n"); //438dc0/4395df 공통 Frame 뒤다.437f0은 실제 단일RET이므로 새 힙 순회/집계를 합성하지 않는다.
        ConsumeChatInputToggle(chatWindowGlobals_->inputLineOff,[this] { if (menu_) menu_->ToggleChatInput(); }); //원문439b96: 양쪽 갱신 가지의 그리기 뒤/커서·Sleep 앞에서 한 번 전환하고0을 쓴다.
        if (menu_) menu_->ModsAfterFrame(); // 실제 Kernel/표시/채팅 전환 뒤 같은 경계의 사건을 발행한다.
        if (afterFrame) afterFrame(*this);
        // 12. 커서 위치를 읽어 같은 자리에 다시 놓고(원본 그대로, 목적 미확인), 설정한 만큼 쉰다.
        POINT cursor{};
        GetCursorPos(&cursor);
        SetCursorPos(cursor.x, cursor.y);
        if (sleepPerLoop_ != 0) Sleep(static_cast<DWORD>(sleepPerLoop_));
        // 13. 원문439c33의 Sleep 뒤 Player 결과 알림이다. known/battle이 아닌 메인 화면은 Session을 요구하지 않는다.
        if (gameplayGlobals_->player.playerKnown && surfaceStorage_->ownerMode.battle) gameplayGlobals_->RequireSession().NotifyPlayerResults();
    }
}

// 소리·음악 묶음이다. noAudio이거나 초기화 전이면 널이다.
ClientAudio* Client::Audio() { return audio_.get(); }
// 원문00435dc0의 같은 갱신 깊이를32비트로 가감하며 게임 시계와 합치지 않는다.
void Client::PauseMovieUpdates(bool paused) { movieUpdatePauseDepth_=std::bit_cast<std::int32_t>(std::bit_cast<std::uint32_t>(movieUpdatePauseDepth_)+(paused ? 1U : 0xffffffffU));if (screen_) screen_->ResetFrameOutput(); } // 영상 진입/이탈은 이전 장면과 보간하지 않는다.
// 실제 현재 갱신 깊이를 관측하며 상태를 합성하지 않는다.
std::int32_t Client::MovieUpdatePauseDepth() const { return movieUpdatePauseDepth_; }
// 원문의 종료 음질3 재초기화도 같은 장기 음향/창/예약 음량으로 수행한다.
void Client::RestoreMovieSound(std::uint32_t quality) { if (audio_) { auto values=ReadAudioOptions();values.quality=static_cast<int>(quality);audio_->Initialize(reinterpret_cast<std::uintptr_t>(window_),values); } }
// 두 검사 옵션은 실제 영상 PCM에도 그대로 적용한다.
bool Client::MovieAudioEnabled() const { return !options_.noAudio; }
bool Client::MovieAudioMuted() const { return options_.audioMute; }

// 원본 init sound 단계의 같은 Client 음향을 한 번만 만든다. noAudio는 창·장치 없이 같은 장기 owner를 준비한다.
void Client::InitializeNativeAudio() {
    if (audio_ || disabledAudio_) throw std::logic_error("실제 Client 음향의 중복 초기화");
    if (!options_.noAudio && (!screen_ || !window_)) throw std::logic_error("실제 음향 초기화 전 화면·창 필요");
    const auto audioLanguage=options_.noAudio && languageNumber_==-1 ? 0U : static_cast<std::uint32_t>(languageNumber_); //창 없는 독립 noAudio 초기화의 미정 번호는 기존 영문 파일 장치를 유지한다. 실제 Run은 언어 해석을 마친다.
    // "init sound"(FUN_004aa600 → FUN_004a9520("thunderCrack.wav") → FUN_004aadd0): 소리 장치·음악 스레드.
    // 장치가 없거나 열리지 않으면 소리 없이 계속 실행한다. noAudio도 실제 이름표/재생 계층은 유지한다.
    if (!options_.noAudio) {
        SceneMusicHooks scene;
        // 원본0043dad0의 현재 예산 serial 재부착이다. UI 생성 전에는 등록된 예산도 없다.
        scene.refresh=[this]() { if (menu_) menu_->RefreshStormPower(); };
        // 원본 00441470(key,1)은 값이 정확히 1일 때만 참이다. 음악/소리 옵션과는 별개다.
        scene.ascendancyPalette=[this]() { return configuration_.GetInt(kAscendancyPaletteOption)==1; };
        // 파일 이름에는 이미 .col이 포함돼 있으므로 GamePalSpec의 .COL을 추가하지 않는다.
        scene.loadPalette=[this](std::string_view name) { LoadScenePalette(name); };
        // 원본 00469c80은 천둥 효과음을 내기 전에 번개 프로세스를 생성한다. 소리 옵션과 별개로 진행한다.
        scene.thunderFlash=[this]() { StartThunderFlash(); };
        SoundFileResolver effectFiles=[this,primary=options_.gameDirectory](std::string_view pattern,bool alternate) { //기본경로는기존계약이며보조경로만41a550처럼각조회때같은owner에서읽는다.
            const auto secondary=alternate ? files_.SecondaryDirectory() : std::filesystem::path{}; //기본4패턴에서는보조root를선행조회하지않고빈보조값도새경로로대신하지않는다.
            return MakeDiskSoundResolver(primary,secondary)(pattern,alternate); //현재FindFirstFile/WAVE의우선순위와부재/실패반환을그대로사용한다.
        };
        audio_ = std::make_unique<ClientAudio>(options_.gameDirectory, options_.edition, std::string(OriginalLanguageName(audioLanguage)),
            [this]() { return clock_->WallSeconds(ClientMilliseconds()); },randomGlobals_->Game(),std::move(scene),std::move(effectFiles)); // 원문 전투 음악도 게임/SP/AI와 같은00532710을 소비한다.
        audio_->SetSceneTints(screen_->Colors().weather);
        audio_->SetView({0,0,0,0,screenWidth_,screenHeight_});
        audio_->Initialize(reinterpret_cast<std::uintptr_t>(window_), ReadAudioOptions());
        if (options_.audioMute) audio_->PushMute();
    } else {
        // 생성자/이름표 초기화는 OS 장치와 음악 스레드를 열지 않는다. 실제 Play가 미초기화 상태에서 0을 반환한다.
        disabledAudio_=std::make_unique<ClientAudio>(options_.gameDirectory,options_.edition,std::string(OriginalLanguageName(audioLanguage)),
            [this] { return clock_->WallSeconds(ClientMilliseconds()); },randomGlobals_->Game()); // 장치 없는 검사도 같은 난수 소비 계약을 유지한다.
        disabledAudio_->Names().Initialize();disabledAudio_->SetView({0,0,0,0,screenWidth_,screenHeight_});
    }
    if (options_.edition==o::OriginalEdition::Patch1078) WorldAudio().BindCurrentView([this] { return CurrentSoundView(); }); // 원문497220/4c6b30은 소리 계산마다 현재 전역을 읽는다. 10.72의 기존 명시 어댑터는 이번 분석 범위에 넣지 않는다.
}

// 현재 위치 소리는 World의 마지막 통지가 아니라 Native snapshot과 같은 실제 Gump 영역을 사용한다.
// 근거: docs/exe/cpp-sound-current-view-20261101.md. 메뉴/State/Guide에서 별도 편의0쓰기를 추가하지 않는다.
SoundView Client::CurrentSoundView() const {
    const auto& pixels=gameplayGlobals_->Camera().Snapshot().pixels;
    const auto clip=menu_ ? menu_->CurrentMapView() : ScreenRect{0,0,screenWidth_,screenHeight_}; // Gump 생성 전에는 같은 초기 전체 화면 입력만 존재한다.
    return {pixels[0],pixels[1],clip.left,clip.top,clip.right,clip.bottom};
}

// 월드가 사용하는 같은 이름표와 실제 SoundPlayer는 소리 옵션/장치 유무와 분리해 유지한다.
ClientAudio& Client::WorldAudio() {
    if (audio_) return *audio_;
    if (disabledAudio_) return *disabledAudio_;
    throw std::logic_error("캠페인 음향 서비스 초기화 전 접근");
}

// 같은 Client 설정을 기존 순서로 읽는다. 메뉴와 공유하는 해석 함수가 원본 초기값과 저장값의 우선순위를 보존한다.
// 2026-11-16 최초 실행 교정에서 몸체를 ClientAudio로 옮겼으며 Client 전용 접근 범위는 유지한다.
ClientAudioOptions Client::ReadAudioOptions() {
    return ReadClientAudioOptions(configuration_);
}

// 옵션 메뉴가 소리 설정을 바꾼 뒤 부른다. 소리 묶음이 없으면(noAudio) 아무 일도 하지 않는다.
void Client::ApplyAudioOptions() {
    if (audio_) audio_->Interpret(reinterpret_cast<std::uintptr_t>(window_), ReadAudioOptions());
}

// 원본 00441d10·00441de0의 경로 인자는 빈 문자열(00540cec)·"d"(00540cf8)·"options.cfg"다.
// 원본은 게임 폴더를 작업 폴더로 바꾸고 d\options.cfg를 연다. cpppj는 같은 위치를 절대 경로로 연다.
void Client::SaveOptions() {
    if (settingsResetPending_) return; // 15차: 초기화 직후의 종료 프레임이 옛 메모리 설정과 진행을 복원하지 않게 한다.
    SaveClientOptionsInGameDirectory(configuration_,options_.gameDirectory,staticStrings_->FileNames(),options_.userData ? options_.userData->OptionsFile() : std::filesystem::path{}); //441d10의 한 칸 작성/지역 복사를 실제 저장 전에 수행한다. 5차: 사용자 홈 정책이면 실제 쓰기 위치만 Saves의 options.cfg다.
}

// 15차의 확정 동작은 파일 초기화 성공 뒤에만 자동 저장을 차단하고 기존 WM_CLOSE 종료 경로를 예약한다.
void Client::ResetAllSettingsAndClose() {
    if (menu_) menu_->DisposeMods(); // 저장 파일을 지우기 전에 늦은 모드 오류 저장부터 끊는다.
    DisposeLanRecovery(); // MOD 종료 사건 뒤에 저장 게시/늦은 callback을 닫는다.
    if (!options_.userData) throw std::logic_error("설정 초기화에는 사용자 데이터 루트가 필요합니다");
    ResetAllUserSettings(*options_.userData);
    settingsResetPending_=true;
    if (window_) RequestClose(); // 창 없는 검사는 같은 파일·저장 관문만 확인하고 스레드 메시지를 합성하지 않는다.
}

// 원본 00436e40은 CRT remove를 부른다. UberGump 004cebf0의 버튼 사건에만 연결되는 함수다.
void Client::ClearFullScreenState() {
    // 5차: 사용자 홈 저장 정책에서는 표식도 Saves 안에서만 정리한다(설치 폴더는 읽기 전용일 수 있다). 호환판은 이 표식을 만들지 않는다.
    const auto marker = options_.userData ? options_.userData->FullScreenStateFile() : options_.gameDirectory / kFullScreenStateFile;
    ::_wremove(marker.c_str()); // 원본ANSI remove와 달리 Windows10/11의 한글 설치 경로에서도 같은 표식을 제거한다.
}

// 현재 DWORD에서 시작하므로 누락 ReadInt는 이전 값을 보존하며 signed 전체 비트도 바꾸지 않는다.
void Client::InterpretFortFileOptions() {
    auto value = std::bit_cast<std::int32_t>(readOnlyForts_); // 원본 ReadInt가 받는 동일 DWORD의 signed 작업값이다.
    configuration_.ReadInt("readOnlyForts", value);
    readOnlyForts_ = std::bit_cast<std::uint32_t>(value);
    configuration_.ReadInt("curServer",nsInfoGlobals_->serverSelection); // 같은54db4c의 현재값에서 읽어 누락 시 보존한다.
    configuration_.ReadInt("rootServerBroadcastPort",nsInfoGlobals_->rootServerBroadcastPort); //00435220의같은0054db54를현재값에서갱신하며누락이면보존한다.
    configuration_.ReadInt("passedDiags",nsInfoGlobals_->passedDiags); //같은0054db70의 현재DWORD를 보존하며 메타 요청의 정보 비트만 공급한다. 원격 클라이언트 검증은 실행하지 않는다.
}

// 원본4353ea..43541a의 세 전역 쓰기다. 누락 ReadInt는 현재값을 보존한 뒤 허용값 검사를 거친다.
void Client::InterpretScriptMenuOptions() {
    constexpr std::uint32_t magic=0x845fed; // 원본이 유일하게 허용하는 userCheat DWORD다.
    gameplayGlobals_->player.special=false;gameplayGlobals_->specialAuxiliary=0;
    auto value=std::bit_cast<std::int32_t>(gameplayGlobals_->energy.userCheat);configuration_.ReadInt("userCheat",value);
    gameplayGlobals_->energy.userCheat=std::bit_cast<std::uint32_t>(value)==magic ? magic : 0U;
}
// 가짜 UI 복사본 없이 현재 장기 소유자를 매번 읽는다. 특수 모드는 기존 Player의 bool 표현을 사용한다.
std::uint32_t Client::ScriptMenuGlobal(std::uint32_t address) const {
    switch (address) { case 0x5cab30:return gameplayGlobals_->energy.userCheat;case 0x55a480:return gameplayGlobals_->player.special;default:throw std::out_of_range("HTML 메뉴 현재 전역 주소 미연결"); }
}

// 원문은 매 해석에서0을 먼저 쓰며 누락 키가 이전 회전 방향을 보존하지 않는다.
void Client::InterpretCursorOptions() {
    auto& mode=gameplayGlobals_->CursorGlobals().RotationMode();mode=0;std::int32_t value=0;
    configuration_.ReadInt("rotmode",value);mode=std::bit_cast<std::uint32_t>(value); // 같은 현재 Config의 signed 전체 비트를 bool로 정규화하지 않는다.
}
// 원본의 현재 DWORD를 signed ReadInt로 빌려 누락 시 보존하고 음수/상위 비트도 그대로 기록한다.
void Client::InterpretMainMenuOptions() {
    auto value=std::bit_cast<std::int32_t>(localStateGlobals_->TellTips());configuration_.ReadInt("tellTips",value);localStateGlobals_->TellTips()=std::bit_cast<std::uint32_t>(value);
    value=std::bit_cast<std::int32_t>(localStateGlobals_->TipNumber());configuration_.ReadInt("tipNumber",value);localStateGlobals_->TipNumber()=std::bit_cast<std::uint32_t>(value); //원문435220처럼 tellTips 바로 뒤에 현재 순번을 읽고 누락/상위 비트를 보존한다.
    value=std::bit_cast<std::int32_t>(localStateGlobals_->AutoDemo());configuration_.ReadInt("autoDemo",value);localStateGlobals_->AutoDemo()=std::bit_cast<std::uint32_t>(value); //원문435220의 뒤쪽 자동 데모 전역이며 false/음수/누락을 bool로 정규화하지 않는다.
}
void Client::InterpretNetworkOptions() {
    auto value=std::bit_cast<std::int32_t>(gameplayGlobals_->GameServerPort());configuration_.ReadInt("gameServerPort",value);gameplayGlobals_->GameServerPort()=std::bit_cast<std::uint32_t>(value);
    std::int32_t simul=localStateGlobals_->Simulconnect()?1:0;configuration_.ReadInt("simulconnect",simul);localStateGlobals_->Simulconnect()=simul!=0; // 원본00441270의 키 누락 보존/비0 분기를 같은 실제 bool에 반영한다.
    configuration_.ReadStringBytes("testBattleAddress",localStateGlobals_->TestBattleAddress()); //435220의 현재 BYTE/NUL 해석이며 누락 키는 기존 주소를 보존하고 접속을 시작하지 않는다.
    connectionGlobals_->PacketDelays()->SelectLag(configuration_.GetInt("lag")); //435220의1/2/3만 현재 선택 분포를 바꾸고 누락/다른 값은 보존한다.
} //현재 DWORD를 signed ReadInt 임시값으로 전달하고 같은 비트를 쓰며 참조 별칭이나 누락 기본값 재설정을 만들지 않는다.
// 최초 감지는 영상 내용을 읽거나 디코더를 열지 않는다. 감지 뒤 옵션 변경이 이 값을 자동으로 덮지 않는다.
void Client::DetectIntroAvailability() { DetectIntroMovie(localStateGlobals_->IntroAvailable(),[this] { std::string path;configuration_.ReadString("introMovie",path);return ResolveIntroMovie(std::move(path),[this](auto name) { return files_.Probe(name); }); },[this](auto name) { return files_.Probe(name); }); }
void Client::InterpretOwnerColorOptions() { // 준비 전의 원문 무시와 현재 DWORD·같은 전체 dirty 증가를 보존한다.
    colorSortInput_->OwnerTables()->SetEnabled(std::bit_cast<std::uint32_t>(configuration_.GetInt("useBanners")),kencloudGlobals_->WorldRedraw());
}
// 원문004dea00의 실제 세 파일/부재 로그를 같은 Client 장부에 연결한다.
void Client::InitializeNativeTranslations() {
    if (options_.edition!=o::OriginalEdition::Patch1078) return; //CD의 전체 Xlat 부모를 새10.78 경로로 대조한 것으로 주장하지 않는다.
    if (nativeTranslations_) throw std::logic_error("Client Xlat 최초 적재의 중복 호출");nativeTranslations_=std::make_unique<o::RawXlat>();
    InitializeNativeXlat(*nativeTranslations_,files_,[this](auto reason,auto path) { const auto prefix=reason==XlatFileFailure::Missing ? "Failed to open the translation file \"" : "Failed to get translation file length for \"";WriteDiagnosticLog(9,std::string(prefix)+std::string(path)+"\"\n"); }); // 두 원문9번 문구와 다음 언어 진행을 구별한다.
}
// 원문004dea70을 현재 Client의 같은 장기 소유자에 연결한다.
void Client::SetLanguage(std::uint32_t language) {
    LanguageRequestHooks hooks;hooks.set=[this](auto key,auto value) { configuration_.Set(key,value); };
    hooks.changed=[] { return kLanguageChangedCommand; };hooks.queue=[this](auto command,auto first,auto second) { input_.PushCommand(command,std::bit_cast<std::int32_t>(first),std::bit_cast<std::int32_t>(second)); };
    RequestOriginalLanguage(language,currentLanguage_,localStateGlobals_->MetaRefresh(),hooks);
}
// 원문435248..43529f의 언어 부분은 창 없이도 같은 Client/Registry에서 호출한다.
void Client::InterpretLanguageOptions() {
    languageOptionsReady_=true;LanguageOptionHooks hooks;
    hooks.read=[this] { std::string name;configuration_.ReadString("currentLanguage",name);return name; };
    hooks.load=[this](auto name) { configuration_.LoadLanguage(name); };
    const bool languageChanged=ApplyOriginalLanguageOption(detectedLanguage_,currentLanguage_,languageNumber_,hooks);
    htmlWindowGlobals_->text.extendedText=true; // 같은재사용클론전역은언어변경뒤에도유효한표시4BYTE를보존한다. 영어원문파일선택/바이트와독립fixture의기본false는그대로다.
    LoadKoreanTranslations(); // 6차: 현재 언어가 korean이면 번역표를 읽고 다른 언어가 되면 비운다(원문 세 언어 장부는 건드리지 않는다).
    if (languageChanged && options_.edition!=o::OriginalEdition::Patch1078) {
        translations_.reset(); //CD 어댑터만 기존 단일 표를 사용한다.10.78은 최초 다중 장부를 언어 변경 때 비우지 않는다.
        const auto name=OriginalLanguageName(static_cast<std::uint32_t>(languageNumber_));
        if (const auto bytes=files_.TryRead("d/xlat."+std::string(name))) translations_.emplace(o::DecodeOriginalText(*bytes));
    }
}
// 6차 한국어: 현재 언어가 korean이면 xlat.korean(UTF-8)을 읽어 번역표로 쓰고 아니면 비운다. 파일이 없으면 영어 원문을 유지한다.
void Client::LoadKoreanTranslations() {
    koreanTranslations_.reset();
    ApplyExtendedFontForLanguage(); // 11차 일본어: 언어를 바꾸면 확장 글리프 글꼴도 그 언어의 외부 글꼴로 바꾼다.
    if (!UsesBundledLanguage(static_cast<std::uint32_t>(currentLanguage_))) return;
    auto text=ReadLanguageTranslationFile(CloneDataRoots(options_.gameDirectory,platform::CurrentExecutableFile().parent_path()),OriginalLanguageName(static_cast<std::uint32_t>(currentLanguage_))); // 휴대 배포의 lang 또는 개발 저장소의 assets/lang에서 찾는다(한국어/일본어 공통).
    if (text) koreanTranslations_.emplace(std::move(*text));
}
// 일본어는 기존 Noto Sans JP, 그 밖의 확장 문자는 공통 한국어 설정을 사용한다. 두 굵기 모두 exe 밖 fonts/에서 읽는다.
void Client::ApplyExtendedFontForLanguage() {
    if (!fonts_) return;const auto roots=CloneDataRoots(options_.gameDirectory,platform::CurrentExecutableFile().parent_path());
    if (currentLanguage_==static_cast<std::int32_t>(kJapaneseLanguageNumber)) fonts_->SetExtendedFace("Noto Sans JP",FindJapaneseFontFile(roots),{},true);
    else fonts_->SetExtendedFace(kKoreanFontFamily,FindKoreanFontFile(roots),FindKoreanFontFile(roots,true),currentLanguage_==static_cast<std::int32_t>(kKoreanLanguageNumber)); // 다른 언어의 기존 확장 글꼴 굵기는 유지한다.
}
// 원문441790의 시작/등록 메시지 재적재를 공유한다. 빈 명령줄은 처음 실행 인자를 재사용하지 않는다.
void Client::LoadNativeConfiguration(std::string_view commandLine,bool detectLanguage) {
    o::ConfigInterface::StartupOptions startup;
    startup.commandLine = std::string(commandLine);
    startup.majorVersion = kMajorVersion;
    startup.minorVersion = options_.edition == o::OriginalEdition::Cd1072 ? kCdMinorVersion : kPatchMinorVersion;
    auto identity = Environment("IDENTITY");
    if (!identity || identity->empty()) identity = Environment("USER");
    startup.identity = identity.value_or(std::string());
    std::optional<StartupFileLocations> startupFiles; // 원문마지막FileSpec은설정Load/경로Set뒤까지살아있다.
    if (options_.edition==o::OriginalEdition::Patch1078) {
        startupFiles.emplace(InitializeNativeStartupFiles(FindWindowsCdDirectory));const auto& locations=*startupFiles;startup.dataPrefix=locations.dataPrefix;startup.installDir=platform::PathToUtf8(locations.installDirectory);startup.cdDir=locations.cdDirectory; // 설정/자산/저장/편집은선택한같은기본root를사용한다.
    } else {
        const auto installUtf8=std::filesystem::absolute(options_.gameDirectory).lexically_normal().u8string();startup.installDir.assign(installUtf8.begin(),installUtf8.end()); //10.72기존경로를보존하며이번10.78탐색근거로확대하지않는다.
        startup.resolveCdDirectory=[this](std::string_view configured) { // 10.72는 설정을 읽은 뒤 현재 CDDir의 표시 파일을 검사하여 한 번만 보조 아카이브를 등록한다.
            auto directory=FindCd1072DataDirectory(options_.gameDirectory,FindWindowsCdDirectory,configured);
            InitializeNativeSecondaryFiles(directory);
            return directory;
        };
    }
    if (detectLanguage) detectedLanguage_=DetectOriginalLanguage(GetUserDefaultLangID()); // 최초 시작만 경로 탐색 뒤 원문 OS 언어를 감지하며 등록 메시지는 현재 감지값을 유지한다.
    configuration_.Startup(startup);
    startupFiles.reset(); // 원문은Load/InstallDir/CDDir설정뒤마지막FileSpec의핸들을반납한다.
    ApplyProductVersion(configuration_); // 원본 시작 계약 뒤 사용자 요청의 제품 표시11.01을 적용한다. 원본 데이터 판본은 바꾸지 않는다.
}

// 원본 00435220에서 지금 쓰는 설정만 읽는다. 나머지 키(네트워크 등)의 전체 부모 순서는 후속이다.
void Client::InterpretOptions() {
    configuration_.ReadInt("cs",gameplayGlobals_->GameAux()->SquidTransmission().compress); //00531850의현재값을같은writer와공유하며누락설정은보존한다.
    InterpretMonitorOptions(); // 최초 설정 적재도 같은 monitor/alert 현재값을 읽는다.
    configuration_.ReadInt("tracelevel",trace_->log.level); // 원문00542658의 같은 장기 필터를 읽으며 덤프 부모의 임시30과 구별한다.
    rendererFrame_->ReadOptions(); //같은 원문 showSoftAsserts의 현재값을 실제 Renderer 진단 관문에 적용한다.
    InterpretLanguageOptions(); //실제 current/published와 같은 Config를 원문 선택 순서로 갱신한다.
    InterpretCursorOptions(); //원문에서 언어 다음에 읽는 rotmode를 실제 C/우클릭과 공유한다.
    // CD 10.72 설정에는 SCREENW/SCREENH가 없으므로 기존 표시 크기(최초 640×480)를 유지한 채 명시된 축만 읽는다.
    std::int32_t width = presentWidth_>0 ? presentWidth_:screenWidth_, height = presentHeight_>0 ? presentHeight_:screenHeight_;
    configuration_.ReadInt("SCREENW", width);
    configuration_.ReadInt("SCREENH", height);
    // 저장된 옛 해상도와 사용할 수 없는 FSR 출력을1280 폭 정책으로 정리한다.
    const auto normalizedSize=NormalizeScreenResolution(width,height,PostProcessAvailable());
    width=static_cast<std::int32_t>(normalizedSize[0]);height=static_cast<std::int32_t>(normalizedSize[1]);
    configuration_.Configuration().Set("SCREENW",std::to_string(width));configuration_.Configuration().Set("SCREENH",std::to_string(height));
    InterpretFsrOptions(); // 시작 시 적재한 옛 FSR 값도 복구된 해상도에 맞추고 논리 화면을 할당한다.
    const auto logicalSize = LogicalScreenSize(width, height);
    const int logicalWidth = static_cast<int>(logicalSize[0]), logicalHeight = static_cast<int>(logicalSize[1]);
    if (logicalWidth != screenWidth_ || logicalHeight != screenHeight_ || width != presentWidth_ || height != presentHeight_) {
        screenWidth_ = logicalWidth;
        screenHeight_ = logicalHeight;
        presentWidth_ = width;
        presentHeight_ = height;
        const HWND window = static_cast<HWND>(window_);
        RECT windowRect{}, clientRect{};
        GetWindowRect(window, &windowRect);
        GetClientRect(window, &clientRect);
        windowWidth_ = ((presentWidth_ - clientRect.right) - windowRect.left) + clientRect.left + windowRect.right; // 7차: 창 클라이언트 영역은 표시 크기다(FSR 해상도가 아니면 논리 크기와 같다).
        windowHeight_ = ((presentHeight_ - clientRect.bottom) - windowRect.top) + clientRect.top + windowRect.bottom;
        MoveWindow(window, 0, 0, windowWidth_, windowWidth_, TRUE); // 원본은 높이 자리에도 폭을 넣는다.
    }
    configuration_.ReadInt("highPriorityValue", highPriority_);
    configuration_.ReadInt("initWindowPos", initWindowPos_);
    { // 435220이 SoundDir/MusicDir 뒤에 호출하는 4413c0("helpWord",&0054db38)이다. 키 부재/빈 값은 캐시를 바꾸지 않고, 대소문자만 다르면 옛 표기를 유지한다(M7.1, 1268).
        const auto configured=configuration_.Configuration().Get("helpWord");std::optional<std::string> display; // 표시 바이트는 한 번만 부호화해 캐시가 소유한다.
        if (configured) { const auto bytes=o::EncodeDisplayText(*configured);display=std::string(bytes.begin(),bytes.end()); }
        static_cast<void>(localStateGlobals_->HelpWord().Interpret(display)); // 반환값은 원문 4413c0의 성공 여부이며 호출 순서만 보존한다.
    }
    PacketRecordOwner()->Requested()=0; //435220은sound 설정을 읽기 전에0054dbac 요청만0으로 재설정한다. 이미 열린 기록 FILE/enabled는 닫거나 지우지 않는다.
    localStateGlobals_->DebugBurst()=0; //435220의 디버그DWORD reset을 같은 옵션 부모에 연결하며 외부 활성화 키를 만들지 않는다.
    static_cast<void>(ReadAudioOptions());InterpretMainMenuOptions(); //원문의 음질/음량/maxSimulSounds ReadInt 뒤 tellTips를 읽는다. 이 부분 부모는 음향 장치 적용이나 전체435220 완료를 대신하지 않는다.
    configuration_.ReadInt("inputLineOff",chatWindowGlobals_->inputLineOff); //원문0054db18은 표시 여부 캐시가 아니라 프레임말 전환 요청이다. 설정 재해석마다 현재값을 읽는다.
    InterpretFortFileOptions(); // 원본처럼 sleepPerLoop/maxFPS보다 먼저 같은 저장 관문 DWORD를 읽는다.
    configuration_.ReadInt("sleepPerLoop", sleepPerLoop_);
    kencloudGlobals_->ReadOptions(configuration_); // 원문435220의 cloudiness/speed/fury/spacer/recenter/algorithm/kenCloud 위치다.
    maxFps_ = kDefaultMaxFps;
    configuration_.Configuration().RemoveKey("maxFPS"); // 옛 저장값/일반 --set 숫자가 원본 기준 갱신을 바꾸지 않게 폐기한다.
    frameQuality_=ReadFrameQuality(configuration_); // 누락·무효는 기본이며 향상은 표시 경로만 바꾼다.
    frameInterval_ = FrameIntervalSeconds(maxFps_);
    InterpretScriptMenuOptions(); // 현재 복원된 설정 순회에서 프레임 옵션 뒤의 원문 치트 관문을 연결한다.
    InterpretNetworkOptions(); //최초/State 재해석도 같은 현재 게임 포트 ReadInt를 수행한다. 전체435220의 미복원 순서를 완료로 주장하지 않는다.
}

// 원본 00436260.
void Client::PaintLoading(NativeHandle dcHandle) {
    if (!screen_ || !(screen_->Flags()&ScreenMode::kFullScreen)) { PaintLoadingLogical(dcHandle);return; }
    // 원본과 다른 전체화면에서도 로딩 그림/문자 위치는 같은 논리 크기에 그린 후 같은 레터박스 안으로 확대한다.
    const HDC dc=static_cast<HDC>(dcHandle);BITMAPINFO bitmap{};bitmap.bmiHeader.biSize=sizeof(BITMAPINFOHEADER);bitmap.bmiHeader.biWidth=screenWidth_;bitmap.bmiHeader.biHeight=-screenHeight_;bitmap.bmiHeader.biPlanes=1;bitmap.bmiHeader.biBitCount=32;bitmap.bmiHeader.biCompression=BI_RGB;
    struct LoadingSurface { HDC dc{}; /* dc: 임시 논리 출력이다. */ HBITMAP bitmap{}; /* bitmap: 실제32비트 픽셀이다. */ HGDIOBJ previous{}; /* previous: 종료 전 되돌릴 선택이다. */
        ~LoadingSurface() { if (previous) SelectObject(dc,previous);if (bitmap) DeleteObject(bitmap);if (dc) DeleteDC(dc); } // 예외 때도 GDI 임시 자원을 반납한다.
    } surface;
    surface.dc=CreateCompatibleDC(dc);void* pixels{};surface.bitmap=CreateDIBSection(dc,&bitmap,DIB_RGB_COLORS,&pixels,nullptr,0);
    if (!surface.dc || !surface.bitmap) throw std::runtime_error("전체화면 로딩 DIB 생성 실패");
    surface.previous=SelectObject(surface.dc,surface.bitmap);PaintLoadingLogical(surface.dc);GdiFlush();
    RECT all{};GetClientRect(static_cast<HWND>(window_),&all);FillRect(dc,&all,static_cast<HBRUSH>(GetStockObject(BLACK_BRUSH)));
    const auto output=screen_->PresentationRect();const int saved=SaveDC(dc);SetStretchBltMode(dc,COLORONCOLOR);
    StretchDIBits(dc,output.left,output.top,output.right-output.left,output.bottom-output.top,0,0,screenWidth_,screenHeight_,pixels,&bitmap,DIB_RGB_COLORS,SRCCOPY);
    if (saved) RestoreDC(dc,saved);
}
// 원본00436260의 배치/문자 출력은 창/전체화면 양쪽에 동일하게 사용한다.
void Client::PaintLoadingLogical(NativeHandle dcHandle) {
    const HDC dc = static_cast<HDC>(dcHandle);
    RECT all{0, 0, screenWidth_, screenHeight_};
    FillRect(dc, &all, static_cast<HBRUSH>(GetStockObject(BLACK_BRUSH)));
    BITMAP bitmap{};
    if (loadingBitmap_ && GetObjectA(static_cast<HBITMAP>(loadingBitmap_), sizeof bitmap, &bitmap) != 0) {
        // 그림을 화면 가운데에 놓는다.
        const HDC memory = CreateCompatibleDC(dc);
        const HGDIOBJ previous = SelectObject(memory, static_cast<HBITMAP>(loadingBitmap_));
        BitBlt(dc, (screenWidth_ - bitmap.bmWidth) / 2, (screenHeight_ - bitmap.bmHeight) / 2, bitmap.bmWidth, bitmap.bmHeight, memory, 0, 0, SRCCOPY);
        SelectObject(memory, previous);
        DeleteDC(memory);
    }
    if (!loadingFont_) return;
    const auto loading=LoadingTextWide(Translate(kLoadingText)),wait=LoadingTextWide(Translate(kPleaseWaitText)); // 폭 측정과 출력에 같은 Unicode 문구를 쓴다.
    LoadingLanguageFont languageFont;std::optional<LoadingBitmapLine> loadingBitmap,waitBitmap; // 선택 전 준비해 예외가 DC의 이전 폰트를 잃지 않게 한다.
    const int textHeight=MulDiv(kLoadingFontPoints,GetDeviceCaps(dc,LOGPIXELSY),72); // 원래20포인트의 현재 논리 픽셀 높이다.
    if (currentLanguage_==static_cast<std::int32_t>(kKoreanLanguageNumber) || currentLanguage_==static_cast<std::int32_t>(kJapaneseLanguageNumber)) {
        const auto roots=CloneDataRoots(options_.gameDirectory,platform::CurrentExecutableFile().parent_path()); // 일반 화면과 같은 배포/개발 외부 fonts 검색이다.
        if (currentLanguage_==static_cast<std::int32_t>(kKoreanLanguageNumber)) {
            if (const auto font=EmbeddedBitmapFont::Load(FindKoreanFontFile(roots))) { loadingBitmap=MakeLoadingBitmapLine(*font,loading,textHeight);waitBitmap=MakeLoadingBitmapLine(*font,wait,textHeight); }
        } else {
            languageFont.file=FindJapaneseFontFile(roots);
            if (!languageFont.file.empty()) { languageFont.registered=AddFontResourceExW(languageFont.file.c_str(),FR_PRIVATE,nullptr)>0;if (languageFont.registered) languageFont.font=CreateFontW(-textHeight,0,0,0,FW_NORMAL,0,0,0,DEFAULT_CHARSET,OUT_TT_ONLY_PRECIS,0,0,FF_SWISS,L"Noto Sans JP"); } // 외부 폰트가 없거나 등록 실패면 기존 Unicode GDI 폰트를 유지한다.
        }
    }
    const HGDIOBJ previousFont = SelectObject(dc,languageFont.font ? languageFont.font : static_cast<HFONT>(loadingFont_));
    SetTextAlign(dc, TA_LEFT | TA_TOP);
    SetBkMode(dc, TRANSPARENT);
    SetBkColor(dc, 0);
    SIZE loadingSize{}, waitSize{};
    if (loadingBitmap && waitBitmap) { loadingSize=loadingBitmap->size;waitSize=waitBitmap->size; }
    else { GetTextExtentPoint32W(dc, loading.c_str(), static_cast<int>(loading.size()), &loadingSize);GetTextExtentPoint32W(dc, wait.c_str(), static_cast<int>(wait.size()), &waitSize); }
    // 두 줄의 왼쪽을 더 긴 줄에 맞추고 화면 오른쪽 아래에 붙인다.
    const int x = std::min(screenWidth_ - loadingSize.cx, screenWidth_ - waitSize.cx) - kLoadingMarginX;
    SetTextColor(dc, RGB(255, 255, 255));
    if (loadingBitmap && waitBitmap) { PaintLoadingBitmapLine(dc,x,(screenHeight_-loadingSize.cy)-waitSize.cy-kLoadingMarginY,*loadingBitmap);PaintLoadingBitmapLine(dc,x,screenHeight_-waitSize.cy-kLoadingMarginY,*waitBitmap); }
    else { TextOutW(dc, x, (screenHeight_ - loadingSize.cy) - waitSize.cy - kLoadingMarginY, loading.c_str(), static_cast<int>(loading.size()));TextOutW(dc, x, (screenHeight_ - waitSize.cy) - kLoadingMarginY, wait.c_str(), static_cast<int>(wait.size())); }
    SelectObject(dc, previousFont);
}

// 원본 00436450. 메뉴/검사 장면이 준비된 뒤 Renderer의 변경 영역만 그려 내보낸다.
void Client::InitializeNativeRendererView() { gameplayGlobals_->Camera().InitializeNativeRenderer(screenWidth_,screenHeight_,gameplayGlobals_->WorldCells(),kencloudGlobals_->WorldRedraw(),gameplayGlobals_->MapRevision()); }

// 원본 한 프레임의 표시 기한을 기준으로 대기한다. 고정 시각 검사/게임 정지의 기존 무대기를 보존한다.
void Client::WaitPresentation(double interval) {
    if (FixedClientTimeEnabled() || (clock_->IsPaused() && frameQuality_!=1)) return; // 향상은 정지/영상 중에도 중간·현재 표본 사이의 표시 기한을 유지한다.
    static const FrameTimerResolution timerResolution; // 최초 대기부터1ms 타이머를 요청하고 종료 때 되돌린다.
    while (true) { // 시각을 새로 포착하거나 논리를 실행하지 않고 표시 기한만 기다린다.
        const double remaining=interval-(clock_->WallSeconds(ClientMilliseconds())-lastDraw_);
        if (!(remaining>0.0)) break;
        if (remaining>0.003) Sleep(1);
    }
}
// 원본 갱신/그리기는 한 번만 하고 향상에서는 그 완성 화면의 중간/현재 색 표본만 두 번 표시한다.
void Client::Frame() {
    if (frameQuality_==1) {
        screen_->BeginFrameOutput();PresentScene(true);const bool prepared=sceneVisible_ && screen_->PrepareFrameOutput(); // 논리 장면·dirty 소비는 한 번뿐이며 독립 시작 그림을 덮지 않는다.
        WaitPresentation(frameInterval_*0.5);if (prepared) screen_->PresentFrameOutput(true);
        WaitPresentation(frameInterval_);lastDraw_=clock_->WallSeconds(ClientMilliseconds());if (prepared) screen_->PresentFrameOutput(false);
        if (afterPresentation && sceneVisible_) afterPresentation(*this); // 검사도 실제 현재 출력이 끝난 뒤에만 관측한다.
    } else {
        WaitPresentation(frameInterval_);lastDraw_=clock_->WallSeconds(ClientMilliseconds());PresentScene(true); // 기본은 원본의 대기→그리기/출력 순서다.
    }
    if (menu_) menu_->ApplyCameraFrame(); //499fe0 말미의 목표 제한/497960 적용은 화면 출력 뒤·마지막 snapshot 복사 앞이다.
    gameplayGlobals_->Camera().CopyRendererSnapshot(); //00436532: 프레임 말미 현재 논리 Renderer의16DWORD를 복사한다.
    ++frames_;
    if (options_.frameLimit != 0 && frames_ == options_.frameLimit) {
        if (!options_.screenshot.empty()) SaveScreenshot();
        // 새 검사 기능: 소리·음악 상태를 줄 단위 글로 남긴다(소리 장치가 실제로 재생 중인지 청취 없이 확인한다).
        if (!options_.audioReport.empty() && audio_) {
            std::ofstream report(options_.audioReport, std::ios::binary);
            report << audio_->Describe();
        }
        PostMessageA(static_cast<HWND>(window_), WM_CLOSE, 0, 0);
    }
}

// 현재 화면 버퍼를 팔레트로 색을 입혀 저장한다.
// 같은 실제 Draw/Lock/Present 경로를 장면 표시와 일반 프레임에서 공유한다. 프레임 대기는 호출자가 소유한다.
void Client::PresentScene() {
    PresentScene(false); //파일 적재 중 즉시 표시는436450의일반프레임호출이아니다.
}
// 같은994b0/470ca0 뒤·499fe0 출력 앞에 일반 프레임 수집을 삽입한다.
void Client::PresentScene(bool captureFrame) {
    if (sceneVisible_) {
        if (frameQuality_==1) screen_->BeginFrameOutput(); // 로딩 즉시 표시도 원본 그리기 도중의 부분 출력은 합친다.
        if ((screen_->Flags() & ScreenMode::kSoftwareMouse) != 0) {
            const auto position = Poll(0); const auto hotspot = cursor_->Hotspot();
            renderer_->SetSoftwareCursor(active_ && screen_->CursorVisible() && (position.code & InputCode::kOutside) == 0 ? cursor_->SoftwareImage() : nullptr,
                {position.x - hotspot.x, position.y - hotspot.y});
        } else renderer_->SetSoftwareCursor(nullptr,{}); // 호환 모드 복귀 때 이전 소프트웨어 커서 캐시를 지운다.
        if (frameQuality_==1 && cursor_ && (screen_->Flags()&ScreenMode::kSoftwareMouse)==0) {
            POINT point{};GetCursorPos(&point);ScreenToClient(static_cast<HWND>(window_),&point);const auto position=screen_->ToLogicalPoint({point.x,point.y});const auto hotspot=cursor_->Hotspot(); // 입력 큐를 소비하지 않고 현재 OS 표시 위치만 읽는다.
            screen_->SetFrameOutputCursor(active_ && screen_->CursorVisible() ? cursor_->SoftwareImage() : nullptr,{position.x-hotspot.x,position.y-hotspot.y});
        } else screen_->SetFrameOutputCursor(nullptr,{}); // 원본 소프트웨어 커서는 이미 논리 화면에 있으므로 중복 합성하지 않는다.
        const bool nativeFrame=!(menu_ && menu_->FinalEndingActive()) && rendererFrame_->Prepare(); // 엔딩은 Native 월드/UI 수집을 거치지 않고 전체 배경만 출력한다.
        if (!nativeFrame && kencloudGlobals_->WorldRedraw()) renderer_->InvalidateAll(); //독립 표시/10.72는 기존 전체 갱신 경계를 유지한다.
        const auto drawing=nativeFrame ? std::optional<RendererWorldDrawing>{rendererFrame_->Drawing()} : std::nullopt;
        screen_->SetClip(0, 0, screenWidth_, screenHeight_);
        // Windows10/11 호환 DIB는 원본 DirectDraw 잠금 종류 대신 같은8비트 표면의 호스트 잠금을 쓴다. 구름 내부의 중첩 잠금/현재 clip은 원문 표시 부모가 유지한다.
        std::uint8_t* buffer = screen_->Lock();
        auto& titleLayer=screen_->TitleLayer();titleLayer.Bind({buffer,static_cast<std::size_t>(screen_->Pitch())*screenHeight_},screen_->Pitch(),screenHeight_);MenuTitleScope titleScope(titleLayer); // 부분 갱신과 UI 가림이 같은 화면을 공유한다.
        try {
            renderer_->Draw(std::span<std::uint8_t>(buffer, static_cast<std::size_t>(screen_->Pitch()) * static_cast<std::size_t>(screenHeight_)), screen_->Pitch(),0,drawing ? &*drawing : nullptr);
        } catch (...) { screen_->Unlock(); throw; }
        screen_->Unlock();
        { const auto& camera=gameplayGlobals_->Camera().Snapshot().pixels;screen_->SetWorldCamera(camera[0],camera[1]); } // 16차: 방금 그린 장면의 카메라다. FSR 3.1이 화면 전체의 이동을 찾을 때 쓴다. (2026-12-31 CP1607)
        if (nativeFrame) rendererFrame_->Finish(); //정상 Draw/잠금 반납 뒤·Present 앞의 같은 원문470ca0이다.
        if (captureFrame) captureSequence_->Frame(); //436450:994b0반환뒤·진단그림/499fe0출력앞이다. owner가현재active를확인한다.
        if (nativeFrame && captureFrame) { rendererFrame_->DrawDiagnosticsBeforeWater();rendererFrame_->DrawWater();rendererFrame_->DrawDiagnosticsAfterWater(); } //원문Hash/Fire/Spot/Water/Board순서를유지한다.
        if ((screen_->Flags()&ScreenMode::kFullScreen) || screen_->EnhancedOutput() || screen_->PostProcessActive()) { // GPU 출력기는 바뀐 영역과 무관하게 화면 전체를 내보내므로 프레임당 한 번만 부른다. 영역마다 부르면 전투 중 1920×1080에서 모니터 갱신을 여러 번 기다려 초당 약 21화면까지 느려졌다. (2026-12-31 CP1607) 두 배 출력도 변경 영역마다 다시 합성하지 않고 프레임당 한 번 내보낸다. (CP1594)
            bool changed=false;renderer_->Present([&changed](ScreenRect) { changed=true; }); // 원본 dirty 소비/캐시는 그대로 진행한다.
            if (changed || screen_->TemporalSettling()) screen_->Update({0,0,screenWidth_,screenHeight_}); // Windows10/11의 비정수 확대는 clip별 GDI 샘플 위상 차이를 피하도록 프레임당 전체 DIB를 한 번 출력한다.
        } else renderer_->Present([this](ScreenRect rect) { screen_->Update(rect); });
        kencloudGlobals_->WorldRedraw()=0; //499fe0은 출력/dirty clear 뒤 같은 전역을0으로 쓰며 뒤 카메라 zoom이 다시1을 쓸 수 있다.
        if (frameQuality_==1 && !captureFrame) { // 로딩/파일 적재의 명시 즉시 출력도 다음 루프를 기다리지 않고 끝낸다.
            if (screen_->PrepareFrameOutput()) { screen_->PresentFrameOutput(true);screen_->PresentFrameOutput(false); }screen_->BeginFrameOutput();
        }
        if (afterPresentation && (frameQuality_!=1 || !captureFrame)) afterPresentation(*this); // 향상 일반 프레임의 관측은 실제 출력 뒤 Frame에서 실행한다.
    }
}
void Client::SaveScreenshot() {
    Capture(options_.screenshot);
}
ClientCaptureSequence& Client::ScreenCapture() { return *captureSequence_; } //모든 명시 입력과 프레임이 같은 owner를 사용한다.
void Client::SaveGifScreenshot() { // 원문이 저장하는 고정 primary 색과 현재8비트 화면을 같은 잠금 안에서 읽는다.
    const std::uint8_t* pixels{};ScreenshotSaveHooks hooks; // 잠금에서 빌린 현재 DIB 포인터와 파일 장치다.
    hooks.set=[this](auto key,auto value) { configuration_.Set(key,value); };
    hooks.read=[this](auto key,auto& value) { return configuration_.ReadString(key,value); };
    hooks.exists=[this](auto path) { return files_.Probe(path)!=0 || (options_.userData && std::filesystem::exists(ResolveScreenshotDiskPath(options_.userData->Captures(),path))); }; // 5차: 사용자 Captures의 기존 번호 파일도 덮어쓰지 않는다. 원문41ab10의 TAFF메타우선/내용미읽기와 같은 현재고리를 사용하며 번호별 Config 재조회/폴링은 부모에 남긴다.
    hooks.lock=[this,&pixels] { pixels=screen_->Lock(); };
    hooks.gif=[this,&pixels](auto path) {
        const auto rgb=ScreenshotPrimaryPalette(colorSortInput_->Primary()->Bytes()); // 현재flash 팔레트가 아닌555d88의같은 기록이다.
        const auto bytes=EncodeScreenshotGif(static_cast<std::uint32_t>(screenWidth_),static_cast<std::uint32_t>(screenHeight_),static_cast<std::uint32_t>(screen_->Pitch()),{pixels,static_cast<std::size_t>(screen_->Pitch())*screenHeight_},rgb); // 패딩을 보존한 현재 논리 버퍼다.
        const auto destination=options_.userData ? ResolveScreenshotDiskPath(options_.userData->Captures(),path) : ResolveScreenshotDiskPath(options_.gameDirectory,path); // 5차: 상대 이름은 설치 폴더가 아닌 사용자 Captures에 저장한다. 명시 절대 경로는 그대로 쓴다.
        if (options_.userData && !std::filesystem::path(std::string(path)).is_absolute()) platform::UserDataRoot::EnsureDirectory(destination.parent_path()); // 첫 저장에서만 사용자 폴더를 만든다.
        std::ofstream output(destination,std::ios::binary|std::ios::trunc); //41b4c0의 기본 디스크 경로다. 원문 fopen처럼 없는 상위 폴더는 생성하지 않는다(사용자 Captures 제외).
        if (!output || !output.write(reinterpret_cast<const char*>(bytes.data()),static_cast<std::streamsize>(bytes.size())) || !output.flush()) throw std::runtime_error("스크린샷 GIF 파일 저장 실패");
    };
    hooks.unlock=[this] { screen_->Unlock(); };
    hooks.log=[this](auto path) { WriteDiagnosticLog(29,"Screen shot written to "+std::string(path)+"\n"); }; // 원문29번 로그도 선택/덤프와 같은 FILE/필터/들여쓰기를 쓴다.
    static_cast<void>(SaveNumberedScreenshot(screenshotNumber_,hooks));
}
// 프레임 관찰 도구도 종료 화면과 같은 팔레트 변환을 쓴다.
void Client::Capture(const std::filesystem::path& path) {
    std::vector<std::uint8_t> rgba(static_cast<std::size_t>(screenWidth_) * static_cast<std::size_t>(screenHeight_) * 4);
    const auto composed=screen_->ColorFrame(); // 출력과 동일한 RGB 타이틀/UI 합성 결과다.
    // 줄마다 팔레트 번호를 RGBA로 바꾼다.
    for (std::size_t y = 0; y < static_cast<std::size_t>(screenHeight_); ++y) {
        // 한 줄의 픽셀.
        for (std::size_t x = 0; x < static_cast<std::size_t>(screenWidth_); ++x) {
            const auto color = composed[y*static_cast<std::size_t>(screenWidth_)+x];
            const auto out = (y * static_cast<std::size_t>(screenWidth_) + x) * 4;
            rgba[out] = static_cast<std::uint8_t>(color>>16); rgba[out + 1] = static_cast<std::uint8_t>(color>>8); rgba[out + 2] = static_cast<std::uint8_t>(color); rgba[out + 3] = 255;
        }
    }
    platform::WriteBitmap(path, static_cast<std::uint32_t>(screenWidth_), static_cast<std::uint32_t>(screenHeight_), rgba);
}

// 검사 전용 OS 클라이언트 캡처다. 논리 DIB를 재확대하지 않고 실제 출력된 픽셀/레터박스를 읽는다.
void Client::CapturePresentation(const std::filesystem::path& path) {
    std::vector<std::uint8_t> presented;int presentedWidth{},presentedHeight{}; // GPU 출력은 화면보다 큰 창도 그대로 읽는다. 창 DC 복사는 화면 밖을 읽지 못한다. (2026-12-30 CP1594)
    if (screen_->ReadPresented(presented,presentedWidth,presentedHeight)) {
        for (std::size_t i=0;i<presented.size();i+=4) { std::swap(presented[i],presented[i+2]);presented[i+3]=255; } // BGRA를 저장 도구의 RGBA로 바꾼다.
        platform::WriteBitmap(path,static_cast<std::uint32_t>(presentedWidth),static_cast<std::uint32_t>(presentedHeight),presented);return;
    }
    RECT client{};GetClientRect(static_cast<HWND>(window_),&client);const int width=client.right,height=client.bottom;if (width<=0 || height<=0) throw std::runtime_error("실제 화면 캡처의 양수 클라이언트 필요");
    struct CaptureSurface { HDC dc{}; /* dc: 실제 창 출력의 복사 대상이다. */ HBITMAP bitmap{}; /* bitmap: 읽을32비트 DIB다. */ HGDIOBJ previous{}; /* previous: 반납 전의 GDI 선택이다. */
        ~CaptureSurface() { if (previous) SelectObject(dc,previous);if (bitmap) DeleteObject(bitmap);if (dc) DeleteDC(dc); } // 캡처 성공/실패 모두 임시 GDI를 반납한다.
    } surface;
    BITMAPINFO bitmap{};bitmap.bmiHeader.biSize=sizeof(BITMAPINFOHEADER);bitmap.bmiHeader.biWidth=width;bitmap.bmiHeader.biHeight=-height;bitmap.bmiHeader.biPlanes=1;bitmap.bmiHeader.biBitCount=32;bitmap.bmiHeader.biCompression=BI_RGB;
    void* pixels{};surface.dc=CreateCompatibleDC(static_cast<HDC>(windowDc_));surface.bitmap=CreateDIBSection(static_cast<HDC>(windowDc_),&bitmap,DIB_RGB_COLORS,&pixels,nullptr,0);
    if (!surface.dc || !surface.bitmap) throw std::runtime_error("실제 화면 캡처 DIB 생성 실패");surface.previous=SelectObject(surface.dc,surface.bitmap);
    GdiFlush();if (!BitBlt(surface.dc,0,0,width,height,static_cast<HDC>(windowDc_),0,0,SRCCOPY)) throw std::runtime_error("실제 화면 캡처 복사 실패");GdiFlush();
    const auto source=static_cast<const std::uint8_t*>(pixels);std::vector<std::uint8_t> rgba(static_cast<std::size_t>(width)*height*4);
    for (std::size_t i=0;i<rgba.size();i+=4) { rgba[i]=source[i+2];rgba[i+1]=source[i+1];rgba[i+2]=source[i];rgba[i+3]=255; } // GDI BGRA만 저장 도구의 RGBA로 바꾼다.
    platform::WriteBitmap(path,static_cast<std::uint32_t>(width),static_cast<std::uint32_t>(height),rgba);
}
// UI는 정지 상태를 한 번만 적용한다. wall 시각은 계속 흐른다.
void Client::Pause(bool paused) {
    if (paused==uiPaused_) return;
    if (paused) PushGamePause();else PopGamePause();
    uiPaused_=paused;
}
// 원본 미션 정지는 메뉴 정지 여부와 무관하게 실제 같은 시계 깊이를 한 번 증가시킨다.
void Client::PushGamePause() { clock_->Pause(ClientMilliseconds()); }
// 원본 미션 재개는 실제 같은 시계의 마지막 깊이가 해제될 때만 시간을 진행한다.
void Client::PopGamePause() { clock_->Resume(ClientMilliseconds());if (!clock_->IsPaused()) uiPaused_=false; } //실제 마지막 정지가 풀리면 호스트 UI의 보유 표식도 반납한다. Native State의 전체 Resume 뒤 다음 모달이 다시 정지할 수 있어야 한다.
// 자동 검사는 표시 단계와 실제 시계 정지를 함께 검사한다.
bool Client::Paused() const { return clock_->IsPaused(); }
// 실제 Client 시계의 기존 Reset만 호출하며 시각 조회/프레임 재캡처/중첩 정지 반납을 추가하지 않는다.
void Client::ResetGameClock() { clock_->Reset(); }
// Native State 부모의 정확한 위치에서 기존 설정 해석 본문을 재사용한다.
void Client::InterpretStateOptions() { InterpretOptions(); }
// 원본 창 제목을 ANSI 바이트로 적용한다(한국어는 후순위).
// 4차 MCP: 같은 창에 WM_CLOSE를 비동기로 보낸다. 메시지 루프가 원문 종료 절차를 수행한다.
void Client::RequestClose() { PostMessageA(static_cast<HWND>(window_), WM_CLOSE, 0, 0); }
void Client::Title(std::string_view title) { SetWindowTextA(static_cast<HWND>(window_), std::string(title).c_str()); }
// 기본 UI만 제공한다. 검사 장면의 독립 실행은 기존 연결점을 보존한다.
UberGump* Client::Menu() { return menu_.get(); }
// 설치 중에는 menu/world가 아직 없을 수 있다. 별도 subscriber 사본이나 로컬 번호 상수를 쓰지 않는다.
const std::uint32_t& Client::CurrentSubscriber() const { return subscriberGlobals_->MySubscriber(); }
// 실제 PATCH 몸체를 반환하며 CD 호출은 미복원 경계로 명시 거부한다.
RawChatChannels& Client::ChatChannels() {
    if (!chat_->channels) throw std::logic_error("CD Chat 채널 몸체는 아직 복원되지 않음");
    return *chat_->channels;
}
// 처리기가 쓰는 물리 저장소 그대로를 읽기 전용으로 공개한다.
std::span<const std::uint8_t> Client::ChatRecords() const { return chat_->records; }
// 팔레트 적용 → 원소 색 표 갱신 순서다. SceneMusic은 이 함수 호출 전에 tint를 썼으므로 여기서 현재 tint를 덮어쓰지 않는다.
void Client::LoadScenePalette(std::string_view name) {
    const auto path=configuration_.PathSpec("DataDir")+"\\"+std::string(name);
    LoadPaletteFile(path,0);
    RefreshPaletteConsumers();
}
// 완성된실제PathSpec경로를읽어원문clear DWORD를전달한다.미리DataDir를붙이지않는다.
void Client::LoadPaletteFile(std::string_view path,std::uint32_t clear) {
    if (options_.edition==o::OriginalEdition::Patch1078) screen_->LoadNativePaletteFile(files_,path,clear); //10.78은현재FILE/부분saved_효과를후단끝까지유지한다.
    else screen_->LoadPalette(GamePalette(files_.Read(path)),options_.edition,clear); //CD/호스트값형decoder의기존계약이다.
}
// 원문435c80이 선택한 우선순위를 실제 현재 스레드에 요청한다.
void Client::SetNativeThreadPriority(std::int32_t priority) { static_cast<void>(SetThreadPriority(GetCurrentThread(),priority)); } //실제 Win32 두 호출 순서이며 실패도 공유 값/설정 쓰기를 취소하지 않는다.
// 기존 전체 부모에 실제 파일/구름/Screen과 같은 고정 초기RGB의9표를 연결한다.
void Client::ChangeFortPalette(const std::span<const std::uint8_t>& name) {
    o::FortPaletteTransitionHooks devices;devices.log=[](auto level,auto text) { std::clog<<"Palette "<<level<<' '<<text; };
    devices.loadPalette=[this](auto path,auto clear) { const auto end=std::find(path.begin(),path.end(),std::uint8_t{});if (end==path.end()) throw std::out_of_range("전체 팔레트 현재 경로 NUL 누락");LoadPaletteFile({reinterpret_cast<const char*>(path.data()),static_cast<std::size_t>(end-path.begin())},clear); };
    devices.buildMaps=[this] { RebuildColorSortMaps();RefreshPaletteConsumers(); }; // 현재 Screen 명명색과 최초 고정RGB 표를 각 실제 소비자에 제공한다.
    kencloudGlobals_->Transition(name,files_,configuration_,randomGlobals_->Game(),std::move(devices));
}
// 기존소비자갱신은한군데에서재사용한다.구름캐시생성이나추가표부모자체의성공을대신하지않는다.
void Client::RebuildColorSortMaps() { static_cast<void>(colorSortInput_->Rebuild(screen_->Colors().basic[1])); }
//현재명명색과같은초기ColorSort입력은별개로소비자에전달한다.
void Client::RefreshPaletteConsumers() {
    if (audio_) audio_->SetSceneTints(screen_->Colors().weather);
    if (cursor_ && ((screen_->Flags()&ScreenMode::kSoftwareMouse)!=0 || frameQuality_==1)) cursor_->BuildSoftware(screen_->Palette());
    if (menu_) menu_->PaletteChanged();else if (renderer_) renderer_->InvalidateAll();
}
// 00470d40처럼 현재 Player의 기술 부모가 있을 때만 실제 TYPE55/flags0x10으로 부착한다.
void Client::RequestThunderFlash(std::int32_t brightness) { StartThunderFlash(brightness); } //원문 명령과 날씨가 같은 부모/효과 경계를 사용한다.
void Client::StartThunderFlash(std::int32_t brightness) {
    if (!gameplayGlobals_->player.playerKnown) return; // 원문595344가0이면 부모 조회조차 하지 않는다.
    if (!surfaceStorage_) throw std::logic_error("번개 기술 부모의 실제 표면 저장소 없음");
    std::uint32_t parent=0;
    if (surfaceStorage_->ownerMode.challenge) {
        parent=challengeGlobals_->ParticipantObject(gameplayGlobals_->player.battleOwner); //00479650은 현재 CS 참가자의 객체를 번개 부모로 사용한다.
    } else {
        const auto players=coreDataGlobals_->Players();const auto at=std::size_t(gameplayGlobals_->player.battleOwner)*180+0x9c; //0048fc60과 같은 현재 Player base/owner다.
        if (at>players.size() || players.size()-at<4) throw std::out_of_range("번개 현재 Player 기술 DWORD 범위");
        for (std::size_t byte=0;byte<4;++byte) parent|=std::uint32_t(players[at+byte])<<(8*byte); // 실제 비정렬DWORD를 상위 비트까지 보존한다.
    }
    if (!parent) return;
    if (parent>65535U || parent>=surfaceStorage_->pool.Capacity()) throw std::out_of_range("번개 기술 부모의 실제 SID 범위");
    auto process=std::make_unique<ThunderProcess>((screen_->Flags()&ScreenMode::kFullScreen)!=0,PaletteFlashHooks{
        [this] { return Time().wall; },[this] { return (screen_->Flags()&ScreenMode::kFullScreen)!=0; },
        [this](unsigned start,unsigned count,ScreenColor* destination) { std::copy_n(screen_->Palette().data()+start,count,destination); },
        [this](unsigned start,unsigned count,ScreenColor* colors) { screen_->SetPalette(start,count,colors,true); },
        [this] { screen_->SetPalette(0,256,nullptr,true); }
    },[this](o::ProcessId id) { std::erase(thunderProcesses_,id); },brightness);
    auto& host=surfaceStorage_->Processes().Host();auto* attached=host.Attach(std::move(process),kThunderProcessType,o::Sid{static_cast<std::uint16_t>(parent)},0x10);
    if (attached) thunderProcesses_.push_back(kernel_->Find(*attached)); // free/dead 부모의 원문 조용한 거부는 등록 목록에도 넣지 않는다.
}
// 종료 중 콜백이 번호를 지우므로 뒤 번호를 하나씩 읽어 제거한다. Screen이 사라지기 전에 호출한다.
void Client::ClearThunderFlashes() {
    // 등록된 프로세스를 즉시 파괴하여 전체화면 복구와 목록 정리가 끝나도록 한다.
    while (!thunderProcesses_.empty()) { // 매 삭제 콜백이 바꾼 현재 뒤 번호를 다시 읽는다.
        auto* process=dynamic_cast<ThunderProcess*>(kernel_->Get(thunderProcesses_.back()));
        if (!process) throw std::logic_error("번개 등록 목록과 실제 Kernel 불일치");
        surfaceStorage_->Processes().Host().Kill(*process,0x10); // Windows10/11 해상도/장치 교체 때도 원본과 달리 안전하게 먼저 효과와 Form을 함께 반납한다.
    }
}
// 개별 효과의 종료/취소 콜백으로 유지되는 현재 등록 수다.
std::size_t Client::ThunderFlashCount() const { return thunderProcesses_.size(); }
// 원본 세 논리 해상도를 바꾸되 Windows10/11 호환 전체화면 선택은 같은 모드로 유지한다.
void Client::ChangeResolution(int width, int height) {
    if (!IsSupportedScreenResolution(width, height, PostProcessAvailable())) // 원본 세 해상도와 Windows10/11 호환 추가 해상도(4차 와이드 포함)만 허용하며 FSR 해상도(7차)는 후처리 장치가 있을 때만 허용한다.
        throw std::invalid_argument("Unsupported resolution");
    const auto logicalSize = LogicalScreenSize(width, height); // FSR 출력은 같은 화면비의1280 폭으로 렌더링한다.
    const int logicalWidth = static_cast<int>(logicalSize[0]), logicalHeight = static_cast<int>(logicalSize[1]);
    if (screenWidth_ == logicalWidth && screenHeight_ == logicalHeight && presentWidth_ == width && presentHeight_ == height) return;
    ClearThunderFlashes();
    const auto mode=screen_->Flags(); // 재생성 전 실제 모드를 보존한다.
    // 현재 RGBQUAD 256개를 새 장치의 저장 팔레트로도 옮긴다. SetPalette만 하면 SetMode의 기본 팔레트 재적용에서 검정으로 덮인다.
    std::array<std::uint8_t,1024> palette{};
    std::memcpy(palette.data(),screen_->Palette().data(),palette.size());
    sceneVisible_ = false;
    kencloudGlobals_->BindRenderer(nullptr);renderer_.reset(); screen_.reset(); // 장치 재생성은 구름 할당/이름/옵션을 지우지 않는다.
    screenWidth_ = logicalWidth; screenHeight_ = logicalHeight; presentWidth_ = width; presentHeight_ = height;
    screen_ = std::make_unique<Screen>(window_, windowDc_, logicalWidth, logicalHeight,&paletteLoaded_);
    screen_->SetPresentSize(presentWidth_, presentHeight_); // 7차: 표시 크기를 SetMode보다 먼저 알린다.
    screen_->Init(); screen_->InitDibSection();
    screen_->BindColorSortInput([owner=colorSortInput_] { return owner->Logical(); }); //해상도재생성은초기입력을다시캡처하지않는다.
    screen_->BindColorMaps([owner=colorSortInput_] { const auto& maps=owner->Maps();return GumpShadeMaps{maps[4],maps[6]}; }); // 이전Screen의현재색표소유자도그대로인계한다.
    screen_->LoadPalette(GamePalette(palette),options_.edition);
    RECT rect{0, 0, presentWidth_, presentHeight_}; // 7차: 창 클라이언트 영역은 표시 크기다.
    AdjustWindowRectEx(&rect, static_cast<DWORD>(GetWindowLongPtrA(static_cast<HWND>(window_), GWL_STYLE)), FALSE, 0);
    windowWidth_ = rect.right - rect.left; windowHeight_ = rect.bottom - rect.top;
    if (!screen_->SetMode(mode, windowWidth_, windowHeight_, initWindowPos_))
        throw std::runtime_error("Unable to change window resolution");
    PublishScreenMode();screenModeInitialized_=1;if ((mode&ScreenMode::kSoftwareMouse) && cursor_) cursor_->BuildSoftware(screen_->Palette());
    renderer_ = std::make_unique<Renderer>(logicalWidth, logicalHeight,options_.edition);
    kencloudGlobals_->BindRenderer(renderer_.get()); // 새 장치를 같은 현재 renderer 전역에 공개한다.
    // 메뉴/독립 검사 화면도 새 화면 크기로 위치 효과음을 계산한다. 미션은 다음 Compose/Resize에서 실제 카메라를 공급한다.
    const auto previous=WorldAudio().View(); // noAudio도 같은 실제 카메라/화면 영역을 유지한다.
    WorldAudio().SetView({previous.cameraX,previous.cameraY,previous.left,previous.top,logicalWidth,logicalHeight});
    sceneVisible_ = true;
    configuration_.SetInt("SCREENW", width); configuration_.SetInt("SCREENH", height); // 설정에는 표시(목표) 크기를 적는다.
    ApplyPresentationOptions(); // 7차: 새로 만든 Screen에 후처리 출력을 다시 연결한다.
}
// 7차: GPU 후처리 장치(Direct3D 11, 없으면 소프트웨어 WARP) 가용성이다. 처음 한 번만 확인하고 NETSTORM_NO_GPU=1이면 항상 쓸 수 없다고 본다.
bool Client::PostProcessAvailable() {
    if (!postProcessAvailable_) {
        const auto disabled = Environment("NETSTORM_NO_GPU");
        postProcessAvailable_ = !(disabled && *disabled == "1") && GpuPresenter::Probe();
    }
    return *postProcessAvailable_;
}
// 16차 FSR 3.1의 가용성과 저장된 선택이다. (2026-12-31 CP1607)
bool Client::TemporalUpscaleAvailable() {
    if (!PostProcessAvailable()) return false;
    if (!temporalUpscaleProbe_) temporalUpscaleProbe_=Fsr31Upscaler::Probe();
    return *temporalUpscaleProbe_ && (!screen_ || screen_->TemporalFailure().empty());
}
Upscaler Client::SelectedUpscaler() { std::string value;configuration_.ReadString(kUpscalerConfigKey,value);return ParseUpscaler(value); }
// 18차 향상된 에셋의 폴더·가용성·적용이다. 묶음이 없거나 손상되면 원본 그림을 쓰고 이유를 로그에 남긴다. (2026-12-30 CP1594)
std::filesystem::path Client::EnhancedAssetsDirectory() const { return EnhancedAssets::Directory(options_.gameDirectory); }
bool Client::EnhancedAssetsAvailable() const { return !enhancedFailed_ && EnhancedAssets::Exists(EnhancedAssetsDirectory()); }
void Client::ApplyEnhancedAssets() {
    const bool wanted=configuration_.GetInt(std::string(kEnhancedAssetsConfigKey))!=0;
    if (wanted!=enhancedWanted_) {
        enhancedWanted_=wanted;enhancedAssets_.reset();
        if (wanted) {
            std::string reason;enhancedAssets_=EnhancedAssets::Load(EnhancedAssetsDirectory(),[this](auto path) { return files_.TryRead(path); },reason);enhancedFailed_=!enhancedAssets_;
            if (enhancedAssets_) platform::ErrorLog::Note("향상된 에셋 사용: 셰이프 "+std::to_string(enhancedAssets_->Shapes().Count())+"개");
            else platform::ErrorLog::Record(platform::LogLevel::kWarning,"assets","향상된 에셋을 쓸 수 없어 원본 그림을 사용: "+reason);
        }
    }
    const auto* current=screen_->EnhancedEnabled() ? screen_->Enhanced().Assets() : nullptr;if (current==enhancedAssets_.get()) return;
    screen_->UseEnhancedAssets(enhancedAssets_);if (renderer_) renderer_->InvalidateAll();if (kencloudGlobals_) kencloudGlobals_->WorldRedraw()=1; // 두 배 층은 새로 그린 칸부터 채워진다.
}
// 선택된 표시 해상도의 FSR 필요 여부를 저장한다. Config 직접 쓰기는 현재 변경 알림으로 재진입하지 않으며 실제 화면 크기는 재시작까지 유지한다.
void Client::InterpretFsrOptions() {
    std::int32_t width=presentWidth_>0 ? presentWidth_:screenWidth_,height=presentHeight_>0 ? presentHeight_:screenHeight_; // 설정에 없는 축은 현재 표시 크기를 사용한다.
    configuration_.ReadInt("SCREENW",width);configuration_.ReadInt("SCREENH",height);
    const bool fsr=IsFsrScreenResolution(width,height) && PostProcessAvailable(); // 지원되는1280 초과 출력에서만 FSR을 켜며 미지원·기본 해상도에서는 끈다.
    if (configuration_.GetInt("fsr1")!=static_cast<std::int32_t>(fsr)) configuration_.Configuration().Set("fsr1",fsr ? "1":"0");
}
// 안티앨리어싱 설정과 실제 표시 해상도로 후처리를 적용한다. 선택한 다음 실행의 해상도가 현재 화면에 FSR을 미리 적용하지 않게 한다.
void Client::ApplyPresentationOptions() {
    maxFps_=kDefaultMaxFps;frameInterval_=FrameIntervalSeconds(maxFps_); // 두 품질 모두 원본 논리 주기를 보존한다.
    configuration_.Configuration().RemoveKey("maxFPS"); // 일반 설정 명령으로 폐기한 상한이 다시 저장되지 않게 한다.
    frameQuality_=ReadFrameQuality(configuration_);
    InterpretFsrOptions(); // 화면 생성 전에도 옛 수동 FSR 설정을 선택 해상도와 동기화한다.
    if (!screen_) return;
    ApplyEnhancedAssets();
    const bool fsr = IsFsrScreenResolution(presentWidth_, presentHeight_); // 현재 표시 폭이1280 이하이면 저장된 과거 토글과 무관하게 FSR을 끈다.
    std::string storedUpscaler;configuration_.ReadString(kUpscalerConfigKey,storedUpscaler);bool temporal=SelectedUpscaler()==Upscaler::Fsr31;
    if (temporal && (fsr || !storedUpscaler.empty()) && !TemporalUpscaleAvailable()) { // 쓸 수 없으면 FSR 1.0으로 그린다. 확대도 저장값도 없으면 장치를 확인할 필요가 없다.
        temporal=false;
        if (!storedUpscaler.empty()) { // 저장된 선택만 바꿔 적는다(AGENTS 16차). 고른 적이 없으면 적지 않아, 나중에 쓸 수 있게 되면 기본값 FSR 3.1로 돌아온다. (2027-01-01 CP1608)
            std::clog<<"FSR 3.1을 쓸 수 없어 업스케일링 방법을 FSR 1.0으로 바꾼다.\n";configuration_.Configuration().Set(std::string(kUpscalerConfigKey),std::string(UpscalerConfigValue(Upscaler::Fsr1)));
        }
    }
    screen_->SetTemporalUpscale(temporal); // 실제로 쓰는 것은 FSR 해상도에서 GPU 출력기가 켜져 있을 때뿐이다.
    screen_->SetFrameQuality(frameQuality_==1); // 추가 표시는 원본 논리 DIB를 읽는 별도 이력에만 연결한다.
    if (cursor_) {
        if (frameQuality_==1) { if (!cursor_->SoftwareImage()) cursor_->BuildSoftware(screen_->Palette());SetCursor(nullptr); } // 향상 커서는 최종 색 복사본 위에만 그린다.
        else cursor_->Apply(); // 기본 복귀는 원본 하드웨어 커서로 돌아간다.
    }
    const bool antiAliasing = configuration_.GetInt("antiAliasing") != 0;
    if (!antiAliasing && !fsr) { screen_->SetPostProcess(false, false); return; }
    if (!PostProcessAvailable()) { std::clog << "후처리(안티앨리어싱/FSR) 장치를 쓸 수 없어 기존 GDI 출력을 유지한다.\n"; return; }
    std::string problem;
    if (!screen_->SetPostProcess(fsr, antiAliasing, &problem)) std::clog << "후처리 출력기를 켤 수 없어 기존 GDI 출력을 유지한다: " << problem << '\n';
}

// 원본 모드 결과의 전역 이름은 유지하되 Windows10/11 호환 장치가 실제 지원하는 플래그를 공개한다.
void Client::PublishScreenMode() {
    const auto mode=screen_->Flags();
    configuration_.SetInt("global.ddFullScreen",(mode&ScreenMode::kFullScreen)!=0);
    configuration_.SetInt("global.ddBackBufferDib",(mode&ScreenMode::kBackBufferDib)!=0);
    configuration_.SetInt("global.ddFlipping",(mode&ScreenMode::kFlipping)!=0);
    configuration_.SetInt("global.ddClouds",(mode&ScreenMode::kClouds)!=0);
    configuration_.SetInt("global.ddAnimating",(mode&ScreenMode::kAnimating)!=0);
    configuration_.SetInt("global.ddParallax",(mode&ScreenMode::kParallax)!=0);
    configuration_.SetInt("global.ddSoftwareMouse",(mode&ScreenMode::kSoftwareMouse)!=0);
    configuration_.SetInt("global.ddFourPage",0);
}
// 원본 ScreenModeAbsChange 명령의 모드 값을 같은 장치에 적용하고 사용자 선택만 저장한다.
void Client::ChangeScreenMode(std::uint32_t flags) {
    if (!screen_) throw std::logic_error("화면 모드 변경의 현재 장치 없음");
    ScreenModeTransitionHooks hooks;hooks.current=[this] { return screen_->Flags(); }; // 같은 Client의 현재 모드를 복구 뒤에도 재조회한다.
    hooks.change=[this](auto requested) { // 원본 DirectDraw와 다른 Windows10/11 DIB 호환 장치/커서/출력 갱신을 같은 성공 경계에 둔다.
        if (!screen_->SetMode(requested,windowWidth_,windowHeight_,initWindowPos_)) throw std::runtime_error("지원하지 않는 화면 모드 조합");
        PublishScreenMode();const auto mode=screen_->Flags();ClearFullScreenState(); // 원본 실패 표식을 새 호환 모드에 남기지 않는다.
        if (cursor_) { if (mode&ScreenMode::kSoftwareMouse) cursor_->BuildSoftware(screen_->Palette());else cursor_->Apply(); }
        if (renderer_) { renderer_->SetSoftwareCursor(nullptr,{});renderer_->InvalidateAll(); }
        InvalidateRect(static_cast<HWND>(window_),nullptr,FALSE);
        screenModeInitialized_=1; // 원문은 화면 장치 성공의 마지막에 초기화 완료 DWORD를 쓴다.
    };
    hooks.diagnostic=[this](auto level,auto text) { WriteDiagnosticLog(static_cast<std::int32_t>(level),text); };
    hooks.initialized=[this] { return screenModeInitialized_!=0; }; // 원문0054dbb4의 현재 초기화 관문이며 HWND 존재로 대체하지 않는다.
    hooks.remember=[this](auto key,auto value) { configuration_.SetInt(std::string(key),static_cast<std::int32_t>(value)); };
    TransitionScreenMode(flags,localStateGlobals_->MetaRefresh(),hooks); // 설정 callback 뒤 현재 DWORD를 증가시키며 미리보기에도 같은 부모를 쓴다.
}
// 원본 AcceptScreenModeChange의 workingFullScreenFlags 저장은 실제 미리보기를 사용자가 확인한 뒤에만 한다.
void Client::AcceptScreenMode() { if (screen_ && (screen_->Flags()&ScreenMode::kFullScreen)) configuration_.SetInt("workingFullScreenFlags",static_cast<std::int32_t>(screen_->Flags())); }
// 실제 UI 자동 검증이 논리 크기/모드와 현재 OS 창/출력/커서 제한을 구별해 기록한다.
std::string Client::ScreenDiagnostics() const {
    std::ostringstream out;if (!screen_) return {};RECT window{},client{},clip{};GetWindowRect(static_cast<HWND>(window_),&window);GetClientRect(static_cast<HWND>(window_),&client);GetClipCursor(&clip);const auto output=screen_->PresentationRect();
    out<<"screen_mode\t"<<screen_->Flags()<<'\t'<<screenWidth_<<'\t'<<screenHeight_<<'\t'<<screen_->Pitch()<<'\t'<<active_<<'\n';
    const auto counts=screen_->FrameOutputCounts();out<<"frame_output\t"<<frameQuality_<<'\t'<<maxFps_<<'\t'<<counts[0]<<'\t'<<counts[1]<<'\t'<<counts[2]<<'\n'; // 논리 프레임과 실제 표시 요청 수를 구별한다.
    out<<"upscaler\t"<<screen_->TemporalOutput()<<'\t'<<screen_->TemporalShown()<<'\t'<<screen_->TemporalFailure()<<'\n'; // 16차: FSR 3.1을 쓸 화면인지, 마지막 화면에 실제로 썼는지, 쓸 수 없는 이유다.
    out<<"screen_transition\t"<<localStateGlobals_->MetaRefresh()<<'\n'; //읽기 전용 진단이며 실제 공통 부모의 갱신 DWORD만 관측하고 설정 재해석을 실행하지 않는다.
    out<<"screen_window\t"<<window.left<<'\t'<<window.top<<'\t'<<window.right<<'\t'<<window.bottom<<'\t'<<client.right<<'\t'<<client.bottom<<'\t'<<GetWindowLongPtrA(static_cast<HWND>(window_),GWL_STYLE)<<'\n';
    out<<"screen_output\t"<<output.left<<'\t'<<output.top<<'\t'<<output.right<<'\t'<<output.bottom<<'\n';
    out<<"screen_cursor_clip\t"<<clip.left<<'\t'<<clip.top<<'\t'<<clip.right<<'\t'<<clip.bottom<<'\n';return out.str();
}
// 원본 00435b30. 원본은 WM_QUIT을 받으면 곧바로 프로세스를 끝낸다(_exit).
bool Client::PumpMessages() {
    // 검사 전용 고정 시각 모드: 메인 루프 밖 대기(시작·타이틀 그림)는 이 펌프를 반복하며 벽시각 기한을 기다리므로, 펌프마다 가상 시계를 한 프레임만큼 전진해 대기가 같은 횟수로 끝나게 한다(기본 OS 시계에서는 효과 없음, 2026-11-09 추가).
    AdvanceFixedClientTime();
    MSG message;
    // 쌓인 메시지를 모두 처리한다.
    while (PeekMessageA(&message, nullptr, 0, 0, PM_REMOVE | PM_NOYIELD)) {
        if (message.message == WM_QUIT) return false;
        TranslateMessage(&message);
        DispatchMessageA(&message);
        RethrowWindowException(); // 7차: 시작/대기 펌프도 같은 예외 경로를 쓴다.
    }
    return true;
}

// 원본 00436020: 글자가 되는 키는 WM_CHAR에서 넣으므로 여기서는 건너뛴다.
void Client::KeyEvent(NativeHandle windowHandle, unsigned message, std::uintptr_t wParam, std::intptr_t lParam) {
    EmitLongPress(longPress_.Cancel()); // 키로 모드/정지/화면을 바꾸기 전에 원래 왼쪽 누름을 전달한다.
    const HWND window = static_cast<HWND>(windowHandle);
    if (imeComposing_ || wParam==VK_PROCESSKEY) {
        if (message==WM_KEYDOWN || message==WM_SYSKEYDOWN) { imeKeyConsumed_=true;imeKeyToken_=(std::uint64_t(static_cast<std::uint32_t>(GetMessageTime()))<<32)|(static_cast<std::uint32_t>(lParam)&0x01ffffffU); } // 같은 조합 키에서 TranslateMessage가 만든 지연 WM_CHAR도 삼킨다.
        return; // IME 자체의 처리와 기본 조합 UI는 창 프로시저가 계속 호출한다.
    }
    const std::uint32_t release = message == WM_KEYUP || message == WM_MBUTTONUP || message == WM_SYSKEYUP ? InputCode::kRelease : 0;
    const std::uint32_t modifiers = ModifierBits();
    POINT cursor{};
    GetCursorPos(&cursor);
    ScreenToClient(window,&cursor);const auto point=screen_ ? screen_->ToLogicalPoint({cursor.x,cursor.y}) : ScreenPoint{cursor.x,cursor.y}; // 원본1:1 입력과 호환 확대 입력의 같은 논리 좌표다.
    const std::int32_t x=point.x,y=point.y;
    BYTE keyboard[256];
    GetKeyboardState(keyboard);
    WORD characters[2] = {0, 0};
    const UINT scan = (static_cast<UINT>(lParam >> 16) & 0xff) | (release != 0 ? 0x80000000u : 0u);
    const int count = ToAscii(static_cast<UINT>(wParam), scan, keyboard, characters, 0);
    // [원본] Esc가 글자가 되지 않는 자판(DAT_0054db58 == 3)에서는 글자 0x1b로 넣는다 — 자판 판별을 옮기지 않아 생략.
    if (!(wParam == VK_ESCAPE && count == 0) && count == 1) return;
    input_.Push((static_cast<std::uint32_t>(wParam) << InputCode::kVirtualKeyShift) | modifiers | release, x, y);
}
// 원본 00436190: 글자 코드를 아래 비트에 넣는다.
void Client::CharacterEvent(NativeHandle windowHandle, std::uintptr_t wParam,std::intptr_t lParam) {
    EmitLongPress(longPress_.Cancel()); // 문자 단축키와 입력 모달 전환도 같은 순서로 보존한다.
    const auto keyToken=(std::uint64_t(static_cast<std::uint32_t>(GetMessageTime()))<<32)|(static_cast<std::uint32_t>(lParam)&0x01ffffffU); // 조합 종료 뒤 도착한 동일 키 문자도 버퍼 제출/삭제로 중복 실행하지 않는다.
    if (imeComposing_ || (imeKeyConsumed_ && imeKeyToken_==keyToken)) return;
    POINT cursor{};
    GetCursorPos(&cursor);
    ScreenToClient(static_cast<HWND>(windowHandle),&cursor);const auto point=screen_ ? screen_->ToLogicalPoint({cursor.x,cursor.y}) : ScreenPoint{cursor.x,cursor.y};
    input_.Push(ModifierBits() | static_cast<std::uint32_t>(wParam),point.x,point.y);
}
// 일반 창 메시지와 MCP가 같은 검증/원자 큐 API를 사용한다. 큐 거부는 기존 내용과 새 본문을 모두 보존한다.
bool Client::QueueCommittedText(std::string_view utf8,std::int32_t x,std::int32_t y) { const auto events=MakeCommittedTextEvents(utf8,x,y);return input_.TryPushBatch(events); }
// 크기는 UTF-16 문자 수가 아닌 BYTE이며, 결과 플래그는 호출자가 기본 창 프로시저에 넘기지 않는다.
void Client::ImeResultEvent(NativeHandle windowHandle) {
    const HWND window=static_cast<HWND>(windowHandle);const HIMC context=ImmGetContext(window);if (!context) return;
    struct Release { HWND window;HIMC context;~Release() { ImmReleaseContext(window,context); } }; // 모든 실패/예외에서 같은 IMM 문맥을 반납한다.
    const Release release{window,context};
    try {
        const LONG length=ImmGetCompositionStringW(context,GCS_RESULTSTR,nullptr,0);
        if (length<0 || (length%static_cast<LONG>(sizeof(char16_t)))!=0 || length>65536) throw std::length_error("IME 확정 결과의 UTF-16 BYTE 범위");
        std::u16string text(static_cast<std::size_t>(length)/sizeof(char16_t),0);
        if (length && ImmGetCompositionStringW(context,GCS_RESULTSTR,text.data(),static_cast<DWORD>(length))!=length) throw std::runtime_error("IME 확정 결과 읽기 실패");
        POINT cursor{};GetCursorPos(&cursor);ScreenToClient(window,&cursor);const auto point=screen_ ? screen_->ToLogicalPoint({cursor.x,cursor.y}) : ScreenPoint{cursor.x,cursor.y};
        if (!QueueCommittedText(CommittedUtf16ToUtf8(text),point.x,point.y)) throw std::length_error("IME 입력 큐 공간 부족: 한 번에 최대39문자");
    } catch (const std::exception& error) { WriteDiagnosticLog(29,error.what());MessageBeep(MB_ICONWARNING); } // 창 프로시저 밖으로 예외를 내보내지 않고 실패한 본문 전체를 거부한다.
}

// 원본 00452e00.
InputEvent Client::Poll(std::uint32_t code) const {
    // UI 스크립트는 사건 좌표와 다음 폴링 좌표를 함께 제공한다. 일반 실행은 비어 있어 원본 경로를 따른다.
    if (inspectPoll) if (const auto event=inspectPoll(code)) return *event;
    const std::uint32_t kept = code & 0x43ffffffu;
    const SHORT state = GetAsyncKeyState(static_cast<int>(kept) >> 16);
    // 지금 눌려 있지 않으면 뗌 표시, 지난 확인 뒤에 눌렸으면 0x40000000.
    std::uint32_t result = (~(static_cast<std::uint32_t>(static_cast<std::int32_t>(state)) << 16) & InputCode::kRelease)
        | ((static_cast<std::uint32_t>(state) & 1u) << 30) | kept;
    POINT cursor{};
    GetCursorPos(&cursor);
    ScreenToClient(static_cast<HWND>(window_),&cursor);const auto output=screen_ ? screen_->PresentationRect() : ScreenRect{0,0,screenWidth_,screenHeight_};
    if (cursor.x<output.left || output.right<cursor.x || cursor.y<output.top || output.bottom<cursor.y)
        result |= InputCode::kOutside;
    if (!active_) result |= InputCode::kOutside;
    // 좌표는 화면 안으로 넣는다(0 ~ 폭, 0 ~ 높이).
    const auto point=screen_ ? screen_->ToLogicalPoint({cursor.x,cursor.y}) : ScreenPoint{cursor.x,cursor.y};
    const std::int32_t x=std::clamp<std::int32_t>(point.x,0,screenWidth_),y=std::clamp<std::int32_t>(point.y,0,screenHeight_);
    return {longPress_.FilterPoll(result), x, y};
}

// 실제 FIFO 크기/버림 정책은 기존 Push와 같다. 보류하지 않은 입력도 같은 경계를 쓴다.
void Client::EmitLongPress(const LongPressTracker::Emits& events) {
    for (const auto& event:events) input_.Push(event.code,event.x,event.y); // 한 누름에서 만든 사건 순서를 유지한다.
}
// 설정은 누름 때 고정하고 이후에는 실제 입력 문맥만 검사한다.
void Client::ValidateLongPress() {
    if (!longPress_.Pending()) return;
    bool valid=active_ && menu_ && longPressContext_==menu_->LongPressContext(longPressOrigin_);
    if (valid) { auto facts=menu_->LongPressAt(longPressOrigin_);facts.enabled=true;facts.physical=true;valid=DecideLongPress(facts).hold; }
    if (!valid) EmitLongPress(longPress_.Cancel());
}
// 멈춘 포인터·창 밖 뗌도 확인하며 취소 조건은 시간 만료보다 먼저 판정한다.
void Client::UpdateLongPress() {
    if (!longPress_.Active()) return;
    ValidateLongPress();
    if (!longPress_.Active()) return;
    POINT cursor{};GetCursorPos(&cursor);ScreenToClient(static_cast<HWND>(window_),&cursor);
    const auto point=screen_ ? screen_->ToLogicalPoint({cursor.x,cursor.y}) : ScreenPoint{cursor.x,cursor.y};
    EmitLongPress(longPress_.Move(point.x,point.y));
    if (!(GetAsyncKeyState(VK_LBUTTON)&0x8000)) { longPressPolledRelease_=true;EmitLongPress(longPress_.LeftUp(point.x,point.y,ModifierBits()));return; }
    if ((GetAsyncKeyState(VK_RBUTTON)|GetAsyncKeyState(VK_MBUTTON)|GetAsyncKeyState(VK_XBUTTON1)|GetAsyncKeyState(VK_XBUTTON2))&0x8000) EmitLongPress(longPress_.Cancel());
    EmitLongPress(longPress_.Tick(LongPressNow()));
}

//00435ae0은 현재 등록 ID로 외부 설정 도구를 깨우며 응답을 기다린다.
void Client::NotifyRegisteredTool() { SendMessageA(HWND_BROADCAST,registeredMessages_.message,0,0x400); }

// 원본 00436550. 원본의 중첩된 범위 비교를 switch로 풀어 썼다. 메시지별 처리 내용은 원본과 같다.
std::intptr_t Client::HandleMessage(NativeHandle windowHandle, unsigned message, std::uintptr_t wParam, std::intptr_t lParam) {
    const HWND window = static_cast<HWND>(windowHandle);
    if (options_.edition==o::OriginalEdition::Patch1078 && message==registeredMessages_.message) {
        RegisteredMessageHooks hooks;hooks.reload=[this] { LoadNativeConfiguration({}); };hooks.interpret=[this] { InterpretOptions(); }; //100h는 원문처럼 재적재 후 명시 해석하며 SaveOptions를 추가하지 않는다.
        hooks.subscriber=[this] { if (configuration_.GetInt("registeredSubId")!=-1) { const auto id=static_cast<std::uint32_t>(configuration_.GetInt("registeredSubId"));if (menu_) menu_->SynchronizeRegisteredSubscriber(id); } }; //4b3410은 같은 키를 두 번 읽는다. Uber 생성 전에는 현재 Template manager가 없다.
        hooks.fullscreen=[this] { return screen_ && (screen_->Flags()&ScreenMode::kFullScreen)!=0; };hooks.restore=[window] { ShowWindow(window,SW_RESTORE); }; //500h는 시작 완료 판정이 아니라 전체화면 창 복원 알림이다.
        DispatchRegisteredMessage(registeredMessages_,message,static_cast<std::uint32_t>(lParam),hooks); // 등록 메시지도 아래의 일반 WndProc/DefWindowProc 처리를 계속한다.
    }
    switch (message) {
    case WM_IME_STARTCOMPOSITION:
        imeComposing_=true;break; // 미완성 조합과 후보는 기본 IME 창에서 표시한다(K1).
    case WM_IME_ENDCOMPOSITION:
        imeComposing_=false;break; // 취소/확정 모두 미완성 본문을 편집 버퍼에 남기지 않는다.
    case WM_KILLFOCUS: {
        EmitLongPress(longPress_.Cancel());
        if (imeComposing_) { const HIMC context=ImmGetContext(window);if (context) { ImmNotifyIME(context,NI_COMPOSITIONSTR,CPS_CANCEL,0);ImmReleaseContext(window,context); }imeComposing_=false; }break; // 다른 창으로 이동할 때 미완성 조합만 취소한다.
    }
    case WM_IME_COMPOSITION:
        if (lParam&GCS_RESULTSTR) {
            ImeResultEvent(window);
            const auto remainder=lParam&~static_cast<std::intptr_t>(GCS_RESULTSTR|GCS_RESULTREADSTR|GCS_RESULTCLAUSE|GCS_RESULTREADCLAUSE); // 직접 받은 결과에서 ANSI WM_IME_CHAR/WM_CHAR가 재생성되지 않게 한다.
            return remainder ? DefWindowProcA(window,message,wParam,remainder) : 0;
        }
        break; // GCS_COMPSTR 등 미완성 조합은 OS 기본 UI가 맡는다.
    case WM_IME_CHAR:
        return 0; // GCS_RESULTSTR에서 직접 받은 문자와 ANSI DBCS 분해가 중복되지 않게 한다.
    case WM_UNICHAR:
        if (wParam==UNICODE_NOCHAR) return TRUE;
        try { if (wParam>0xffffU) throw std::invalid_argument("표시 인코딩 미지원 Unicode 문자");const char16_t scalar=static_cast<char16_t>(wParam);if (!QueueCommittedText(CommittedUtf16ToUtf8({&scalar,1}))) MessageBeep(MB_ICONWARNING); }
        catch (const std::exception& error) { WriteDiagnosticLog(29,error.what());MessageBeep(MB_ICONWARNING); }return 0;
    case WM_KEYDOWN:
    case WM_KEYUP:
        KeyEvent(window, message, wParam, lParam);
        break;
    case WM_DESTROY:
        RemovePropW(window,L"MicrosoftTabletPenServiceProperty"); // 게임 창이 소유한 터치/펜 속성을 마지막에 반납한다.
        if (options_.edition==o::OriginalEdition::Patch1078) static_cast<void>(CleanupNativeGameForExit()); // 원문의 현재 관문 뒤 기존 전체 State 정리를 공유한다.
        PostQuitMessage(0);
        break;
    case WM_SIZE:
        EmitLongPress(longPress_.Cancel()); // 창 크기 변경 뒤에는 이전 좌표의 누름을 변환하지 않는다.
        clientWidth_ = LOWORD(lParam);
        clientHeight_ = HIWORD(lParam);
        if (screen_) screen_->SetActive(active_);
        if (renderer_) renderer_->InvalidateAll();
        break;
    case WM_DISPLAYCHANGE:
    case WM_DPICHANGED:
        EmitLongPress(longPress_.Cancel());
        // 원본 독점 모드 복구와 달리 현대 Windows 모니터/DPI 변경은 같은 DIB의 출력/입력 범위만 갱신한다.
        if (screen_) screen_->RelayoutFullscreen();
        if (renderer_) renderer_->InvalidateAll();
        break;
    case WM_ACTIVATE:
        if (LOWORD(wParam)==WA_INACTIVE) EmitLongPress(longPress_.Cancel());
        // 원본과 다른 borderless는 강제 최소화 없이 다른 앱에 커서를 반납한다.
        // 클릭으로 활성화됐으면 그 클릭은 게임 입력으로 넣지 않는다(제목 표시줄 클릭은 예외).
        activatedByClick_ = LOWORD(wParam) == WA_CLICKACTIVE && !nonClientClick_;
        nonClientClick_ = false;
        break;
    case WM_PAINT:
        {
            PAINTSTRUCT paint;
            const HDC dc = BeginPaint(window, &paint);
            if (titleBitmaps_ && titleBitmaps_->Active()) titleBitmaps_->Redraw(); //원문startup의Renderer없음/paint깊이비영분기다.현대host는Renderer장치를먼저할당하므로실제startup깊이로구별한다.
            else if (sceneVisible_ && renderer_) renderer_->InvalidateAll();
            else PaintLoading(dc);
            EndPaint(window, &paint);
        }
        break;
    case WM_CLOSE:
        if (menu_) menu_->DisposeMods(); // Native 종료 정리 이전에 destroy 사건과 늦은 오류 저장을 끝낸다.
    DisposeLanRecovery(); // MOD 종료 사건 뒤에 저장 게시/늦은 callback을 닫는다.
        closing_ = true;
        if (screen_) screen_->Clear({0, 0, screenWidth_, screenHeight_}, 0);
        break;
    case WM_ERASEBKGND:
        return 1;
    case WM_ACTIVATEAPP:
        active_ = wParam != 0;
        if (!active_) EmitLongPress(longPress_.Cancel());
        if (screen_) screen_->SetActive(active_);
        if (active_ && renderer_) renderer_->InvalidateAll();
        if (!active_) {
            Sleep(0);
            return DefWindowProcA(window, message, 0, lParam);
        }
        // Windows10/11 DIB 호환 전체화면은 잃어버린 독점 DirectDraw 표면이 없어 같은 버퍼를 다시 출력한다.
        break;
    case WM_SETCURSOR:
        if (cursor_ && LOWORD(lParam) == HTCLIENT) {
            if (screen_ && ((screen_->Flags() & ScreenMode::kSoftwareMouse) != 0 || frameQuality_==1)) SetCursor(nullptr);
            else cursor_->Apply();
            return TRUE;
        }
        break;
    case WM_GETMINMAXINFO:
        if (windowWidth_ != -1 && (!screen_ || !(screen_->Flags()&ScreenMode::kFullScreen))) {
            // 창을 화면 크기에 맞춘 한 가지 크기로만 둔다.
            auto* info = reinterpret_cast<MINMAXINFO*>(lParam);
            info->ptMaxSize = {windowWidth_, windowHeight_};
            info->ptMaxTrackSize = {windowWidth_, windowHeight_};
            return 0;
        }
        break;
    case WM_NCLBUTTONDOWN:
    case WM_NCRBUTTONDOWN:
    case WM_NCMBUTTONDOWN:
        nonClientClick_ = GetActiveWindow() != window;
        break;
    case WM_SYSCOMMAND:
        if (wParam == SC_KEYMENU) return 0; // Alt가 메뉴를 열지 않게 한다.
        break;
    case WM_CHAR:
        CharacterEvent(window, wParam,lParam);
        break;
    case WM_SYSKEYDOWN:
    case WM_SYSKEYUP:
        if ((lParam & 0x20000000) != 0) { // Alt와 함께 눌린 키.
            // 원본 Alt-Enter의 모드 전환을 Windows10/11 호환 장치로 전달한다. 반복 keydown은 무시한다.
            if (wParam==VK_RETURN) { if (message==WM_SYSKEYDOWN && !(lParam&0x40000000) && screen_) ChangeScreenMode((screen_->Flags()&ScreenMode::kFullScreen) ? static_cast<std::uint32_t>(configuration_.GetInt("windowScreenFlags")) : static_cast<std::uint32_t>(configuration_.GetInt("workingFullScreenFlags")));return 0; }
            if (wParam != VK_MENU) KeyEvent(window, message, wParam, lParam);
            return 0;
        }
        break;
    case WM_COMMAND:
        if (LOWORD(wParam) == kMenuExit) { DestroyWindow(window); return 0; }
        // [원본] 0x9c45: 소리 켜고 끄기 — 소리를 옮기면 더한다.
        break;
    case WM_QUERYNEWPALETTE:
    case WM_PALETTECHANGED:
        if (message == WM_PALETTECHANGED && reinterpret_cast<HWND>(wParam) == window) break;
        // [원본] 창 모드에서 논리 팔레트를 다시 고르고 창을 다시 그리게 한다. 256색 화면에서만 뜻이 있다.
        if (screen_) InvalidateRect(window, nullptr, TRUE);
        return 1;
    case WM_MOUSEMOVE: {
        const ScreenPoint actual{static_cast<std::int16_t>(LOWORD(lParam)),static_cast<std::int16_t>(HIWORD(lParam))};const auto point=screen_ ? screen_->ToLogicalPoint(actual) : actual;
        ValidateLongPress();EmitLongPress(longPress_.Tick(LongPressMessageNow()));EmitLongPress(longPress_.Move(point.x,point.y));break;
    }
    case WM_CANCELMODE:
    case WM_CAPTURECHANGED:
    case WM_XBUTTONDOWN:
        EmitLongPress(longPress_.Cancel());break;
    case WM_LBUTTONDOWN:
    case WM_RBUTTONDOWN:
    case WM_MBUTTONDOWN:
        if (activatedByClick_) { // 창을 활성화한 클릭은 삼킨다.
            activatedByClick_ = false;
            nonClientClick_ = false;
            break;
        }
        [[fallthrough]];
    case WM_LBUTTONUP:
    case WM_RBUTTONUP:
    case WM_MBUTTONUP: {
        const bool release = message == WM_LBUTTONUP || message == WM_RBUTTONUP || message == WM_MBUTTONUP;
        const std::uint32_t button = message == WM_LBUTTONUP || message == WM_LBUTTONDOWN ? InputCode::kLeftButton
            : message == WM_RBUTTONUP || message == WM_RBUTTONDOWN ? InputCode::kRightButton : InputCode::kMiddleButton;
        const ScreenPoint actual{static_cast<std::int16_t>(LOWORD(lParam)),static_cast<std::int16_t>(HIWORD(lParam))};const auto point=screen_ ? screen_->ToLogicalPoint(actual) : actual; // 캡처된 음수 좌표/확대 좌표를 signed로 유지한다.
        const auto modifiers=ModifierBits(); // 누름 시점의 수정 키를 보류 사건에도 그대로 보존한다.
        if (button==InputCode::kLeftButton) {
            if (!release) {
                longPressPolledRelease_=false;const bool enabled=NormalizeLongPressEnabled(LongPressConfig(configuration_,kLongPressConfigKey));
                auto facts=enabled && menu_ ? menu_->LongPressAt({button|modifiers,point.x,point.y}) : LongPressFacts{};
                facts.enabled=enabled;facts.physical=true;
                facts.otherButtonDown=(wParam&(MK_RBUTTON|MK_MBUTTON|MK_XBUTTON1|MK_XBUTTON2))!=0;
                const auto decision=DecideLongPress(facts);longPressOrigin_={button|modifiers,point.x,point.y};longPressContext_=decision.hold ? menu_->LongPressContext(longPressOrigin_) : std::string{};
                EmitLongPress(longPress_.LeftDown(point.x,point.y,modifiers,LongPressMessageNow(),decision,decision.hold ? NormalizeLongPressMs(LongPressConfig(configuration_,kLongPressMsConfigKey))/1000.0 : 0));
            } else {
                if (longPressPolledRelease_) { longPressPolledRelease_=false;break; }
                ValidateLongPress();
                EmitLongPress(longPress_.Move(point.x,point.y));
                EmitLongPress(longPress_.Tick(LongPressMessageNow())); // 프레임 사이에 기준 시간을 넘어 뗀 경우도 경계를 지킨다.
                EmitLongPress(longPress_.LeftUp(point.x,point.y,modifiers));
            }
        } else {
            if (!release) EmitLongPress(longPress_.Cancel());
            input_.Push(button|modifiers|(release ? InputCode::kRelease : 0U),point.x,point.y);
        }
        break;
    }
    default:
        break;
    }
    return DefWindowProcA(window, message, wParam, lParam);
}

// 화면 장치. Run이 만든 뒤에만 쓴다.
Screen& Client::GetScreen() { return *screen_; }
// 입력 큐.
InputQueue& Client::Input() { return input_; }
// 설정.
o::ConfigInterface& Client::Configuration() { return configuration_; }
// 같은 Client의 실제 한 DWORD 주소를 저장 소비자에 제공한다.
const std::uint32_t& Client::ReadOnlyForts() const { return readOnlyForts_; }
// 같은 Client가 소유한 실제 장부만 전달하며 새 Session용 복제본을 만들지 않는다.
const std::shared_ptr<o::RawFortBadgesGlobals>& Client::FortBadges() const { return fortBadges_; }
// 현재 변환표와 원래 할당을 같은 Client 수명으로 전달한다.
const std::shared_ptr<FortTypeConversionStorage>& Client::FortTypeConversion() const { return fortTypeConversion_; }
// 새 Session의 fallback을 만드는 대신 같은 Client의 실제 난수 소유자를 빌린다.
const std::shared_ptr<ClientColorSortInput>& Client::ColorSortInput() const { return colorSortInput_; } //같은Client소유슬롯이다.
// 같은 Client 두 DWORD owner를 수명째 빌리며 새 객체/캐시를 만들지 않는다.
const std::shared_ptr<ClientSubscriberGlobals>& Client::SubscriberGlobals() const { return subscriberGlobals_; }
const std::shared_ptr<ClientRandomGlobals>& Client::RandomGlobals() const { return randomGlobals_; }
const std::shared_ptr<ClientSpGlobals>& Client::SpGlobals() const { return spGlobals_; } // 같은 실제 저장소를 빌리며 초기화/할당/재시드는 하지 않는다.
const std::shared_ptr<ClientKencloudGlobals>& Client::KencloudGlobals() const { return kencloudGlobals_; } // 조회 자체에 생성/난수 소비/초기화 효과는 없다.
// 큰 메뉴/로컬 로그인 분배기가 같은 실제144BYTE 다섯 블록과 기한을 빌린다.
const std::shared_ptr<ClientLocalStateGlobals>& Client::LocalStateGlobals() const { return localStateGlobals_; }
const std::shared_ptr<ClientCdGlobals>& Client::CdGlobals() const { return cdGlobals_; } // 같은 현재 CD 캐시를 조회하며 확인 장치를 여기서 실행하지 않는다.
// 같은 활동 표/Zone owner를 조회하며 Session 교체나 조회 자체로 초기화하지 않는다.
const std::shared_ptr<ClientConnectionActivityGlobals>& Client::ConnectionActivityGlobals() const { return connectionActivityGlobals_; }
// 같은 현재 표의 소유권만 조회하며 연결 종료·등록·개수 쓰기를 실행하지 않는다.
const std::shared_ptr<ClientConnectionGlobals>& Client::ConnectionGlobals() const { return connectionGlobals_; }
void Client::PublishNativePacketTable(std::shared_ptr<o::PacketRegistrationTable> table) { if (!table || table->LastType()!=(Edition()==o::OriginalEdition::Patch1078 ? 137U:126U)) throw std::invalid_argument("현재 Client 패킷표의 실제 판본/owner 불일치");nativePacketTable_=std::move(table); } //새fake표를만들거나현재함수를호출하지않는다.
const std::shared_ptr<o::PacketRegistrationTable>& Client::NativePacketTable() const { if (!nativePacketTable_) throw std::logic_error("선택한 현재 Client observer 표 미공개");return nativePacketTable_; } //진입불필요한caller에는선행요구하지않는다.

const std::shared_ptr<ClientFortGlobals>& Client::FortGlobals() const { return fortGlobals_; } // 같은 실제 이름/목록의 주소를 유지한다.
//같은 Client의 현재 Core/캐시 소유자를 조회하며 외부 Player 수명을 변경하지 않는다.
const std::shared_ptr<ClientCoreDataGlobals>& Client::CoreDataGlobals() const { return coreDataGlobals_; }
// 실제 Player/factory의 단일 할당 소유자를 세션에 빌린다. 조회는 초기화를 실행하지 않는다.
const std::shared_ptr<ClientPlayerRecords>& Client::PlayerRecords() const { return playerRecords_; }
// 현재 전역의 주소를 빌리며 조회 자체는 게임/초기화를 수행하지 않는다.
const std::shared_ptr<ClientGameplayGlobals>& Client::GameplayGlobals() const { return gameplayGlobals_; }
const std::shared_ptr<ClientConstructionGlobals>& Client::ConstructionGlobals() const { return constructionGlobals_; } // 현재 Client의 같은 장기 상태 owner다.
// 실제 현재 NSInfo/서버 이름 소유자를 조회하며 목록을 다시 읽거나 초기화하지 않는다.
const std::shared_ptr<ClientHtmlWindowGlobals>& Client::HtmlWindowGlobals() const { return htmlWindowGlobals_; } // 같은 실제 장기 HTML 상태를 조회한다.
const std::shared_ptr<ClientChatWindowGlobals>& Client::ChatWindowGlobals() const { return chatWindowGlobals_; } // 같은 장기 소유자를 조회한다.
const std::shared_ptr<ClientNsInfoGlobals>& Client::NsInfoGlobals() const { return nsInfoGlobals_; }
const std::shared_ptr<ClientChallengeGlobals>& Client::ChallengeGlobals() const { return challengeGlobals_; } // 현재 CS owner만 빌리고 Native 생성/목록 초기화는 앞당기지 않는다.
//현재 manager와 실제 할당의 한 소유자를 반환하며 공통 초기화 시점을 앞당기지 않는다.
const std::shared_ptr<ClientChatManagerGlobals>& Client::ChatManagerGlobals() const { return chatManagerGlobals_; }
const std::shared_ptr<ClientStaticStrings>& Client::StaticStrings() const { return staticStrings_; } // 같은 실제 고리의 소유자를 조회한다.
//초기 say와 이후 등록을 보존한 같은 표를 반환하며 Session 해제 때 다시 초기화하지 않는다.
const std::shared_ptr<ClientDotCommandGlobals>& Client::DotCommandGlobals() const { return dotCommandGlobals_; }
// 파일 시스템.
const o::BaseFileSystem& Client::Files() const { return files_; }
StartupFileLocations Client::InitializeNativeStartupFiles(const std::function<std::string()>& findCd) { // 원문441790순서로선택한같은VFS/게임루트를실제Run과공유한다.
    auto result=PrepareStartupFiles(files_,options_.gameDirectory,findCd);options_.gameDirectory=result.installDirectory;return result;
}
// 원문은 CD를 찾았을 때만 별도 목록을 등록한다. Windows10/11 한글 CD 경로는 ANSI 대신 UTF-8/W 경로로 보존한다.
void Client::InitializeNativeSecondaryFiles(std::string_view directory) {
    files_.SetSecondaryDirectory(directory.empty()?std::filesystem::path{}:std::filesystem::path(std::u8string(reinterpret_cast<const char8_t*>(directory.data()),directory.size())));
    if (!directory.empty()) files_.RegisterArchives(true);
}
// 타입·그림. Run이 "init types"에서 만든 뒤에만 쓴다.
const GameAssets& Client::Assets() const { return *assets_; }
// 프로세스 커널.
o::Kernel& Client::GetKernel() { return *kernel_; }
const std::shared_ptr<o::Kernel>& Client::ProcessKernelOwner() const { return kernel_; } // 실제 전역 Kernel 객체를 공유한다.
const std::shared_ptr<o::FrameTime>& Client::FrameClockOwner() const { return time_; } // 같은 현재 프레임의 수명을 공유한다.
const std::shared_ptr<ClientPacketRecord>& Client::PacketRecordOwner() { if (!packetRecord_) packetRecord_=std::make_shared<ClientPacketRecord>(time_,options_.userData);return packetRecord_; } //생성만으로 디렉토리/기록 파일이나 요청 값을 바꾸지 않는다.
// 자산 초기화 이전에 가짜 빈 월드로 성공하지 않는다.
const std::shared_ptr<RawSurfaceStorage>& Client::SurfaceStorage() const { if (!surfaceStorage_) throw std::logic_error("Client 실제 월드 물리 초기화 전 조회");return surfaceStorage_; }
// 원본 변경 영역 기반의 Renderer.
Renderer& Client::GetRenderer() { return *renderer_; }
// 원본 글꼴 슬롯.
FontStore& Client::Fonts() { return *fonts_; }
// 원본 커서 번호와 프레임.
Cursor& Client::GetCursor() { return *cursor_; }
// 통계 출력은 창을 초기화 도중 닫았어도 아직 없는 Renderer를 참조하지 않는다.
std::pair<std::uint64_t, std::uint64_t> Client::RenderCounts() const {
    return renderer_ ? std::make_pair(renderer_->DrawCount(), renderer_->PresentCount()) : std::make_pair(std::uint64_t{0}, std::uint64_t{0});
}
// 별도 성공 상태를 만들지 않고 실제 Frame/구름 owner의 현재 관측만 반환한다.
std::string Client::RendererFrameDiagnostics() const { return rendererFrame_ ? rendererFrame_->Diagnostics() : std::string{}; }
// 준비된 장면을 로딩 화면 대신 표시하고 남아 있는 창 영역도 검증한다.
void Client::ShowScene() { sceneVisible_ = true; renderer_->InvalidateAll(); InvalidateRect(static_cast<HWND>(window_), nullptr, FALSE); }
// 이번 프레임의 시각.
const o::FrameTime& Client::Time() const { return *time_; }
// 정지와 무관한 실제 원본 벽 시계를 조회한다. 부착/idle의 여러 읽기도 각각 OS 눈금을 사용한다.
// 장기 전송의 현재 시계 조회가 Client의 실제 시계 저장소를 함께 보유하게 한다.
const std::shared_ptr<o::GameClock>& Client::GameClockOwner() const { return clock_; }
double Client::WallSeconds() const { return clock_->WallSeconds(ClientMilliseconds()); }
double Client::GameSeconds() const { return clock_->GameSeconds(ClientMilliseconds()); } // 시간 패킷의 서버 응답은 현재 프레임 시각보다 실제 새 시계를 사용한다.
// 창이 활성인가.
bool Client::Active() const { return active_; }
// 번역표가 없거나 영어면 원문 그대로다.
std::string Client::Translate(std::string_view text) const {
    if (UsesBundledLanguage(static_cast<std::uint32_t>(currentLanguage_))) return koreanTranslations_ ? koreanTranslations_->Translate(text,currentLanguage_) : std::string(text); // 6차 한국어: 클론 추가 번역표이며 없는 키/파일은 영어 원문이다.
    if (nativeTranslations_) {
        if (currentLanguage_==0 || currentLanguage_==1) return std::string(text); //원문5435b4를 읽으며 아직 갱신 전일 수 있는 공개542384를 쓰지 않는다.
        std::vector<std::uint8_t> bytes;
        try { bytes=o::EncodeOriginalText(text); }catch (const std::invalid_argument&) { return std::string(text); } //원본과 다른 Windows10/11 UTF-8 표시 경계: 원문1252로 표현할 수 없는 사용자 이름은 원래 문자열로 유지한다.
        const std::string_view original(reinterpret_cast<const char*>(bytes.data()),bytes.size());const auto translated=nativeTranslations_->Translate(original,currentLanguage_);
        return o::DecodeOriginalText({reinterpret_cast<const std::uint8_t*>(translated.data()),translated.size()});
    }
    return translations_ ? translations_->Translate(text, languageNumber_) : std::string(text);
}
// Native선택문자열비교는문자열내용대신같은원문/번역저장소의포인터정체성을사용한다.
std::uint64_t Client::TranslationIdentity(std::string_view text,std::uint32_t sourceAddress) const {
    constexpr std::uint64_t kOwnedText=std::uint64_t{1}<<63; //호스트번역포인터와보호PE의32비트원문주소영역을구별한다.
    const auto identity=[sourceAddress](std::string_view input,std::string_view output) { return input.data()==output.data() ? std::uint64_t(sourceAddress):kOwnedText|static_cast<std::uint64_t>(reinterpret_cast<std::uintptr_t>(output.data())); }; //폴백입력뷰의임시주소는외부에노출하지않는다.
    if (UsesBundledLanguage(static_cast<std::uint32_t>(currentLanguage_))) return koreanTranslations_ ? identity(text,koreanTranslations_->TranslateView(text,currentLanguage_)):sourceAddress;
    if (nativeTranslations_) {
        if (currentLanguage_==0 || currentLanguage_==1) return sourceAddress;std::vector<std::uint8_t> bytes;
        try { bytes=o::EncodeOriginalText(text); }catch (const std::invalid_argument&) { return sourceAddress; }
        const std::string_view original(reinterpret_cast<const char*>(bytes.data()),bytes.size());return identity(original,nativeTranslations_->Translate(original,currentLanguage_));
    }
    return translations_ ? identity(text,translations_->TranslateView(text,languageNumber_)):sourceAddress;
}

}  // namespace netstorm::client

namespace netstorm::client { // 실제 Client 장치가 원문 주변음의 선택된 경계를 수행한다.
void Client::UpdateAmbientSound() {
    o::AmbientSoundHooks hooks;hooks.wallSeconds=[this] { return WallSeconds(); };
    hooks.sound=[this](auto name,auto loop,auto volume,auto pan,auto priority,auto limit) { static_cast<void>(WorldAudio().Sounds().PlayByName(name,loop,volume,pan,priority,limit)); }; //장치가 없어도 이름표/같은 난수의 수명은 유지한다.
    hooks.currentDialog=[this] { return menu_ ? menu_->CurrentDialog() : 0U; }; // 소리 요청 복귀 뒤 같은 현재565dd4를 읽는다.
    hooks.flash=[this](auto brightness) { RequestThunderFlash(brightness); };
    o::StepAmbientSound(localStateGlobals_->AmbientSound(),randomGlobals_->Game(),hooks);
}
}

namespace netstorm::client { // 시간 알림은 같은 현재 Config/UI를 그 호출 지점에서만 읽는다.
void Client::InterpretMonitorOptions() { connectionActivityGlobals_->AutoRestart()=1;auto& state=localStateGlobals_->MonitorTime();configuration_.ReadInt("monitor",state.monitor);configuration_.ReadInt("alert",state.alert); } // 원문 옵션 해석의00531908=1 뒤 monitor/alert를 읽으며 누락 키/기한은 보존한다.
void Client::UpdateMonitorTime() {
    MonitorTimeHooks hooks;hooks.wallSeconds=[this] { return WallSeconds(); };hooks.calendar=MonitorCalendarText;
    hooks.handle=[this]() -> std::string_view { if (!menu_) throw std::logic_error("시간 알림의 현재 이름 UI 소유자 없음");return menu_->CurrentHandle(); };
    hooks.format=[this] { const auto text=configuration_.PathSpec("monitorFormat");const auto bytes=o::EncodeOriginalText(text);return std::string(bytes.begin(),bytes.end()); }; // 세 치환 인자는0이며 시간 본문은 별도 다음 스택 인자다.
    hooks.submit=[this](auto format,auto line) { if (!menu_) throw std::logic_error("시간 알림의 실제 Chat 제출 소유자 없음");menu_->SubmitMonitorChat(format,line); };
    StepMonitorTime(localStateGlobals_->MonitorTime(),hooks);
}
// alert는 monitor 관문보다 앞이며 이름 주소는 Config 문구 조회 뒤 서식 시점까지 빌린다.
void Client::MonitorMetaParticipantName(std::span<const std::uint8_t> name) {
    auto& state=localStateGlobals_->MonitorTime();if (state.alert && GetFocus()!=static_cast<HWND>(window_)) SetFocus(static_cast<HWND>(window_));if (!state.monitor) return;
    const auto text=[](std::span<const std::uint8_t> bytes) -> std::string_view { const auto end=std::find(bytes.begin(),bytes.end(),0);if (end==bytes.end()) throw std::out_of_range("입장 모니터 이름의 실제 NUL 물리 부족");return {reinterpret_cast<const char*>(bytes.data()),static_cast<std::size_t>(end-bytes.begin())}; }; //같은 실제 기록/Handle의 NUL 주소를 반환한다.
    const auto own=text(gameplayGlobals_->Subscribers()->Handle());const bool mine=_stricmp(text(name).data(),own.data())==0;const auto source=configuration_.PathSpec("monitorMessage");const auto encoded=o::EncodeOriginalText(source);const std::string message(encoded.begin(),encoded.end());std::array<char,256> line;
    const auto length=mine ? std::snprintf(line.data(),line.size(),"EVERYONE: %s\n",message.c_str()):std::snprintf(line.data(),line.size(),"%s: %s\n",text(name).data(),message.c_str());if (length<0 || static_cast<std::size_t>(length)>=line.size()) throw std::out_of_range("입장 모니터의 원문256BYTE 서식 범위");
    const auto currentFormat=configuration_.PathSpec("monitorFormat");const auto formatBytes=o::EncodeOriginalText(currentFormat);if (!menu_) throw std::logic_error("입장 모니터의 실제 Chat 제출 owner 없음");menu_->SubmitMonitorChat(std::string_view(reinterpret_cast<const char*>(formatBytes.data()),formatBytes.size()),std::string_view(line.data(),static_cast<std::size_t>(length)));
}
}

namespace netstorm::client { // 실제Client수명과현재게임root에서만클론언어번들을선택한다.
std::optional<std::filesystem::path> Client::ResolveKoreanBuiltinFile(std::string_view name) const {
    return FindBuiltinKoreanFile(files_,CloneDataRoots(options_.gameDirectory,platform::CurrentExecutableFile().parent_path()),name); // 후보검사가영어/명시사용자경로를먼저거부한다.
}
std::optional<std::vector<std::uint8_t>> Client::ReadLocalizedGameFile(std::string_view name) const {
    return netstorm::client::ReadLocalizedGameFile(files_,CloneDataRoots(options_.gameDirectory,platform::CurrentExecutableFile().parent_path()),name); // Config/Script용이며Fort/그래픽원문요청은같은VFS로통과한다.
}
std::vector<std::string> Client::MatchLocalizedGameFiles(std::string_view pattern) const {
    return netstorm::client::MatchLocalizedGameFiles(files_,CloneDataRoots(options_.gameDirectory,platform::CurrentExecutableFile().parent_path()),pattern); // 영어열거결과와명시작업namespace는바꾸지않는다.
}
}

// 복구 owner는 Native 사용자 경로가 준비된 실제 요청 때만 만든다.
namespace netstorm::client { // 실제 Client의 저장 검증 소유권을 지연 생성한다.
// 닫힌 Client에서는 새 장치를 만들더라도 저장을 다시 허용하지 않는다.
ClientLanRecovery& Client::LanRecovery(){if(!lanRecovery_){lanRecovery_=std::make_unique<ClientLanRecovery>(*this);if(lanRecoveryClosed_)lanRecovery_->Dispose();}return *lanRecovery_;}
void Client::DisposeLanRecovery(){lanRecoveryClosed_=true;if(lanRecovery_)lanRecovery_->Dispose();} // 재생성/늦은 파일 쓰기를 함께 차단한다.
}
