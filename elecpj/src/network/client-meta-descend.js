// 영역 확인창의 Yes(DecendToChalLevel, 020000a4)가 현재 메타를 떠나 같은 19 상태를 다시 실행한다.
// cpppj MetaConnectionRuntime::DescendToZone(004b8810/0042bf40)의 순서를 따른다(3차 LAN 메타, 2026-12-18 E2775).
// 사용: descendClientMetaZone(client, zone, ui). 잠긴 영역은 ZoneLocked 안내만 열고 아무것도 바꾸지 않는다.

// 장기 존 표의 기록 폭·개수·전체 바이트이다.
export const META_ZONE_STRIDE = 144, META_ZONE_COUNT = 51, META_ZONE_BYTES = META_ZONE_STRIDE * META_ZONE_COUNT;

// 현재 존 기록의 DWORD를 읽는다.
function word(records, at) { if (at < 0 || at + 4 > records.length) throw new RangeError('메타 영역 하강의 현재 기록 범위'); return new DataView(records.buffer, records.byteOffset + at, 4).getUint32(0, true); }
// 패킷의 DWORD를 쓴다.
function put(packet, at, value) { new DataView(packet.buffer, packet.byteOffset + at, 4).setUint32(0, value >>> 0, true); }

// 원문은 표시 정리 뒤의 존 바이트를 보관했다가 19 실행이 정상 복귀한 뒤에만 되돌린다.
// ui: challenge()(메타 모드), records()(7344바이트 존 표), tell(이름), sendStatus(writer), sail([x,y]), leaveDisplay(), state()(current DWORD), processState()(19 직접 실행, Promise 가능).
export async function descendClientMetaZone(client, zone, ui) {
    zone |= 0;
    if (!ui.challenge()) return false;
    if (zone < 0 || zone >= META_ZONE_COUNT) throw new RangeError('메타 영역 하강의 실제 51기록 물리 범위');
    if (word(ui.records(), zone * META_ZONE_STRIDE + 0x84)) { ui.tell('ZoneLocked'); return false; }
    ui.sendStatus(packet => { put(packet, 4, client.currentSubscriber()); put(packet, 8, 0x80); });
    // 송신 뒤 현재 51기록을 다시 읽어 요청 ID와 처음 일치하는 영역의 원문 위치로 항해한다.
    for (let index = 0; index < META_ZONE_COUNT; index++) {
        const at = index * META_ZONE_STRIDE;
        if (word(ui.records(), at) !== zone >>> 0) continue;
        ui.sail([word(ui.records(), at + 0x88), word(ui.records(), at + 0x8c)]); break;
    }
    const state = ui.state();
    state.current[0x34 / 4] = zone >>> 0; state.current[0] = 19; state.current[0x40 / 4] = 1;
    ui.leaveDisplay();
    const saved = ui.records().slice(0, META_ZONE_BYTES);
    await ui.processState();
    ui.records().set(saved);
    return true;
}
