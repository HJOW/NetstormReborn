// 실제 CPP 공개 ReadImage의 고정 manager/수신 병합/부분 실패를 콘솔에서 관측한다.
#include "client/CampaignTemplateStorage.h"
#include <algorithm>
#include <fstream>
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 실제 저장소와 명시 입력·진단 callback을 사례마다 소유한다.
using Storage=netstorm::client::CampaignTemplateStorage; // 실제 제품 저장소의 짧은 이름이다.
// JSON 문자열의 ASCII/UTF-8 BYTE를 보존한다.
std::string Quote(std::string_view value){std::ostringstream out;out<<'"';for(unsigned char byte:value){if(byte=='"'||byte=='\\')out<<'\\'<<char(byte);else if(byte<32)out<<"\\u"<<std::hex<<std::setw(4)<<std::setfill('0')<<unsigned(byte);else out<<char(byte);}out<<'"';return out.str();}
// 실제 미사용 꼬리를 포함해 전체 little-endian 저장소를 기록한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str();} // 각 BYTE를 생략하지 않는다.
// 정렬 가정 없이 실제 DWORD를 조회/작성한다.
std::uint32_t Read(std::span<const std::uint8_t> bytes,std::size_t at){std::uint32_t value{};for(unsigned i=0;i<4;++i)value|=std::uint32_t(bytes[at+i])<<(8*i);return value;}
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value){for(unsigned i=0;i<4;++i)bytes[at+i]=static_cast<std::uint8_t>(value>>(8*i));} // 인접 BYTE는 보존한다.
// 모든 섹션의16BYTE/물리 버퍼를 기록한 뒤 기존 current를 복원한다. Find는 pos/end를 초기화하지 않는다.
std::string Snapshot(Storage& storage){
    std::ostringstream out;out<<"{\"headers\":"<<Quote(Hex(storage.Headers()))<<",\"version\":"<<storage.SerializationVersion()<<",\"depth\":"<<storage.LoadingDepth()<<",\"owned\":"<<storage.OwnedImages()<<",\"images\":[";bool first=true;
    for(unsigned slot=0;slot<9;++slot){const auto token=Read(storage.Headers(),slot*20);if(!token)continue;if(!first)out<<',';first=false;const std::string current(storage.CurrentSection(slot));const auto order=storage.SectionOrder(slot);out<<"{\"slot\":"<<slot<<",\"current\":"<<Quote(current)<<",\"sections\":[";bool sectionFirst=true;
        for(const auto& name:order){if(!sectionFirst)out<<',';sectionFirst=false;const auto stream=storage.FindSection(slot,name);out<<"{\"name\":"<<Quote(name)<<",\"node\":"<<stream.section<<",\"generation\":"<<stream.generation;storage.AccessSection(stream,[&](auto fields,const auto& memory){const auto pointer=Read(fields,0);out<<",\"fields\":"<<Quote(Hex(fields))<<",\"bytes\":"<<Quote(pointer?Hex(memory.buffer(pointer)):"");});out<<'}';} // 실제 전체 물리 폭을 읽는다.
        storage.FindSection(slot,current.empty()?"__관측_누락__":current);out<<"],\"manager\":"<<Quote(Hex(storage.ManagerBytes(token)))<<'}';
    }out<<"],\"managers\":[";for(std::uint32_t token=1;token<=storage.OwnedImages();++token){if(token>1)out<<',';out<<Quote(Hex(storage.ManagerBytes(token)));}out<<"]}";return out.str();
}
// 선택된 사례의 실제 저장소/입력 변경이며 예상 출력은 계산하지 않는다.
void Run(unsigned id,const std::vector<std::uint8_t>& original){
    Storage storage;bool battle=id!=12&&id!=13;unsigned slot=id==19?9:id==20?0xffffffffU:1;std::vector<std::uint8_t> image=original;std::vector<std::string> events;
    const auto install=[&](unsigned target,std::string name){storage.Install(target,{},name);}; // 빈 실제 manager를 준비하며 섹션을 먼저 만들지 않는다.
    if(id!=14&&id!=15)install(1,"Receiver.fort");if(id==16||id==17)install(2,"Replacement.fort");
    if(id==1||id==2||id==18){auto stream=storage.CreateSection(1,"State");const std::array<std::uint8_t,5> old{9,8,7,6,5};storage.WriteSection(stream,old);stream=storage.CreateSection(1,"Temp");storage.WriteSection(stream,old);}
    if(id==18)storage.Borrow(3,1);if(id==3)image.clear();if(id==4||id==5||id==17)image[0]^=1;if(id==6)image.resize(1);if(id==7)image.resize(8);if(id==21)image.resize(image.size()/2);if(id==22){image[0]=0x46;image[1]=0xfe;}
    if(id==23){auto headers=storage.Headers();Put(headers,28,1);Put(headers,32,1);Put(headers,36,1);} // 같은 실제 header에 공급하는 명시 입력이다.
    netstorm::client::TemplateImageLoadHooks hooks;
    const auto event=[&](std::string value){events.push_back(value);}; // 실제 호출 순서만 기록한다.
    hooks.assertion=[&](auto kind){const auto label=kind==netstorm::client::TemplateImageAssertion::MissingManager?"tm":kind==netstorm::client::TemplateImageAssertion::NotInBattle?"inBattleMode":"valid";event("assert:"+std::string(label));if(id==15&&std::string(label)=="tm")install(1,"Repaired.fort");else if(id!=5&&id!=13&&id!=17)throw std::runtime_error("hook:assert:"+std::string(label));};
    hooks.typeCount=[&] {event("types");if(id==10)throw std::runtime_error("hook:types");if(id==16)Put(storage.Headers(),20,Read(storage.Headers(),40));return id==8||id==9?256:188;};
    hooks.tooManyTypes=[&]{event("many");if(id==9)throw std::runtime_error("hook:many");};
    hooks.rejectFile=[&](auto name){event("reject:"+std::string(name));if(id==17)Put(storage.Headers(),20,Read(storage.Headers(),40));};
    hooks.changed=[&]{event("changed");if(id==11)throw std::runtime_error("hook:changed");};
    storage.SerializationVersion()=0x12345678;storage.LoadingDepth()=9;const auto before=Snapshot(storage);std::string error="none";
    try{storage.ReadImage(slot,image,battle,hooks);if(id==2)storage.ReadImage(slot,image,battle,hooks);}catch(const std::out_of_range&){error="range";}catch(const std::invalid_argument&){error="argument";}catch(const std::logic_error&){error="logic";}catch(const std::runtime_error& failure){error=failure.what();}
    std::cout<<"{\"id\":"<<id<<",\"input\":"<<before<<",\"result\":"<<Snapshot(storage)<<",\"error\":"<<Quote(error)<<",\"events\":[";for(std::size_t index=0;index<events.size();++index){if(index)std::cout<<',';std::cout<<Quote(events[index]);}std::cout<<"]}\n"; // 호출 뒤 실제 상태만 출력한다.
}
}
// 보호 원본 한 파일을 읽기 전용 입력으로 받아24사례를 실행한다. GUI/네트워크/파일 쓰기는 없다.
int main(int argc,char** argv){try{if(argc!=2)return 2;std::ifstream file(argv[1],std::ios::binary);std::vector<std::uint8_t> bytes((std::istreambuf_iterator<char>(file)),{});if(bytes.size()<32)throw std::runtime_error("실제 입력 Fort 누락");for(unsigned id=0;id<24;++id)Run(id,bytes);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}}
