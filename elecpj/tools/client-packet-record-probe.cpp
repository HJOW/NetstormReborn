// 실제 CPP ClientPacketRecord의 사용자 FILE 바이트/부분 쓰기와 요청 DWORD를 console에서 관측한다.
#include "client/ClientPacketRecord.h"
#include "platform/Utf8Path.h"
#include <array>
#include <filesystem>
#include <fstream>
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 실제 파일을 닫은 뒤 BYTE를 읽으며 기대 접두를 재계산하지 않는다.
// 사용자 파일의 실제 BYTE만 소문자 hex로 내보낸다.
std::string Hex(const std::filesystem::path& file) { std::ifstream input(file,std::ios::binary);if(!input)throw std::runtime_error("관측 FILE 읽기 실패");std::ostringstream text;char byte;while(input.get(byte))text<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(static_cast<unsigned char>(byte));return text.str(); } // 실제 파일 끝까지 순서대로 읽는다.
// 선택한 제품 예외의 유무만 관측하고 원문 기록 효과는 그대로 둔다.
template<class F> bool Failed(F operation) { try{operation();return false;}catch(const std::exception&){return true;} }
}
// 새 임시 사용자 루트 하나만 받아 원본/설치/기존 자료에 쓰지 않는다.
int main(int argc,char** argv) { try {
    if(argc!=2)return 2;const netstorm::platform::UserDataRoot user(netstorm::platform::PathFromUtf8(argv[1]));const auto frame=std::make_shared<netstorm::o::FrameTime>();netstorm::client::ClientPacketRecord record(frame,user);netstorm::o::PacketConnection node;node.sender=static_cast<std::uint32_t>(-7);node.address[4]=192;node.address[5]=168;node.address[6]=1;node.address[7]=5;const std::array<std::uint8_t,7> first{1,39,7,0,128,255,0};const std::array<std::uint8_t,4> second{1,39,4,0},bad{1,39,12,0};
    record.Write(true,node,{},0);std::cout<<"disabled\t"<<record.Requested()<<'\t'<<!std::filesystem::exists(user.Root())<<'\n';record.Requested()=7;std::string name="../기록.bin";name.push_back('\0');name+="ignored";record.Open(name);frame->wall=1.25;frame->number=0x100000002ULL;record.Write(true,node,first,1);frame->wall=-2.5;frame->number=0xffffffffULL;node.sender=11;node.address[4]=127;node.address[5]=0;node.address[6]=0;node.address[7]=1;record.Write(false,node,second,65535);record.Close();std::cout<<"two\t"<<Hex(user.Diagnostics()/netstorm::platform::PathFromUtf8("기록.bin"))<<'\t'<<record.Requested()<<'\n';
    record.Open("partial.bin");const auto partial=Failed([&]{record.Write(false,node,bad,4);});record.Close();std::cout<<"partial\t"<<partial<<'\t'<<Hex(user.Diagnostics()/"partial.bin")<<'\n';record.Open("short.bin");const auto shortPacket=Failed([&]{record.Write(true,node,std::span(first).first(2),7);});record.Close();std::cout<<"short\t"<<shortPacket<<'\t'<<Hex(user.Diagnostics()/"short.bin")<<'\n';
    std::filesystem::create_directory(user.Diagnostics()/"blocked");record.Open("blocked");const auto missing=Failed([&]{record.Write(false,node,second,4);});record.Close();record.Write(false,node,{},0);std::cout<<"missing\t"<<missing<<'\t'<<record.Requested()<<'\n';const auto invalid=Failed([&]{record.Open(".");});const auto noFile=Failed([&]{record.Write(false,node,second,4);});record.Close();std::cout<<"invalid\t"<<invalid<<'\t'<<noFile<<'\t'<<record.Requested()<<'\n';
    return 0;
}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
