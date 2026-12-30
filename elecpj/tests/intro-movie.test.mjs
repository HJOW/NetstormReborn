// 인트로 영상의 첫 실행·단추·건너뛰기·소리 시계·저장·앱 전용 주소를 창 없이 검사한다. (2026-12-26 E3035)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import { createIntroExtensions, createMovieAudio, darkestColor, IntroMoviePlayer, movieFileName, resolveMovie, subtitleLanguage } from '../src/platform/intro-movie.js';
import { SmackerDecoder } from '../src/platform/smacker-decoder.js';
import { createMainMenuButtons } from '../../webpj/www/ui/main-menu.js';
import * as codec from '../src/host/options-codec.js';

// CommonJS 모듈을 불러오기 위한 require 함수이다.
const require = createRequire(import.meta.url);
// 시험 대상인 영상 목록·자동화 판정·인트로 IPC 함수이다.
const { listMovies, automated, makeIntroHandler } = require('../main/intro-ipc.js');
// 인트로 본 여부를 저장하는 옵션 파일 저장소이다.
const { OptionsFileStore } = require('../main/options-file-store.js');
// 게임 자료 루트와 요청 파일 경로를 구하는 함수들이다.
const { contentRoots, resolveRequestFile } = require('../main/app-paths.js');
// 실제 영어 영상이다. 한 번만 읽어 여러 검사가 빌려 쓴다.
const MOVIE = new Uint8Array(fs.readFileSync(new URL('../../cpppj/assets/MOVIE/englishintro2x.smk', import.meta.url)));
const settle = () => new Promise(resolve => setImmediate(resolve)); // 대역 읽기의 이행이 모두 끝나게 한다.

// 재생기가 만지는 앱의 값만 가진 대역이다. 창 사건은 실제 EventTarget으로 보낸다.
function makeApp({ language = 'english', context = null } = {}) {
    const view = Object.assign(new EventTarget(), { AbortController }), data = new Map(), calls = [];
    const app = {
        view, calls, data, options: { audio: true, fixedFrameMs: 0 }, _view: () => view, _audioContext: context, _displayDirty: false, _mainMenu: { dirty: false }, _mainMenuActivity: { armed: true },
        _gameData: { pathSpec: key => key === 'introMovie' ? `C:\\NS\\MOVIE\\${language}intro2x.smk` : '', set: (key, value) => data.set(key, value) },
        _audio: { pushMute: () => calls.push('mute'), popMute: () => calls.push('unmute') }, _gameClock: { pushGamePause: () => calls.push('pause'), popGamePause: () => calls.push('resume') },
        _clock: { reset: () => calls.push('clock') }, _applyCursor: () => {}, _enterMainMenu: () => calls.push('menu'),
        _presenter: { lookup: 'game', stale: false, shown: [], setPalette(rgb) { this.lookup = rgb.slice(); }, present(_context, surface) { this.shown.push({ ...surface, pixels: surface.pixels.slice() }); } },
    };
    app.platform = { extensions: { invoke: (name, fallback, ...args) => { if (name === 'presentation.cursorVisible') calls.push('cursor:' + args[0]); return fallback(...args); } } };
    return app;
}
// 저장 표시를 기억하는 호스트 대역이다.
function makeHost(state) { const host = { marks: 0, intro: { read: () => ({ files: ['englishintro2x.smk', 'germanintro2x.smk'], seen: false, autoPlay: true, ...state }), markSeen: () => { host.marks += 1; } } }; return host; }
// 막힘 여부를 볼 수 있는 입력 사건을 창에 보낸다. 게임이 받았으면 passed가 참이다.
function send(app, type, fields = {}) { const event = Object.assign(new Event(type, { cancelable: true }), fields); let passed = false; const listen = () => { passed = true; }; app.view.addEventListener(type, listen); app.view.dispatchEvent(event); app.view.removeEventListener(type, listen); return passed; }

test('첫 실행은 한 번만 재생하고 봤음을 저장한 뒤 메인 메뉴를 연다', async () => {
    const app = makeApp(), host = makeHost(), clock = { now: 0 }, intro = createIntroExtensions(host, { load: async () => MOVIE, now: () => clock.now }), extension = intro.extensions;
    intro.ready(app); assert.equal(app.data.get('intro'), 0); assert.equal(extension['intro.available'](app), true);
    assert.equal(extension['intro.start'](app), true); assert.equal(host.marks, 1); assert.equal(app.data.get('intro'), 1); assert.equal(extension['intro.active'](app), true); assert.equal(extension['intro.play'](app), false);
    assert.deepEqual(app.calls, ['mute', 'pause', 'cursor:false']); assert.equal(extension['intro.frame'](app), true); await settle();
    assert.equal(extension['intro.start'](app), true); assert.equal(extension['intro.active'](app), false); // 재생 중의 시작 입력은 끝내기다.
    assert.deepEqual(app.calls.slice(3), ['resume', 'unmute', 'clock', 'cursor:true', 'menu']); assert.equal(app._mainMenuActivity.armed, false);
    assert.equal(extension['intro.start'](app), false); assert.equal(extension['intro.play'](app), true); assert.equal(host.marks, 1); intro.dispose(app); assert.equal(extension['intro.active'](app), false);
});

