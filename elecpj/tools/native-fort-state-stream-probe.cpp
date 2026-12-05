// 실제 Native State Get와 Template의 고정 stream 수명을 World 없이 공개 API로 관측한다.
#include "client/NativeFortSnapshot.h"
#include "client/ClientMain.h"
#include "client/CampaignTemplateStorage.h"
#include "client/RawSurfaceWorld.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 입력·관측만 담당하며 조회와 쓰기는 실제 CPP가 진행한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 두 제품 이름공간의 별칭이다.
// 현재 DWORD의 입력/관측에만 쓰는 little endian 함수다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value) { for(unsigned byte=0;byte<4;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); } // 주변 바이트를 유지한다.
// 실제 bytes와 trace를 행 구분자 없이 표현한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // NUL도 보존한다.
// CPP malloc의 미정 바이트만 관측에서 제외하며 제품의 쓰기를 바꾸지 않는다.
std::vector<std::uint8_t> Defined(std::span<const std::uint8_t> bytes,bool initialized) {
    std::vector<std::uint8_t> output(bytes.begin(),bytes.end());if(!initialized)return output;
    for(std::size_t at=0;at<output.size();++at){if(at>=28)continue;if(at==0)output[at]&=7;else if(!((at>=4&&at<10)||(at>=12&&at<18)||(at>=22&&at<26)))output[at]=0;}return output; // 원문이 쓰지 않은 필드와 flags 상위5비트만 지운다.
}
// 독립 State 입력을 실제 manager에 설치한다.
void Install(c::CampaignTemplateStorage& templates,unsigned slot,unsigned length) {
    o::FortTemplate fort;const auto names=o::FortTemplate::SectionNames();fort.sections.resize(names.size());for(unsigned index=0;index<names.size();++index)if(names[index]=="State"){fort.sections[index].resize(length);for(unsigned byte=0;byte<length;++byte)fort.sections[index][byte]=static_cast<std::uint8_t>(slot*32+byte);}templates.Install(slot,std::move(fort),slot==1?"first.fort":"second.fort"); // 슬롯마다 구별되는 실제 BYTE를 준다.
}
// 한 입력의 실제 Get 또는 공개 stream writer를 실행한다.
void Run(const std::string& name) {
    c::ClientOptions options;options.gameDirectory=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path()/"originals";options.noAudio=true;c::Client client(std::move(options));auto storage=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,std::span<const o::RiftTypeRecord>{},std::span<const o::RiftTypeFrames>{},std::span<const o::SquidDisplayShape>{});const_cast<std::shared_ptr<c::RawSurfaceStorage>&>(client.SurfaceStorageIfInitialized())=storage; // 비const 실제 Client의 공개 필드 대여에 독립 저장소만 설치한다.
    auto templates=std::make_shared<c::CampaignTemplateStorage>();const bool blank=name=="empty";const auto length=name=="short1"?1U:name=="short27"?27U:name=="empty"?0U:name=="long40"?40U:28U;Install(*templates,1,length);Install(*templates,2,name=="borrow-short"?27U:28U);templates->State(1).position=13;if(name=="end-zero")templates->State(1).end=0;if(name=="borrowed"||name=="borrow-short")templates->Borrow(1,2);if(name=="manager-zero"||name=="repair-manager"||name=="assert-throw")Put(templates->Headers(),20,0);
    std::string trace;std::optional<std::string> detail;storage->BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){trace+=std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";if(name=="repair-manager")templates->Borrow(1,2);if(name=="assert-throw")throw 1;});bool failed=false;std::vector<std::uint8_t> result;
    try {
        if(name.starts_with("stream-")){const auto stream=templates->CreateSection(1,"State");templates->WriteSection(stream,std::array<std::uint8_t,2>{0x11,0x22});if(name=="stream-current")templates->CreateSection(1,"Temp");if(name=="stream-recreate")templates->CreateSection(1,"State");if(name=="stream-borrow-clear"){templates->Borrow(2,1);templates->Clear(2);}if(name=="stream-owner-clear")templates->Clear(1);templates->WriteSection(stream,std::array<std::uint8_t,2>{0x33,0x44});}
        else {const auto selected=name=="slot-nine"?9U:name=="slot-negative"?0xffffffffU:1U;const auto bytes=c::GetNativeFortTemplateState(client,name=="no-templates"?nullptr:templates,selected);result=Defined(bytes,blank);}
    }catch(...){failed=true;}
    std::cout<<"case\t"<<name<<'\t'<<failed<<'\t'<<Hex(result)<<'\t'<<(trace.empty()?"-":Hex({reinterpret_cast<const std::uint8_t*>(trace.data()),trace.size()}))<<'\n';
    for(unsigned slot=1;slot<=2;++slot){try{const auto& state=templates->State(slot);const auto bytes=Defined(state.bytes,blank&&slot==1);std::cout<<"state\t"<<slot<<"\t1\t"<<state.present<<'\t'<<state.position<<'\t'<<state.end<<'\t'<<Hex(bytes)<<'\n';}catch(...){std::cout<<"state\t"<<slot<<"\t0\t0\t0\t0\t-\n";}} // 현재 같은 cursor와 실제 전체 State를 관측한다.
}
}
// 게임 실행 없이 독립 상태/쓰기 입력만 진행한다.
int main() { try{for(const auto name:{"normal28","long40","short1","short27","empty","end-zero","borrowed","borrow-short","manager-zero","repair-manager","assert-throw","slot-nine","slot-negative","no-templates","stream-current","stream-recreate","stream-borrow-clear","stream-owner-clear"})Run(name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
