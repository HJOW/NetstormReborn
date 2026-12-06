// CPP NativeMetaBattleOptions의 현재 CS/자기 참가자와 원문67h 복사·음향/NSInfo 순서를 옮긴다.
// 선택한 실제 장치만 도달 위치에서 요구한다.
function need(hook) { if (typeof hook !== 'function') throw new Error('메타67h 수신의 실제 장치 미연결'); return hook; }
// 같은 현재 BYTE/WORD/DWORD를 비정렬 little endian으로 읽는다.
function read(bytes, at, width = 4) { if (at > bytes.length || width > bytes.length - at) throw new RangeError('메타67h 수신의 실제 필드 부족'); let value = 0; for (let byte = 0; byte < width; byte += 1) value += bytes[at + byte] * 2 ** (8 * byte); return value >>> 0; } // 요청한 폭 밖의 BYTE는 읽지 않는다.

// 첫 전투/자기 참가자 뷰만 호출 끝까지 보유한다. 음향 뒤 packet 길이·현재 필드는 다시 읽는다.
export function receiveNativeMetaBattleOptions(challenge, packet, hooks) {
    const battle = challenge.battle(read(packet, 4, 1));
    if (!(read(battle, 0, 1) & 1)) { need(hooks.log)('ERROR in handleBattleOptions: battle ' + read(packet, 4, 1) + ' is not valid!\n'); return; }
    if (read(packet, 5, 2) > 160) { need(hooks.log)('ERROR in handleChalBattleOptions: option data too long\n[bufferLen == 160, optionLen == ' + read(packet, 5, 2) + ']\n'); return; }
    const own = challenge.participant(need(hooks.owner)());
    if (read(own, 0xa4) === read(packet, 4, 1) && (read(own, 0x64, 1) & 4)) return;
    need(hooks.guySound)(); const count = read(packet, 5, 2); let offset = 0;
    // 원문의 rep movsd처럼 네 source BYTE를 먼저 보관한 뒤 같은 목적지 DWORD를 쓴다.
    for (; offset + 4 <= count; offset += 4) {
        if (7 + offset > packet.length || 4 > packet.length - 7 - offset) throw new RangeError('메타67h source DWORD 부족'); const word = read(packet, 7 + offset);
        if (0x59 + offset > battle.length || 4 > battle.length - 0x59 - offset) throw new RangeError('메타67h destination DWORD 부족');
        // 같은 DWORD의 네 BYTE를 출력하며 겹친 다음 source는 선행 복사하지 않는다.
        for (let byte = 0; byte < 4; byte += 1) battle[0x59 + offset + byte] = word >>> (8 * byte);
    }
    // 나머지0..3BYTE도 각 source 읽기 뒤 목적지 범위를 확인한다.
    for (; offset < count; offset += 1) { const value = read(packet, 7 + offset, 1); if (0x59 + offset >= battle.length) throw new RangeError('메타67h destination BYTE 부족'); battle[0x59 + offset] = value; }
    battle[0x58] = read(packet, 5, 1); const ownBattle = read(own, 0xa4); if (ownBattle && ownBattle === read(packet, 4, 1)) need(hooks.refreshInfo)();
}