test('이미 봤거나 자동화·고정 시각 실행이면 자동으로 틀지 않고, 영상 파일이 없으면 표시만 남긴다', () => {
    // 이미 봤거나 자동 재생이 꺼진 경우 인트로가 시작되지 않는지 확인한다.
    for (const state of [{ seen: true }, { autoPlay: false }]) { const app = makeApp(), host = makeHost(state), intro = createIntroExtensions(host); intro.ready(app); assert.equal(app.data.get('intro'), 1); assert.equal(intro.extensions['intro.start'](app), false); assert.equal(host.marks, 0); }
    const fixed = makeApp(), fixedHost = makeHost(); fixed.options.fixedFrameMs = 25; assert.equal(createIntroExtensions(fixedHost).extensions['intro.start'](fixed), false); assert.equal(fixedHost.marks, 0);
    const korean = makeApp({ language: 'korean' }), host = makeHost({ files: [] }), extension = createIntroExtensions(host).extensions; // 영어 영상까지 빠진 설치본이다.
    assert.equal(extension['intro.available'](korean), false); assert.equal(extension['intro.play'](korean), false); assert.equal(extension['intro.start'](korean), false); assert.equal(host.marks, 1); assert.equal(extension['intro.open'](korean, 'C:\\x\\koreanintro2x.smk'), false);
    assert.deepEqual(createIntroExtensions({}).extensions, {}); // 영상 장치가 없는 호스트에는 단추도 없다.
});

test('대체 영어 영상만 자막 언어를 정하며 직접 지정하거나 현지 영상을 넣으면 표시하지 않는다', () => {
    // 네 언어의 요청 경로가 대소문자와 디렉터리를 포함해도 파일 이름만 본다.
    for (const language of ['korean', 'japanese', 'french', 'spanish']) {
        const path = 'MOVIE/' + language.toUpperCase() + 'INTRO2X.SMK';
        assert.equal(subtitleLanguage(path, 'englishintro2x.smk'), language);
        assert.equal(subtitleLanguage(path, movieFileName(path)), null);
    }
    // 영어·독일어 영상과 사용자가 따로 지정한 경로는 번역 대상에서 제외한다.
    for (const name of ['englishintro2x.smk', 'germanintro2x.smk', 'customintro2x.smk', 'other.smk']) {
        assert.equal(subtitleLanguage(name, 'englishintro2x.smk'), null);
    }
});

test('표시 프레임이 자막 경계를 지날 때와 다시 그릴 때만 아래 여백을 갱신한다', async () => {
    const audio = makeContext(), app = makeApp({ context: audio, language: 'korean' });
    const intro = createIntroExtensions(makeHost(), { load: async () => MOVIE, now: () => 0 }), api = intro.extensions;
    const lines = [], context = {
        // 글자 위치만 기록하고 영상의 실제 그리기는 기존 표시기 대역에 맡긴다.
        save() {}, restore() {}, setTransform() {}, fillText(text, x, y) { lines.push([text, x, y]); },
    };
    const layout = { logicalWidth: 640, logicalHeight: 480, canvasWidth: 640, canvasHeight: 480 };
    // 오디오 시계를 프레임 중간으로 옮겨 중간 장을 생략한 경우도 검사한다.
    const show = frame => {
        audio.currentTime = audio.started[0] + (frame + 0.5) * 0.06666;
        lines.length = 0;
        api['intro.frame'](app);
        api['intro.render'](app, context, layout);
        return lines.slice();
    };
    assert.ok(api['intro.start'](app)); await settle();
    assert.deepEqual(show(11), []);
    assert.equal(show(12).length, 1);
    assert.deepEqual(show(49), []);
    const pair = show(92);
    assert.equal(pair.length, 2);
    assert.ok(pair.every(([, x, y]) => x === 320 && y > 400 && y < 480));
    assert.deepEqual(show(92), []);
    app._displayDirty = true;
    assert.deepEqual(show(92), pair);
    assert.deepEqual(show(136), []);
    intro.dispose(app);
});

