// 장면 음악이 다음 곡을 고를 때 묻는 두 월드 조회다: 로컬 플레이어가 희생 의식 중인지(원본 00449220), 메타 대기실에 자리를 잡았는지(원본 0042cbd0).
// 사용:
//   sceneSacrificing(storage, owner)            // 현재 저장소에서 owner의 사제 3칸 안에 의식 중인 제단이 있으면 참
//   sceneWaitingRoom(challenge, known, owner, globals) // 메타 화면이고 플레이어를 알며 참가자 기록의 전투 자리(+0xa4)가 비영이면 참. owner 는 함수다
//   bindSceneMusicWorld(state, app)             // SceneMusicState 가 곡을 고를 때마다 현재 앱의 월드를 읽게 한다
// 곡·시각·난수는 건드리지 않는다. 이 모듈은 DOM 을 쓰지 않는다. (2026-12-30 WB04-E3079: CM-AUD-1, 의식·대기가 곡보다 길 때 다른 곡으로 넘어가던 것 수정)
import { RawPriestLookup } from '../core/raw-priest-lookup.js';
import { RawSquidFinder } from '../core/raw-squid-finder.js';
import { RawTempleRitual } from '../core/raw-temple-ritual.js';

// 객체 슬롯의 X·Y 좌표와 프레임 위치, 메타 참가자 기록에서 전투 자리를 담는 DWORD 위치다.
const X = 14, Y = 18, FRAME = 36, BATTLE_SEAT = 0xa4;
// 제단 부류를 나타내는 TYPE flags2 비트와 사제 둘레에서 제단을 찾는 반경(칸)이다.
const ALTAR_GENUS = 0x400000, RADIUS = 3;
// 좌표를 칸 번호로 올릴 때 더하는 원본 float32 상수다.
const CELL_BIAS = Math.fround(0.99999);

// 바이트 보기에서 little endian 값을 읽는 DataView 를 만든다.
const view = (bytes) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
// 좌표를 원본처럼 거의 올림한 칸 번호로 바꾼다. 계산할 수 없는 좌표는 거부한다.
function cell(value) {
    const raised = value + CELL_BIAS;
    if (!(raised >= -2147483648 && raised < 2147483648)) throw new RangeError('장면 음악 제단 좌표 범위');
    return Math.trunc(raised);
}

// 하위 조회를 받아 원본 순서로 판정한다: 사제 → 사제 좌표 둘레의 제단 → 제단 프레임 저장 → 바칠 수 있는 수 → 의식 단계가 0이 아닌지.
// hooks: priest(owner)→SID(없으면 0), altar(x, y)→SID(없으면 0), count(sid)→수. count 가 프레임을 바꿔도 앞서 읽은 값을 쓴다.
export function sacrificingWith(pool, owner, hooks) {
    const priest = hooks.priest(owner >>> 0); if (!priest) return false;
    const raw = view(pool.slot(priest)), altar = hooks.altar(raw.getFloat32(X, true), raw.getFloat32(Y, true)); if (!altar) return false;
    const frame = view(pool.slot(altar)).getInt32(FRAME, true);
    return RawTempleRitual.stageFromCount(frame, hooks.count(altar)) !== 0;
}

// 현재 게임 저장소(RawSurfaceStorage)의 사제 목록·공간 해시·제단 정보로 owner 의 희생 의식 여부를 판정한다.
export function sceneSacrificing(storage, owner) {
    const { pool, hash, types } = storage;
    return sacrificingWith(pool, owner, {
        priest: (player) => new RawPriestLookup(pool, { priests: storage.sidLists.priests }).find(player),
        altar: (x, y) => {
            const column = cell(x), row = cell(y), finder = new RawSquidFinder(pool, hash, types);
            // 묻히지 않은 첫 제단 부류를 고른다.
            for (let sid = finder.begin({ left: column - RADIUS, top: row - RADIUS, right: column + RADIUS, bottom: row + RADIUS }, 1); sid; sid = finder.next()) if (types[pool.slot(sid)[10]].flags2 & ALTAR_GENUS) return sid;
            return 0;
        },
        count: (sid) => storage.fortSaveVirtual.level(sid),
    });
}

// 메타 대기실 판정이다. challenge 는 메타 화면 여부, known 은 플레이어를 아는지, owner() 는 참가자 번호, globals 는 현재 메타 기록이다. 기록이 아직 없으면 거짓이다.
export function sceneWaitingRoom(challenge, known, owner, globals) {
    if (!challenge || !known) return false;
    const participant = owner() >>> 0;
    return Boolean(globals?.current) && view(globals.participant(participant)).getUint32(BATTLE_SEAT, true) !== 0;
}

// 장면 음악 상태의 네 현재 조회를 앱에 연결한다. 저장소·플레이어·메타 기록이 아직 없거나 반납됐으면 해당 상황이 아닌 것으로 본다.
export function bindSceneMusicWorld(state, app) {
    const player = () => app._clientGameplay?.player ?? null; // 곡을 고르는 순간의 현재 플레이어다.
    state.currentPlayersReady = () => player()?.playerKnown ?? 0;
    state.currentLocalPlayer = () => player()?.battleOwner ?? 0;
    state.currentSacrificing = (owner) => app._surfaceStorage ? sceneSacrificing(app._surfaceStorage, owner) : false;
    state.currentWaitingRoom = () => sceneWaitingRoom(app._surfaceStorage?.ownerMode.challenge, player()?.playerKnown, () => player().battleOwner, app._clientChallenge);
    return state;
}
