// 기존 제품 저장 API로 격리 시험용 Fort 통계만 작성한다. 게임 배포물에는 포함하지 않는다.
#include "o/RawFortSpWrite.h"
#include "o/SpStore.h"
#include "platform/Utf8Path.h"
#include <algorithm>
#include <array>
#include <charconv>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <iterator>
#include <stdexcept>
#include <string>
#include <vector>

namespace { // 이 실행 파일에서만 쓰는 시험 파일 입출력 경계다.
namespace fs=std::filesystem; // 실제 경로 비교와 파일 존재 여부를 조회한다.
constexpr std::size_t kCoreBytes=276; // 기존 CoreData 섹션의 고정 크기다.
// 범위를 확인한 뒤 명시한 폭의 little-endian 정수를 읽는다.
std::uint32_t Read(std::span<const std::uint8_t> bytes,std::size_t offset,std::size_t width) {
    const auto field=bytes.subspan(offset,width);std::uint32_t value{};
    for(std::size_t index=0;index<field.size();++index) value|=std::uint32_t(field[index])<<(8*index); // 인접 필드를 읽지 않는다.
    return value;
}
// 같은 버퍼의 정수 필드만 little-endian으로 쓴다.
void Put(std::span<std::uint8_t> bytes,std::size_t offset,std::uint32_t value,std::size_t width=4) {
    for(std::size_t index=0;index<width;++index) bytes[offset+index]=static_cast<std::uint8_t>(value>>(8*index)); // 주어진 폭만 교체한다.
}
// 통계 인수를 부호 없는 정수 전체 문자열로 제한한다.
std::uint32_t Number(const std::string& text,std::uint32_t maximum) {
    std::uint32_t value{};const auto parsed=std::from_chars(text.data(),text.data()+text.size(),value);
    if(parsed.ec!=std::errc{} || parsed.ptr!=text.data()+text.size() || !value || value>maximum) throw std::runtime_error("통계 인수 범위 오류");
    return value;
}
// 작업 루트를 인수로 받아 extracted 내부의 새 파일만 만들고 원본 파일은 읽기만 한다.
int Run(const std::vector<std::string>& args) {
    if(args.size()!=7) throw std::runtime_error("사용법: netstorm_fort_stats_fixture 작업루트 입력fort 출력fort 첫통계 둘째통계 랭크");
    const auto root=fs::canonical(netstorm::platform::PathFromUtf8(args[1])/"extracted");
    const auto source=fs::canonical(netstorm::platform::PathFromUtf8(args[2]));
    const auto output=fs::weakly_canonical(netstorm::platform::PathFromUtf8(args[3]));
    const auto match=std::mismatch(root.begin(),root.end(),output.begin(),output.end());
    if(match.first!=root.end() || output==root || fs::exists(output)) throw std::runtime_error("출력은 extracted 내부의 새 파일이어야 합니다");
    const auto first=Number(args[4],65535),second=Number(args[5],65535),rank=Number(args[6],255);
    std::ifstream input(source,std::ios::binary);if(!input) throw std::runtime_error("입력 Fort 열기 실패");
    std::vector<std::uint8_t> bytes{std::istreambuf_iterator<char>(input),std::istreambuf_iterator<char>()};
    if(bytes.size()<2 || bytes[0]!=0x46) throw std::runtime_error("Fort 머리 오류");
    std::size_t offset=2;
    for(std::size_t section=0;section<4;++section) { // 기존 앞 네 섹션 중 CoreData 위치만 확인한다.
        if(offset+2>bytes.size()) throw std::runtime_error("Fort 섹션 머리 범위 오류");
        const auto length=Read(bytes,offset,2);
        if(length<2 || length>bytes.size()-offset) throw std::runtime_error("Fort 섹션 길이 오류");
        if(section==3) {if(length!=kCoreBytes+2) throw std::runtime_error("CoreData 크기 오류");offset+=2;break;}
        offset+=length;
    }
    std::array<std::uint8_t,kCoreBytes> core{}; // 기존 제품 API가 작성할 새 섹션 버퍼다.
    std::copy_n(bytes.begin()+offset,12,core.begin()); // 기술 비트와 기존 저장 시드는 보존한다.
    Put(core,0,first,2);Put(core,2,second,2);Put(core,4,rank,1);
    std::array<std::uint8_t,16> stream{};Put(stream,0,1);Put(stream,12,kCoreBytes); // 불투명 버퍼 토큰과 용량만 설정한다.
    netstorm::o::MemStreamHooks hooks;
    hooks.buffer=[&](std::uint32_t token)->std::span<std::uint8_t> {if(token!=1) throw std::runtime_error("시험 버퍼 토큰 오류");return core;};
    hooks.assertion=[](auto) {throw std::runtime_error("기존 저장 API 용량 진단");};
    netstorm::o::WriteMemStream(stream,std::span(core).first(12),12,hooks);
    netstorm::o::GameRandom random(1526); // 시험 직렬화에만 쓰는 기존 제품 난수 소유자다.
    const netstorm::o::FortSpWriteHooks writer{[&](std::uint32_t limit){return random.Next(limit);},hooks};
    for(const auto value:std::array{rank,first,second}) netstorm::o::WriteFortSp(stream,static_cast<float>(value),writer); // 기존 저장 부모의 순서로 공개 API를 호출한다.
    if(Read(stream,4,4)!=kCoreBytes || Read(stream,8,4)!=kCoreBytes) throw std::runtime_error("CoreData 저장 길이 오류");
    std::copy(core.begin(),core.end(),bytes.begin()+offset);
    fs::create_directories(output.parent_path());std::ofstream file(output,std::ios::binary);
    file.write(reinterpret_cast<const char*>(bytes.data()),static_cast<std::streamsize>(bytes.size()));file.close();
    if(!file) throw std::runtime_error("출력 Fort 쓰기 실패");
    std::cout<<"시험 Fort 작성 완료: "<<netstorm::platform::PathToUtf8(output)<<'\n';return 0;
}
} // 시험 보조 경계다.

// Windows의 실제 wide 인수를 UTF-8 경계로 전달하고 실패를 비영 종료로 남긴다.
int wmain(int argc,wchar_t** argv) {
    try {
        std::vector<std::string> args;
        for(int index=0;index<argc;++index) args.push_back(netstorm::platform::PathToUtf8(fs::path(argv[index]))); // OS 인수를 손실 없이 옮긴다.
        return Run(args);
    }catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
}