test('원본 영상이 없는 네 언어는 영어 영상을 틀고 영어·독일어·사용자 영상은 바꾸지 않는다', async () => {
    const both = ['englishintro2x.smk', 'germanintro2x.smk'];
    // 원본 CD에 영상이 없는 언어다. 단추가 보이고 첫 실행에 영어 영상을 읽는다.
    for (const language of ['korean', 'japanese', 'french', 'spanish']) {
        const app = makeApp({ language }), host = makeHost(), loaded = [], intro = createIntroExtensions(host, { load: async name => { loaded.push(name); return MOVIE; }, now: () => 0 });
        assert.equal(intro.extensions['intro.available'](app), true); assert.equal(intro.extensions['intro.start'](app), true); assert.equal(host.marks, 1); await settle(); assert.deepEqual(loaded, ['englishintro2x.smk']); intro.dispose(app);
        assert.equal(intro.extensions['intro.open'](app, `C:\\x\\${language}intro2x.smk`), true); intro.dispose(app); // 편집에서 돌아오는 길도 같다.
    }
    assert.equal(resolveMovie('MOVIE/englishintro2x.smk', both), 'englishintro2x.smk'); assert.equal(resolveMovie('MOVIE/germanintro2x.smk', both), 'germanintro2x.smk'); assert.equal(resolveMovie('germanintro2x.smk', ['englishintro2x.smk']), null);
    assert.equal(resolveMovie('koreanintro2x.smk', [...both, 'koreanintro2x.smk']), 'koreanintro2x.smk'); assert.equal(resolveMovie('other.smk', both), null); assert.equal(resolveMovie('intro2x.smk', both), null); assert.equal(resolveMovie('', both), null);
});

test('벽시계 재생은 원래 간격으로 장을 넘기고 마지막 장 앞에서 끝난다', async () => {
    const app = makeApp(), clock = { now: 1000 }, done = [], player = new IntroMoviePlayer(app, { load: async () => MOVIE, now: () => clock.now }), layout = { logicalWidth: 1024, logicalHeight: 768 };
    assert.equal(player.open('englishintro2x.smk', () => done.push('done')), true); assert.equal(player.open('x'), false); player.render(null, layout); assert.equal(player.status().phase, 'loading'); await settle();
    const reference = new SmackerDecoder(MOVIE); // 화면에 나온 장을 같은 번호의 해독 결과와 견준다.
    // 200장은 66.66ms 간격으로 하나씩 본다.
    for (let frame = 0; frame < 200; frame += 1) { if (frame) clock.now += 66.67; player.frame(); player.render(null, layout); reference.next(); assert.equal(player.status().frame, frame); }
    const last = app._presenter.shown.at(-1), row = 100; assert.equal(last.width, 1024); assert.deepEqual(last.pixels.subarray((224 + row) * 1024 + 192, (224 + row) * 1024 + 832), reference.pixels.subarray(row * 640, (row + 1) * 640));
    const black = darkestColor(reference.palette); assert.equal(last.pixels[0], black); assert.equal(last.pixels[223 * 1024 + 500], black); assert.equal(last.pixels.at(-1), black);
    const drawn = app._presenter.shown.length; player.render(null, layout); assert.equal(app._presenter.shown.length, drawn); app._displayDirty = true; player.render(null, layout); assert.equal(app._presenter.shown.length, drawn + 1);
    player.render(null, { logicalWidth: 1280, logicalHeight: 720 }); assert.equal(app._presenter.shown.at(-1).pixels.length, 1280 * 720); // 해상도가 바뀌면 새 표면에 다시 놓는다.
    clock.now += 60_000; player.frame(); assert.ok(player.status().position < 14); // 숨겨진 동안의 긴 틈은 한 번에 더하지 않는다.
    // 남은 시간을 큰 걸음으로 흘려 자연히 끝나게 한다.
    for (let guard = 0; player.active() && guard < 1000; guard += 1) { clock.now += 240; player.frame(); if (player.active()) { player.render(null, layout); assert.ok(player.status().frame <= 1888); } }
    assert.deepEqual(done, ['done']); assert.equal(player.active(), false); assert.equal(app._presenter.lookup, 'game'); assert.equal(app._presenter.stale, true); assert.equal(player.frame(), false); assert.equal(player.render(null, layout), false);
});

