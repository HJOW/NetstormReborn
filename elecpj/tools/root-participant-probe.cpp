// 실제 CPP188BYTE 참가자 생성자를 링크해 전체 바이트/현재 CRT clock 관측을 출력한다. 게임/GUI/소켓은 실행하지 않는다.
#include "root/ParticipantState.h"
#include <array>
#include <iomanip>
#include <iostream>
#include <optional>
#include <sstream>
#include <stdexcept>
#include <string>
#include <vector>

namespace { // 실제 생성자 입력/결과의 독립 TSV 직렬화만 담당한다.
// 실제 입력/전체 출력 바이트를 손실 없이 ASCII로 표현한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream text;for(const auto byte:bytes)text<<std::hex<<std::setw(2)<<std::setfill('0')<<static_cast<unsigned>(byte);return text.str(); }
// 현재 little endian DWORD를 관측한다. clock 필드는 입력 장치로 같은 관측값을 JS에 공급한다.
std::uint32_t Read(std::span<const std::uint8_t> bytes,std::size_t at) { return std::uint32_t(bytes[at])|(std::uint32_t(bytes[at+1])<<8U)|(std::uint32_t(bytes[at+2])<<16U)|(std::uint32_t(bytes[at+3])<<24U); }
}

// NULL/빈 이름·실제13제거문자·UTF-8·상위BYTE·39/40BYTE·첫NUL과 flags/id를 교차해96개를 관측한다.
int main() {
    const std::array<std::uint8_t,13> removed{46,63,61,40,41,91,93,126,34,96,59,58,32}; // 이름 입력에 제거 문자 전부를 직접 포함한다.
    std::string special="a";for(const auto byte:removed)special.push_back(static_cast<char>(byte));special+='b'; // 문자열 escape/문자셋 해석 차이를 배제한다.
    const std::vector<std::optional<std::string>> names{std::nullopt,std::string{},special,std::string("한글 사제"),std::string("\xff.x\x80",4),std::string(39,'A'),std::string(40,'B'),std::string("A\0B",3)}; // 실제 raw 이름 입력이다.
    const std::array<std::uint32_t,6> masks{0,1,0x200,0x100,0x1b00,0xffffffffU}; // 보존/제거할 실제 flags 비트를 교차한다.
    const std::array<std::uint8_t,6> identity{1,2,3,4,5,6};const std::array<std::uint8_t,10> core{10,11,12,13,14,15,16,17,18,19};const std::array<std::uint8_t,8> position{30,31,32,33,34,35,36,37}; // 고정 폭 원문 입력이다.
    std::uint32_t seed=0;std::cout<<"id\tsubscriber\tflags\tseed\tname\tresult\tclock\tbytes\n";
    for(const auto& name:names){ // 이름별로 같은 현재 buffer/시계 결과를 독립 관측한다.
        for(const auto flags:masks){ // 실제 허용 비트/금지200을 모두 관측한다.
            for(const auto id:{0U,0xffffffffU}){ // DWORD0/최댓값도 원문 그대로 쓴다.
                std::array<std::uint8_t,188> player{};for(std::size_t at=0;at<player.size();++at)player[at]=static_cast<std::uint8_t>(at*37+seed*11); // 미작성 영역이 드러나도록 고정 ramp로 채운다.
                const auto subscriber=0x12345678U+seed;std::string result="ok";std::optional<std::string_view> selected;if(name)selected=*name;
                try{netstorm::root::InitializeParticipant(player,id,subscriber,selected,identity,core,position,flags);}catch(const std::out_of_range&){result="range";}
                const auto encoded=name?Hex({reinterpret_cast<const std::uint8_t*>(name->data()),name->size()}):"-";std::cout<<id<<'\t'<<subscriber<<'\t'<<flags<<'\t'<<seed<<'\t'<<encoded<<'\t'<<result<<'\t'<<Read(player,0x6c)<<'\t'<<Hex(player)<<'\n';++seed;
            }
        }
    }
}
