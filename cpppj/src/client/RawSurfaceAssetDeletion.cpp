// 현재 자산의 실제 VT+14/+18/+34를 같은 장기 삭제 부모에 연결한다.
#include "client/RawSurfaceWorld.h"
#include "o/RawOutpostLifecycle.h" //두목록제거와현재영역갱신뒤실제Damageable부모를재사용한다.
#include <array> // 보호 PE에서 읽은83개 생성자 VT를 고정 메타데이터로 보관한다.
#include <stdexcept>
#include <string>

namespace netstorm::client { // 실제 Pool/전역만 사용하며 임시 World나 Session을 생성하지 않는다.
namespace { // 주소는 가상 선택용 정수이며 호스트 함수 포인터로 실행하지 않는다.
// 자산 가상 표 주소와 그 삭제 처리 선택값을 담는 표 항목이다.
struct NativeAssetDeletionEntry {
    std::uint32_t table; // 현재 raw 슬롯의 VT DWORD다.
    std::uint32_t pre; // 원본 VT+14의 실제 전처리 진입점이다.
    std::uint32_t post; // 원본 VT+18의 실제 후처리 진입점이다.
    std::uint32_t notice; // 원본 VT+34의 실제 부모 삭제 통지 진입점이다.
};
#include "AssetDeletionVtables.inc"

// 효과를 호출하는 시점의 VT를 읽으며 TYPE/owner/상태로 가상 선택을 바꾸지 않는다.
const NativeAssetDeletionEntry& CurrentAssetDeletionEntry(const o::SidPool& pool,o::Sid sid) {
    const auto raw=pool.Slot(sid);
    const auto table=std::uint32_t(raw[0])|(std::uint32_t(raw[1])<<8)|(std::uint32_t(raw[2])<<16)|(std::uint32_t(raw[3])<<24);
    for (const auto& entry:kNativeAssetDeletionEntries) if (entry.table==table) return entry; // 실제 생성자83개만 허용한다.
    throw std::logic_error("장기 자산 삭제의 미지 VT: "+std::to_string(table));
}
}

// 최초메뉴에서약한실제장치만연결하고이미선택된함수의수명은각호출이보유한다.
void RawSurfaceStorage::BindRegionLifecycle(std::function<void(o::Sid,std::uint32_t)> vortexOwner,std::function<void(o::Sid,std::uint32_t)> vortexPre,std::function<void(float,float)> region) {
    if (!UsesNativeTransmissionDevices() || borrowed_ || !vortexOwner || !vortexPre || !region || vortexOwner_ || vortexPre_ || regionChanged_) throw std::invalid_argument("장기 영역의 최초 Native 가상 장치 중복/누락");
    vortexOwner_=std::move(vortexOwner);vortexPre_=std::move(vortexPre);regionChanged_=std::move(region);
}

// 현재83자산의 통지만 소비하며 다른 Form은 기존 실제 Host 분배로 남긴다.
bool RawSurfaceStorage::NotifyAssetDependency(o::Sid receiver,o::Sid parent,std::uint32_t value) {
    if (!UsesNativeTransmissionDevices()) throw std::logic_error("장기 자산 통지의 Native 판본 계약");
    const auto raw=pool.Slot(receiver);const auto table=std::uint32_t(raw[0])|(std::uint32_t(raw[1])<<8)|(std::uint32_t(raw[2])<<16)|(std::uint32_t(raw[3])<<24);
    for (const auto& entry:kNativeAssetDeletionEntries) { // TYPE/owner/상태를 읽지 않고 실제 현재 가상표만 선택한다.
        if (entry.table==table) { EmitDefaultAssetEffect({o::SquidDestroyEffect::ReleaseDependent,receiver,parent,value});return true; }
    }
    return false;
}

// 공통/표면/피해가능 객체/간헐천과 여섯 전용 통지는 기존 실제 몸체를 공유한다.
void RawSurfaceStorage::EmitDefaultAssetEffect(const o::SquidDestroyEvent& event) {
    if (!UsesNativeTransmissionDevices()) throw std::logic_error("장기 자산 가상 효과의 Native 판본 계약");
    const auto& entry=CurrentAssetDeletionEntry(pool,event.sid);
    if (event.effect==o::SquidDestroyEffect::ReleaseDependent) {
        if (entry.notice==0x0041c100U) return; // 실제77VT의 빈 ret8이며 상태·TYPE·통지 인자를 추가로 읽지 않는다.
        if (entry.notice==0x0048f0a0U) { DestroyAsset(event.sid,0);return; } // 실제 세 VT는 두 인자를 무시하며 서버 관문 없이 현재 가상10(flags0)을 부른다.
        if (entry.notice==0x0045b4a0U || entry.notice==0x0045b5b0U || entry.notice==0x0045b680U) { NotifyAviaryHome(event.sid,entry.notice);return; }
        throw std::logic_error("장기 자산의 전용 부모 삭제 통지 미연결: "+std::to_string(entry.notice));
    }
    const bool pre=event.effect==o::SquidDestroyEffect::PreDestroy;
    if (!pre && event.effect!=o::SquidDestroyEffect::PostDestroy) throw std::logic_error("장기 자산의 가상 삭제 효과 종류 오류");
    const auto method=pre ? entry.pre:entry.post;
    switch (method) {
    case 0x0044a4d0U:DaisDeletion().AltarPre(event.sid,event.flags);return; // 제단의 현재 다이스/추상 룬 정리 뒤 실제 부모다.
    case 0x0044afd0U:DaisDeletion().DaisPre(event.sid,event.flags);return; // 다이스의 현재 제단/604/참여 상태와 실제 부모다.
    case 0x00449580U:DaisDeletion().DaisPost(event.sid,event.flags);return; // 실제 Player SID 두 쌍을 정리한 뒤 전체 Damageable이다.
    case 0x00448b60U:DamageablePost().PostDestroy(event.sid,event.flags);return; // 실제 제단 Post의 단일 tail jump를 그대로 공유한다.
    case 0x004919b0U:PriestPre().PreDestroy(event.sid,event.flags);return; // 현재 사제 목록/보호막 조회와 실제 Carrier 부모를 공유한다.
    case 0x004906c0U:PlayerPreDestroy(event.sid,event.flags);return; // 공통 Pre 앞뒤에 실제 현재 Player SID/flags를 다시 읽고 쓴다.
    case 0x0049a4a0U:ResidencePostDestroy(event.sid,event.flags);return; // 같은 실제50칸 거주 구역 목록과 공통 Post다.
    case 0x00450920U:DudePostDestroy(event.sid,event.flags);return; // 기존30칸 population 제거 본체를 장기로 사용한다.
    case 0x0042ae80U:BalloonBody().PreDestroy(event.sid,event.flags);return; // 그림자 우선 삭제와 현재 Carrier 부모를 같은 장기 본체에서 실행한다.
    case 0x0045e7e0U:FlyerPre().PreDestroy(event.sid,event.flags);return; // 실제 세 VT만 같은 WORD 대상 정리·Damageable 부모를 선택한다.
    case 0x0041e960U:BombPre().PreDestroy(event.sid,event.flags);return; //실제Point Blast의자연폭발관문뒤현재소리와공통부모를같은장기본문에서선택한다.
    case 0x00457990U:FenceLifetime().PreDestroy(event.sid,event.flags);return; //같은장기이웃/정리/두Regular뒤실제Damageable부모를호출한다.
    case 0x0048edf0U:IceTower().PostDestroy(event.sid,event.flags);return; //실제완성형세VT의현재역할/로딩/표면/재성장과Damageable부모다.
    case 0x0048eb80U:IceTower().GrowingPostDestroy(event.sid,event.flags);return; //성장형은일반Damageable후처리를추가하지않는다.
    case 0x004dca50U: { //네실제신전은같은전체장기부모를선택한다.
        const auto preBody=vortexPre_;if (!preBody) throw std::logic_error("장기 신전의 실제 삭제 전처리 미결합");preBody(event.sid,event.flags);return;
    }
    case 0x00455840U: { //Outpost는실제두목록제거뒤에만현재투표/부모를선택한다.
        o::OutpostPreDestroyHooks hooks;hooks.regionChanged=[this](auto x,auto y) { const auto update=regionChanged_;if (!update) throw std::logic_error("장기 Outpost의 실제 영역 갱신 미결합");update(x,y); };
        hooks.damageablePre=[this](auto sid,auto flags) { DamageablePre().PreDestroy(sid,flags); };
        o::RawOutpostLifecycle::PreDestroyNative(pool,sidLists.outposts,sidLists.residences,event.sid,event.flags,hooks);return;
    }
    case 0x0041f910U: //실제오벨리스크의단일jmp는현재공통Pre와동일한인자/순서를사용한다.
    case 0x004b0950U:CommonDeletion().PreDestroy(event.sid,event.flags);return;
    case 0x004b0840U:CommonDeletion().PostDestroy(event.sid,event.flags);return;
    case 0x0044b4b0U: // 실제 Damageable의 가상 전처리다. 내부44afd0과 구별한다.
    case 0x00484f80U:DamageablePre().PreDestroy(event.sid,event.flags);return; // Nugget의 실제 단일 점프 thunk다.
    case 0x0044b9e0U:DamageablePost().PostDestroy(event.sid,event.flags);return;
    case 0x00426890U:CarrierPre().PreDestroy(event.sid,event.flags);return; //실제다섯Carrier VT가같은장기finder/보충부모를사용한다.
    case 0x004221b0U: // 다리의 고유 전처리다.
    case 0x00422300U: // 다리의 고유 후처리다.
    case 0x00442240U: // 섬의 고유 전처리다.
    case 0x00442640U:SurfaceLifetime().Hooks().emit(event);return; // noIsland의 고유 후처리다.
    case 0x00485580U:GeyserLifetime().PreDestroy(event.sid,event.flags);return;
    case 0x00485540U:GeyserLifetime().PostDestroy(event.sid,event.flags);return;
    default:throw std::logic_error("장기 자산의 전용 삭제 몸체 미연결: "+std::to_string(method));
    }
}
}
