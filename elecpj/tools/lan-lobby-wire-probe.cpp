// 제품 LAN 대기실 cpp를 같은 번역 단위에 포함해 지역 wire 함수 자체를 콘솔에서 관측한다. Host/Join/Poll은 호출하지 않는다.
#include "client/LanBattleLobby.cpp"
#include <iostream>
#include <sstream>
#include <iomanip>
// 관측 입력/출력만 작성하는 지역 도구다. 제품의 계산을 복제하지 않는다.
namespace {
using Bytes=std::vector<std::uint8_t>; // 원문 span에 직접 빌려 줄 명시 BYTE 입력이다.
// 고정 ASCII TSV에 전체 원시 바이트를 기록한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream output;for(const auto byte:bytes)output<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(byte);return bytes.empty()?"-":output.str();} // 각 BYTE의 두 hex만 쓴다.
// 원문 문자열을 UTF-8로 재해석하지 않고 같은 BYTE로 관측한다.
std::string HexText(std::string_view text){return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()});}
// 명시 입력 문자열의 전체 BYTE 사본이다. 종료 NUL을 임의로 추가하지 않는다.
Bytes Data(std::string_view text){return {text.begin(),text.end()};}
// 같은 원문 함수의 반환/예외 종류와 실제 변경된 전체 입력을 한 행에 기록한다.
void Case(std::string_view id,std::string_view op,Bytes data,std::uint32_t a=0,std::uint32_t b=0,std::uint32_t c=0,std::string text={}){
    const auto input=Hex(data)+(op=="Copy"?"|"+HexText(text):"");std::string outcome="ok",result="-";
    try{
        if(op=="Envelope")result=Hex(netstorm::client::Envelope(static_cast<netstorm::client::LobbyCommand>(a),b,data));
        else if(op=="Read")result=std::to_string(netstorm::client::Read(data,a,b));
        else if(op=="Put")netstorm::client::Put(data,a,c,b);
        else if(op=="Text")result=HexText(netstorm::client::Text(data,a,b));
        else if(op=="Name")netstorm::client::Name({reinterpret_cast<const char*>(data.data()),data.size()});
        else if(op=="Ports")netstorm::client::Ports(a,b);
        else if(op=="Copy")netstorm::client::Copy(data,a,b,text);
        else if(op=="Peer")result=HexText(netstorm::client::Peer(data,b));
        else if(op=="Advertised")result=std::to_string(netstorm::client::AdvertisedPort({reinterpret_cast<const char*>(data.data()),data.size()}));
        else throw std::logic_error("관측 op 미등록");
    }catch(const std::out_of_range&){outcome="range";}catch(const std::invalid_argument&){outcome="type";}catch(const std::logic_error&){outcome="logic";}
    std::cout<<id<<'\t'<<op<<'\t'<<input<<'\t'<<a<<'\t'<<b<<'\t'<<c<<'\t'<<outcome<<'\t'<<result<<'\t'<<Hex(data)<<'\n';
}
// 실제 불변 경로 생성/조회/fallback과 정렬 결과를 기록한다.
void Routes(std::string_view id,std::vector<std::pair<std::uint32_t,std::uint32_t>> input,std::uint32_t query,std::uint32_t fallback){
    std::ostringstream source,output;for(const auto& [subscriber,port]:input)source<<subscriber<<':'<<port<<';';std::string outcome="ok",result="-"; // 넓은 입력값을 먼저 보존한다.
    try{const netstorm::client::LanBattleRoutes routes(input);for(const auto& entry:routes.Entries())output<<entry.subscriber<<':'<<entry.port<<';';const auto found=routes.Find(query);output<<'|'<<(found?std::to_string(*found):"null")<<'|'<<routes.Resolve(query,fallback);result=output.str();}catch(const std::invalid_argument&){outcome="type";}
    std::cout<<id<<"\tRoutes\t"<<(source.str().empty()?"-":source.str())<<'\t'<<query<<'\t'<<fallback<<"\t0\t"<<outcome<<'\t'<<result<<"\t-\n";
}
}
// 유한 명시 입력만 순서대로 실행한다. 실제 게임/소켓/World/시각/난수는 실행하지 않는다.
int main(){
    for(std::uint32_t command: {0U,1U,2U,3U,4U,5U,255U}){Case("env"+std::to_string(command),"Envelope",Bytes{0,255,78,82,76,49,0,128},command,6801);Case("empty"+std::to_string(command),"Envelope",{},command,0xffffffffU);} // 모든 제어 번호와 범위 밖 enum의 실제 BYTE를 관측한다.
    Case("envBig","Envelope",Bytes(65530,0xa5),3,65536);
    const Bytes field{0x11,0x22,0x80,0xff,0,0x7f,0xa5}; // 비정렬/상위 BYTE/인접 stale 관측 입력이다.
    for(std::uint32_t width=0;width<=4;++width){Case("read"+std::to_string(width),"Read",field,1,width);Case("put"+std::to_string(width),"Put",field,1,width,0xfedcba98U);} // 유효한 DWORD 폭만 실행하며 미정의 shift는 만들지 않는다.
    Case("readEnd","Read",field,7,0);Case("readPast","Read",field,8,0);Case("readShort","Read",field,5,3);Case("putPast","Put",field,8,0,7);Case("putShort","Put",field,5,3,7);
    Case("text","Text",field,1,4);Case("textEmpty","Text",field,4,1);Case("textNoNul","Text",field,0,4);Case("textZero","Text",field,7,0);Case("textPast","Text",field,7,1);
    Case("copy","Copy",Bytes(10,0xa5),2,5,0,"Hi");Case("copyEmpty","Copy",Bytes(10,0xa5),9,1,0,"");Case("copyExact","Copy",Bytes(10,0xa5),2,2,0,"Hi");Case("copyPast","Copy",Bytes(10,0xa5),9,5,0,"X");Case("copyEmbedded","Copy",Bytes(10,0xa5),2,5,0,std::string("A\0B",3));
    const std::vector<Bytes> names{{},Data("A"),Data(" "),Bytes(31,'Z'),Bytes(32,'Z'),Bytes{'A',0,'B'},Bytes{'A',31,'B'},Bytes{'A',127,'B'},Bytes{'A',128,255}};std::uint32_t index=0;
    for(const auto& name:names)Case("name"+std::to_string(index++),"Name",name); // 이름의 길이/제어/상위 BYTE를 원문 함수로 판정한다.
    for(const auto& [lobby,game]:std::vector<std::pair<std::uint32_t,std::uint32_t>>{{6800,6801},{1,65535},{0,1},{1,0},{1,1},{65536,1},{1,65536},{0xffffffffU,1}})Case("ports"+std::to_string(index++),"Ports",{},lobby,game); // 넓은 포트 관문을 WORD 절삭 전에 관측한다.
    Bytes address(20,0xa5);address[4]=192;address[5]=168;address[6]=0;address[7]=17;Case("peer","Peer",address,0,6801);Case("peerZero","Peer",address,0,0);Case("peerWide","Peer",address,0,0xffffffffU);
    for(const auto text:{"127.0.0.1:6801","x:00080","x:0","x:65535","x:65536","x:9999999999999999999999","x:","x","x:-1","x:1a","x: 1","x:1:2"})Case("advertised"+std::to_string(index++),"Advertised",Data(text)); // 마지막 콜론과 매 단계 상한을 대조한다.
    Routes("routeEmpty",{},1,0xffffffffU);Routes("routeOne",{{0xffffffffU,65535}},0xffffffffU,7);Routes("routeSorted",{{7,6802},{1,6801},{2,6801}},2,0xffffffffU);Routes("routeAbsent",{{7,6802},{1,6801}},3,0xfedcba98U);Routes("routeDuplicate",{{7,6802},{7,6803}},7,9);Routes("routeZeroId",{{0,6801}},1,9);Routes("routeZeroPort",{{7,0}},7,9);Routes("routeWide",{{7,65536}},7,9);Routes("routeMax",{{8,8},{7,7},{6,6},{5,5},{4,4},{3,3},{2,2},{1,1}},8,0);Routes("routeNine",{{1,1},{2,2},{3,3},{4,4},{5,5},{6,6},{7,7},{8,8},{9,9}},9,0);
}
