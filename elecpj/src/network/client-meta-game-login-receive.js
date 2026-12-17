// 방장이 메타 참가자의 7c 게임 로그인을 받아 검증·응답하고 연결을 배정한다(cpppj ReceiveClientMetaGameLogin 004b2cc0, 2026-12-18 E2785).
// 사용: dispatch.registerCanonicalDirect(0x7c, 0x004b2cc0, (sender, _c, packet) => receiveClientMetaGameLogin(client, sender, packet)).
import { currentAllocationBytes } from '../../../webpj/www/core/current-allocation-bytes.js';
import { findMetaBattleMaster } from './native-meta-master.js';
import { notifyClientMetaMaster } from './client-meta-master-notify.js';

// 비정렬 DWORD를 읽는다.
function read(bytes, at) { if (at < 0 || at + 4 > bytes.length) throw new RangeError('메타 게임 로그인의 실제 DWORD 읽기 범위'); return new DataView(bytes.buffer, bytes.byteOffset + at, 4).getUint32(0, true); }
// 비정렬 DWORD를 쓴다.
function put(bytes, at, value) { new DataView(bytes.buffer, bytes.byteOffset + at, 4).setUint32(0, value >>> 0, true); }

// status 0은 참가자의 로그인 요청(방장 검증→응답→연결 배정), 1은 방장 통지 요청, 그 밖은 캐시 DWORD만 쓴다.
export function receiveClientMetaGameLogin(client, sender, packet) {
    const status = read(packet, 4), challenge = client.challengeGlobals(), game = client.gameplayGlobals(), storage = client.surfaceStorage();
    const assertion = (expression, file, line) => storage.assertDisplay(expression, file, line);
    if (status === 0) {
        let accepted = false;
        const master = findMetaBattleMaster(challenge, game.player.battleOwner);
        // 자신이 이 전투의 방장일 때만 요청한 참가자의 구독자·전투·좌석을 현재 CS와 비교한다.
        if ((master >>> 0) === (game.player.battleOwner >>> 0)) {
            const record = challenge.participant(read(packet, 12));
            if (read(record, 4) === read(packet, 16) && read(record, 0xa4) === read(packet, 20) && read(record, 0xa8) === read(packet, 24)) accepted = true;
        }
        const reply = new Uint8Array(28); currentAllocationBytes(reply);
        reply[0] = 1; reply[1] = 0x7c; reply[2] = 28; reply[3] = 0; put(reply, 4, accepted ? 1 : 2); put(reply, 8, client.currentSubscriber());
        const registry = client.connectionGlobals(), pending = sender | 0;
        registry.sendMutableNative(pending, reply, client.playerRecords().records(), assertion);
        if (!accepted) return;
        const target = (read(packet, 24) + 1) | 0;
        registry.disconnectNative(target, assertion); game.server().value = true;
        registry.assignNative(pending, target, game.server().value ? 1 : 0, assertion); game.server().value = false;
        return;
    }
    if (status === 1) {
        const master = findMetaBattleMaster(challenge, game.player.battleOwner);
        if (master < 0) return;
        if (read(challenge.participant(master >>> 0), 4) === read(packet, 8)) notifyClientMetaMaster(client);
        return;
    }
    client.localStateGlobals().cachedPeerIndex().value = 0xffffffff; // 그 밖은 현재 캐시 DWORD만 쓴다.
}

// 고정 수신 본문을 기본 표에 등록한다. 관찰기·버전·길이는 기본 표가 이미 채운다.
export function installClientMetaGameLoginReceiver(client, dispatch) {
    dispatch.observe(0x7c, () => {}); dispatch.version(0x7c, 1, 0); dispatch.requireLength(0x7c, 28); // 원문 비NULL 빈 관찰기와 고정 길이28이다.
    dispatch.registerCanonicalDirect(0x7c, 0x004b2cc0, (sender, _connection, packet) => receiveClientMetaGameLogin(client, sender, packet));
}
