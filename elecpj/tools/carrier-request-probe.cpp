// 실제 ConnectMotion이 저장한 세 송신 경계의 지연 설치·교체·해제를 창 없이 검사한다.
// 접근 지정자만 바꾼 검사 헤더를 사용하며 제품 본문과 실제 게임 결과는 대체하지 않는다.
#include "client/RawCampaignSession.cpp"
#include "client/ClientMain.h"
#include "client/ClientPlayerRuntime.h"
#include <iostream>
#include <iomanip>
#include <sstream>

namespace { // 각 사례가 실제 Client/Session과 명시 외부 송신 장치를 독립적으로 소유한다.
using namespace netstorm::client;
using namespace netstorm::o;

// 세 실제 모듈이 저장한 같은 형식의 송신 callable이다.
using Sender = std::function<void(std::int32_t,std::span<const std::uint8_t>)>;

// 정상 반환과 실제 예외를 구별하며 성공값을 주입하지 않는다.
bool Invoked(const Sender& send,std::span<const std::uint8_t> packet) {
    try { send(9,packet);return true; } catch (const std::exception&) { return false; }
}

// 신구 제품 본문에서 같은 현재 도착 권한을 읽는다. 옛 bool을 검사 쪽에서 보정하지 않는다.
template<class State> bool CurrentArrivalBoss(const State& state) {
    if constexpr (requires { state.Boss(); }) return state.Boss();
    else return state.boss;
}

// 같은 실제 일반 전투 생성/모듈 설치 후, Login이 바꾸는 현재 서비스만 명시 입력으로 교체한다.
bool Run(const std::filesystem::path& root,const GameAssets& assets,const BaseFileSystem& files,
    unsigned kind,bool initialSender,unsigned authorityOnly=0) {
    ClientOptions options;options.gameDirectory=root;options.noAudio=true;options.forceModsOff=true;
    Client client(std::move(options));InitializeClientPlayerRecords(client);
    const auto game=client.GameplayGlobals();game->world.editor=0;game->world.missionPost=false;
    const std::uint32_t meta=0;client.CoreDataGlobals()->Select(game->player,meta,1,1);
    auto surface=MakeRawSurfaceStorage(assets,game->Authority(),game->GameAux());
    surface->ownerMode={false,true,false};surface->links.battle=true;surface->links.mission=false;
    client.LocalStateGlobals()->State().current[0]=7;
    auto sp=std::make_shared<ClientSpGlobals>(client.RandomGlobals(),[]{return 1700000000;});sp->Store().Initialize();
    SoundList names(OriginalEdition::Patch1078);names.Initialize();
    auto request=std::make_shared<GeneralBattleStartRequest>();request->handle="LateSender";
    RawCampaignSessionServices s;s.installMode=CampaignInstallMode::GeneralBattle;s.adoptPreparedWorld=true;
    s.adoptInitializedPlayers=true;s.generalBattleStart=request;s.localLogin.emplace();
    s.missionFortFileSelect=[](auto)->MissionFortFileSelection { throw std::logic_error("송신 결선 검사에서 파일 선택 금지"); };
    s.gameplayGlobals=game;s.subscriberGlobals=client.SubscriberGlobals();s.playerRecords=client.PlayerRecords();
    s.coreDataGlobals=client.CoreDataGlobals();s.localStateGlobals=client.LocalStateGlobals();
    s.randomGlobals=client.RandomGlobals();s.spGlobals=sp;s.processKernel=&client.GetKernel();
    s.surfaceStorage=surface;s.templateStorage=std::make_shared<CampaignTemplateStorage>();
    s.soundNames=&names;s.fortBadges=client.FortBadges();s.fortTypeConversion=client.FortTypeConversion();
    s.missionOptions=std::make_shared<std::array<std::uint8_t,87>>();
    s.missionRestrictions=std::make_shared<std::array<std::uint32_t,256>>();
    s.unixSeconds=[]{return 1700000000;};s.sound.wallSeconds=[]{return 100.25;};
    s.production.allocationBytes=[](auto bytes){std::fill(bytes.begin(),bytes.end(),std::uint8_t{0xa5});};
    s.ai.allocationBytes=[](auto bytes){std::fill(bytes.begin(),bytes.end(),std::uint8_t{0xa6});};
    s.sound.playLoopAt=[](auto...)->SoundHandle{throw std::logic_error("미선택 반복 소리");};
    s.sound.playOnceAt=[](auto...)->SoundHandle{throw std::logic_error("미선택 위치 소리");};
    s.sound.play=[](auto...)->SoundHandle{throw std::logic_error("미선택 소리 재생");};
    s.sound.stop=[](SoundHandle){throw std::logic_error("미선택 소리 정지");};
    s.sound.isPlaying=[](SoundHandle)->std::uint32_t{throw std::logic_error("미선택 소리 조회");};
    // 송신 장치만 명시 외부 입력이다. Span/대상 보존과 호출 횟수를 실제 경계에서 관측한다.
    const std::array<std::uint8_t,7> packet{1,2,3,4,0xa5,0,0xff};
    unsigned a{},b{},c{};bool payload=true;
    const auto receiver=[&](unsigned& count) -> Sender {
        return [&,counter=&count](std::int32_t target,std::span<const std::uint8_t> bytes) {
            ++*counter;payload=payload && target==9 && bytes.size()==packet.size()
                && std::equal(bytes.begin(),bytes.end(),packet.begin());
        };
    };
    if (initialSender) s.carrierRequest=receiver(a);
    RawCampaignSession session(assets,files,{},"",std::move(s));auto& impl=*session.impl_;
    impl.ConnectBuilding();impl.ConnectMotion();
    if (authorityOnly==2) {
        const auto observe=[]<class Halt,class Priest>(const Halt& halt,const Priest& priest) { // 구제품에서도 실제 저장된 사본을 관측하며 기대값으로 보정하지 않는다.
            std::array<std::uint32_t,5> value{halt.battle,priest.loading,priest.suppressNeutralReturn,halt.carrierType,halt.nuggetCarrierType};
            if constexpr(requires { halt.Battle();priest.Loading();priest.SuppressNeutralReturn();halt.CarrierType();halt.NuggetCarrierType(); }) value={halt.Battle(),priest.Loading(),priest.SuppressNeutralReturn(),halt.CarrierType(),halt.NuggetCarrierType()};
            return value;
        };
        bool passed=true; // 실제 같은 owner를 생성 후 여러 차례 변경한다.
        // 같은 owner의 전투·로딩·미션 상태를 네 번 바꿔 가며 지연 설치가 현재 값을 읽는지 확인한다.
        for (unsigned index=0;index<4;++index) {
            surface->ownerMode.battle=(index&1)!=0;impl.objectState.loadingDepth=index==1 ? 0x80000000U:index==2 ? 1U:0U;game->world.missionPost=(index&1)==0;
            game->GameAux()->RainWalkerType()=0x80000000U+index;game->GameAux()->EmptyCarrierType()=0xffffffffU-index;
            const auto actual=observe(impl.motionState.halt,impl.motionState.priest);const std::array<std::uint32_t,5> expected{surface->ownerMode.battle,impl.objectState.loadingDepth!=0,game->world.missionPost,game->GameAux()->RainWalkerType(),game->GameAux()->EmptyCarrierType()};
            const bool equal=actual==expected;passed=passed && equal;std::cout<<"{\"modes\":["<<actual[0]<<','<<actual[1]<<','<<actual[2]<<','<<actual[3]<<','<<actual[4]<<"],\"passed\":"<<equal<<"}\n";
        }
        return passed;
    }
    if (authorityOnly) {
        auto& authority=*game->Authority();const auto saved=authority.boss; // 실제 Login과 같은 장기 권한의 주소다.
        std::array<bool,4> observed{},halt{},priest{},cleanup{};const std::array<bool,4> requested{false,true,false,true}; // 같은 실제 owner에 네 번의 권한 변화를 입력한다.
        for (std::size_t index=0;index<requested.size();++index) { // 생성자/ConnectMotion을 다시 호출하지 않고 네 상태를 읽는다.
            authority.boss=requested[index];observed[index]=CurrentArrivalBoss(impl.motionState.carrier);
            halt[index]=CurrentArrivalBoss(impl.motionState.halt);priest[index]=CurrentArrivalBoss(impl.motionState.priest);cleanup[index]=CurrentArrivalBoss(impl.motionState.cleanup);
        }
        authority.boss=saved;const bool passed=observed==requested && halt==requested && priest==requested && cleanup==requested;
        const auto values=[](const auto& value) { std::ostringstream out;out<<'['<<value[0]<<','<<value[1]<<','<<value[2]<<','<<value[3]<<']';return out.str(); }; // 실제 관측 배열만 JSON으로 쓴다.
        std::cout<<"{\"authority\":"<<values(observed)<<",\"halt\":"<<values(halt)<<",\"priest\":"<<values(priest)<<",\"cleanup\":"<<values(cleanup)<<",\"passed\":"<<passed<<"}\n";
        return passed;
    }
    const Sender& boundary=kind==0 ? impl.carrierMove->hooks_.send :
        kind==1 ? impl.carrierPickup->hooks_.send : impl.salvageCommand->hooks_.send;
    const auto random=client.RandomGlobals()->Game().State();const auto free=surface->pool.FreeCount();
    const std::vector<std::uint8_t> players(impl.players.begin(),impl.players.end());
    const bool first=Invoked(boundary,packet);
    impl.services.carrierRequest=receiver(b);const bool late=Invoked(boundary,packet);
    impl.services.carrierRequest=receiver(c);const bool swapped=Invoked(boundary,packet);
    impl.services.carrierRequest={};const bool removed=!Invoked(boundary,packet);
    const bool unchanged=random==client.RandomGlobals()->Game().State() && free==surface->pool.FreeCount()
        && std::equal(players.begin(),players.end(),impl.players.begin());
    const bool passed=first==initialSender && late && swapped && removed
        && a==unsigned(initialSender) && b==1 && c==1 && payload && unchanged;
    std::cout<<"{\"kind\":"<<kind<<",\"initial\":"<<initialSender<<",\"first\":"<<first
        <<",\"late\":"<<late<<",\"swapped\":"<<swapped<<",\"removed\":"<<removed
        <<",\"counts\":["<<a<<','<<b<<','<<c<<"],\"payload\":"<<payload
        <<",\"unchanged\":"<<unchanged<<",\"passed\":"<<passed<<"}\n";
    return passed;
}
}

// 실제 모듈의 여섯 독립 사례만 실행한다. Client::Run·창·소켓·게임 승패는 실행하지 않는다.
int main(int argc,char** argv) {
    try {
        if (argc!=2 && !(argc==3 && (std::string_view(argv[2])=="--authority" || std::string_view(argv[2])=="--modes"))) throw std::invalid_argument("읽기 전용 게임 자료 루트와 선택 --authority/--modes 필요");
        const std::filesystem::path root=argv[1];BaseFileSystem files(root);files.RegisterArchive(root/"netstorm.tarc");
        GameAssets assets(files,OriginalEdition::Patch1078);bool passed=true;
        if (argc==3) return Run(root,assets,files,0,false,std::string_view(argv[2])=="--modes" ? 2U:1U) ? 0:1;
        // 이동·내용물 요청·회수와 최초 송신 장치 유무를 각각 새 실제 Session에서 검사한다.
        for (unsigned kind=0;kind<3;++kind) for (const bool initial:{false,true}) passed=Run(root,assets,files,kind,initial) && passed;
        return passed ? 0 : 1;
    } catch (const std::exception& error) { std::cerr<<error.what()<<'\n';return 2; }
}
