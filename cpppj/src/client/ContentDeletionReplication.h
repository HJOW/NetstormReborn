// 실제 LAN 삭제에서 서버의 내용물 선지급 억제를 같은 삭제 프레임에 보존한다.
#pragma once
#include "o/SidPool.h"
#include <cstdint>

namespace netstorm::client { // 11.01 Client 연결부에만 적용하며 원본 writer/수명 몸체는 보존한다.
// 삭제 WORD의 상위 비트4000으로 전달하는 억제 표식이다. 원본의 최근 표식 하위4비트와 겹치지 않는다.
inline constexpr std::uint32_t kContentPaidDeletion=0x40000000U;
// 현재 VT로 실제 PATCH Content를 고르고 다른 자산의 같은 오프셋을 지급 상태로 해석하지 않는다.
inline bool IsReplicatedContent(const o::SidPool& pool,o::Sid sid) {
    if (pool.Edition()!=o::OriginalEdition::Patch1078) return false;
    const auto raw=pool.Slot(sid);const auto table=std::uint32_t(raw[0])|(std::uint32_t(raw[1])<<8)|(std::uint32_t(raw[2])<<16)|(std::uint32_t(raw[3])<<24);
    return table==0x512208U;
}
// 서버 preDestroy 뒤 아직 반납되지 않은 내용물의+22를 기존 삭제 flags에 덧붙인다.
inline std::uint32_t ContentDeletionFlags(const o::SidPool& pool,o::Sid sid,std::uint32_t flags) {
    return IsReplicatedContent(pool,sid) && pool.Slot(sid)[22] ? flags|kContentPaidDeletion:flags;
}
// 원격 가상 삭제 전에 서버의 억제 값을 복원한다. 표식이 없으면 원래 지급/부모 dead 판정을 유지한다.
inline void RestoreContentDeletionPaid(o::SidPool& pool,o::Sid sid,std::uint32_t flags) {
    if ((flags&kContentPaidDeletion) && IsReplicatedContent(pool,sid)) pool.AllocatedBytes(sid)[22]=1;
}
}
