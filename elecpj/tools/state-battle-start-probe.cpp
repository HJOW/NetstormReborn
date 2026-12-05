// 실제 CPP 상태 시작·observer와 실제 패킷 등록/소유 복제 장부를 명시 입력으로 관측한다.
#include "o/RawStateBattleStart.h"
#include "o/RawPacketCopy.h"
#include "o/PacketRegistrationTable.h"
#include <algorithm>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <string>
#include <vector>

namespace { // 게임/GUI/소켓을 실행하지 않는 실제 CPP 공개 API의 콘솔 부모다.
using namespace netstorm::o; // 원문 상태/등록/복제 타입만 짧게 참조한다.
// UTF-8 문자열/제어 문자를 JSON 값으로 보호한다.
std::string Quote(const std::string& value){std::ostringstream out;out<<'"';for(const unsigned char byte:value){if(byte=='"'||byte=='\\')out<<'\\'<<char(byte);else if(byte<32)out<<"\\u"<<std::hex<<std::setw(4)<<std::setfill('0')<<unsigned(byte);else out<<char(byte);}out<<'"';return out.str();} // 실제 순서를 유지한다.
// 현재 전체 BYTE를 고정 소문자 hex로 기록한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;out<<std::hex<<std::setfill('0');for(const auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str();} // padding/미사용 부분도 생략하지 않는다.
// 검사 입력/외부 효과의 지정 DWORD만 쓴다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value){for(unsigned i=0;i<4;++i)bytes[at+i]=std::uint8_t(value>>(8*i));} // 원문 little endian이다.
// 한 사례의 현재 실제 상태·패킷·장부와 외부 효과 입력이다.
struct Scene {
    std::array<LocalMissionStateBlock,5> blocks{};std::vector<std::uint8_t> packet=std::vector<std::uint8_t>(600); // 같은 다섯144BYTE 블록과 실제 패킷 저장소다.
    std::uint32_t checking{},zonePending{},gamePort{6801},subscriber{0xfedcba98},recordRequested{};bool server{}; // 원문 참조 전역의 현재 DWORD/역할이다.
    std::string operation="observe",missing,throwAt;unsigned sending{1},length{600},prefill{},mode{};bool nullPacket{}; // 명시 관문/물리/장치 선택 입력이다.
    RawPacketCopies copies;std::vector<std::uint32_t> issued;std::vector<std::string> events,records; // 실제 발급한 모든 token과 호출/기록 선택이다.
    // 같은 seed의 전체 원시 물리를 만들고 사례별 입력만 명시한다.
    explicit Scene(unsigned id){
        for(unsigned block=0;block<5;++block)for(unsigned word=0;word<36;++word)blocks[block][word]=0xa0b0c000U+id*1024U+block*64U+word; // 구별 가능한 실제 stale DWORD 입력이다.
        for(std::size_t i=0;i<packet.size();++i)packet[i]=std::uint8_t(i*29+id*7); // 헤더/주소 외의 물리 보존도 확인한다.
        blocks[1][0]=29;blocks[3][0]=19;packet[0]=1;packet[1]=0x1a;packet[14]=2;Put(packet,4,0x89abcdef);Put(packet,10,0x0123abcd);
        if(id>=10)operation="zone";if(id>=32){operation="peer";packet[1]=0x1b;Address("tcp,127.0.0.1:6799,c");}
        switch(id){
        case 0:sending=0;nullPacket=true;length=0;break;
        case 1:packet[14]=0;break;case 2:packet[14]=1;break;case 3:packet[14]=8;break;
        case 4:packet[14]=255;mode=1;break;case 5:packet[14]=255;break;
        case 6:length=14;break;case 7:sending=0x100;packet[14]=8;break;
        case 8:packet[14]=255;missing="assert";break;case 9:packet[14]=255;throwAt="assert";break;
        case 10:break;case 11:recordRequested=1;break;
        case 12:checking=0x100;blocks[1][0]=19;break;case 13:checking=0x80000000;blocks[1][0]=33;break;
        case 14:checking=1;blocks[1][0]=19;packet[14]=255;mode=3;break;
        case 15:mode=4;break;case 16:throwAt="duplicateAfter";break;case 17:missing="duplicate";break;
        case 18:recordRequested=1;missing="record";break;case 19:recordRequested=1;throwAt="record";break;
        case 20:throwAt="disconnect10";break;case 21:length=13;break;case 22:packet[1]=138;break;
        case 23:nullPacket=true;length=0;break;case 24:length=0;break;
        case 25:zonePending=0xffffffff;break;case 26:prefill=3;break;case 27:mode=32;break;
        case 28:packet[14]=255;missing="assert";break;case 29:checking=1;blocks[1][0]=19;missing="assert";break;
        case 30:checking=0xffffffff;break;case 31:checking=0x100;blocks[1][0]=33;packet[14]=8;prefill=2;recordRequested=0x100;break;
        case 32:server=true;nullPacket=true;length=0;checking=0x100;blocks[1][0]=19;recordRequested=1;missing="all";break;
        case 33:zonePending=5;length=0;checking=0x100;blocks[1][0]=19;recordRequested=1;missing="all";break;
        case 34:break;case 35:recordRequested=1;break;case 36:checking=0x100;blocks[1][0]=19;mode=2;break;
        case 37:checking=0xffffffff;blocks[1][0]=33;break;case 38:recordRequested=1;mode=8;break;
        case 39:missing="run";break;case 40:throwAt="run";break;case 41:length=8;recordRequested=1;break;
        case 42:length=4;recordRequested=1;break;
        case 43:length=68;std::fill(packet.begin()+8,packet.begin()+68,'A');break;
        case 44:length=69;std::fill(packet.begin()+8,packet.begin()+68,'A');packet[68]=0;break;
        case 45:length=68;std::fill(packet.begin()+8,packet.begin()+67,'A');packet[67]=0;break;
        case 46:packet[8]=0;break;case 47:checking=0x100;blocks[1][0]=19;missing="assert";break;
        case 48:recordRequested=0x80000000;break;case 49:recordRequested=1;missing="record";break;
        case 50:length=0;break;case 51:recordRequested=1;mode=32;break;case 52:mode=16;break;
        case 53:checking=0x100;blocks[1][0]=19;mode=2;break;case 54:nullPacket=true;length=0;break;
        case 55:length=4;recordRequested=1;missing="record";break;
        default:throw std::invalid_argument("상태 시작 관측 입력 번호");
        }
        for(unsigned i=0;i<prefill;++i)issued.push_back(copies.Adopt({std::uint8_t(i+1),0xa5,0})); // 실제 소유 할당으로 다음 token을 구별한다.
    }
    // 원래 패킷 저장소에 명시 주소와 NUL만 쓴다.
    void Address(const std::string& text){std::copy(text.begin(),text.end(),packet.begin()+8);packet[8+text.size()]=0;}
    // 선택한 실제 API에 전달할 NULL/부분 span이며 전체 물리는 별도로 보존한다.
    std::span<std::uint8_t> Packet(){return nullPacket?std::span<std::uint8_t>{}:std::span(packet).first(length);}
    // 실제 모든 물리·현재 전역·발급 token/소유 BYTE와 등록 대여 관측이다.
    std::string State(const PacketRegistrationTable& table,const PacketRegistrationLease& lease) const {
        std::ostringstream out;out<<"{\"state\":"<<Quote(Hex({reinterpret_cast<const std::uint8_t*>(blocks.data()),sizeof(blocks)}))<<",\"packet\":"<<Quote(Hex(packet))<<",\"checking\":"<<checking<<",\"zonePending\":"<<zonePending<<",\"gamePort\":"<<gamePort<<",\"subscriber\":"<<subscriber<<",\"recordRequested\":"<<recordRequested<<",\"server\":"<<(server?"true":"false")<<",\"callbackActive\":"<<(table.ConnectionCallbackActive()?"true":"false")<<",\"leaseActive\":"<<(lease.Active()?"true":"false")<<",\"copies\":[";
        for(std::size_t i=0;i<issued.size();++i){if(i)out<<',';out<<"{\"token\":"<<issued[i]<<",\"bytes\":"<<Quote(Hex(*copies.Acquire(issued[i])))<<"}";} // 실제 장부에서 다시 pin해 전체 원문을 읽는다.
        out<<"],\"records\":[";for(std::size_t i=0;i<records.size();++i){if(i)out<<',';out<<Quote(records[i]);}out<<"]}";return out.str(); // 성공한 기록 선택만 원래 순서로 남긴다.
    }
    // 해당 실제 장치 진입만 기록하고 명시한 외부 실패를 던진다.
    void Event(const std::string& kind,const std::string& value=""){events.push_back(kind+value);if(throwAt==kind)throw std::runtime_error("hook:"+kind);}
};
// 실제 등록/복제와 같은 참조 상태에서 observer/두 수신 중 선택한 공개 몸체만 실행한다.
void Run(unsigned id){
    Scene s(id);auto table=std::make_shared<PacketRegistrationTable>(OriginalEdition::Patch1078);auto actor=std::make_shared<std::uint32_t>(id);auto lease=table->BindSession(actor);
    PacketDispatchHooks boundary;boundary.now=[]()->std::uint32_t{throw std::logic_error("미선택 시계");};boundary.record=[](auto&,auto,auto){throw std::logic_error("미선택 수신 기록");};boundary.terminate=[](auto&){throw std::logic_error("미선택 종료");};boundary.close=boundary.terminate;boundary.release=boundary.terminate;RawPacketDispatch dispatch(OriginalEdition::Patch1078,std::move(boundary),table);
    StateBattleStartGlobals globals{{s.blocks[0],s.blocks[1],s.blocks[2],s.blocks[3],s.blocks[4]},s.zonePending,s.gamePort,s.subscriber,s.recordRequested,RawCheckingFlag(s.checking)};StateBattleStartHooks hooks;
    hooks.assertion=[&](auto expression,auto file,auto line){s.Event("assert",":"+std::string(expression)+":"+std::string(file)+":"+std::to_string(line));if((s.mode&1)&&line==0x48f)s.packet[14]=2;if((s.mode&2)&&line!=0x48f){s.blocks[1][0]=33;s.gamePort=7010;s.subscriber=0x1234;s.recordRequested=1;s.blocks[4][23]=0xa1b2c3d4;Put(s.packet,s.operation=="zone"?10:4,0x12345678);}};
    hooks.duplicate=[&](auto packet){s.Event("duplicate",":"+std::to_string(s.blocks[4][0])+":"+std::to_string(s.blocks[4][31]));const auto token=s.copies.Duplicate(packet,*table);if(token)s.issued.push_back(token);s.Event("copied",":"+std::to_string(token));if(s.throwAt=="duplicateAfter")throw std::runtime_error("hook:duplicateAfter");if(s.mode&4){s.zonePending=0xffffffff;s.gamePort=7777;s.subscriber=0xabcd;s.recordRequested=0x100;Put(s.packet,10,0x0badf00d);}return token;};
    hooks.openRecord=[&](auto name){s.Event("record",":"+std::string(name));s.records.emplace_back(name);if(s.mode&8){s.Address("ipx,1");s.gamePort=65535;hooks.run=[&]{s.Event("runReplacement",":"+std::to_string(s.blocks[3][0])+":"+std::to_string(s.blocks[3][31]));s.blocks[4][0]=24;};}};
    hooks.disconnect=[&](auto sender){s.Event("disconnect"+std::to_string(sender));};
    hooks.run=[&]{s.Event("run",":"+std::to_string(s.blocks[3][0])+":"+std::to_string(s.blocks[3][31]));if(s.mode&16){s.blocks[3][0]=8;s.blocks[4][0]=9;s.zonePending=17;}};
    if(s.missing=="assert"||s.missing=="all")hooks.assertion={};if(s.missing=="duplicate"||s.missing=="all")hooks.duplicate={};if(s.missing=="record"||s.missing=="all")hooks.openRecord={};if(s.missing=="run"||s.missing=="all")hooks.run={};if(s.missing=="all")hooks.disconnect={};
    dispatch.ObservePacket(0x1a,[&](auto packet,auto sending){s.Event("observer",":"+std::to_string(sending)+":"+(table->ConnectionCallbackActive()?"1":"0"));ObserveBattleStartZone(packet,sending,hooks);});
    const auto input=s.State(*table,*lease);std::string error="none";
    const auto selected=[&]{if(s.operation=="observe")ObserveBattleStartZone(s.Packet(),s.sending,hooks);else if(s.operation=="zone")ReceiveBattleStartZone(s.Packet(),globals,hooks);else ReceiveBattleStartPeer(s.Packet(),globals,s.server,hooks);};
    try{selected();if(s.mode&32)selected();}catch(const std::out_of_range&){error="range";}catch(const std::invalid_argument&){error="type";}catch(const std::logic_error&){error="logic";}catch(const std::runtime_error& failure){error=failure.what();}
    std::cout<<"{\"id\":"<<id<<",\"operation\":"<<Quote(s.operation)<<",\"sending\":"<<s.sending<<",\"length\":"<<s.length<<",\"nullPacket\":"<<(s.nullPacket?"true":"false")<<",\"prefill\":"<<s.prefill<<",\"mode\":"<<s.mode<<",\"missing\":"<<Quote(s.missing)<<",\"throwAt\":"<<Quote(s.throwAt)<<",\"input\":"<<input<<",\"result\":"<<s.State(*table,*lease)<<",\"error\":"<<Quote(error)<<",\"events\":[";
    for(std::size_t i=0;i<s.events.size();++i){if(i)std::cout<<',';std::cout<<Quote(s.events[i]);}std::cout<<"]}\n"; // 실제 전체 결과/호출 순서를 한 행에 고정한다.
}
}
// 56개 고정 입력은 각각 독립 실제 표/장부에서 실행한다.
int main(){try{for(unsigned id=0;id<56;++id)Run(id);}catch(const std::exception& error){std::cerr<<error.what();return 1;}return 0;} // 게임/GUI/소켓을 열지 않는다.
