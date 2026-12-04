// 실제 C++ 입장 codec의 양방향 부분 wire/Ready/거부/원본 호환/시간 경계를 관측한다.
#include "client/ModLanAdmission.h"
#include "platform/Json.h"
#include <algorithm>
#include <array>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <iterator>
#include <stdexcept>
namespace { // 실제 codec에 명시 벡터만 공급하며 소켓/게임/guest는 호출하지 않는다.
using namespace netstorm::client::modding;using namespace netstorm::platform::modding; // 제품의 실제 제어/구성 형식이다.
using netstorm::platform::Json; // 벡터 파일의 원문 JSON이다.
Json vectors; // main이 한 번 읽은 독립 구성 입력이다.
// 고정 관측 BYTE를 소문자 hex로 표시한다.
std::string Hex(std::span<const std::uint8_t> bytes) { constexpr char digits[]="0123456789abcdef";std::string out;for(auto byte:bytes){out+=digits[byte>>4];out+=digits[byte&15];}return out; } // 각 BYTE를 두 문자로 보존한다.
// 짝수 hex 벡터만 실제 입력 배열로 옮긴다.
std::vector<std::uint8_t> Bytes(std::string_view hex) { std::vector<std::uint8_t> result;for(std::size_t at=0;at<hex.size();at+=2)result.push_back(static_cast<std::uint8_t>(std::stoul(std::string(hex.substr(at,2)),nullptr,16)));return result; } // 게임 프레임을 합성하지 않는다.
// 독립 정상 구성의 실제 decoder와 고정 전투/seed를 사용한다.
ModLanOffer Offer(bool empty=false) { return{DecodeModLanConfig(Bytes(vectors["cases"].Items()[empty?0:1]["wireHex"].AsString())),42,12345}; }
// 본문 하나를 바꾼 뒤 실제 CNG로 digest를 다시 확정한 유효 불일치 입력이다.
ModLanOffer Other(unsigned kind) { if(!kind)return Offer(true);auto offer=Offer();auto wire=EncodeModLanConfig(offer.config);const auto version=offer.config.packages[0].version;const auto target=kind==1?std::vector<std::uint8_t>(version.begin(),version.end()):Bytes(kind==2?offer.config.packages[0].sha256:offer.config.runtimeSha256);const auto found=std::search(wire.begin(),wire.end()-32,target.begin(),target.end());if(found==wire.end()-32)throw std::runtime_error("불일치 입력 필드 부재");if(kind==1)*found='2';else std::fill(found,found+32,0x11);const auto digest=Bytes(ModLanSha256({reinterpret_cast<const char*>(wire.data()),wire.size()-32}));std::copy(digest.begin(),digest.end(),wire.end()-32);offer.config=DecodeModLanConfig(wire);return offer; }
// 현재 미송신/수신 준비 범위만큼 실제 codec을 한 번 진행한다.
bool Transfer(ModLanAdmission& from,ModLanAdmission& to,std::size_t chunk,std::vector<std::uint8_t>& wire) { const auto out=from.Outgoing();const auto count=std::min({out.size(),to.Wanted(),chunk});if(!count)return false;const std::vector<std::uint8_t> bytes(out.begin(),out.begin()+count);wire.insert(wire.end(),bytes.begin(),bytes.end());from.Sent(count);to.Received(bytes);return true; }
// 양쪽 phase/고정 원인/합의 seed와 전체 실제 wire를 기록한다.
void Pair(std::string_view name,std::size_t chunk,ModLanOffer local,ModLanOffer host,ModLanAdmissionRules clientRules={},ModLanAdmissionRules serverRules={}) {
    ModLanAdmission client(false,std::move(local),clientRules,0),server(true,std::move(host),serverRules,0);std::vector<std::uint8_t> forward,backward;for(unsigned step=0;step<20000;++step){const auto a=Transfer(client,server,chunk,forward),b=Transfer(server,client,chunk,backward);if((client.Ready()&&server.Ready())||(client.Failed()&&server.Failed())||(!a&&!b))break;} // 원문 입출력 경계만 유한 반복한다.
    const auto seed=[](const ModLanAdmission& value){return value.Ready()?std::to_string(value.Accepted().seed):"-";};std::cout<<"pair\t"<<name<<'\t'<<chunk<<'\t'<<client.Ready()<<','<<client.Failed()<<','<<server.Ready()<<','<<server.Failed()<<','<<seed(client)<<','<<seed(server)<<'\t'<<client.Failure().code<<':'<<client.Failure().id<<'\t'<<server.Failure().code<<':'<<server.Failure().id<<'\t'<<Hex(forward)<<'\t'<<Hex(backward)<<'\n';
}
}
// 실제 라이브러리에 독립 입력15사례를 실행한다.
int main(int argc,char** argv) {
    if(argc!=2)throw std::runtime_error("저장소 경로 필요");std::ifstream file(std::filesystem::path(argv[1])/"shared/modding/lan-v1/conformance/config-vectors.json",std::ios::binary);const std::string raw{std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()};const auto parsed=Json::Parse(raw);if(!parsed)throw std::runtime_error("입장 벡터 부재");vectors=*parsed;
    for(const auto chunk:std::array<std::size_t,3>{1,3,65535}){auto local=Offer(),host=Offer();local.seed=1;host.seed=999;Pair("success"+std::to_string(chunk),chunk,local,host);} // 세 실제 분할 크기의 wire는 같아야 한다.
    for(unsigned kind=0;kind<4;++kind){ModLanAdmissionRules rules;rules.sendEmptyProfile=true;Pair("mismatch"+std::to_string(kind),1,Other(kind),Offer(),rules);} // 목록/버전/본문/실행 자료 순서다.
    auto local=Offer();++local.battleId;Pair("battle",3,local,Offer());local=Offer();++local.seed;ModLanAdmissionRules verify;verify.verifySeed=true;Pair("localSeed",3,local,Offer(),{},verify);Pair("remoteSeed",3,local,Offer(),verify,{});
    auto host=Offer();host.battleId=99;host.seed=7;ModLanAdmissionRules relaxed;relaxed.verifyBattle=false;Pair("relaxed",65535,Offer(),host,relaxed,relaxed);ModLanAdmissionRules extended;extended.sendEmptyProfile=true;Pair("emptyExtended",1,Offer(true),Offer(true),extended,{});
    const std::array<std::uint8_t,2> native{1,0x27};ModLanAdmission legacy(true,Offer(true),{},0);legacy.Received(native);const auto prefix=legacy.TakeNativePrefix();std::cout<<"legacyEmpty\t"<<legacy.Ready()<<'\t'<<Hex(prefix)<<'\t'<<legacy.TakeNativePrefix().size()<<'\n';ModLanAdmission active(true,Offer(),{},0);active.Received(native);const auto refusal=std::vector<std::uint8_t>(active.Outgoing().begin(),active.Outgoing().end());const auto before=active.Failed();active.Sent(refusal.size());std::cout<<"legacyActive\t"<<before<<','<<active.Failed()<<'\t'<<active.Failure().code<<'\t'<<Hex(refusal)<<'\n';
    ModLanAdmission timeout(false,Offer(),{},100);timeout.Tick(15099);const auto timeoutBefore=timeout.Failed();timeout.Tick(15100);std::cout<<"timeout\t"<<timeoutBefore<<','<<timeout.Failed()<<'\t'<<timeout.Failure().code<<'\t'<<timeout.Outgoing().size()<<','<<timeout.Wanted()<<'\n';
}
