// 클라이언트의 소리·음악 소유자. 원본 WinMain "init sound" 순서와 Interpret Options의 소리 부분을 복원된 계층에 잇는다.
#include "client/ClientAudio.h"
#include "o/ConfigInterface.h" // Client와 메뉴의 공통 음량 해석에 기존 ReadInt를 사용한다(2026-11-16).
#include <cstring>
#include <exception>
#include <sstream>
#include <stdexcept>
#include <utility>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 ClientAudio 형식의 함수 본문이 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다: CompleteSceneBoundaries.
namespace {
// "init sound"에서 장치를 연 직후 미리 적재하는 효과음이다. 천둥 곡이 시작될 때 지연 없이 나게 한다.
// 원본: 00438dc0 안의 `FUN_004a9520("thunderCrack.wav")`(문자열 인자).
// 이력: 2026-10-10 추가 — 클라이언트에 소리를 연결하면서.
constexpr std::string_view kPreloadedSound="thunderCrack.wav";
// 효과음 폴더 이름과 음악 폴더 이름이다. 게임 폴더 아래의 상대 경로이며 원본 설정 SoundDir·MusicDir의 값("\SOUND"·"\MUSIC")에 해당한다.
// 이력: 2026-10-10 추가.
constexpr const char* kSoundDirectory="sound";
constexpr const char* kMusicDirectory="music";

// 호출자가 준 장면 경계를 보존하고 미연결 부분만 안전한 기본값으로 채운다. 장치 없는 독립 검사도 같은 생성자를 쓴다.
// 사용: 팔레트를 적용하려면 ascendancyPalette와 loadPalette를 모두 제공해야 한다. clock은 wallSeconds 인자로 통일한다.
SceneMusicHooks CompleteSceneBoundaries(std::function<double()> wallSeconds,SceneMusicHooks hooks) {
    if (static_cast<bool>(hooks.ascendancyPalette)!=static_cast<bool>(hooks.loadPalette))
        throw std::invalid_argument("Both palette option and loader must be connected");
    hooks.wallSeconds=std::move(wallSeconds);
    // 희생 판정은 월드가 필요하다. 실제 Client는 BindCurrentWorld로 현재 조회를 연결하고, 월드 없는 독립 검사만 "진행 중 아님"을 쓴다.
    if (!hooks.sacrificing) hooks.sacrificing=[](std::uint32_t) { return false; };
    // 대기실 판정도 같다. 연결하지 않은 독립 검사는 "대기실 아님"이다.
    if (!hooks.waitingRoom) hooks.waitingRoom=[] { return false; };
    // 공급되지 않은 화면 기능만 비운다. 음악/효과음의 내부 경계는 MakeSceneMusicHooks가 맡는다.
    if (!hooks.refresh) hooks.refresh=[] {};
    if (!hooks.ascendancyPalette) hooks.ascendancyPalette=[] { return false; };
    if (!hooks.loadPalette) hooks.loadPalette=[](std::string_view) {};
    if (!hooks.thunderFlash) hooks.thunderFlash=[] {};
    return hooks;
}
}

// 원본 00435220의 소리 옵션 ReadInt 순서다. 없는 키는 실행 파일 초기값을 보존하고 명시된 0도 그대로 읽는다.
ClientAudioOptions ReadClientAudioOptions(o::ConfigInterface& config) {
    ClientAudioOptions result;
    // 값을 복사한 뒤 기존 설정 reader가 덮어쓴 값만 반환한다. 원래 Client 몸체를 공유한다(2026-11-16).
    const auto read = [&config](const char* key, std::int32_t current) { config.ReadInt(key, current); return current; };
    result.sound = read("sound", result.sound ? 1 : 0) != 0;
    result.music = read("music", result.music ? 1 : 0) != 0;
    result.quality = read("soundQuality", result.quality);
    result.soundVolumeStep = read("soundVolume", result.soundVolumeStep);
    result.musicVolumeStep = read("musicVolume", result.musicVolumeStep);
    result.maxSimulSounds = read("maxSimulSounds", result.maxSimulSounds);
    result.swapSpeakers = read("swapLeftRightSpeakers", result.swapSpeakers ? 1 : 0) != 0;
    return result;
}

