// 요청→수락→확인을 마치기 전에는 원본 로그인/type1을 진행하지 않는다.
#include "client/ModLanAdmission.h"
#include <algorithm>
#include <array>
#include <stdexcept>
#include <utility>

namespace netstorm::client::modding { // 원본 registry와 분리된 제어 바이트다.
namespace { // 고정 폭/제한된 문자열만 다룬다.
using namespace platform::modding; // 공통 구성 검증과 원인 값이다.
constexpr std::array<std::uint8_t,8> kMagic{0xff,0xfe,'N','S','M','L',1,0}; // Native 타입0xfe는 원본 최대0x89 밖이므로 기존 프레임과 모호하지 않다.
constexpr std::uint32_t kHello=1,kWelcome=2,kConfirm=3,kReject=4; // 제어 채널의 phase 번호이며 Native 타입 번호가 아니다.
constexpr std::size_t kHeader=16,kMaxPayload=kModLanMaxConfigBytes+12; // 헤더16B와 offer의 정수12B를 포함한 상한이다.
// 작은 정수를 항상 little endian으로 쓴다.
void Put(std::vector<std::uint8_t>& bytes,std::uint32_t value){for(unsigned shift=0;shift<32;shift+=8)bytes.push_back(static_cast<std::uint8_t>(value>>shift));} // 네 바이트만 추가한다.
// 길이가 이미 확인된 정수만 읽는다.
std::uint32_t Get(std::span<const std::uint8_t> bytes,std::size_t at){if(at>bytes.size()||bytes.size()-at<4)throw std::invalid_argument("Truncated MOD admission field");std::uint32_t result=0;for(unsigned n=0;n<4;++n)result|=std::uint32_t(bytes[at+n])<<(n*8);return result;} // 호스트 정렬/포인터 캐스트를 사용하지 않는다.
// 오류 id/코드는 ASCII 한도를 지키고 UI 명령 기호를 포함하지 않는다.
bool Safe(std::string_view text,std::size_t limit){return text.size()<=limit&&std::all_of(text.begin(),text.end(),[](char c){return (c>='a'&&c<='z')||(c>='A'&&c<='Z')||(c>='0'&&c<='9')||c=='.'||c=='-';});}
// 원인 코드는 상대의 임의 문장이 될 수 없다.
bool Code(std::string_view value){constexpr std::array<std::string_view,9> codes{"modListMismatch","modVersionMismatch","modContentMismatch","modRuntimeMismatch","modBattleMismatch","modSeedMismatch","modProtocolRequired","modInvalidAdmission","modAdmissionTimeout"};return std::find(codes.begin(),codes.end(),value)!=codes.end();} // 지원한 코드만 표시한다.
// 길이 접두어 문자열은 거부 응답에서만 사용한다.
void Text(std::vector<std::uint8_t>& bytes,std::string_view value){Put(bytes,static_cast<std::uint32_t>(value.size()));bytes.insert(bytes.end(),value.begin(),value.end());}
// 선언 바이트와 전투/seed/비교 flags를 결합한다.
std::vector<std::uint8_t> Offer(const ModLanOffer& value,std::uint32_t flags){std::vector<std::uint8_t> bytes;Put(bytes,value.battleId);Put(bytes,value.seed);Put(bytes,flags);const auto config=EncodeModLanConfig(value.config);bytes.insert(bytes.end(),config.begin(),config.end());return bytes;}
// 구성 decoder의 전체 제한/해시 검사를 재사용한다.
ModLanOffer ReadOffer(std::span<const std::uint8_t> bytes){if(bytes.size()<12)throw std::invalid_argument("Truncated MOD offer");return {DecodeModLanConfig(bytes.subspan(12)),Get(bytes,0),Get(bytes,4)};}
// 확인은 프로필 digest와 합의한 전투/seed를 그대로 되돌려준다.
std::vector<std::uint8_t> Confirmation(const ModLanOffer& value){std::vector<std::uint8_t> bytes;for(std::size_t at=0;at<64;at+=2)bytes.push_back(static_cast<std::uint8_t>(std::stoul(value.config.sha256.substr(at,2),nullptr,16)));Put(bytes,value.battleId);Put(bytes,value.seed);return bytes;} // 앞 단계에서 검증한64자리만 변환한다.
} // namespace

ModLanAdmission::ModLanAdmission(bool incoming,ModLanOffer local,ModLanAdmissionRules rules,std::uint64_t started):incoming_(incoming),local_(std::move(local)),accepted_(local_),rules_(rules),started_(started),phase_(incoming?Phase::Probe:Phase::SendHello){
    static_cast<void>(EncodeModLanConfig(local_.config));
    if(!incoming_){if(local_.config.packages.empty()&&!rules_.sendEmptyProfile){phase_=Phase::Ready;return;}const auto payload=Offer(local_,(rules_.verifySeed?1U:0U)|(rules_.verifyBattle?2U:0U));Frame(kHello,payload,Phase::SendHello);}
}
std::span<const std::uint8_t> ModLanAdmission::Outgoing()const{return std::span<const std::uint8_t>(output_).subspan(sent_);}
void ModLanAdmission::Frame(std::uint32_t kind,std::span<const std::uint8_t> payload,Phase sending){if(payload.size()>kMaxPayload)throw std::length_error("MOD admission payload limit");output_.assign(kMagic.begin(),kMagic.end());Put(output_,kind);Put(output_,static_cast<std::uint32_t>(payload.size()));output_.insert(output_.end(),payload.begin(),payload.end());sent_=0;input_.clear();phase_=sending;}
void ModLanAdmission::Sent(std::size_t count){if(!count||count>Outgoing().size())throw std::invalid_argument("Invalid MOD admission send count");sent_+=count;if(sent_!=output_.size())return;output_.clear();sent_=0;if(phase_==Phase::SendHello)phase_=Phase::Welcome;else if(phase_==Phase::SendWelcome)phase_=Phase::Confirm;else if(phase_==Phase::SendConfirm)phase_=Phase::Ready;else if(phase_==Phase::Rejecting)phase_=Phase::Failed;else throw std::logic_error("Unexpected MOD admission send phase");}
std::size_t ModLanAdmission::Wanted()const{
    if(!Outgoing().empty()||Ready()||Failed())return 0;if(phase_==Phase::Probe)return 2-input_.size();if(input_.size()<kHeader)return kHeader-input_.size();const auto size=Get(input_,12);if(size>kMaxPayload)throw std::logic_error("Unchecked MOD admission length");return kHeader+size-input_.size();
}
void ModLanAdmission::Received(std::span<const std::uint8_t> bytes){if(bytes.empty()||bytes.size()>Wanted())throw std::invalid_argument("Invalid MOD admission receive count");input_.insert(input_.end(),bytes.begin(),bytes.end());
    if(phase_==Phase::Probe&&input_.size()==2){if(input_[0]!=kMagic[0]||input_[1]!=kMagic[1]){if(local_.config.packages.empty()){native_=std::move(input_);phase_=Phase::Ready;}else Reject("modProtocolRequired");return;}phase_=Phase::Hello;}
    if(input_.size()<kHeader||Ready()||Failed())return;
    if(!std::equal(kMagic.begin(),kMagic.end(),input_.begin())||Get(input_,12)>kMaxPayload){Reject("modInvalidAdmission");return;}
    if(input_.size()==kHeader+Get(input_,12)){try{Process();}catch(const std::invalid_argument&){Reject("modInvalidAdmission");}catch(const std::length_error&){Reject("modInvalidAdmission");}}
}
void ModLanAdmission::Reject(std::string code,std::string id){failure_={std::move(code),std::move(id)};if(incoming_){std::vector<std::uint8_t> payload;Text(payload,failure_.code);Text(payload,failure_.id);Frame(kReject,payload,Phase::Rejecting);}else{input_.clear();output_.clear();sent_=0;phase_=Phase::Failed;}}
void ModLanAdmission::Process(){const auto kind=Get(input_,8);const auto payload=std::span<const std::uint8_t>(input_).subspan(kHeader);
    if(kind==kReject&&phase_==Phase::Welcome){const auto codeSize=Get(payload,0);if(codeSize>32||payload.size()<4+codeSize+4)throw std::invalid_argument("Invalid MOD refusal");const std::string code(payload.begin()+4,payload.begin()+4+codeSize);const auto idSize=Get(payload,4+codeSize);if(idSize>64||payload.size()!=8+codeSize+idSize)throw std::invalid_argument("Invalid MOD refusal id");const std::string id(payload.begin()+8+codeSize,payload.end());if(!Code(code)||!Safe(id,64))throw std::invalid_argument("Unknown MOD refusal");Reject(code,id);return;}
    if(phase_==Phase::Hello&&kind==kHello){auto remote=ReadOffer(payload);const auto flags=Get(payload,8);if(flags&~3U)throw std::invalid_argument("Invalid MOD offer flags");const auto mismatch=CompareModLanConfig(local_.config,remote.config);if(!mismatch.code.empty()){Reject(mismatch.code,mismatch.id);return;}if((rules_.verifyBattle||(flags&2U))&&remote.battleId!=local_.battleId){Reject("modBattleMismatch");return;}if((rules_.verifySeed||(flags&1U))&&remote.seed!=local_.seed){Reject("modSeedMismatch");return;}accepted_=local_;const auto reply=Offer(accepted_,0);Frame(kWelcome,reply,Phase::SendWelcome);return;}
    if(phase_==Phase::Welcome&&kind==kWelcome){auto remote=ReadOffer(payload);if(Get(payload,8))throw std::invalid_argument("Invalid MOD welcome flags");const auto mismatch=CompareModLanConfig(local_.config,remote.config);if(!mismatch.code.empty()){Reject(mismatch.code,mismatch.id);return;}if(rules_.verifyBattle&&remote.battleId!=local_.battleId){Reject("modBattleMismatch");return;}if(rules_.verifySeed&&remote.seed!=local_.seed){Reject("modSeedMismatch");return;}accepted_=std::move(remote);const auto confirm=Confirmation(accepted_);Frame(kConfirm,confirm,Phase::SendConfirm);return;}
    if(phase_==Phase::Confirm&&kind==kConfirm){if(payload.size()!=40||Confirmation(accepted_)!=std::vector<std::uint8_t>(payload.begin(),payload.end()))throw std::invalid_argument("Invalid MOD confirmation");input_.clear();phase_=Phase::Ready;return;}
    throw std::invalid_argument("Unexpected MOD admission frame");
}
void ModLanAdmission::Tick(std::uint64_t now){if(!Ready()&&!Failed()&&now-started_>=kModAdmissionTimeout){failure_={"modAdmissionTimeout",""};input_.clear();output_.clear();sent_=0;phase_=Phase::Failed;}}
bool ModLanAdmission::Ready()const{return phase_==Phase::Ready;}
bool ModLanAdmission::Failed()const{return phase_==Phase::Failed;}
const platform::modding::ModLanMismatch& ModLanAdmission::Failure()const{return failure_;}
const ModLanOffer& ModLanAdmission::Accepted()const{if(!Ready())throw std::logic_error("MOD admission is pending");return accepted_;}
std::vector<std::uint8_t> ModLanAdmission::TakeNativePrefix(){if(!Ready())throw std::logic_error("MOD admission is pending");return std::exchange(native_,{});}
} // namespace netstorm::client::modding