// 원하는 시각을 넣을 수 있는 소리 장치 대역이다.
function makeContext() { const context = { currentTime: 5, outputLatency: 0, state: 'running', destination: {}, started: [], stopped: 0, createBuffer: (channels, frames, rate) => { const data = Array.from({ length: channels }, () => new Float32Array(frames)); return { rate, frames, getChannelData: channel => data[channel] }; }, createBufferSource: () => ({ connect() {}, disconnect() {}, start: at => context.started.push(at), stop: () => { context.stopped += 1; } }), resume: async () => {} }; return context; }

test('소리가 나는 동안은 소리 위치를 따르고 장치가 멈추면 벽시계로 잇는다', async () => {
    const context = makeContext(), app = makeApp({ context }), clock = { now: 0 }, player = new IntroMoviePlayer(app, { load: async () => MOVIE, now: () => clock.now });
    player.open('englishintro2x.smk'); await settle(); assert.equal(context.started.length, 1);
    const start = context.started[0]; clock.now = 50; context.currentTime = start + 2; player.frame(); assert.equal(player.status().clock, 'audio'); assert.equal(player.status().position, 2);
    clock.now = 900; player.frame(); assert.equal(player.status().position, 2); // 짧은 멈춤은 기다린다.
    clock.now = 1100; player.frame(); assert.equal(player.status().clock, 'wall'); assert.ok(player.status().position > 2); player.finish(); assert.equal(context.stopped, 1);
    const muted = makeApp({ context: makeContext() }); muted.options.audio = false; const silent = new IntroMoviePlayer(muted, { load: async () => MOVIE, now: () => 0 }); silent.open('a'); await settle(); assert.equal(silent.status().clock, 'wall'); silent.dispose();
    const buffer = createMovieAudio(context, new SmackerDecoder(MOVIE)), pcm = new SmackerDecoder(MOVIE).decodeAudio(0), samples = new Int16Array(pcm.buffer);
    // 표본 위치마다 좌우 음성 값이 원본 PCM과 같은지 확인한다.
    assert.equal(buffer.rate, 22050); assert.equal(buffer.frames, 2778014); for (const index of [0, 50_000, 2_778_013]) { assert.equal(buffer.getChannelData(0)[index], samples[index * 2] / 32768); assert.equal(buffer.getChannelData(1)[index], samples[index * 2 + 1] / 32768); }
});

test('두 마우스 단추·ESC·Space만 끝내며 그 입력의 뗌까지 게임에 넘기지 않는다', async () => {
    const clock = { now: 0 }, app = makeApp(), player = new IntroMoviePlayer(app, { load: async () => MOVIE, now: () => clock.now });
    const open = async () => { player.open('a'); await settle(); clock.now += 1000; };
    await open(); assert.equal(send(app, 'keydown', { code: 'KeyA', key: 'a' }), false); assert.equal(send(app, 'pointerdown', { button: 1 }), false); assert.equal(send(app, 'keydown', { code: 'Space', repeat: true }), false); assert.equal(send(app, 'keydown', { code: 'Escape', altKey: true }), false); assert.equal(player.active(), true);
    assert.equal(send(app, 'keydown', { code: 'Enter', altKey: true }), true); assert.equal(send(app, 'pointermove'), true); assert.equal(player.active(), true); // 전체화면 전환과 커서 이동은 게임이 받는다.
    // 왼쪽·오른쪽 단추가 영상을 끝내고 그 입력을 삼키는지 확인한다.
    for (const button of [0, 2]) { if (!player.active()) await open(); assert.equal(send(app, 'pointerdown', { button }), false); assert.equal(player.active(), false); assert.equal(send(app, 'pointerup'), false); assert.equal(send(app, 'click'), false); assert.equal(send(app, 'pointerup'), true); }
    for (const code of ['Escape', 'Space']) { await open(); assert.equal(send(app, 'keydown', { code }), false); assert.equal(player.active(), false); assert.equal(send(app, 'keydown', { code: 'KeyB' }), true); assert.equal(send(app, 'keyup', { code }), true); }
    player.open('a'); await settle(); send(app, 'pointerdown', { button: 0 }); assert.equal(player.active(), true); player.dispose(); // 시작을 부른 두 번 누르기는 무시한다.
    assert.equal(send(app, 'keydown', { code: 'Escape' }), true);
});

test('파일을 읽거나 풀지 못하면 기록하고 메뉴로 넘어가며 버린 읽기는 되살아나지 않는다', async (t) => {
    t.mock.method(console, 'error', () => {});
    // 읽기 실패와 깨진 파일 두 경우 모두 메뉴로 넘어가는지 확인한다.
    for (const load of [async () => { throw new Error('없음'); }, async () => new Uint8Array(200)]) { const app = makeApp(), done = []; const player = new IntroMoviePlayer(app, { load }); player.open('a', () => done.push(1)); await settle(); await settle(); assert.deepEqual(done, [1]); assert.equal(player.active(), false); }
    let give; const app = makeApp(), player = new IntroMoviePlayer(app, { load: () => new Promise(resolve => { give = resolve; }), now: () => 0 }); player.open('a'); await settle(); player.finish(); give(MOVIE); await settle(); assert.equal(player.active(), false); assert.equal(player.status(), null);
});