// 점프 표 004359d0·004359e0과 같은 값이다. `step - 1`을 부호 없이 3과 비교해 범위 밖은 모두 0이다.
std::int32_t VolumeFromStep(std::int32_t step) {
    // 부호 없는 비교: 0 이하(음수 포함)는 큰 값으로 바뀌어 기본 분기로 간다.
    const auto index=static_cast<std::uint32_t>(step)-1U;
    switch (index) {
    case 0: return -4000;
    case 1: return -2000;
    case 2: return -1000;
    case 3: return -500;
    default: return 0;
    }
}

// 선언 순서대로 만든다: 이름 표/상태 → 장치 → 재생 → 음악 파일 → 두 채널 → 음악 제어 → 스레드 실행기 → 곡 선택 → 장면 음악.
// 어떤 OS 자원도 여기서 열지 않는다(장치·스레드는 Initialize가 연다).
ClientAudio::ClientAudio(std::filesystem::path gameDirectory,o::OriginalEdition edition,std::string language,
    std::function<double()> wallSeconds,std::uint32_t randomSeed,SceneMusicHooks external)
    :ClientAudio(std::move(gameDirectory),edition,std::move(language),std::move(wallSeconds),randomSeed,std::move(external),nullptr,{}) {}

// Client의 같은 게임 난수를 빌리고 생성 시점에는 원문 난수 호출/재시드를 추가하지 않는다.
ClientAudio::ClientAudio(std::filesystem::path gameDirectory,o::OriginalEdition edition,std::string language,
    std::function<double()> wallSeconds,o::GameRandom& random,SceneMusicHooks external)
    :ClientAudio(std::move(gameDirectory),edition,std::move(language),std::move(wallSeconds),0,std::move(external),&random,{}) {}

// 실제Client의효과음resolver만장기장치에인계하며음악경로와생성시자원상태는바꾸지않는다.
ClientAudio::ClientAudio(std::filesystem::path gameDirectory,o::OriginalEdition edition,std::string language,
    std::function<double()> wallSeconds,o::GameRandom& random,SceneMusicHooks external,SoundFileResolver effectsResolver)
    :ClientAudio(std::move(gameDirectory),edition,std::move(language),std::move(wallSeconds),0,std::move(external),&random,std::move(effectsResolver)) {}

// 독립 검사와 실제 Client의 장치/감독 조립은 동일하며 활성 난수의 주소만 명시적으로 선택한다.
ClientAudio::ClientAudio(std::filesystem::path gameDirectory,o::OriginalEdition edition,std::string language,
    std::function<double()> wallSeconds,std::uint32_t randomSeed,SceneMusicHooks external,o::GameRandom* sharedRandom,SoundFileResolver effectsResolver)
    :list_(edition),
     device_(list_,state_,effectsResolver ? std::move(effectsResolver) : MakeDiskSoundResolver(gameDirectory),language,kSoundDirectory),
     player_(list_,state_,device_.Hooks()),
     primary_(edition,primaryState_,device_.BindMusicBuffers(files_.FileHooks())),
     secondary_(edition,secondaryState_,device_.BindMusicBuffers(files_.FileHooks())),
     music_(edition,state_,player_,primary_),
     runtime_(state_,runtimeState_,primary_,secondary_,music_,device_.MusicBuffers(),MakeWin32MusicRuntimeHooks()),
     selection_(selected_,music_,MusicDirectories{std::string(kMusicDirectory),std::nullopt},
         files_.OpenHooks(MakeDiskSoundResolver(gameDirectory)),device_.MusicBuffers()),
     localRandom_(randomSeed),
     random_(sharedRandom ? *sharedRandom : localRandom_),
     sceneMusic_(scene_,random_,MakeSceneMusicHooks(selection_,selected_,primaryState_,player_,CompleteSceneBoundaries(std::move(wallSeconds),std::move(external)))) {}

// 스레드 합류 → 장치 닫기 순서를 Shutdown이 지킨다. 그 뒤 멤버가 선언의 반대 순서로 사라진다.
ClientAudio::~ClientAudio() {
    try { Shutdown(); } catch (...) {}
}

// 옵션 값을 먼저 반영하고(원본 Interpret Options가 장치 초기화보다 앞서 전역을 채운다), 장치를 연다.
// 원본은 소리 옵션과 무관하게 "init sound"에서 장치를 연다. 실패하면 장치 계층이 소리 옵션을 끈다.
bool ClientAudio::Initialize(std::uintptr_t window,const ClientAudioOptions& options) {
    options_=options;
    ApplyValues(options);
    return OpenDevice(window,options.quality);
}

