// stdin의 같은 독립 BYTE 입력을 실제 CPP 주소/Root0Fh 본문에 전달한다.
#include "client/RootServerEndpoint.h"
#include "o/RawRootLoginReply.h"
#include <algorithm>
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <vector>
namespace { // 제품 결과를 계산하지 않고 public 효과/부분 쓰기만 관측한다.
// 관측 BYTE를 고정 소문자 hex로 쓴다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream out;for(auto byte:bytes)out<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return out.str(); } // 모든 실제 BYTE를 보존한다.
// 같은 C문자열의 좁은 BYTE를 그대로 hex로 쓴다.
std::string Hex(std::string_view value) { return Hex({reinterpret_cast<const std::uint8_t*>(value.data()),value.size()}); }
// 신뢰된 독립 입력 fixture의 hex를 실제 저장소로 바꾼다.
std::vector<std::uint8_t> Bytes(const std::string& value) { std::vector<std::uint8_t> out;for(std::size_t at=0;at<value.size();at+=2)out.push_back(static_cast<std::uint8_t>(std::stoul(value.substr(at,2),nullptr,16)));return out; } // 각 입력 쌍은 BYTE 하나다.
// 진단이 현재 필드를 바꿀 때도 실제 원문 observer가 후행 재조회한다.
void Put(std::vector<std::uint8_t>& bytes,std::size_t at,std::uint32_t value,std::size_t width=4) { for(std::size_t byte=0;byte<width;++byte)bytes.at(at+byte)=static_cast<std::uint8_t>(value>>(byte*8)); } // 지정 폭만 입력한다.
// 같은 공개 호출과 선택된 훅을 실행하고 실패 뒤 부분 상태도 보존한다.
void Run(const std::vector<std::string>& fields) {
    const auto& kind=fields.at(0);const auto& name=fields.at(1);auto bytes=Bytes(fields.at(2));const auto a=std::stoll(fields.at(3)),b=std::stoll(fields.at(4));bool failed=false;std::string trace;
    if(kind=="endpoint"){netstorm::client::RootServerEndpoint result;unsigned calls{};try{result=netstorm::client::ResolveRootServerEndpoint({reinterpret_cast<const char*>(bytes.data()),bytes.size()},static_cast<std::uint32_t>(a),[&]{++calls;return static_cast<std::int32_t>(b);});}catch(const std::exception&){failed=true;}std::cout<<"root\t"<<kind<<'\t'<<name<<'\t'<<failed<<'\t'<<Hex(result.host)<<'\t'<<result.port<<'\t'<<calls<<'\n';return;}
    if(kind=="record"){std::vector<char> endpoint(static_cast<std::size_t>(a),std::bit_cast<char>(std::uint8_t{0xaa})),title(static_cast<std::size_t>(b),std::bit_cast<char>(std::uint8_t{0xbb}));std::int32_t subscriber=123;try{netstorm::client::ReadRootServerRecord({reinterpret_cast<const char*>(bytes.data()),bytes.size()},endpoint,title,&subscriber);}catch(const std::exception&){failed=true;}std::cout<<"root\t"<<kind<<'\t'<<name<<'\t'<<failed<<'\t'<<Hex({reinterpret_cast<const std::uint8_t*>(endpoint.data()),endpoint.size()})<<'\t'<<Hex({reinterpret_cast<const std::uint8_t*>(title.data()),title.size()})<<'\t'<<subscriber<<'\n';return;}
    if(kind=="observe"){try{netstorm::o::ObserveRootLoginReply(bytes,static_cast<std::uint32_t>(a),[&](auto expression,auto line){trace+=std::string(expression)+":"+std::to_string(line)+";";if(name=="mutate"){if(line==0x3ac)Put(bytes,12,10);if(line==0x3ad)Put(bytes,10,2,1);if(line==0x3ae)Put(bytes,11,3,1);}});}catch(const std::exception&){failed=true;}std::cout<<"root\t"<<kind<<'\t'<<name<<'\t'<<failed<<'\t'<<Hex(bytes)<<'\t'<<(trace.empty()?"-":trace)<<'\n';return;}
    netstorm::o::LocalMissionStateBlock old{},phase{},immediate{},current{},next;next.fill(0xccccccccU);phase[0]=static_cast<std::uint32_t>(a);std::vector<std::uint8_t> zones(static_cast<std::size_t>(b),0xaa);std::uint32_t refresh=7;netstorm::o::RootLoginReplyHooks hooks;
    hooks.version=[&](auto major,auto minor){trace+="version:"+std::to_string(major)+":"+std::to_string(minor)+";";return name!="version-denied";};hooks.clearZones=[&]{trace+="clear;";std::fill(zones.begin(),zones.end(),std::uint8_t{});};hooks.checksum=[&](auto value){trace+="checksum:"+std::to_string(value)+";";};hooks.server=[&](auto value){trace+="server:"+Hex(std::string_view(value))+";";if(name=="server-failure")throw std::runtime_error("선택된 서버 장치 실패");};hooks.saveServers=[&]{trace+="save;";if(name=="save-failure")throw std::runtime_error("선택된 저장 장치 실패");};
    try{netstorm::o::ReceiveRootLoginReply(bytes,{{old,phase,immediate,current,next},zones,refresh},hooks);}catch(const std::exception&){failed=true;}std::cout<<"root\t"<<kind<<'\t'<<name<<'\t'<<failed<<'\t'<<trace<<'\t'<<next[0]<<','<<next[13]<<','<<next[20]<<','<<refresh<<'\t'<<Hex(zones)<<'\n';
}
}
// 콘솔 행만 읽고 GUI/게임/외부 네트워크를 실행하지 않는다.
int main() { try{std::string line;while(std::getline(std::cin,line)){if(line.empty())continue;std::vector<std::string> fields;std::size_t begin{};for(;;){const auto at=line.find('\t',begin);fields.push_back(line.substr(begin,at==line.npos?line.npos:at-begin));if(at==line.npos)break;begin=at+1;}Run(fields);}return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} } // 각 입력 행은 독립적인 실제 저장소다.
