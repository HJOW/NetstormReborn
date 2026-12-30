// 원본 송금의 금액 조회·플래그 분기·SP와 지갑을 별도 상태로 보존한다.
#include "client/SendMoneyInput.h"
#include "o/OriginalText.h"
#include "o/ConfigInterface.h"
#include <array>
#include <bit>
#include <cmath>
#include <stdexcept>
#include <string>
#include <utility>

namespace netstorm::client { // 실제 입력 사건만 처리하며 메뉴 생성 조건을 실행에 덧붙이지 않는다.
namespace { // 도달한 경계와 정수 패킷 작성만 지역화한다.
// 선택된 경계가 없으면 그 자리에서 실패하며 이미 발생한 효과를 되돌리지 않는다.
template<class Function> const Function& Need(const Function& function) { if (!function) throw std::logic_error("Send Money 실제 장치 미연결");return function; }
// 원본 _ftol의64비트 절삭 후 하위DWORD를 쓰며 불확정 정수의 하위DWORD는0이다.
std::int32_t Amount(float value) { const double exact=value;if (!std::isfinite(exact) || exact>=9223372036854775808.0 || exact< -9223372036854775808.0) return 0;return std::bit_cast<std::int32_t>(static_cast<std::uint32_t>(static_cast<std::int64_t>(exact))); }
// 같은 고정/All/X의 플래그 분기를 공유하되 All에는 원문에 없는 inSingle 진단을 넣지 않는다.
void Transfer(std::uint32_t target,std::int32_t amount,bool diagnose,const SendMoneyHooks& h,std::string_view source,std::uint32_t line) {
    const auto flags=Need(h.flags)(target);const auto negative=static_cast<float>(std::bit_cast<std::int32_t>(0U-std::bit_cast<std::uint32_t>(amount))); // 원본 DWORD neg 뒤 signed fild다.
    if (flags&0x20U) {
        if (diagnose && Need(h.checking)() && !Need(h.mission)()) { if (h.assertionAt) h.assertionAt("inSingle",source,line);else Need(h.assertion)(); }
        Need(h.addLocal)(negative);Need(h.wallet)(target,amount);
    } else if (flags&1U) {
        Need(h.addOwner)(Need(h.local)(),negative);
        std::array<std::uint8_t,11> packet{1,0x6c,11,0,static_cast<std::uint8_t>(target),static_cast<std::uint8_t>(Need(h.local)()),0}; //0040af90 초기 헤더와 실제 송금 kind0이다.
        const auto value=std::bit_cast<std::uint32_t>(amount);
        for (std::size_t byte=0;byte<4;++byte) packet[7+byte]=static_cast<std::uint8_t>(value>>(8*byte)); //원본 비정렬 signed 금액을 낮은 BYTE부터 쓴다.
        Need(h.send)(packet);
    }
}
}
bool IsSendMoneyCommand(std::uint32_t code) { //실제 입력 코드의 하위26비트만 비교한다.
    code&=0x03ffffffU;return code==0x02000120U || code==0x02000108U || code==0x020000ecU || code==0x02000100U || code==0x0200012bU || code==0x02000118U;
}
std::uint32_t SendMoneyScriptCode(std::string_view name) { // 원본 이름표의 확인 버튼 연결을 복원한다.
    // 원본 여섯 이름은 고정300/700/1000·X 입력·All 확인/실행의 서로 다른 명령이다.
    static constexpr std::array<std::pair<std::string_view,std::uint32_t>,6> names{{
        {"send300bucks",0x02000120U},{"send700bucks",0x02000108U},{"sendbucks",0x020000ecU},
        {"sendxbucks",0x02000100U},{"sendallbucks2",0x0200012bU},{"sendallbucks",0x02000118U}}};
    const auto key=o::AsciiLower(name);
    for (const auto& [label,code]:names) if (key==label) return code; // 숫자 메뉴와 같은 코드를 기존 입력 큐로 보낸다.
    return 0xffffffffU;
}
// 송금 명령 사건을 처리해 금액 입력 창을 열거나 송금을 실행한다.
bool DispatchSendMoneyInput(const InputEvent& event,const SendMoneyHooks& h) {
    const auto code=event.code&0x03ffffffU;if (!IsSendMoneyCommand(code)) return false;if (event.code&0x80000000U) return true;
    const auto target=std::bit_cast<std::uint32_t>(event.y);
    if (code==0x02000100U) { Need(h.numberDialog)(target);return true; }
    if (code==0x0200012bU) { Need(h.askAll)(target);return true; }
    if (code==0x02000118U) {
        if (Need(h.canAfford)(Need(h.money)())) Transfer(target,Amount(Need(h.money)()),false,h,{},0);
        return true;
    }
    const auto amount=code==0x02000120U ? 300 : code==0x02000108U ? 700 : 1000;
    const auto line=code==0x02000120U ? 0x913U : code==0x02000108U ? 0x8e9U : 0x8c2U; // 원문 고정300/700/1000의 서로 다른 Userinput.cpp 진단줄이다.
    if (Need(h.canAfford)(static_cast<float>(amount))) Transfer(target,amount,true,h,".\\Userinput.cpp",line);return true;
}
// 입력한 첫 줄의 금액이 가진 돈 안에서 유효하면 송금을 확정한다.
std::uint32_t ConfirmSendMoney(const std::uint32_t& target,std::string_view text,const SendMoneyHooks& h) {
    const auto line=text.substr(0,text.find('\n'));const std::string terminated(line);const auto amount=o::ConfigParseLong(terminated); // 원본 CopyText/첫LF/NUL 뒤 _atol 의미를 기존 CRT 파서로 유지한다.
    if (amount>0) {
        const auto visible=Need(h.known)() ? Need(h.money)() : 0.0F;
        if (static_cast<float>(amount)<=visible && Need(h.canAfford)(static_cast<float>(amount))) Transfer(target,amount,true,h,".\\Ui.cpp",0x61c);
    }
    return 1;
}
}
