// 현재 CPP LoadFortCoreData를 실제 Template/Player/Core에 실행해 웹 이식과 독립된 결과를 수집한다.
#include "client/FortCoreDataLoad.h"
#include <algorithm>
#include <array>
#include <fstream>
#include <iostream>
#include <string>
#include <vector>

namespace { // 입력과 관측만 다루며 CoreData 읽기 알고리즘은 제품 함수를 호출한다.
// TSV의 빈 마지막 칸까지 그대로 분리한다.
std::vector<std::string> Fields(const std::string& text) { std::vector<std::string> result;std::size_t start{};for (;;) { const auto at=text.find('\t',start);result.push_back(text.substr(start,at==text.npos?at:at-start));if (at==text.npos) return result;start=at+1; } } // 원시열 경계만 읽는다.
// 입력 hex를 원시 파일 BYTE로 바꾼다.
std::vector<std::uint8_t> Bytes(const std::string& text) { std::vector<std::uint8_t> result;if (text=="-") return result;for (std::size_t at=0;at<text.size();at+=2) result.push_back(static_cast<std::uint8_t>(std::stoul(text.substr(at,2),nullptr,16)));return result; } // payload를 해석하지 않는다.
// 출력은 메모리의 모든BYTE를 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes) { constexpr char digits[]="0123456789abcdef";std::string result;for (const auto byte:bytes) { result+=digits[byte>>4];result+=digits[byte&15]; }return result; } // 낮은BYTE부터 관측한다.
// 현재 MemStream의 지정 DWORD만 읽는다.
std::uint32_t Read(std::span<const std::uint8_t> bytes,std::size_t at) { std::uint32_t value{};for (std::size_t byte=0;byte<4;++byte) value|=std::uint32_t(bytes[at+byte])<<(byte*8);return value; } // 주소토큰은 출력하지 않는다.
// 실제 입력 한 건을 같은 제품 저장소로 실행한다.
void Run(const std::vector<std::string>& f,std::ostream& output) {
    using namespace netstorm::client;using namespace netstorm::o; // 기존 제품 타입을 한 관측 함수 안에서만 사용한다.
    if (f.size()!=11) throw std::runtime_error("CoreData oracle 입력11열 필요");
    bool post=std::stoul(f[1])!=0,meta=std::stoul(f[3])!=0;std::uint32_t editor=std::stoul(f[2]),slot=std::stoul(f[5]),seed=std::stoul(f[7]),depth=std::stoul(f[8]);const bool minimum=std::stoul(f[4])!=0;const auto mode=f[10];
    CampaignTemplateStorage storage;FortTemplate fort;fort.sections.resize(35);const auto installed=slot>=1&&slot<=8?slot:1U;storage.Install(installed,std::move(fort),"core.fort");const auto stream=storage.CreateSection(installed,"CoreData");const auto payload=Bytes(f[9]);storage.WriteSection(stream,payload);
    std::array<std::uint8_t,1620> players;players.fill(0xa5);std::array<std::uint8_t,3> shortCore{21,22,23};PlayerWorldState player{};ClientCoreDataGlobals core;core.Players()=players;core.Select(player,0,std::stoul(f[6]),1);if (core.Current().empty()) core.Current()=core.Cached();
    constexpr std::array<std::uint8_t,10> cache{10,0,244,1,8,85,102,119,136,153};std::copy(cache.begin(),cache.end(),core.Cached().begin());core.Active()=17;std::string trace,status="N";std::uint32_t depthCalls{};
    // 관측 경계별 효과만 적용하며 읽기/최소 병합/무결성 결과를 계산하지 않는다.
    const auto record=[&](std::string text) { if (!trace.empty()) trace+=';';trace+=text; };
    FortCoreDataLoadContext context{post,editor,meta,player,core,depth};
    context.depthChanged=[&](auto value) { record("L:"+std::to_string(value));++depthCalls;if ((mode=="depth-start-throw"&&depthCalls==1)||(mode=="depth-end-throw"&&depthCalls==2)) throw std::runtime_error("depth"); };
    context.assertion=[&](auto expression,auto path,auto line) { record("A:"+std::string(path)+':'+std::to_string(line)+':'+std::string(expression));if (mode=="assert-cache") core.Current()=core.Cached();if (mode=="assert-throw") throw std::runtime_error("assert"); };
    context.refreshRank=[&] { record("rank");if (mode=="rank-cache") core.Current()=core.Cached();else if (mode=="rank-short") core.Current()=shortCore;else if (mode=="rank-meta0") meta=false;else if (mode=="rank-seed") seed=0x87650000;else if (mode=="rank-throw") throw std::runtime_error("rank"); };
    context.seed=[&]()->std::uint32_t& { record("seed");if (mode=="seed-throw") throw std::runtime_error("seed");return seed; };
    context.invalidData=[&] { record("invalid");if (mode=="invalid-cache") core.Current()=core.Cached();else if (mode=="invalid-throw") throw std::runtime_error("invalid"); };
    try { LoadFortCoreData(storage,slot,minimum,context); }catch (const std::exception&) { status="E"; }
    std::uint32_t position{},end{};storage.AccessSection(stream,[&](auto fields,const auto&) { position=Read(fields,4);end=Read(fields,8); });
    const auto pointer=core.Current().data()==core.Cached().data()?2:core.Current().data()==shortCore.data()?3:1;
    output<<status<<'\t'<<seed<<','<<depth<<','<<core.Active()<<','<<player.battleOwner<<','<<player.templateOwner<<','<<player.playerKnown<<','<<pointer<<','<<position<<','<<end<<'\t'<<Hex(players)<<':'<<Hex(core.Cached())<<':'<<Hex(core.Current())<<'\t'<<(trace.empty()?"-":trace)<<'\n';
}
} // 콘솔 관측의 지역 장치가 끝난다.
// 입력TSV와 새 출력TSV 경로만 받으며 GUI/네트워크를 실행하지 않는다.
int main(int argc,char** argv) { if (argc!=3) return 2;std::ifstream input(argv[1]);std::ofstream output(argv[2]);if (!input||!output) return 3;std::string line;try { while (std::getline(input,line)) { if (!line.empty()&&line.back()=='\r') line.pop_back();if (line.empty()||line.front()=='#') continue;Run(Fields(line),output); } }catch (const std::exception& error) { std::cerr<<error.what()<<'\n';return 1; }return 0; } // 실제 한 입력당 한 결과만 쓴다.
