// 실제 공개 CS 조회와 원문 진단 뒤 current/캡처 물리의 차이를 창 없이 관측한다.
#include "client/ClientChallengeGlobals.h"
#include <algorithm>
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <vector>
namespace { // 외곽 입력만 구성하며 기대값/원문 결과를 재계산하지 않는다.
using Owner=netstorm::client::ClientChallengeGlobals; // 같은 제품 public owner의 짧은 별칭이다.
// 실제 BYTE 전체를 소문자16진수로 출력한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // NUL/미작성 꼬리도 유지한다.
// trace 문자열은 줄바꿈/구분자를 섞지 않고 BYTE 그대로 출력한다.
std::string Hex(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 독립 입력의 x86 폭만 작성한다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value,std::size_t width=4) { for(std::size_t byte=0;byte<width;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); } // 지정 폭만 사용한다.
// 미선택 CS 바이트를 A5로 구별하고 검색/전투 슬롯 입력만0으로 둔다.
void Seed(Owner& owner) { auto bytes=owner.Bytes();std::fill(bytes.begin(),bytes.end(),std::uint8_t{0xa5});for(unsigned index=0;index<40;++index){auto record=owner.Participant(index);Put(record,4,0);record[0x64]=0;}auto battle=owner.Battle(0);battle[0]=1;for(unsigned slot=0;slot<8;++slot)Put(battle,0x38+slot*4,0); } // 참가자 active를 검색의 기대값으로 쓰지 않는다.
// 같은 현재 전투의 독립 버전 입력을 만든다.
void Versions(Owner& owner) { const std::array<unsigned,8> ids{1,2,3,1,0,2,0,39};auto battle=owner.Battle(0);for(unsigned slot=0;slot<8;++slot)Put(battle,0x38+slot*4,ids[slot]);for(const auto& row:std::array<std::array<unsigned,3>,4>{{{1,50,100},{2,500,65535},{3,0,7},{39,256,300}}}){auto peer=owner.Participant(row[0]);Put(peer,0xb2,row[1],2);Put(peer,0xb4,row[2],2);} } // 하한/상한은 선언 입력이며 집계는 제품 본문이 한다.
// 실제 peer packet은 선언 len과 다른 NUL/물리 길이도 독립 선택한다.
std::vector<std::uint8_t> Packet(std::uint8_t participant,std::uint32_t subscriber,std::span<const std::uint8_t> body) { std::vector<std::uint8_t> bytes(10+body.size());bytes[0]=1;bytes[1]=0x7b;bytes[4]=participant;Put(bytes,5,subscriber);std::copy(body.begin(),body.end(),bytes.begin()+10);return bytes; }
// 반환 뷰가 지칭하는 실제 CS와 상대 오프셋만 출력하며 호스트 주소는 내보내지 않는다.
std::string Position(std::span<const std::uint8_t> view,std::span<const std::uint8_t> first,std::span<const std::uint8_t> other) { if(view.empty())return "-";const auto address=reinterpret_cast<std::uintptr_t>(view.data());for(const auto& item:std::array{std::pair{first,1},std::pair{other,2}}){if(item.first.empty())continue;const auto begin=reinterpret_cast<std::uintptr_t>(item.first.data());if(address>=begin&&address<begin+item.first.size())return std::to_string(item.second)+":"+std::to_string(address-begin);}return "static"; } // 이름0번의 정적 NUL과 미선택 뷰를 구별한다.
// 한 모드의 현재/이전 실제 CS와 trace·투영/반환 뷰를 함께 관측한다.
void Run(const std::string& name) {
    Owner owner;std::span<std::uint8_t> first,other;std::span<const std::uint8_t> view,packet;std::vector<std::uint8_t> input,external;std::string trace,result="-";bool failed=false;
    const bool noCurrent=name=="scalars-default"||name=="find-no-current"||name=="name-no-current"||name=="name-invalid-no-current"||name=="peer-current-zero"||name=="free-no-current"||name=="free-invalid"||name=="bounds-invalid-no-current"||name=="bounds-external";
    if(!noCurrent){owner.Prepare([]{});Seed(owner);first=owner.Bytes();}
    if(name=="bounds-external"){external.resize(21328,0xa5);first=external;first[8]=1;for(unsigned slot=0;slot<8;++slot)Put(first,8+0x38+slot*4,0);} // 현재 포인터가 없어도 명시 캡처 span은 별도로 사용할 수 있다.
    if(name=="name-switch"||name=="bounds-switch"){owner.Current()=0;owner.Prepare([]{});Seed(owner);other=owner.Bytes();owner.Participant(0)[0x64]=1;std::copy_n("NEW NAME\0",9,owner.Participant(0).begin()+0x26);owner.Current()=1;}
    // 진단 결과만 외곽에서 바꾸고 원문 메서드의 호출 순서/쓰기 자체는 바꾸지 않는다.
    std::function<void(std::string_view,std::uint32_t)> assertion=[&](auto expression,auto line){trace+=std::string(expression)+":"+std::to_string(line)+";";if(name=="name-failure"||name=="bounds-failure")throw 1;if(name=="name-switch"||name=="bounds-switch")owner.Current()=2;if(name=="bounds-mutate"){Put(owner.Battle(0),0x38,39);auto peer=owner.Participant(39);Put(peer,0xb2,19,2);Put(peer,0xb4,123,2);}};
    if(name=="bounds-no-assert")assertion={};
    try {
        if(name=="scalars-default"||name=="scalars-preserve"){
            if(name=="scalars-preserve"){owner.GeometryMode()=0xffffffffU;owner.ZoneGlyphType()=0x12345678;owner.ParticipantType()=65537;owner.BattleType()=9;auto& p=owner.Projection();p.camera.sine=.2F;p.camera.cosine=-.3F;p.camera.height=-0.0F;p.camera.animating=0xffffffffU;p.calibrated=17;p.referenceHeight=1.1F;p.referenceScale=-3.75F;owner.Prepare([]{});owner.Prepare([]{});}result="scalar";
        }else if(name.starts_with("find-")){
            std::uint32_t subscriber=0xfeedbeefU;if(name=="find-zero")subscriber=0;if(name=="find-inactive"){subscriber=123;Put(owner.Participant(1),4,123);Put(owner.Participant(3),4,123);}if(name=="find-last"){subscriber=123;Put(owner.Participant(39),4,123);}if(name=="find-invalid-current")owner.Current()=99;const auto found=owner.FindParticipantBySubscriber(subscriber);result=found?std::to_string(*found):"null";
        }else if(name.starts_with("name-")){
            std::int32_t index=1;if(name=="name-active")owner.Participant(1)[0x64]=1;if(name=="name-zero"||name=="name-failure"||name=="name-switch")index=0;if(name=="name-negative"||name=="name-invalid-no-current")index=-1;if(name=="name-40")index=40;view=owner.ParticipantNameBytes(index,assertion);result="view";
        }else if(name.starts_with("peer-")){
            if(name=="peer-current-zero")packet={};
            else if(name=="peer-short"){input.resize(4);packet=input;}
            else{Put(owner.Participant(2),4,0x11223344);std::vector<std::uint8_t> body{'t','c','p',',','1','2','7','.','0','.','0','.','1',':','7','0','0','0',0,'T','A','I','L'};if(name=="peer-empty")body={0};if(name=="peer-no-nul")body={'A','B','C','D','E','F','G'};if(name=="peer-overflow"){body.assign(60,'A');body.push_back(0);}input=Packet(2,name=="peer-mismatch"?99:0x11223344,body);if(name=="peer-mismatch")input.resize(9);if(name=="peer-index-40"){input.resize(5);input[4]=40;}packet=input;if(name=="peer-overlap"){auto alias=owner.Bytes().subspan(0xb70+2*460+0x1a0-11,64);std::copy_n(input.begin(),10,alias.begin());alias[10]='A';alias[11]='B';alias[12]='C';alias[13]=0;packet=alias;}}
            owner.ReceivePeerAddress(packet);result="void";
        }else if(name.starts_with("free-")){
            if(name=="free-empty")owner.Battle(0)[0]=0;if(name=="free-mixed"){const std::array<unsigned,8> ids{0,1,0,0xffffffffU,2,0,39,0};for(unsigned slot=0;slot<8;++slot)Put(owner.Battle(0),0x38+slot*4,ids[slot]);}result=std::to_string(owner.FreeBattleSlots(name=="free-invalid"?10:0));
        }else{
            if(name=="bounds-mixed"||name=="bounds-switch")Versions(owner);if(name=="bounds-inactive"||name=="bounds-switch"||name=="bounds-mutate"||name=="bounds-failure"||name=="bounds-no-assert")owner.Battle(0)[0]=0;if(name=="bounds-peer-40")Put(owner.Battle(0),0x38,40);if(name=="bounds-peer-large")Put(owner.Battle(0),0x38,0xffffffffU);
            const auto index=name=="bounds-negative"||name=="bounds-invalid-no-current"||name=="bounds-captured-invalid"?-1:name=="bounds-10"?10:0;
            if(name=="bounds-short"||name=="bounds-captured-invalid")owner.UpdateBattleVersionBounds(first.first(21327),index,assertion);else if(name=="bounds-external")owner.UpdateBattleVersionBounds(first,index,assertion);else owner.UpdateBattleVersionBounds(index,assertion);result="void";
        }
    }catch(...){failed=true;}
    const auto& p=owner.Projection();std::cout<<"case\t"<<name<<'\t'<<failed<<'\t'<<owner.Current()<<'\t'<<result<<'\t'<<(trace.empty()?"-":Hex(trace))<<'\n';
    std::cout<<"scalars\t"<<owner.GeometryMode()<<'\t'<<owner.ZoneGlyphType()<<'\t'<<owner.ParticipantType()<<'\t'<<owner.BattleType()<<'\n';
    std::cout<<"projection\t"<<std::bit_cast<std::uint32_t>(p.camera.sine)<<'\t'<<std::bit_cast<std::uint32_t>(p.camera.cosine)<<'\t'<<std::bit_cast<std::uint32_t>(p.camera.height)<<'\t'<<p.camera.animating<<'\t'<<p.calibrated<<'\t'<<std::bit_cast<std::uint32_t>(p.referenceHeight)<<'\t'<<std::bit_cast<std::uint32_t>(p.referenceScale)<<'\n';
    std::cout<<"bytes\t"<<(first.empty()?"-":Hex(first))<<"\nother\t"<<(other.empty()?"-":Hex(other))<<"\npacket\t"<<(packet.empty()?"-":Hex(packet))<<"\nview\t"<<(view.empty()?"-":Hex(view))<<'\t'<<Position(view,first,other)<<'\n';
}
}
// 실제 공개 메서드의 독립45사례를 고정 순서로 실행한다.
int main() { try{for(const auto name:{"scalars-default","scalars-preserve","find-zero","find-none","find-inactive","find-last","find-no-current","find-invalid-current","name-active","name-inactive","name-zero","name-negative","name-40","name-failure","name-switch","name-no-current","name-invalid-no-current","peer-current-zero","peer-mismatch","peer-plain","peer-empty","peer-no-nul","peer-overflow","peer-index-40","peer-short","peer-overlap","free-empty","free-mixed","free-no-current","free-invalid","bounds-empty","bounds-mixed","bounds-inactive","bounds-switch","bounds-mutate","bounds-negative","bounds-10","bounds-invalid-no-current","bounds-peer-40","bounds-peer-large","bounds-short","bounds-captured-invalid","bounds-failure","bounds-no-assert","bounds-external"})Run(name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} } // 원문 조회 외 게임/창/네트워크는 열지 않는다.
