// 실제 장면 감독/Client 상태를 빌려 Native 결과 요청→cleanup→메뉴 프레임과 장치 수명을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { SceneMusicDriver, musicSeconds } from '../../webpj/www/audio/scene-music-driver.js';
import { SceneMusicState } from '../../webpj/www/audio/scene-music.js';
import { makeNetstormFortMusic } from '../../webpj/www/editor/netstorm-fort-music.js';

// 실제 음향 계산은 감독에 맡기고 파일 해독/물리 출력만 고정 장치로 기록한다.
function scene() {
    const state = new SceneMusicState(), clock = { now: 100 }, played = [], audio = { music: new Map(['ser22.mus', 'fanfare.mus', 'defeat.mus', 'rain22.mus', 'thu22.mus'].map((name) => [name, {}])), playMusic: (name) => { played.push(name); return true; } };
    const loader = { loadMusic: async (name) => { audio.music.set(name, {}); }, releaseMusic: (name) => audio.music.delete(name) };
    let randomCalls = 0; // Native 메뉴 복귀 전후에 증가하지 않아야 하는 실제 공유 난수 호출 수다.
    const options = { state, audio, prepare: loader.loadMusic, release: loader.releaseMusic, wallSeconds: () => clock.now, random: { next: () => { randomCalls++; return 0; } } };
    const app = { options: { audio: true }, _audio: audio, _assetLoader: {}, _gameClock: { wallSeconds: () => clock.now }, _clientSceneMusicState: state, _sceneMusic: null, _missionAudioLoader: () => loader,
        _playMenuMusic: () => assert.fail('결과 잠금을 우회하는 메뉴 직접 재생'), _endSceneMusic: () => { app._sceneMusic?.end(); app._sceneMusic = null; } };
    return { app, state, clock, played, audio, options, randomCalls: () => randomCalls };
}

test('Native 승리/패배는 같은 감독과 잠금을 cleanup 뒤에도 유지하고 만료 뒤 메뉴를 재생한다', () => {
    for (const [outcome, name, deadline] of [[1, 'fanfare.mus', 'fanfareEnd'], [2, 'defeat.mus', 'defeatEnd']]) { // 단위 입력의 결과별 실제 길이와 잠금을 같은 감독에서 비교한다.
        const f = scene(), driver = new SceneMusicDriver(f.options); f.app._sceneMusic = driver; driver.begin();
        const native = makeNetstormFortMusic(f.app); f.state.resultState = outcome; native.request(name); assert.equal(driver.selected, name); assert.equal(f.state[deadline], 100 + musicSeconds(name));
        f.state.resultState = 0; driver.writeSongEndBits(0n); f.app._endSceneMusic(); native.restore(); native.request('ser22.mus');
        assert.equal(f.app._sceneMusic, driver); assert.equal(driver.selected, name); assert.equal(f.randomCalls(), 1); assert.equal(f.state.battle, 0);
        f.clock.now = f.state[deadline] - 0.001; driver.frame(); assert.equal(driver.selected, name); f.clock.now = f.state[deadline]; driver.frame(); assert.equal(driver.selected, 'ser22.mus'); assert.equal(f.randomCalls(), 1);
    }
});

test('Native는 기존 감독 없는 결과 요청도 같은 실제 장치로 준비하고 새 전투에도 잠금을 인계한다', () => {
    const f = scene(), native = makeNetstormFortMusic(f.app); f.state.resultState = 2; native.request('defeat.mus'); assert.equal(f.app._sceneMusic, null);
    f.state.resultState = 0; native.restore(); const menu = f.app._sceneMusic; assert.equal(menu.selected, 'defeat.mus'); assert.equal(f.randomCalls(), 0);
    menu.writeSongEndBits(0n); f.app._endSceneMusic(); const battle = new SceneMusicDriver(f.options); f.app._sceneMusic = battle; battle.begin();
    assert.equal(battle.selected, 'defeat.mus'); assert.equal(f.randomCalls(), 1); f.clock.now = f.state.defeatEnd; battle.frame(); assert.notEqual(battle.selected, 'defeat.mus');
});

test('Native 명시 음악 장치와 음향 없는 실행은 외부 상태/난수/장치를 새로 만들지 않는다', () => {
    const f = scene(), requests = [], override = makeNetstormFortMusic(f.app, (name) => requests.push(name)); override.request('fanfare.mus'); override.restore(); assert.deepEqual(requests, ['fanfare.mus']); assert.equal(f.app._sceneMusic, null); assert.equal(f.randomCalls(), 0);
    f.app._audio = null; const silent = makeNetstormFortMusic(f.app); silent.request('defeat.mus'); silent.restore(); assert.equal(f.app._sceneMusic, null); assert.equal(f.randomCalls(), 0);
});

// 정리 중 다른 State 경로가 새 감독을 만들어도 예외로 끝내지 않고, 새 감독을 끝낸 뒤 결과 잠금을 가진 보관 감독으로 되돌린다. (2026-12-24 E2998, EL-9-90)
test('Native 정리 중 끼어든 새 감독은 끝내고 결과 잠금을 가진 보관 감독을 되살린다(EL-9-90)', () => {
    const f = scene(), driver = new SceneMusicDriver(f.options); f.app._sceneMusic = driver; driver.begin();
    const native = makeNetstormFortMusic(f.app); f.state.resultState = 3; native.request('defeat.mus'); assert.equal(driver.selected, 'defeat.mus');
    f.state.resultState = 0; f.app._endSceneMusic(); const intruder = new SceneMusicDriver(f.options); let ended = 0; const end = intruder.end.bind(intruder); intruder.end = () => { ended++; end(); }; f.app._sceneMusic = intruder;
    assert.doesNotThrow(() => native.restore()); assert.equal(ended, 1); assert.equal(f.app._sceneMusic, driver); assert.equal(driver.selected, 'defeat.mus');
});
