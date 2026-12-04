// 실제 CNG/ModLanConfig를 공통 독립 벡터에 실행하며 guest/게임/소켓은 열지 않는다.
#include "platform/ModLanConfig.h"
#include "platform/Json.h"
#include <filesystem>
#include <fstream>
#include <iostream>
#include <iterator>
#include <stdexcept>
namespace { // 명시 저장소 자산만 읽는다.
using namespace netstorm::platform;using namespace netstorm::platform::modding; // 실제 제품 구성/JSON 형식이다.
// 고정 파일을 BYTE 그대로 읽는다.
std::string Read(const std::filesystem::path& path) { std::ifstream file(path,std::ios::binary);if(!file)throw std::runtime_error("구성 관측 입력 부재");return{std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()}; }
// 실제 BYTE를 고정 소문자 hex로 기록한다.
std::string Hex(std::span<const std::uint8_t> bytes) { constexpr char digits[]="0123456789abcdef";std::string result;for(auto byte:bytes){result+=digits[byte>>4];result+=digits[byte&15];}return result; } // 바이트마다 두 문자다.
// 벡터의 유효 hex만 명시 BYTE로 옮긴다.
std::vector<std::uint8_t> Bytes(std::string_view hex) { std::vector<std::uint8_t> result;for(std::size_t at=0;at<hex.size();at+=2)result.push_back(static_cast<std::uint8_t>(std::stoul(std::string(hex.substr(at,2)),nullptr,16)));return result; } // 관측 입력의 짝수 hex만 사용한다.
// WB 검증/정규화 사본만 구성에 전달한다.
std::vector<ModPackageResult> Packages(const Json& item) { std::vector<ModPackageResult> result;for(const auto& value:item["normalizedPackages"].Items()){ModPackageResult package;package.succeeded=true;package.normalized=value.AsString();const auto parsed=Json::Parse(package.normalized);if(!parsed)throw std::runtime_error("정규화 입력 JSON 오류");package.package=*parsed;result.push_back(std::move(package));}return result; } // 원래 입력 순서를 보존한다.
// 형식/크기 거부만 세고 실제 해시 공급자 오류는 실패로 전달한다.
bool Rejected(std::span<const std::uint8_t> bytes) { try{DecodeModLanConfig(bytes);return false;}catch(const std::invalid_argument&){return true;}catch(const std::length_error&){return true;} }
}
// 실제 제품 encoder/decoder의 wire와 전체 접두/악성 입력 거부 결과를 출력한다.
int main(int argc,char** argv) {
    if(argc!=2)throw std::runtime_error("저장소 경로 필요");const std::filesystem::path root=argv[1];const auto vectors=Json::Parse(Read(root/"shared/modding/lan-v1/conformance/config-vectors.json"));if(!vectors)throw std::runtime_error("독립 벡터 JSON 오류");const ModRuntimeSources trusted{Read(root/"cpppj/assets/modding/v0/mod-api.js"),Read(root/"cpppj/assets/modding/v0/mod-math.js")};unsigned index=0;
    for(const auto& vector:(*vectors)["hashVectors"].Items()){const auto text=vector["text"].AsString();std::cout<<"hash\t"<<index++<<'\t'<<ModLanSha256(text)<<'\n';} // UTF-8와 NUL을 포함한 실제 CNG 해시다.
    index=0;for(const auto& vector:(*vectors)["cases"].Items()){const auto config=MakeModLanConfig(Packages(vector),trusted);const auto wire=EncodeModLanConfig(config);std::cout<<"wire\t"<<index<<'\t'<<Hex(wire)<<'\t'<<config.sha256<<'\t'<<config.runtimeSha256<<'\n';unsigned rejected=0;for(std::size_t count=0;count<wire.size();++count)if(Rejected(std::span<const std::uint8_t>(wire).first(count)))++rejected;auto trailing=wire;trailing.push_back(0);std::cout<<"prefix\t"<<index++<<'\t'<<rejected<<'\t'<<Rejected(trailing)<<'\n';} // 잘린 모든 접두와 뒤 BYTE도 실제 decoder에 전달한다.
    index=0;for(const auto& vector:(*vectors)["invalid"].Items())std::cout<<"invalid\t"<<index++<<'\t'<<Rejected(Bytes(vector["wireHex"].AsString()))<<'\n'; // 정상 digest를 가진 비정규 구성17개다.
}
