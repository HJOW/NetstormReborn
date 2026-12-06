// CPP와 독립 선언한 현재/이전 CS·packet·callback 입력만 구성한다. 기대 결과를 재계산하지 않는다.
import { ClientChallengeGlobals } from '../src/network/client-challenge-globals.js';
import { receiveNativeMetaBattleOptions } from '../src/network/native-meta-battle-options.js';
// 지정 little endian 폭의 입력만 기록한다.
function put(bytes, at, value, width = 4) { for (let byte = 0; byte < width; byte += 1) bytes[at + byte] = value >>> (8 * byte); } // 주변 데이터는 보존한다.
// 원문에서 읽지 않는 CS도 식별하며 명시할 전투/참가자 입력만 선택한다.
function seed(challenge, tag) { const bytes = challenge.bytes(); for (let at = 0; at < bytes.length; at += 1) bytes[at] = (at * 11 + tag) & 255; for (let index = 0; index < 10; index += 1) challenge.battle(index)[0] = 1; for (let index = 0; index < 40; index += 1) { const own = challenge.participant(index); own[0x64] = 0; put(own, 0xa4, 1); } } // 게임/Ready 성공 상태를 만들지 않는 독립 기록 입력이다.
// 빈 뷰도 명확히 구별하는 전체 hex다.
function hex(bytes) { return bytes.length ? Buffer.from(bytes).toString('hex') : '-'; }
// 새 사례의 실제 장기 owner와 원문 callback/겹침을 실행하고 전체 결과를 반환한다.
export function metaBattleOptionsCase(name) {
    const challenge = new ClientChallengeGlobals(), input = new Uint8Array(215); let first = new Uint8Array(), packet = input, ownIndex = 1, count = 8, battle = 1, trace = '', error = '';
    try {
        if (name !== 'no-cs' && name !== 'packet-short') { challenge.prepare(() => {}); seed(challenge, 0x35); first = challenge.bytes(); }
        if (name.startsWith('count-')) count = Number(name.slice(6)); if (name === 'too-long') count = 161; if (name === 'battle-nine') battle = 9; if (name === 'battle-ten') battle = 10; if (name === 'owner39') ownIndex = 39; if (name === 'owner40') ownIndex = 40;
        // CPP 입력과 별도로 선언한 각 packet BYTE와 고정/겹친 뷰다.
        for (let at = 0; at < input.length; at += 1) input[at] = (at * 13 + 7) & 255;
        if (name === 'overlap-forward') packet = challenge.battle(1).subarray(0x50, 0x50 + 80); if (name === 'overlap-backward') packet = challenge.battle(1).subarray(0x5b, 0x5b + 80); if (name.startsWith('overlap-')) count = 16;
        packet[0] = 1; packet[1] = 0x67; put(packet, 2, 7 + count, 2); packet[4] = battle; put(packet, 5, count, 2);
        if (first.length) { const own = challenge.participant(Math.min(ownIndex, 39)); put(own, 0xa4, battle); if (name === 'invalid-battle' || name === 'missing-log') challenge.battle(1)[0] = 0; if (name === 'master' || name === 'master-other') { own[0x64] = 4; if (name === 'master-other') put(own, 0xa4, 2); } if (name === 'no-own') put(own, 0xa4, 0); }
        if (name === 'packet-short') packet = packet.subarray(0, 4); if (name === 'source-short-dword') packet = packet.subarray(0, 12); if (name === 'source-short-byte') { put(packet, 5, 7, 2); packet = packet.subarray(0, 13); }
        const original = challenge.current, hooks = {
            owner: () => { trace += 'owner;'; if (name === 'owner-switch') { challenge.current = 0; challenge.prepare(() => {}); seed(challenge, 0x62); put(challenge.participant(1), 0xa4, 2); } return ownIndex; },
            log: text => { trace += 'log:' + text + ';'; },
            guySound: () => { trace += 'sound;'; if (name === 'sound-switch') { challenge.current = 0; challenge.prepare(() => {}); seed(challenge, 0x62); put(challenge.participant(1), 0xa4, 0); } if (name === 'sound-packet') { packet[4] = 2; put(packet, 5, 3, 2); } if (name === 'sound-own') put(challenge.participant(ownIndex), 0xa4, 2); if (name === 'sound-owner-index') ownIndex = 2; if (name === 'sound-grow') put(packet, 5, 203, 2); if (name === 'sound-overflow') put(packet, 5, 207, 2); if (name === 'sound-invalidates') challenge.battle(1)[0] = 0; if (name === 'sound-throw') throw new Error('observer sound stop'); },
            refreshInfo: () => { trace += 'refresh:' + Number(challenge.current === original) + ';'; if (name === 'refresh-throw') throw new Error('observer refresh stop'); },
        };
        if (name === 'missing-owner') hooks.owner = undefined; if (name === 'missing-sound') hooks.guySound = undefined; if (name === 'missing-refresh') hooks.refreshInfo = undefined; if (name === 'missing-log') hooks.log = undefined;
        try { receiveNativeMetaBattleOptions(challenge, packet, hooks); } catch (cause) { error = cause instanceof RangeError ? 'range' : cause.message; }
        return { error, trace, changed: Number(challenge.current !== original), packet: hex(packet), first: hex(first), current: hex(challenge.current ? challenge.bytes() : new Uint8Array()) };
    } finally { challenge.dispose(); }
}