namespace { //실제 옵션 재해석과 장치 없는 집중 검사가 같은 순서 몸체를 사용한다.
template<class F> const F& NeedAudioInterpret(const F& hook) { if (!hook) throw std::logic_error("음향 옵션의 실제 재해석 경계 미연결");return hook; } //미연결 장치를 성공으로 채우지 않는다.
}
// 원문4355df..435680: 옵션 전역→장치 열기/닫기→효과음/음악 음량→현재 곡의 순서다.
void ReinterpretClientAudioOptions(const ClientAudioOptions& options,const ClientAudioInterpretHooks& hooks) {
    NeedAudioInterpret(hooks.globals)(options);
    if (options.sound) NeedAudioInterpret(hooks.open)(options.quality);else NeedAudioInterpret(hooks.close)(); //이미 열린 경우의0 반환도 기존 OpenDevice/장치 몸체가 정한다.
    NeedAudioInterpret(hooks.effectVolume)(VolumeFromStep(options.soundVolumeStep));NeedAudioInterpret(hooks.musicVolume)(VolumeFromStep(options.musicVolumeStep));
    NeedAudioInterpret(hooks.selectMusic)(options.music); //장치 열기 실패의 자연 반환 뒤에도 현재 음악 옵션을 같은 선택기에 전달한다.
}

// 실제 장치의 성공/실패와 같은 음량 보류 상태를 원문의 재해석 순서로 연결한다.
void ClientAudio::Interpret(std::uintptr_t window,const ClientAudioOptions& options) {
    options_=options;ClientAudioInterpretHooks hooks;hooks.globals=[this](const auto& values) { ApplyOptionGlobals(values); };
    hooks.open=[this,window](auto quality) { static_cast<void>(OpenDevice(window,quality,false)); };hooks.close=[this] { CloseDevice(); };
    hooks.effectVolume=[this](auto volume) { player_.SetMasterVolume(volume); };hooks.musicVolume=[this](auto volume) { music_.SetVolume(volume); };
    hooks.selectMusic=[this](auto enabled) { const std::string current(selected_.Current());if (!current.empty()) selection_.Select(current.c_str(),enabled ? 1 : 0); };
    ReinterpretClientAudioOptions(options,hooks);
}

// 음악 스레드를 합류한 뒤 장치를 닫는다.
void ClientAudio::Shutdown() {
    CloseDevice();
}
// 현재 장치 수명과 별개인 원본 소리 옵션을 영상 종료의 재초기화 관문에 제공한다.
bool ClientAudio::SoundEnabled() const { return state_.enabled; }

// 같은 실제 음악 준비/채널/잠금 부모로 기본 채널만 정지한다.
void ClientAudio::StopMusic() { music_.Stop(); }

// 원본 메인 루프 3단계. 초기화·옵션과 무관하게 실제 버퍼 상태로 센다.
void ClientAudio::CountPlaying() {
    player_.Recount();
}

// 장면 음악 감독의 프레임 확인이다.
void ClientAudio::SceneFrame() {
    sceneMusic_.Frame();
}

// 독립/10.72의 명시 battle을 보존해 쓰고 감독의 Start를 부른다. 실제 현재 조회가 연결되면 그 값을 조건에 사용한다.
void ClientAudio::StartScene(bool battle) {
    scene_.battle=battle ? 1U : 0U;
    sceneMusic_.Start();
}

// 실제 owner가 준비된 Client만 현재 조회를 설치한다. 장치 수명과 구별하며 빈 함수는 명시 fallback을 복구한다.
void ClientAudio::BindCurrentBattle(std::function<std::uint32_t()> reader) { scene_.currentBattle=std::move(reader); }

// 네 조회는 곡 기한이 지났을 때만 불린다. 연결만으로 곡·시각·난수를 바꾸지 않는다.
void ClientAudio::BindCurrentWorld(std::function<std::uint32_t()> playersReady,std::function<std::uint32_t()> localPlayer,std::function<bool(std::uint32_t)> sacrificing,std::function<bool()> waitingRoom) {
    scene_.currentPlayersReady=std::move(playersReady);scene_.currentLocalPlayer=std::move(localPlayer);scene_.currentSacrificing=std::move(sacrificing);scene_.currentWaitingRoom=std::move(waitingRoom);
}

