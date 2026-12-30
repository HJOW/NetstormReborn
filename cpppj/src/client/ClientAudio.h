// 원본 WinMain의 "init sound" 단계와 Interpret Options의 소리·음악 부분, 장면 음악 호출 위치를 클라이언트에 붙이는 소유자다.
// 이미 복원한 효과음(SoundList·SoundPlayer·SoundDevice)과 음악(MusicFileStore·MusicChannel·SoundMusic·MusicRuntime·MusicSelection)·
// 장면 음악(SceneMusic)을 한 객체에 담아 원본의 초기화·종료 순서대로 연다. 위치 효과음의 화면·카메라는 클라이언트가 공급한다.
#pragma once
#include "client/Sound.h"
#include "client/SoundDevice.h"
#include "client/SoundMusicFile.h"
#include "client/SoundMusicRuntime.h"
#include "client/SoundMusicSelection.h"
#include "client/SoundSceneMusic.h"
#include "o/RiftType.h"
#include "o/SpStore.h"
#include <cstdint>
#include <filesystem>
#include <functional>
#include <string>
#include <string_view>

namespace netstorm::o { // 음향 설정을 읽을 때 빌리는 기존 원본 설정 계층이다.
class ConfigInterface; // 설정 저장소를 소유하지 않고 기존 ReadInt 인터페이스만 참조한다.
}

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 ClientAudioOptions, ClientAudioInterpretHooks, ClientAudio 형식이 있다.
namespace netstorm::client {
// 옵션 음량 단계(soundVolume·musicVolume)를 장치에 넘기는 1/100 dB 음량으로 바꾼다.
// 단계 1 → -4000, 2 → -2000, 3 → -1000, 4 → -500이고 5와 그 밖의 값(0·음수·6 이상)은 0(최대)이다.
// 사용: 효과음은 SoundPlayer::SetMasterVolume에, 음악은 SoundMusic::SetVolume에 이 결과를 넘긴다.
// 원본: Interpret Options 00435605~00435631(효과음 점프 표 004359d0)과 0043563e~0043566a(음악 점프 표 004359e0).
//       `단계 - 1`을 부호 없이 3과 비교하므로 0 이하와 5 이상은 모두 기본 분기(0)로 간다. CD판은 비교하지 않았다.
// 이력: 2026-10-10 추가 — 클라이언트에 소리 옵션을 연결하면서(기계어를 직접 판독했고 x86 대조 도구는 아직 적용하지 않았다).
std::int32_t VolumeFromStep(std::int32_t step);

// Interpret Options가 읽는 소리 관련 설정을 한곳에 모은 값이다. 설정 키가 없으면 원본 실행 파일의 초기값을 사용한다.
// 사용: Client가 설정 객체에서 읽어 채우고 ClientAudio::Initialize·Interpret에 넘긴다.
// 이력: 2026-10-10 추가.
struct ClientAudioOptions {
    // 효과음 사용 여부(설정 sound, DAT_0054daa0)와 음악 사용 여부(설정 music, DAT_00531880)다.
    bool sound{true},music{true};
    // 장치 음질 0~3(설정 soundQuality, DAT_005318fc). 3은 22,050Hz 스테레오 16비트다.
    std::int32_t quality{3};
    // 효과음·음악 음량 단계는 모두 5가 최초값이며 VolumeFromStep으로 장치 음량이 된다.
    // 원본 DAT_00531900·00531904의 초기 DWORD 5를 사용한다. 옛 사용자 옵션의 3·2를 기본값으로 쓰던 부분을 2026-11-16 교정했다.
    std::int32_t soundVolumeStep{5},musicVolumeStep{5};
    // 동시에 재생하는 효과음의 한도(설정 maxSimulSounds, 기본 8). 0이면 한도가 없다.
    std::int32_t maxSimulSounds{8};
    // 좌우 스피커를 바꾼다(설정 swapLeftRightSpeakers, DAT_0054db8c).
    bool swapSpeakers{};
};

// 원본 초기값에 명시된 설정만 덮어쓴다. Client와 메뉴가 같은 해석을 쓰며 설정/음향 장치는 변경하지 않는다.
// 2026-11-16 최초 실행 교정에서 기존 Client 전용 읽기 몸체를 공유하여 누락 음량 키의 표시 차이를 없앴다.
ClientAudioOptions ReadClientAudioOptions(o::ConfigInterface& config);

// 옵션 전역/장치와 음량·현재 곡의 순서를 실제 ClientAudio와 창 없는 집중 검사가 공유한다.
struct ClientAudioInterpretHooks {
    std::function<void(const ClientAudioOptions&)> globals; //옵션의 현재 전역을 먼저 쓴다. 열기 실패가 끈 enabled를 나중에 덮지 않는다.
    std::function<void(std::int32_t)> open; //기존 OpenDevice/Initialize의 이미 열림·품질 하향·실패 수명을 사용한다.
    std::function<void()> close; //기존 음악 합류/장치 종료이며 게임 시계·Scene songEnd를 새로 쓰지 않는다.
    std::function<void(std::int32_t)> effectVolume,musicVolume; //장치 자연 반환 뒤 같은 음소거 깊이/예약 음량을 갱신한다.
    std::function<void(bool)> selectMusic; //원문 현재 곡 선택이며 장면 난수/새 기한 시작과 구별한다.
};
void ReinterpretClientAudioOptions(const ClientAudioOptions& options,const ClientAudioInterpretHooks& hooks); //최초 해석 뒤4355df..435680의 순서 몸체다.

// 클라이언트가 소유하는 소리·음악 묶음이다. 한 프로세스에 하나만 만든다.
// 사용: 생성자는 어떤 OS 자원도 열지 않는다. Initialize(창 핸들, 옵션)가 장치→미리 적재→음악 스레드 순서로 연다.
//       메인 루프는 매 프레임 CountPlaying()과 SceneFrame()을 부르고, 장면이 바뀌면 StartScene()·RequestMusic()을 부른다.
//       옵션이 바뀌면 Interpret()를 다시 부른다. 소멸자가 음악 스레드를 합류한 뒤 장치를 닫는다.
//       주 스레드에서만 부른다(음악 스레드와는 SoundMusic·장치의 잠금으로 분리돼 있다).
// 범위: 화면 경계는 생성자의 external로 연결한다. 희생·대기실·번개 효과는 클라이언트에서 아직 비어 있다.
//       효과음의 화면 영역·카메라는 SetView로 갱신한다. 현재 GUI의 표시 영역을 쓰며 원본 가변 패널 배치는 후속이다.
// 이력: 2026-10-10 추가.
class ClientAudio {
public:
    // gameDirectory 아래의 sound·music 폴더를 쓴다. language는 효과음 언어 폴더 이름(보통 "english"),
    // wallSeconds는 정지와 무관하게 흐르는 실시간 시계(초), randomSeed는 첫 원소 곡을 고르는 난수의 시작 상태다.
    // external은 화면/월드 경계다. 미제공 기능은 기본값으로 비우며 팔레트 설정 조회와 로더는 한 쌍으로 제공한다.
    ClientAudio(std::filesystem::path gameDirectory,o::OriginalEdition edition,std::string language,
        std::function<double()> wallSeconds,std::uint32_t randomSeed,SceneMusicHooks external={});
    // 실제 Client는 게임과 같은00532710을 빌린다. random은 음향보다 오래 살아야 하며 생성/종료는 시드나 상태를 쓰지 않는다.
    ClientAudio(std::filesystem::path gameDirectory,o::OriginalEdition edition,std::string language,
        std::function<double()> wallSeconds,o::GameRandom& random,SceneMusicHooks external={});
    // 실제Client는효과음조회때현재보조root를읽는resolver를준다. 기존두생성자의기본디스크계약은유지한다.
    ClientAudio(std::filesystem::path gameDirectory,o::OriginalEdition edition,std::string language,
        std::function<double()> wallSeconds,o::GameRandom& random,SceneMusicHooks external,SoundFileResolver effectsResolver);
    // 음악 스레드를 합류하고 장치를 닫는다. 이미 닫혔으면 아무 일도 하지 않는다.
    ~ClientAudio();
    // 내부 객체가 서로의 주소를 보관하므로 복제·이동하지 않는다.
    ClientAudio(const ClientAudio&)=delete;
    // 장치 내부 객체가 서로의 주소를 보관하므로 복사 대입을 금지한다.
    ClientAudio& operator=(const ClientAudio&)=delete;
    // 원본 "init sound"(004aa600 → 004a9520("thunderCrack.wav") → 004aadd0): 장치를 열고, 천둥 효과음을 미리 적재하고, 음악 스레드를 만든다.
    // 이어 옵션의 나머지(음량·한도·좌우 바꿈)를 적용한다. 장치가 없거나 초기화에 실패하면 소리 없이 계속 실행한다(false).
    // window는 살아 있는 창 핸들(DirectSound 협조 수준에 필요)이다. 이미 초기화됐으면 Interpret와 같다.
    bool Initialize(std::uintptr_t window,const ClientAudioOptions& options);
    // 원본 Interpret Options(00435220)의 소리 부분: 소리가 켜져 있으면 장치를 열고 아니면 닫는다 → 효과음 음량 → 음악 음량 →
    // 현재 곡 이름을 음악 옵션으로 다시 선택한다(꺼졌으면 정지, 켜졌고 멈춰 있으면 다시 시작).
    // 사용: 옵션 메뉴에서 소리·음악·음량·좌우 바꿈을 바꾼 뒤 부른다.
    void Interpret(std::uintptr_t window,const ClientAudioOptions& options);
    // 음악 스레드를 합류하고 장치를 닫는다. 반복해서 불러도 된다. 이름 표와 현재 곡 이름은 보존한다.
    void Shutdown();
    void StopMusic(); //004aad70의 준비된 기본 음악 채널 정지만 호출한다. 장치/작업 스레드 전체 Shutdown과 구별한다.
    // 메인 루프 3단계(원본 004a8e60): 재생 중인 효과음 수를 다시 센다.
    void CountPlaying();
    // 메인 루프 10단계(원본 00469f60): 곡이 끝났는지 확인하고 다음 곡을 요청한다. 게임 시계 정지와 무관하게 호출한다.
    void SceneFrame();
    // 장면에 들어가며 곡을 시작한다(원본 00469fc0). battle이 거짓이면 메뉴 곡 ser22.mus, 참이면 난수로 고른 원소 곡이다.
    void StartScene(bool battle);
    // 실제 Client의 현재 battle owner 조회를 연결한다. 빈 함수는 독립/10.72의 StartScene 명시값으로 되돌린다.
    // 현재 owner가 준비된 뒤 연결하며 장치 초기화/옵션 변경/Shutdown은 이 조회를 지우지 않는다.
    void BindCurrentBattle(std::function<std::uint32_t()> reader);
    // 곡을 고를 때 묻는 현재 월드 조회 넷을 함께 연결한다: 플레이어를 아는지, 로컬 플레이어 번호, 희생 의식 중인지, 메타 대기실인지.
    // 사용: 월드 저장소가 준비된 뒤 한 번 부른다. 조회는 이 객체보다 오래 사는 저장소를 읽어야 한다. (2026-12-30 CP1600: CM-AUD-1)
    void BindCurrentWorld(std::function<std::uint32_t()> playersReady,std::function<std::uint32_t()> localPlayer,std::function<bool(std::uint32_t)> sacrificing,std::function<bool()> waitingRoom);
    // 음악 감독과 진단이 같은 현재 battle을 값으로 읽는다. 조회로 owner나 fallback을 초기화하지 않는다.
    std::uint32_t CurrentBattle() const;
    // 곡을 직접 요청한다(원본 00469db0). 결과 화면·희생 의식·대기실에서 쓴다. 현재 곡과 같으면 아무 일도 하지 않는다.
    void RequestMusic(std::string_view name);
    // 원본 다음 곡 요청(00469f00)이다. 곡 순환과 날씨를 함께 적용한다. 명시 검사 및 후속 장면 전환 호출자에서 쓴다.
    void NextSceneMusic();
    // 지금 선택된 곡의 파일 이름이다. 음악을 꺼 두어도 선택은 남는다. 검사와 진단이 읽는다. (2026-12-30 CP1600)
    std::string_view MusicName() const { return selected_.Current(); }
    // 팔레트 로더가 채운 원소별 색 번호를 복사한다. 현재 tint는 바꾸지 않아 ApplyWeather의 팔레트 로드 전 대입 순서를 보존한다.
    void SetSceneTints(std::array<std::uint32_t,4> tints);
    // 효과음과 음악을 함께 음소거한다(원본 004aa900/004aa970 — 영상·안내 창이 열릴 때 쓰는 공유 음소거). 깊이가 0이 아닌 동안은 음량 옵션이 바뀌어도 예약만 된다.
    // 사용: 검사 실행이 장치와 음악 스트림을 실제로 돌리면서도 소리는 내지 않게 할 때 쓴다. PopMute가 마지막 해제에서 예약한 음량을 되돌린다.
    void PushMute();
    // PushMute 한 번을 되돌린다. 깊이가 0이면 아무 일도 하지 않는다.
    void PopMute();
    // 효과음 재생 계층이다. 월드가 소리를 낼 때 SoundList::Lookup으로 얻은 항목을 넘긴다.
    SoundPlayer& Sounds();
    // 효과음 이름 표다.
    SoundList& Names();
    // 독립 검사/10.72 어댑터의 명시 화면·카메라를 교체한다. BindCurrentView가 연결되면 현재 전역 조회가 우선한다.
    // 재생 중인 반복 소리의 음량·좌우·화면 밖 정지는 다음 PlayLoopAt 요청이 처리한다. 장치 재초기화에도 이 값은 보존한다.
    // 원본: 00497220·004c6a40·004c6ac0·004c6b30이 읽는 카메라/화면 전역을 복원한 SoundState::view에 공급한다.
    void SetView(SoundView view);
    // 같은 Client 수명의 snapshot/지도 전역 조회를 연결한다. 빈 함수를 넘기면 명시 SetView 값으로 돌아간다.
    void BindCurrentView(std::function<SoundView()> reader);
    // 실제 위치 재생과 같은 현재 화면·카메라를 값으로 읽는다. 조회 결과를 장치 반납/다음 프레임의 캐시로 쓰지 않는다.
    SoundView View() const;
    // 장면 음악의 상태(곡 색인·곡 끝 시각 등)다. 검사에서만 읽는다.
    const SceneMusicState& Scene() const;
    std::uint32_t& ResultState(); //005c85ac의 실제 장면 음악 결과 DWORD를 Native State/로그인과 같은 주소로 빌린다.
    const std::uint32_t& ResultState() const; //별도 결과 사본 없이 현재 SceneMusicState 필드를 읽는다.
    // 00565e68의 같은 songEnd8BYTE에 비트를 직접 쓴다. 곡 요청/Frame/난수/장치 효과와 Native cleanup 호출 연결은 포함하지 않는다.
    void WriteSongEndBits(std::uint64_t bits) noexcept;
    // 소리 장치가 열려 있으면 참이다.
    bool DeviceReady() const;
    bool SoundEnabled() const; //0054daa0의 현재 실제 소리 옵션이다. 장치 실패가 끈 값도 그대로 읽는다.
    // 검사용 상태 보고다. 장치·옵션·음량·지금 곡·채널 활성·곡 길이·재생 커서·음악 스레드 오류를 줄마다 `이름\t값`으로 적는다.
    std::string Describe();
private:
    // 공개 생성자들이 같은 음향 계층을 조립한다. sharedRandom이 있으면 지역 시드 대신 해당 장기 객체를 빌린다.
    ClientAudio(std::filesystem::path gameDirectory,o::OriginalEdition edition,std::string language,
        std::function<double()> wallSeconds,std::uint32_t randomSeed,SceneMusicHooks external,o::GameRandom* sharedRandom,SoundFileResolver effectsResolver);
    // 장치를 열고(성공하면 true) 음악 스레드를 시작한다. 이미 열려 있으면 false다. Initialize·Interpret가 함께 쓴다.
    bool OpenDevice(std::uintptr_t window,int quality,bool preload=true); //초기 init sound만 천둥을 미리 읽고 옵션 재열기는 기존 장치 초기화만 수행한다.
    // 음악 스레드를 합류한 뒤 장치를 닫는다(원본에 없는 순서 보장: 스레드가 닫힌 버퍼를 건드리면 안 된다).
    void CloseDevice();
    // 옵션 값을 상태와 음량에 적용한다(장치 열기·닫기는 하지 않는다).
    void ApplyValues(const ClientAudioOptions& options);
    void ApplyOptionGlobals(const ClientAudioOptions& options); //장치 열기보다 앞서 현재 옵션 전역만 쓰고 음량은 별도 순서에 둔다.

