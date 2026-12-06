// 공개 Graph 진단 교체 뒤 Storage checking 재결합이 실제 기본 진단을 다시 설치하는지 관측한다.
#include "client/RawSurfaceWorld.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 모든 입력은 게임/World 없는 실제 장기 저장소에만 적용한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 실제 공개 형식이다.
// 첫 오류/효과의 UTF-8 BYTE다.
std::string Hex(std::string_view text){if(text.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(unsigned char value:text)out<<std::setw(2)<<unsigned(value);return out.str();}
template<class F>std::string Capture(F&& work){try{work();return {};}catch(const std::exception& error){return error.what();}} // 앞선 상태는 보존한다.
// 실제 Source 없는 장기 owner를 구성한다.
std::shared_ptr<c::RawSurfaceStorage> Storage(){std::vector<o::RiftTypeRecord> types(188);std::vector<o::RiftTypeFrames> frames;for(unsigned i=0;i<188;++i)frames.emplace_back(std::vector<o::FrameCode>{});return std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,std::vector<o::SquidDisplayShape>(188));}
}
// 전체 checking DWORD와 실제 두 진단 함수 선택/예외를 비교한다.
int main(){try{
 for(std::uint32_t value:{0U,1U,0x80000000U,0xffffffffU})for(const auto name:{"normal","override","rebind","throwDefault","clearChecking","copyCurrent"}){ // 현재 owner 재결합을 공개 API로만 실행한다.
  const auto original=value;auto s=Storage();const std::string mode=name;std::string trace;std::uint32_t initial=1;std::optional<std::string> detail;s->BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){trace+="base:"+std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";if(mode=="throwDefault")throw std::runtime_error("base stopped");});s->BindChecking(o::RawCheckingFlag(initial));auto& graph=s->Graph();if(mode!="normal")graph.BindDiagnostics({o::RawCheckingFlag{1U},[&](auto expression,auto file,auto line){trace+="custom:"+std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";}});if(mode!="override")s->BindChecking(o::RawCheckingFlag(value));if(mode=="clearChecking")value=0;if(mode=="copyCurrent")value=0x80000000U;s->graph.records[0]={11,7,13};const auto error=Capture([&]{graph.Free(0);});std::cout<<mode<<'\t'<<original<<'\t'<<value<<'\t'<<Hex(error)<<'\t'<<Hex(trace)<<'\t'<<s->graph.records[0].surfaces<<','<<s->graph.records[0].inUse<<','<<s->graph.records[0].reserved<<'\t'<<(&graph==&s->Graph())<<'\n';
 }
 return 0;
}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}}