// 음악 판단과 같은 현재 원문 소비자를 진단에서도 읽고 과거 StartScene 인자를 현재값으로 보고하지 않는다.
std::uint32_t ClientAudio::CurrentBattle() const { return sceneMusic_.CurrentBattle(); }

// 감독의 곡 요청을 그대로 전달한다.
void ClientAudio::RequestMusic(std::string_view name) {
    sceneMusic_.Request(name);
}
// 감독의 다음 곡/날씨 적용을 그대로 전달한다. 소리 옵션이 꺼져도 날씨는 진행한다.
void ClientAudio::NextSceneMusic() { sceneMusic_.Next(); }
// 팔레트 검색 결과만 갱신한다. 현재 tint의 변경 시점은 SceneMusic이 맡는다.
void ClientAudio::SetSceneTints(std::array<std::uint32_t,4> tints) { scene_.tints=tints; }

// 음악 제어가 효과음 음량 예약까지 함께 맡는다.
void ClientAudio::PushMute() { music_.PushMute(); }

// 마지막 해제에서 예약한 두 음량을 되돌린다.
void ClientAudio::PopMute() { music_.PopMute(); }

// 월드가 효과음을 낼 때 쓰는 재생 계층이다.
SoundPlayer& ClientAudio::Sounds() { return player_; }

// 효과음 이름 표다.
SoundList& ClientAudio::Names() { return list_; }

// 독립 검사/10.72의 명시값만 바꾼다. 실제 Client의 현재 전역 조회가 연결돼 있으면 그 값을 덮지 않는다.
void ClientAudio::SetView(SoundView view) { state_.view=view; }

// 위치 재생과 진단이 같은 현재 공용 전역을 읽게 연결하며 조회 자체로 장치/카메라를 초기화하지 않는다.
void ClientAudio::BindCurrentView(std::function<SoundView()> reader) { state_.currentView=std::move(reader); }

// 장치 수명과 독립적으로 원문 소비 위치의 현재 화면을 읽는다. docs/exe/cpp-sound-current-view-20261101.md를 따른다.
SoundView ClientAudio::View() const { return player_.CurrentView(); }

// 장면 음악의 읽기 전용 상태다.
const SceneMusicState& ClientAudio::Scene() const { return scene_; }
// Native State와 로그인 Timer가 원래 장면 음악이 읽던 같은 결과 DWORD를 직접 사용한다.
std::uint32_t& ClientAudio::ResultState() { return scene_.resultState; }
// 읽기 전용 조회도 같은 필드 주소를 유지하며 상태를 초기화하지 않는다.
const std::uint32_t& ClientAudio::ResultState() const { return scene_.resultState; }

// 같은 double의 객체 표현8BYTE만 복사해 -0/NaN payload도 부동소수 산술이나 다른 기한 변경 없이 보존한다.
void ClientAudio::WriteSongEndBits(std::uint64_t bits) noexcept { std::memcpy(&scene_.songEnd,&bits,sizeof(bits)); }

// 장치 초기화가 끝났는지다.
bool ClientAudio::DeviceReady() const { return state_.initialized; }

// 원본 순서: 004aa600(장치) → 004a9520(천둥 효과음 적재) → 004aadd0(음악 스레드). 음악 스레드를 못 만들면 장치를 닫고 소리를 끈다.
bool ClientAudio::OpenDevice(std::uintptr_t window,int quality,bool preload) {
    if (!device_.Initialize(window,quality)) return false;
    if (preload) player_.Preload(kPreloadedSound); //4355f1의 옵션 재열기는 WinMain의 별도 천둥 preload를 반복하지 않는다.
    try {
        runtime_.Initialize();
    } catch (const std::exception&) {
        // 스레드/이벤트를 만들지 못했다: 반쯤 열린 상태를 남기지 않는다.
        device_.Shutdown();
        state_.enabled=false;
        return false;
    }
    runtimeRunning_=true;
    return true;
}

// 음악 스레드가 닫힌 버퍼를 건드리지 않도록 스레드를 먼저 합류한다(원본 004a8ef0에는 없는 순서 보장).
void ClientAudio::CloseDevice() {
    if (runtimeRunning_) {
        runtime_.Shutdown();
        runtimeRunning_=false;
    }
    device_.Shutdown();
}

