// CPP RawCampaignSession::ReceiveFixedAlliancePacket을 typed/Native의 같은 실제 Session 상태에 적용한다.
export function receiveFixedAlliancePacket(owner, entry, packet, status) {
    if (entry === 0x00491220) return owner.participation.receiveAlliance(packet, outbound => owner.tables.broadcast.send(outbound));
    if (entry !== 0x0048f880) throw new RangeError('알 수 없는 고정 동맹 수신 본문');
    if (packet.length < 6) throw new RangeError('동맹 통지의 실제 6BYTE 미만 입력');
    const source = packet[4], target = packet[5];
    if (owner.state.assetState.readBoss()) { owner.participation.addAlly(source, target); owner.participation.addAlly(target, source); owner.tables.broadcast.send(packet); }
    if (typeof status !== 'function') throw new Error('동맹 통지의 실제 MessageBoard 미연결'); status(7, source, target); // 같은 현재 동맹/방송 뒤에만 UI 장치를 선택한다.
}