    // 효과음 이름 표와 재생 전역, 장치(동적 dsound.dll), 재생 계층이다. 선언 순서가 곧 생성 순서이며 소멸은 반대로 한다.
    SoundList list_;
    // state_: 재생 계층이 읽고 쓰는 원본 전역이다. 값은 클라이언트가 소유한다 (SoundState).
    SoundState state_;
    // device_: 동적 dsound.dll·주 버퍼·효과음/음악 버퍼를 소유하는 Windows 장치다. 원본 COM 순서와 장치 경계를 연결한다 (SoundDevice).
    SoundDevice device_;
    // player_: 소리 항목의 재생·정지·재생 여부를 맡는 재생 계층이다 (SoundPlayer).
    SoundPlayer player_;
    // 음악 파일 소유자와 두 채널(기본·보조), 음악 제어, 음악 스레드의 상태와 실행기다.
    MusicFileStore files_;
    // primaryState_: 원본 채널 배치의 상태다. 버퍼/파일은 장치 경계의 32비트 토큰이고, 남은 바이트는 수정하지 않은 원본 필드를 보존한다 (MusicChannelState).
    // secondaryState_: 원본 채널 배치의 상태다. 버퍼/파일은 장치 경계의 32비트 토큰이고, 남은 바이트는 수정하지 않은 원본 필드를 보존한다 (MusicChannelState).
    MusicChannelState primaryState_,secondaryState_;
    // primary_: 한 음악 채널의 제어다. 원본 CRITICAL_SECTION과 같은 재귀 잠금으로 파일/버퍼 상태를 보호한다 (MusicChannel).
    // secondary_: 한 음악 채널의 제어다. 원본 CRITICAL_SECTION과 같은 재귀 잠금으로 파일/버퍼 상태를 보호한다 (MusicChannel).
    MusicChannel primary_,secondary_;
    // music_: 효과음과 음악의 공통 음소거 제어다. 최초 PushMute에서 음량을 예약하고 마지막 PopMute에서 최신 예약값을 복원한다 (SoundMusic).
    SoundMusic music_;
    // runtimeState_: 원본 스레드/수동 리셋 종료 이벤트/스레드 번호 전역이다. 초기 배치 외에는 Runtime이 관리한다 (MusicRuntimeState).
    MusicRuntimeState runtimeState_;
    // runtime_: 원본 필드 배치를 사용하는 실행 중 상태.
    MusicRuntime runtime_;
    // 현재 곡 이름·음악 옵션, 곡 선택 계층이다.
    MusicSelectionState selected_;
    // selection_: 원본 00435200→00435160 / CD 00484aa0→00484a10의 음악 선택 계층이다 (MusicSelection).
    MusicSelection selection_;
    // 독립 음향 검사의 기존 시드만 보관한다. 공통 난수를 빌리는 제품에서는 이 객체를 소비하지 않는다.
    o::GameRandom localRandom_;
    // 장면 음악이 실제 소비하는 동일 난수다. 제품은 Client 전역을, 독립 검사는 localRandom_을 참조한다.
    o::GameRandom& random_;
    // scene_: 장면별 음악 감독이 읽고 쓰는 원본 전역이다. 값은 클라이언트가 소유하고 감독이 살아 있는 동안 유지해야 한다 (SceneMusicState).
    SceneMusicState scene_;
    // sceneMusic_: 사용: state·random·hooks 대상은 이 객체보다 오래 살아야 한다. 주 스레드에서만 부른다 (SceneMusic).
    SceneMusic sceneMusic_;
    // 음악 스레드를 시작했는지(Shutdown 전까지 참)와 마지막으로 적용한 옵션이다.
    bool runtimeRunning_{};
    // options_: Interpret Options가 읽는 소리 관련 설정을 한곳에 모은 값이다. 기본값은 원본 setup.cfg·options.cfg의 기본값이다 (ClientAudioOptions).
    ClientAudioOptions options_;
};
}
