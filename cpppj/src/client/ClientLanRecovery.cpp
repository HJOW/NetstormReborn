// 검증한976B/원문을 Native 복구 전에 확정하고 설치 설정에는 쓰지 않는다.
#include "client/ClientLanRecovery.h"
#include "client/ClientMain.h"
#include "client/ClientTimeSource.h" // 고정 시각 검사는 기존 MOD 강제 비활성 정책을 공유한다.
#include "client/SavedStateFileRead.h"
#include "platform/ErrorLog.h"
#include <stdexcept>

namespace netstorm::client { // 실제 World/소켓을 만들지 않는 Client 연결 장치다.
ClientLanRecovery::ClientLanRecovery(Client& client,Loader loader):client_(client),loader_(std::move(loader)){
    if(client.UserData()&&client.Edition()==o::OriginalEdition::Patch1078)store_=std::make_shared<LanRecoveryStore>(client.UserSavedStateFile());
} // 생성만으로 파일/검증기/JS를 실행하지 않는다.
std::shared_ptr<LanRecoverySession> ClientLanRecovery::NewSession(){if(disposed_)throw std::logic_error("Disposed Client LAN recovery");return store_?store_->NewSession():nullptr;} // 빈 결과는 기존 Native 파일 factory를 선택한다.
// 단일 읽기의 검증 사본만 caller에 공개한다.
std::int32_t ClientLanRecovery::ReadSaved(const std::shared_ptr<modding::ModLanBattle>& expected,std::uint32_t expectedBattleId,std::shared_ptr<const LanBattleRoutes> expectedRoutes,SavedStateReadPurpose purpose){
    prepared_.reset();rejected_=reported_=false;failure_.clear();kind_=LanRecoveryReadKind::Absent;if(disposed_){Reject("recoveryDisposed");return 0;}
    try{
        if(!store_){kind_=LanRecoveryReadKind::Legacy;return ReadClientSavedState(client_,purpose);}const auto record=store_->Read();kind_=record.kind;
        if(kind_==LanRecoveryReadKind::Blocked){Reject(record.error);return 0;}
        const bool lan=kind_==LanRecoveryReadKind::LanEmpty||kind_==LanRecoveryReadKind::LanMods;
        if((expected||expectedBattleId)&&!lan){Reject("missingLanCheckpoint");return 0;}
        if(lan){
            if(kind_==LanRecoveryReadKind::LanMods&&(client_.ModsForcedOff()||FixedClientTimeEnabled())){Reject("modRecoveryForcedOff");return 0;}
            modding::ClientModSources sources;if(kind_==LanRecoveryReadKind::LanMods){if(!loader_)throw std::runtime_error("Missing trusted recovery loader");sources=loader_();}
            auto restored=DecodeLanRecoveryCapsule(record.capsule,sources.validation,sources.runtime);
            if(expectedBattleId){
                if(restored.battleId!=expectedBattleId||bool(expected)!=!restored.frozen->packages.empty()||!expectedRoutes||expectedRoutes->Entries().size()!=restored.routes->Entries().size())throw std::runtime_error("Current LAN battle/checkpoint mismatch");
                for(const auto& route:expectedRoutes->Entries())if(restored.routes->Find(route.subscriber)!=route.port)throw std::runtime_error("Current LAN routes/checkpoint mismatch"); // 같은 전투의 실제 고정 subscriber/포트를 빠짐없이 대조한다.
            }
            if(expected){if(expected->BattleId()!=restored.battleId||expected->Frozen()->config.sha256!=restored.frozen->config.sha256||!expected->Seed()||*expected->Seed()!=restored.seed)throw std::runtime_error("Current MOD battle/checkpoint mismatch");restored.faultedIds.insert(expected->Faulted().begin(),expected->Faulted().end());} // 같은 프로세스의 새 로컬 오류는 이전 checkpoint로 해제하지 않는다.
            prepared_=std::move(restored);
        }
        if(kind_==LanRecoveryReadKind::Absent)return 0;if(kind_==LanRecoveryReadKind::Legacy)return ReadClientSavedState(client_,purpose);return ReadClientSavedStateImage(client_,record.nativeImage,purpose);
    }catch(const std::exception& error){Reject(error.what());return 0;}
    catch(...){Reject("Unknown recovery read failure");return 0;}
}
std::int32_t ClientLanRecovery::InspectSaved(){return ReadSaved({},0,{},SavedStateReadPurpose::Inspect);} // 실제 재접속은 기존 ReadSaved 기본 Apply로 다시 검증·반영한다.
const std::optional<LanRecoveryCapsule>& ClientLanRecovery::Prepared()const{return prepared_;} // 검증 값의 수명은 다음 읽기/반납까지다.
bool ClientLanRecovery::Rejected()const{return rejected_;} // Native 반환값으로 차단을 추정하지 않는다.
bool ClientLanRecovery::Absent()const{return kind_==LanRecoveryReadKind::Absent;} // 파일 부재와 원래 저장 벽시각0을 구별한다.
void ClientLanRecovery::Reject(std::string reason){prepared_.reset();kind_=LanRecoveryReadKind::Blocked;rejected_=true;reported_=false;failure_=std::move(reason);platform::ErrorLog::Record(platform::LogLevel::kError,"MOD recovery",failure_);} // 상세는 로그/개발 보고에만 남긴다.
void ClientLanRecovery::ClearPrepared(){prepared_.reset();} // 저장소/다음 설치 설정을 변경하지 않는다.
std::optional<std::string> ClientLanRecovery::TakeFailure(){if(disposed_||!rejected_||reported_)return {};reported_=true;return failure_;} // 중복 창을 만들지 않는다.
platform::Json ClientLanRecovery::Diagnostics()const{using platform::Json;return Json::MakeObject().Set("kind",static_cast<std::uint32_t>(kind_)).Set("rejected",rejected_).Set("disposed",disposed_).Set("prepared",prepared_.has_value()).Set("failure",failure_).Set("saveFailure",store_?store_->LastFailure():"");} // 순수 메모리 조회다.
void ClientLanRecovery::Dispose(){if(disposed_)return;disposed_=true;prepared_.reset();if(store_)store_->Dispose();} // 이후 lease도 Native open 전 거절된다.
// 현재 제품의 실제 언어 번호(한국어7/일본어5/프랑스어2/독일어3/스페인어4)를 사용한다.
std::string LanRecoveryFailureBody(std::uint32_t language){switch(language){
    case 7:return "저장된 전투 구성으로 복구할 수 없습니다. 로그에서 원인을 확인해 주세요.";
    case 2:return "Impossible de reprendre cette bataille avec sa configuration enregistrée. Consultez le journal.";
    case 3:return "Diese Schlacht kann mit der gespeicherten Konfiguration nicht fortgesetzt werden. Siehe Protokoll.";
    case 4:return "No se puede reanudar esta batalla con la configuración guardada. Consulta el registro.";
    case 5:return "保存された構成で戦闘を再開できません。ログで原因を確認してください。";
    default:return "This battle cannot be resumed with its saved configuration. Check the log for details.";
}} // 바이트/프로토콜 상세를 일반 UI에 넣지 않는다.
} // namespace netstorm::client