test('Intro 단추는 영상이 있는 호스트에서만 Edit와 Credits 사이에 생긴다', () => {
    assert.equal(createMainMenuButtons()[5], null); const buttons = createMainMenuButtons(undefined, false, { canIntro: true }); assert.equal(buttons[5].label, 'Intro'); assert.deepEqual(buttons.map(Boolean), [true, false, true, true, false, true, true, true, false]);
    assert.equal(movieFileName('C:\\NS\\MOVIE\\EnglishIntro2x.SMK'), 'englishintro2x.smk'); assert.equal(movieFileName(null), '');
});

test('봤음 표시는 cpppj와 같은 intro 키로 다른 설정을 보존해 저장하고 IPC는 두 연산만 받는다', (t) => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-intro-')); t.after(() => fs.rmSync(root, { recursive: true, force: true }));
    const store = new OptionsFileStore(root, { codec }), file = path.join(root, 'Saves', 'options.cfg'); store.setUpscale(true); assert.equal(store.getIntroSeen(), false);
    const movies = path.join(root, 'movie'); fs.mkdirSync(movies); fs.writeFileSync(path.join(movies, 'EnglishIntro2x.smk'), 'x'); fs.writeFileSync(path.join(movies, 'readme.txt'), 'x'); fs.mkdirSync(path.join(movies, 'dir.smk'));
    const call = (request, trusted = true) => { const event = {}; makeIntroHandler({ directory: movies, store, autoPlay: () => true, isTrustedSender: () => trusted })(event, ...request); return event.returnValue; };
    assert.deepEqual(call([{ op: 'read' }]), { ok: true, value: { seen: false, autoPlay: true, files: ['englishintro2x.smk'] } }); assert.deepEqual(call([{ op: 'markSeen' }]), { ok: true, value: true });
    assert.equal(store.getIntroSeen(), true); assert.equal(store.getUpscale(), true); assert.equal(codec.readIntroOption(fs.readFileSync(file)), true); assert.equal(call([{ op: 'read' }]).value.seen, true);
    // 잘못된 IPC 요청들이 모두 거부되는지 확인한다.
    for (const request of [[], [null], [{ op: 'delete' }], [{ op: 'read', path: '..' }], [{ op: 'read' }, 1]]) assert.equal(call(request).ok, false);
    assert.equal(call([{ op: 'read' }], false).ok, false); assert.deepEqual(listMovies(path.join(root, 'none')), []);
    store.resetAll(); assert.equal(store.getIntroSeen(), false); assert.throws(() => store.setIntroSeen(), /초기화/u); // 15차 전체 초기화 뒤 다음 실행은 인트로부터 시작한다.
});

test('자동화 실행 판정과 영상의 앱 전용 주소는 폴더 밖을 가리키지 않는다', () => {
    const none = () => false; assert.equal(automated({ hasSwitch: none, argv: [], env: {} }), false); assert.equal(automated({ hasSwitch: name => name === 'remote-debugging-port', argv: [], env: {} }), true); assert.equal(automated({ hasSwitch: none, argv: ['--netstorm-mcp'], env: {} }), true); assert.equal(automated({ hasSwitch: () => true, argv: [], env: { NETSTORM_PLAY_INTRO: '1' } }), false);
    const roots = contentRoots({ isPackaged: false }), url = name => 'netstorm-app://game/movie/' + name; assert.deepEqual(listMovies(roots.movie), ['englishintro2x.smk', 'germanintro2x.smk']);
    assert.equal(resolveRequestFile(url('englishintro2x.smk'), roots), path.join(roots.movie, 'englishintro2x.smk')); assert.equal(resolveRequestFile(url('..%2fmodding%2fx'), roots), null); assert.equal(resolveRequestFile(url(''), roots), null); assert.equal(resolveRequestFile(url('englishintro2x.smk'), { ...roots, movie: undefined }), null);
    assert.equal(contentRoots({ isPackaged: true, resourcesPath: path.resolve('/g/resources'), execPath: path.resolve('/g/Netstorm.exe'), platform: 'win32', appPath: path.resolve('/g/resources/app') }).movie, path.resolve('/g/resources/movie'));
});
