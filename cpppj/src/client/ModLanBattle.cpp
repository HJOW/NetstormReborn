// 전투 seed는 MOD에만 전달하며 Native RNG를 읽거나 쓰는 장치는 받지 않는다.
#include "client/ModLanBattle.h"
#include "platform/ErrorLog.h"
#include <algorithm>
#include <stdexcept>
#include <utility>

namespace netstorm::client::modding { // 네트워크/VM callbacks는 약한 전투 owner만 보유한다.
// 검증된 고정 사본과 복구 seed가 빠진 요청을 소켓 생성 전에 거부한다.
ModLanBattle::ModLanBattle(std::shared_ptr<const ModLanSnapshot> frozen,std::uint32_t battleId,bool host,std::optional<std::uint32_t> seed,bool recovery)
    :frozen_(std::move(frozen)),battleId_(battleId),host_(host),recovery_(recovery),seed_(seed){
    if(!frozen_||(recovery_&&!seed_))throw std::invalid_argument("Missing frozen LAN MOD context/seed");
    const auto actual=platform::modding::MakeModLanConfig(frozen_->packages,frozen_->sources);
    if(actual.sha256!=frozen_->config.sha256)throw std::invalid_argument("Changed frozen LAN MOD sources");
}
// 각 노드가 역할/현재 seed를 한 번 읽고 기존 부분 합의 상태는 그대로 보관한다.
std::shared_ptr<const ModLanAdmissionPolicy> ModLanBattle::Policy(){
    if(disposed_)throw std::logic_error("Disposed LAN MOD context");if(frozen_->packages.empty())return {};
    auto policy=std::make_shared<ModLanAdmissionPolicy>();const auto weak=weak_from_this();if(weak.expired())throw std::logic_error("LAN MOD context needs shared ownership");
    policy->offer=[weak](bool incoming)->std::optional<ModLanOffer>{if(const auto battle=weak.lock())return battle->Offer(incoming);return {};};
    policy->rulesFor=[weak](bool incoming){if(const auto battle=weak.lock())return battle->Rules(incoming);return ModLanAdmissionRules{};};
    policy->accepted=[weak](bool,const auto& offer){const auto battle=weak.lock();if(!battle)throw std::logic_error("Expired LAN MOD context");battle->Accept(offer);};
    policy->rejected=[weak](bool incoming,auto code,auto id){if(const auto battle=weak.lock())battle->Reject(incoming,code,id);};return policy;
}
// client의 최초 송신만 미정 seed0을 제시하고 수신 연결은 host 합의를 기다린다.
std::optional<ModLanOffer> ModLanBattle::Offer(bool incoming)const{if(disposed_||!failure_.empty()||(!seed_&&(host_||incoming)))return {};return ModLanOffer{frozen_->config,battleId_,seed_.value_or(0)};}
// 수신자는 미정 seed의 새 참가자도 받지만 상대의 검증 flags는 codec이 함께 확인한다.
ModLanAdmissionRules ModLanBattle::Rules(bool incoming)const{return {true,recovery_||(!incoming&&seed_.has_value()),false};}
// 이미 정한 최초 seed의 재기록은 host/peer/복구 모두 허용하지 않는다.
void ModLanBattle::Accept(const ModLanOffer& offer){if(disposed_)throw std::logic_error("Disposed LAN MOD context");if(offer.battleId!=battleId_||offer.config.sha256!=frozen_->config.sha256||(seed_&&*seed_!=offer.seed))throw std::invalid_argument("Conflicting LAN MOD agreement");seed_=offer.seed;accepted_=true;}
// 서버의 개별 거부는 현재 정상 명단의 게임/VM을 종료하지 않는다.
void ModLanBattle::Reject(bool incoming,std::string_view code,std::string_view id){if(disposed_)return;const auto message=std::string(code)+(id.empty()?"":":"+std::string(id));platform::ErrorLog::Record(platform::LogLevel::kError,"MOD LAN admission",message);if(!incoming&&failure_.empty())failure_=message;}
// 원래 초기화의 난수 소비를 끝낸 외부 부모가 값만 넘긴다.
void ModLanBattle::FreezeHostSeed(std::uint32_t seed){if(disposed_||!host_||seed_)throw std::logic_error("LAN MOD host seed already frozen/unavailable");seed_=seed;}
std::optional<std::uint32_t> ModLanBattle::Seed()const{return seed_;} // 조회로 RNG를 진행하지 않는다.
bool ModLanBattle::Ready()const{return !disposed_&&failure_.empty()&&seed_.has_value()&&(!recovery_||accepted_);} // Native Ready를 합성하지 않는다.
std::uint32_t ModLanBattle::BattleId()const{return battleId_;} // 원본 슬롯을 재조회하지 않는다.
const std::shared_ptr<const ModLanSnapshot>& ModLanBattle::Frozen()const{return frozen_;} // 읽기 전용 고정 owner다.
// 관리자 저장/교체와 무관하게 같은 실행 원문의 오류를 먼저 남긴다.
void ModLanBattle::MarkFault(std::string_view id,std::string_view normalized){if(disposed_)return;const auto found=std::find_if(frozen_->packages.begin(),frozen_->packages.end(),[&](const auto& package){return package.package["manifest"]["id"].AsString()==id&&package.normalized==normalized;});if(found!=frozen_->packages.end()&&faulted_.insert(std::string(id)).second&&faultChanged_)try{faultChanged_();}catch(const std::exception& error){platform::ErrorLog::Record(platform::LogLevel::kError,"MOD recovery fault",error.what());}catch(...){platform::ErrorLog::Record(platform::LogLevel::kError,"MOD recovery fault","Unknown fault persistence callback error");}}
void ModLanBattle::OnFaultChanged(std::function<void()> callback){if(disposed_)throw std::logic_error("Disposed MOD battle fault observer");faultChanged_=std::move(callback);} // 구성/seed를 바꾸지 않고 새 로컬 오류만 통지한다.
const std::set<std::string>& ModLanBattle::Faulted()const{return faulted_;} // 최초 입장 구성 해시는 바꾸지 않는다.
// 오류 중지한 로컬 VM만 생략하고 다른 참가자의 선언은 바꾸지 않는다.
std::vector<platform::modding::ModPackageResult> ModLanBattle::SessionPackages()const{std::vector<platform::modding::ModPackageResult> packages;if(disposed_)return packages;for(const auto& package:frozen_->packages)if(!faulted_.contains(package.package["manifest"]["id"].AsString()))packages.push_back(package);return packages;} // 고정 ID 순서의 값 사본만 전달한다.
std::optional<std::string> ModLanBattle::TakeFailure(){if(reported_||failure_.empty()||disposed_)return {};reported_=true;return failure_;} // UI 중복 예약을 막는다.
// MCP의 반복 조회가 합의 준비/실행/게임 시각을 바꾸지 않게 한다.
platform::Json ModLanBattle::Diagnostics()const{using platform::Json;auto ids=Json::MakeArray();for(const auto& id:faulted_)ids.Push(id);return Json::MakeObject().Set("battleId",battleId_).Set("configSha256",frozen_->config.sha256).Set("seedKnown",seed_.has_value()).Set("seed",seed_?Json(*seed_):Json{}).Set("faultedIds",std::move(ids)).Set("ready",Ready()).Set("disposed",disposed_).Set("failure",failure_);} // 고정 원문에 있는 오류 ID만 순서대로 복사한다.
void ModLanBattle::Dispose(){disposed_=true;faultChanged_={};} // 이미 만든 약한 정책도 새 합의를 공개하지 못한다.
} // namespace netstorm::client::modding
