// CPP와 별도로 현재 Client/packet/모드 입력만 구성하고 공개 수신의 전체 효과를 반환한다.
import { multiplayerFortScene } from './netstorm-multiplayer-connect-support.mjs';
import { resetMissionBattleOptions } from '../../webpj/www/core/raw-mission-battle-options.js';
import { receiveClientMetaBattleOptions } from '../src/network/client-meta-battle-options.js';
// 독립 입력 필드만 little endian으로 기록한다.
function put(bytes, at, value, width = 4) { for (let byte = 0; byte < width; byte += 1) bytes[at + byte] = value >>> (8 * byte); } // 이웃 BYTE는 보존한다.
// 빈 뷰와 전체 BYTE를 구별한다.
function hex(bytes) { return bytes.length ? Buffer.from(bytes).toString('hex') : '-'; }
// float 원시 비트의 출력이다. 현재 저장소의 NaN은 bits getter에서 직접 읽는다.
function bits(value) { const bytes = new DataView(new ArrayBuffer(4)); bytes.setFloat32(0, value, true); return bytes.getUint32(0, true); }
// 실제 NoWorld Client의 공개 수신을 실행한다. 창·프레임·소켓은 시작하지 않는다.
export async function clientMetaBattleOptionsCase(t, name) {
    const scene = multiplayerFortScene(t), { app } = scene, client = scene.network.client(), game = app._clientGameplay, local = app._clientLocal, challenge = client.challengeGlobals(), storage = app._surfaceStorage, options = game.battleOptionsOwner(), input = new Uint8Array(180); let packet = input, count = 87, error = '', trace = '';
    try {
        if (name === 'no-types') storage.types.length = 0;
        // 실제 자산의 비용만 독립 입력으로 설정한다. 제품 수신의 기대 결과는 계산하지 않는다.
        for (let at = 0; at < storage.types.length; at += 1) storage.types[at].cost = at - 50;
        options.fill(0); resetMissionBattleOptions(options); game.gameAux().refundPercent = 123; game.manaRadius().value = 19; game.energy.radiusSquared = 361; game.player.battleOwner = 1;
        // 원문 packet의 미선택 꼬리도 구별한다.
        for (let at = 0; at < input.length; at += 1) input[at] = (at * 7 + 3) & 255;
        input.set(options, 7); if (name.startsWith('count-')) count = Number(name.slice(6)); if (['too-long', 'assert-shrink', 'assert-throw'].includes(name)) count = 88;
        packet[0] = 1; packet[1] = 0x67; packet[4] = 1; put(packet, 2, 7 + count, 2); put(packet, 5, count, 2);
        if (name === 'short-header') packet = packet.subarray(0, 6); if (name === 'short-dword') packet = packet.subarray(0, 12); if (name === 'short-byte') { put(packet, 5, 7, 2); packet = packet.subarray(0, 13); }
        if (name === 'bad-range') packet[11] = 4; if (name === 'bad-cost') packet[23] = 4; if (name === 'bad-refund') packet[22] = 6; if (name === 'bad-type') game.gameAux().geyserType = 188;
        const ranges = game.manaRanges(); if (name === 'range-nan') new Uint32Array(ranges.buffer, ranges.byteOffset, ranges.length)[3] = 0x7f801234; if (name === 'range-low') ranges[3] = 5; if (name === 'range-high') ranges[3] = 50;
        storage.ownerMode.battle = ['saved-battle', 'saved-mission'].includes(name); game.world.missionPost = name === 'saved-mission'; local.savedGame().value = ['saved-battle', 'saved-mission', 'saved-fort'].includes(name);
        if (name.startsWith('meta-')) {
            challenge.prepare(() => {}); const bytes = challenge.bytes();
            // 전체 CS 입력을 CPP와 독립 선언하고 현재 전투/자기 기록만 선택한다.
            for (let at = 0; at < bytes.length; at += 1) bytes[at] = (at * 11 + 0x35) & 255;
            challenge.battle(1)[0] = 1; const own = challenge.participant(1); own[0x64] = 0; put(own, 0xa4, name === 'meta-other' ? 2 : 1); if (name === 'meta-master') own[0x64] = 4; if (name === 'meta-invalid') challenge.battle(1)[0] = 0; if (name === 'meta-owner40') game.player.battleOwner = 40; if (name === 'meta-battle10') packet[4] = 10;
        }
        storage.bindDisplayDiagnostics({ value: null }, (expression, file, line) => { trace += expression + '|' + file + '|' + line + ';'; if (name === 'assert-shrink') put(packet, 5, 4, 2); if (name === 'assert-throw') throw new Error('observer assertion stop'); });
        try { receiveClientMetaBattleOptions(client, 9, packet); } catch (cause) { error = cause instanceof RangeError ? 'range' : cause.message; }
        const costs = new Uint8Array(storage.types.length * 4);
        // 실제 현재 TYPE 전체를 직렬화한다.
        for (let at = 0; at < storage.types.length; at += 1) put(costs, at * 4, bits(storage.types[at].cost));
        return { error, trace, options: hex(options), range: game.manaRadius().bits, squared: game.energy.radiusSquaredBits, refund: game.gameAux().refundPercent, costs: hex(costs), challenge: hex(challenge.current ? challenge.bytes() : new Uint8Array()), packet: hex(packet) };
    } finally { await scene.finish(); }
}
