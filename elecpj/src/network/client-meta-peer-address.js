// 서버가 보내는 0x7b 참가자 주소를 현재 CS 참가자 기록에 저장한다. 방장 접속(State28~33)이 이 주소를 읽는다.
// cpppj InstallClientPacketDefaults의 004b4790 수신기이며 웹 기본 표는 메타 계열이라 등록하지 않는다(3차 LAN 메타, 2026-12-18 E2775).
// 사용: installClientPacketDefaults 뒤 installClientMetaPeerAddressReceiver(client, dispatch)를 호출한다.

// 관찰기·버전·가변 길이는 웹 기본 표가 이미 등록하므로 수신 본문만 더한다.
export function installClientMetaPeerAddressReceiver(client, dispatch) {
    dispatch.registerCanonicalDirect(0x7b, 0x004b4790, (_sender, _connection, packet) => { const challenge = client.challengeGlobals(); challenge.receivePeerAddress(packet); });
}