// 소리 전역과 음량을 옵션으로 채운다. 음량 두 호출은 초기화 여부와 무관하게 부른다(원본 00435631·0043566a).
void ClientAudio::ApplyValues(const ClientAudioOptions& options) {
    ApplyOptionGlobals(options);player_.SetMasterVolume(VolumeFromStep(options.soundVolumeStep));music_.SetVolume(VolumeFromStep(options.musicVolumeStep));
}
// 초기 Initialize는 기존 순서를 유지하며 옵션 재해석만 장치 뒤 음량 경계를 사용한다.
void ClientAudio::ApplyOptionGlobals(const ClientAudioOptions& options) {
    state_.enabled=options.sound;
    state_.swapSpeakers=options.swapSpeakers;
    state_.maxPlaying=options.maxSimulSounds;
    selected_.enabled=options.music ? 1 : 0;
}

// 줄마다 `이름\t값`. 장치에서 읽는 값은 장치가 열려 있고 음악 버퍼가 있을 때만 적는다.
std::string ClientAudio::Describe() {
    std::ostringstream out;
    // 한 줄을 적는 도우미다.
    const auto line=[&out](const char* name,const auto& value) { out<<name<<'\t'<<value<<'\n'; };
    line("deviceReady",state_.initialized ? 1 : 0);
    line("soundEnabled",state_.enabled ? 1 : 0);
    line("musicOption",selected_.enabled);
    line("musicRuntime",state_.musicInitialized ? 1 : 0);
    line("masterVolume",state_.masterVolume);
    line("musicVolume",state_.musicVolume);
    line("maxPlaying",state_.maxPlaying);
    // 공유 음소거 깊이와, 음소거 중 요청된 최신 음량(해제될 때 적용된다)이다.
    line("muteDepth",state_.volumeHoldDepth);
    line("pendingMasterVolume",state_.pendingMasterVolume);
    line("pendingMusicVolume",state_.pendingMusicVolume);
    line("playingEffects",state_.playing);
    // 지금까지 효과음을 재생한 횟수(다음 재생 일련번호)다. 천둥 곡이 시작되면 천둥 효과음 때문에 0보다 커진다.
    line("soundSerial",state_.serial);
    // 실제 위치 재생과 같은 현재 조회를 한 번 받아 한 보고의 여섯 필드를 함께 기록한다.
    const auto view=View();
    line("soundCameraX",view.cameraX);
    line("soundCameraY",view.cameraY);
    line("soundLeft",view.left);
    line("soundTop",view.top);
    line("soundRight",view.right);
    line("soundBottom",view.bottom);
    line("musicName",std::string(selected_.Current()));
    line("musicActive",primary_.Active() ? 1 : 0);
    line("musicDuration",MusicChannelDuration(primaryState_));
    // 파일에서 읽어 링 버퍼에 채운 위치와 데이터 전체 길이(바이트)다. 시간이 지나며 읽은 위치가 버퍼 크기를 넘어 전진하면 장치 커서가 소비한 만큼 스레드가 다시 채웠다는 뜻이다.
    line("musicReadOffset",primaryState_.Field(MusicField::ReadOffset));
    line("musicDataLength",primaryState_.Field(MusicField::Length));
    line("sceneIndex",scene_.index);
    line("sceneBattle",CurrentBattle()); // 현재00594fbc와 명시 fallback을 음악 감독과 같은 경계에서 구별한다.
    line("sceneTint",scene_.tint);
    line("scenePaletteDirty",scene_.paletteDirty);
    // 원소별 검색 색은 현재 색과 따로 기록한다(팔레트 로드 전의 tint를 유지하는 원본 순서 확인).
    for (std::size_t i=0;i<scene_.tints.size();++i) line(("sceneTint"+std::to_string(i)).c_str(),scene_.tints[i]);
    line("songEnd",scene_.songEnd);
    const auto token=primaryState_.Field(MusicField::Buffer);
    if (state_.initialized && token!=0) {
        const auto buffers=device_.MusicBuffers();
        std::uint32_t status=0,play=0,write=0;
        // 음악 버퍼의 실제 장치 상태: 비트 1 재생 중, 4 반복 재생. 재생 커서가 시간에 따라 전진하면 장치가 소리를 내고 있다.
        if (buffers.status(token,status)>=0) line("musicBufferStatus",status);
        if (buffers.cursor(token,play,write)>=0) { line("musicPlayCursor",play);line("musicWriteCursor",write); }
    }
    line("workerFailed",runtime_.WorkerFailure() ? 1 : 0);
    return out.str();
}
}
