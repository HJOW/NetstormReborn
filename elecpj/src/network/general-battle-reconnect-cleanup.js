// CPP RawCampaignSessionLogin::CleanupReconnectClients(004a7510)의 현재 객체 정리다.
// 사용: cleanupGeneralBattleReconnectClients(owner). 같은 Session의 HP/SP·TYPE·가상 count·World 삭제를 순서대로 빌린다.
export function cleanupGeneralBattleReconnectClients(owner) {
    const pool = owner.core.pool; // 원문은 client 영역 SID5..14999만 순서대로 훑는다.
    if (pool.capacity < 15000) throw new RangeError('PATCH 재접속 client SID 물리 누락');
    for (let sid = 5; sid < 15000; sid++) { // 각 효과 뒤 같은 실제 슬롯의 현재 TYPE/표식을 다시 읽는다.
        const raw = pool.physical(sid); // 독립 사본이 아닌 현재50BYTE를 빌려 환불의 부분 효과를 보존한다.
        if ((raw[11] & 7) || raw[10] < 70 || !(raw[40] & 1)) continue;
        owner.hp.addSp(owner.playerState.battleOwner, Math.fround(owner.hp.typeCostUnits(raw[10])));
        const type = owner.core.types[raw[10]]; // 환불/표시 효과가 바꿀 수 있는 현재 TYPE은 환불 뒤에 조회한다.
        if (!type) throw new RangeError('재접속 정리 현재 TYPE 물리 범위');
        if ((type.flags2 & 0x4000) && (raw[40] & 8) && owner.rewardCount(sid) > 0) continue;
        owner.world.destroy(sid, 0); // 실제 가상+10/인자0만 사용하며 별도 SID 반납이나 실패 복구를 덧붙이지 않는다.
    }
}
