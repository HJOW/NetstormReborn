// 실제 표면 TYPE의 숫자 비트와 문자열 바이트를 변경 없이 읽는다.
#include "observed-surface-types.h"
#include "o/RiftType.h"
#include <bit>
#include <cstdint>
#include <sstream>
#include <stdexcept>
#include <string_view>

namespace netstorm::observation { // 제품의 현재 값을 대여하는 검사 전용 범위다.
namespace { // 출력 보조 기능은 이 관측기에만 사용한다.
// 임의 바이트를 길이와 소문자 16진수로 출력해 NUL과 구분자를 보존한다.
void WriteText(std::ostringstream& out, std::string_view text) {
    if (text.size() > 1048576) throw std::range_error("TYPE 문자열 상한 초과");
    constexpr char hex[] = "0123456789abcdef"; // 바이트 두 자리에 사용한다.
    out << '\t' << text.size() << '\t';
    for (const unsigned char byte : text) out << hex[byte >> 4] << hex[byte & 15]; // 전체 원문 바이트를 출력한다.
}
}
// TYPE의 현재30 DWORD와 fromAsset 및 세 원문 문자열을 번호 순서대로 읽는다.
std::string DumpObservedSurfaceTypes(std::span<const o::RiftTypeRecord> types) {
    if (types.size() > 4096) throw std::range_error("TYPE 표 상한 초과");
    std::ostringstream out; // 게임 메모리와 분리된 관측 결과다.
    out << "netstorm_surface_types\t1\t" << types.size() << '\n';
    for (std::size_t index = 0; index < types.size(); ++index) { // 표의 모든 물리 원소를 순서대로 읽는다.
        const auto& t = types[index];
        out << "type\t" << index;
        const float floats[] = {t.cost,t.range,t.airDamagePerSecond,t.damagePerSecond,t.minUsage[0],t.minUsage[1],t.minUsage[2],t.maxUsage[0],t.maxUsage[1],t.maxUsage[2]};
        const std::int32_t signedValues[] = {t.maxHitPoints,t.zOrder,t.damageEffect,t.level,t.techBitIndex,t.theme,t.group,t.footX,t.footY,t.hotspotX,t.hotspotY,t.defaultFrame,t.useAirDamage,t.directions,t.frameCount};
        const std::uint32_t unsignedValues[] = {t.constructorAddress,t.flags1,t.flags2,t.containerListFlags,t.contentListFlags};
        for (const auto value : floats) out << '\t' << std::bit_cast<std::uint32_t>(value); // 단정도의 원래 비트를 보존한다.
        for (const auto value : signedValues) out << '\t' << static_cast<std::uint32_t>(value); // signed DWORD도 원래 비트로 쓴다.
        for (const auto value : unsignedValues) out << '\t' << value; // 생성자 식별자와 플래그를 주소로 해석하지 않는다.
        out << '\t' << static_cast<unsigned>(t.fromAsset);
        WriteText(out,t.name); WriteText(out,t.description); WriteText(out,t.kind); // 세 문자열은 서로 독립된 원문이다.
        out << '\n';
    }
    return out.str();
}
}
