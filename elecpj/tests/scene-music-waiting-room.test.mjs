// 대기실 음악 판정을 원본 관측과 elecpj 의 실제 메타 기록으로 확인한다. 창·음향 장치는 열지 않는다. (2026-12-30 WB04-E3079)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { bindSceneMusicWorld, sceneWaitingRoom } from '../../webpj/www/audio/scene-music-world.js';
import { SceneMusicState } from '../../webpj/www/audio/scene-music.js';
import { requestNetstormMetaMusic } from '../../webpj/www/editor/netstorm-fort-music.js';
import { ClientChallengeGlobals } from '../src/network/client-challenge-globals.js';

// 참가자 기록의 전투 자리(+0xa4)에 DWORD 를 쓴다.
const seat = (globals, index, value) => { const record = globals.participant(index); new DataView(record.buffer, record.byteOffset, record.byteLength).setUint32(0xa4, value, true); };

test('대기실 판정은 원본 관측 216행의 반환·조회 순서·메타 기록 교체와 같다', () => {
    const list = fs.readFileSync(new URL('../../cpppj/tests/fixtures/scene-world-queries-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/).filter((line) => line && line[0] !== '#').map((line) => line.split('\t')).filter((row) => row[1] === 'waiting');
    assert.equal(list.length, 216);
    // 관측 한 행마다 새 메타 기록으로 판정한다.
    for (const row of list) {
        const [owner, , , , , mutate, challenge, known, flag] = row[2].split(',').map(Number), globals = new ClientChallengeGlobals(), events = [];
        assert.ok(globals.prepare(() => {})); const first = globals.current; seat(globals, owner, flag);
        const result = sceneWaitingRoom(challenge !== 0, known, () => { events.push('local'); if (mutate) { globals.current = 0; globals.prepare(() => {}); seat(globals, owner, 0x80000000); } return owner; }, globals);
        assert.deepEqual([Number(result), events.join('|') || '-', globals.current === first ? 'A' : 'B'], [row[3] === '0' ? 0 : 1, row[4], row[6]], row.join(' '));
    }
});

test('앱에 연결한 조회는 메타 화면에서 자리를 잡은 동안만 참이다', () => {
    const globals = new ClientChallengeGlobals(), app = { _surfaceStorage: { ownerMode: { challenge: true } }, _clientGameplay: { player: { playerKnown: 1, battleOwner: 3 } }, _clientChallenge: globals };
    const state = bindSceneMusicWorld(new SceneMusicState(), app); assert.equal(state.currentWaitingRoom(), false); // 메타 기록을 아직 만들지 않았다.
    globals.prepare(() => {}); assert.equal(state.currentWaitingRoom(), false); seat(globals, 3, 7); assert.equal(state.currentWaitingRoom(), true);
    app._surfaceStorage.ownerMode.challenge = false; assert.equal(state.currentWaitingRoom(), false);
});

// 메인 메뉴에서 바로 메타로 들어온 앱의 최소 대역이다. 곡은 이미 해독돼 있고 시계만 움직인다.
function menuApp() {
    const clock = { now: 100 }, played = [], audio = { music: new Map(['ser22.mus', 'anticipation.mus'].map((name) => [name, {}])), playMusic: (name) => { played.push(name); return true; }, closed: false };
    const loader = { loadMusic: async (name) => { audio.music.set(name, {}); }, releaseMusic: (name) => audio.music.delete(name) }, globals = new ClientChallengeGlobals();
    const app = { options: { audio: true }, _audio: audio, _assetLoader: {}, _gameClock: { wallSeconds: () => clock.now }, _sceneMusic: null, _missionAudioLoader: () => loader,
        _surfaceStorage: { ownerMode: { challenge: true } }, _clientGameplay: { player: { playerKnown: 1, battleOwner: 3 } }, _clientChallenge: globals };
    app._clientSceneMusicState = bindSceneMusicWorld(new SceneMusicState(), app); globals.prepare(() => {}); return { app, clock, played, globals };
}

test('감독 없이 메타에 들어와도 자리를 잡으면 대기 곡이 나오고, 앉아 있는 동안 이어지다 떠나면 메뉴 곡이다', () => {
    const { app, clock, played, globals } = menuApp(); seat(globals, 3, 7); requestNetstormMetaMusic(app, 'anticipation.mus');
    const driver = app._sceneMusic; assert.equal(driver.selected, 'anticipation.mus'); assert.equal(played.at(-1), 'anticipation.mus');
    // 곡 길이(약 107초)의 세 배 동안 프레임을 돌린다.
    for (let second = 0; second < 320; second += 1) { clock.now += 1; driver.frame(); assert.equal(driver.selected, 'anticipation.mus'); }
    seat(globals, 3, 0); driver.frame(); assert.equal(driver.selected, 'ser22.mus'); requestNetstormMetaMusic(app, 'anticipation.mus'); assert.equal(app._sceneMusic, driver);
});

test('소리를 끈 실행은 감독을 만들지 않고 요청을 조용히 넘긴다', () => { const { app } = menuApp(); app._audio = null; requestNetstormMetaMusic(app, 'anticipation.mus'); assert.equal(app._sceneMusic, null); });
