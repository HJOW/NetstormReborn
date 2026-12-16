// 실제 메뉴 자원으로 로그인 진행 창의 본문·버튼·교체 수명을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { Netstorm } from '../www/netstorm.js';
import { GameData } from '../www/assets/game-data.js';
import { buildMenuResources } from '../www/assets/menu-assets.js';
import { LocalMissionProgress } from '../www/core/raw-local-mission-state.js';
import { createMissionLoadingWindow, createMenuLoadingWindow, missionLoginProgressText } from '../www/ui/mission-loading-window.js';
import { MainMenuScreen } from '../www/ui/main-menu.js';
import { IndexedSurface } from '../www/render/indexed-surface.js';
import { DATA_ROOT, readDataMap } from './helpers.mjs';

// 같은 출하 메뉴 자산과 설정을 여러 검사에서 읽기 전용으로 사용한다.
const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
const files = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu').map((entry) => entry.path));
const resources = buildMenuResources(files);

// 선택 직후 실제 진행 창을 먼저 그린 뒤 다음 프레임에서 미션 준비를 시작한다.
test('미션 선택은 초기화보다 먼저 진행 창 한 프레임을 표시한다', () => {
    const app = new Netstorm(), calls = [];
    app._resources = resources; app._gameData = GameData.build({ files, language: 'english' });
    app._mainMenu = new MainMenuScreen({ resources }); app._mainMenu.resize(1024, 768);
    app._canvas = {}; app._layout = { visible: true }; app._clock = { tick: () => {} }; app._clientClockPreparing = true;
    app._render = () => { assert.equal(app._mainMenu.dialog, app._missionLoadingWindow); calls.push('draw'); };
    app._startFrameLoop = () => {}; app._beginCampaignFromDialog = (name) => { calls.push(name); return true; };
    app._runDialogCommand({ name: 'MissionBegin', argument: 'Tutorial1' });
    assert.ok(app._missionLoadingWindow); assert.deepEqual(calls, []);
    app._onFrame(100); assert.deepEqual(calls, ['draw']);
    app._onFrame(120); assert.deepEqual(calls, ['draw', 'Tutorial1', 'draw']);
    app._closeMissionLoading();
});

// 표시 프레임 이전에 취소하면 예약된 미션 준비를 실행하지 않는다.
test('미션 시작 대기 중 취소는 예약된 초기화를 지운다', () => {
    const app = new Netstorm(); let started = false;
    app._resources = resources; app._gameData = GameData.build({ files, language: 'english' });
    app._mainMenu = new MainMenuScreen({ resources }); app._mainMenu.resize(1024, 768);
    app._canvas = {}; app._layout = { visible: true }; app._startFrameLoop = () => {};
    app._beginCampaignFromDialog = () => { started = true; return true; };
    app._runDialogCommand({ name: 'MissionBegin', argument: 'Tutorial1' });
    app._onDialogCommand({ name: 'DoNothing' });
    assert.equal(app._missionStartPending, null); assert.equal(app._missionLoadingWindow, null); assert.equal(started, false);
});

// 비동기 스커미시 에셋 응답은 진행 창을 취소한 뒤에는 미션을 만들지 않는다.
test('스커미시 에셋 대기 취소는 늦게 완료된 시작을 무시한다', async () => {
    const app = new Netstorm(); let finish;
    app._state = 'mainMenu'; app._clientGuide = {}; app._missionLoadingWindow = {};
    app._assetLoader = { loadBundle: () => new Promise((resolve) => { finish = resolve; }) };
    const loading = app._missionLoadingWindow, pending = app._beginSkirmish({}, loading);
    app._missionLoadingWindow = null; finish(new Map());
    assert.equal(await pending, false);
});

// 메뉴 안내는 cf570 최종 body의 원래 LF를 보존하고 미션 취소 명령을 생성하지 않는다.
test('메뉴 작업 안내: 같은 돌 창·한국어·네 화면비·취소 없음', () => {
    const data = GameData.build({ files, language: 'english' });
    assert.equal(createMenuLoadingWindow({ message: '불러오는 중', resources, gameData: data, screen: { width: 1024, height: 768 } }).content.styleText, '~.불러오는 중\n');
    // 실제 지원 논리 화면비의 동일 스타일 본문·화면 중앙 배치·단추 생략을 확인한다.
    for (const height of [720, 800, 960, 1024]) {
        const options = { resources, gameData: data, screen: { width: 1280, height }, message: '불러오는 중\n기다려 주십시오 (25%)' };
        const window = createMenuLoadingWindow(options);
        assert.equal(window.buttons.length, 0); assert.equal(window.content.styleText, '~.' + options.message + '\n');
        assert.deepEqual([window.baseWidth, window.baseHeight], [400, 94]);
        assert.equal(window.x, (1280 - window.baseWidth) / 2); assert.equal(window.y, (height - window.baseHeight) / 2);
        const surface = new IndexedSurface(1280, height); window.draw(surface); assert.ok(surface.pixels.some((pixel) => pixel !== 0));
    }
});

// 미션 장치를 초기화하지 않은 메뉴에서도 표시/교체/닫기하며 게임 상태와 기존 메뉴 그림을 보존한다.
test('메뉴 작업 안내: 독립 앱 진입점·교체·다른 창 보호·닫기 후 화면 복원', () => {
    const app = new Netstorm(); app._resources = resources; app._gameData = GameData.build({ files, language: 'english' });
    app._mainMenu = new MainMenuScreen({ resources }); app._mainMenu.resize(1024, 768);
    const state = app.state, guide = app._clientGuide, world = app._campaignWorld, clock = app._gameClock;
    const before = new IndexedSurface(1024, 768); app._mainMenu.render(before);
    const first = app.showMenuLoading('Loading\nPlease Wait (0%)');
    assert.equal(app._mainMenu.dialog, first); assert.equal(app._missionLoadingWindow, null);
    assert.equal(first.buttons.length, 0);
    app._mainMenu.resize(1280, 720); assert.equal(first.screen.width, 1280); assert.equal(first.screen.height, 720);
    const next = app.showMenuLoading('Loading\nPlease Wait (100%)'); assert.equal(first.closed, true); assert.equal(app._mainMenu.dialog, next);
    app.closeMenuLoading(); app.closeMenuLoading(); assert.equal(next.closed, true); assert.equal(app._mainMenu.dialog, null);
    app._mainMenu.resize(1024, 768); const after = new IndexedSurface(1024, 768); app._mainMenu.render(after); assert.deepEqual(after.pixels, before.pixels);
    assert.equal(app.state, state); assert.equal(app._clientGuide, guide); assert.equal(app._campaignWorld, world); assert.equal(app._gameClock, clock);
    const own = app.showMenuLoading('Loading'); const other = { cancel: () => false, fit: () => {}, place: () => {}, screen: {} }; app._mainMenu.setDialog(other);
    app.closeMenuLoading(); assert.equal(own.closed, true); assert.equal(app._mainMenu.dialog, other);
    assert.throws(() => app.showMenuLoading('한'.repeat(256)), /1024BYTE/); assert.equal(app._mainMenu.dialog, other);
});

// 비동기 작업의 표시 기회가 Native 프레임/게임 시간/입력으로 바뀌지 않으며 교체도 같은 일시 정지를 유지한다.
test('메뉴 작업 안내: 표시 전용 프레임과 시계 정지의 단일 수명', () => {
    const app = new Netstorm(), calls = [];
    app._resources = resources; app._gameData = GameData.build({ files, language: 'english' }); app._mainMenu = new MainMenuScreen({ resources }); app._mainMenu.resize(1024, 768);
    app._gameClock = { pushGamePause: () => calls.push('pause'), popGamePause: () => calls.push('resume'), captureFrame: () => { throw new Error('게임 프레임을 진행하면 안 됨'); } };
    app._clock = { reset: () => calls.push('reset') }; app._canvas = {}; app._frameSeconds = 5;
    app._render = (now) => calls.push(['draw', now]); app._startFrameLoop = () => calls.push('schedule');
    app.showMenuLoading('Loading (0%)'); app.showMenuLoading('Loading (100%)'); app._onFrame(100000);
    assert.deepEqual(calls, ['pause', ['draw', 5000], 'schedule']); assert.equal(app._frameSeconds, 5);
    app.closeMenuLoading(); app.closeMenuLoading(); assert.deepEqual(calls.slice(-2), ['resume', 'reset']);
    assert.throws(() => app.showMenuLoading('한'.repeat(256)), /1024BYTE/u); assert.equal(calls.filter((call) => call === 'pause').length, 1);
});

// 원본 상태별 번역 뒤 첫 주소와 남은 시간만 치환한다.
test('미션 진행 문구: 현재 번역과 원본 서식', () => {
    assert.equal(missionLoginProgressText(LocalMissionProgress.MissionStarting, 9, (text) => text), 'Initializing.');
    assert.equal(missionLoginProgressText(LocalMissionProgress.ConnectingCountdown, 12, (text) => text), 'Connecting to Game Server  - Countdown 12.');
    assert.equal(missionLoginProgressText(LocalMissionProgress.MissionTransferring, 0, () => '미션 시작 중'), '미션 시작 중');
    assert.throws(() => missionLoginProgressText('unknown', 0, (text) => text), /종류 범위/);
});

// 확장 표시 문자도 원본 바이트 한도를 통과해 본문과 Cancel 지시문으로 돌아온다.
test('미션 진행 창: 한국어 본문·Cancel과 원본 바이트 한도', () => {
    const data = GameData.build({ files, language: 'english' });
    const window = createMissionLoadingWindow({ message: '미션 시작 중', cancelText: '취소', resources, gameData: data, screen: { width: 1024, height: 768 } });
    assert.ok(window.content.styleText.includes('미션 시작 중'));
    assert.equal(window.buttons.length, 1); assert.equal(window.buttons[0].label, '취소');
    assert.deepEqual(window.buttons[0].command, { name: 'LeaveBattle', argument: '3\n', instant: true });
    assert.throws(() => createMissionLoadingWindow({ message: '한'.repeat(256), cancelText: '취소', resources, gameData: data, screen: { width: 1024, height: 768 } }), /1024BYTE/);
});

// 같은 앱 메뉴에서 시작·진행을 실제 돌 창으로 표시하고 다른 창은 종료하지 않는다.
test('미션 진행 창: 앱 로그인 장치의 실제 메뉴 표시·교체·닫기', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    app._resources = resources; app._gameData = GameData.build({ files, language: 'english' });
    app._mainMenu = new MainMenuScreen({ resources }); app._mainMenu.resize(1024, 768);
    const login = app._campaignLoginServices();
    login.startingProgress(); const first = app._mainMenu.dialog;
    assert.ok(first.content.styleText.includes('Starting Mission...')); assert.equal(first.buttons[0].command.name, 'LeaveBattle');
    // 시작 안내는 원본 State7 처럼 왼쪽 85px 를 뺀 영역 가운데에 놓이고, 화면 크기가 바뀌어도 영역의 왼쪽 위 모서리를 지킨다. (2026-11-21 WB04-E1131)
    assert.deepEqual(first.screen, { left: 85, top: 0, width: 1024 - 85, height: 768 });
    assert.equal(first.x, 85 + ((1024 - 85) - first.baseWidth) * 0.5);
    app._mainMenu.resize(1280, 720);
    assert.deepEqual(first.screen, { left: 85, top: 0, width: 1280 - 85, height: 720 }); assert.equal(first.x, 85 + ((1280 - 85) - first.baseWidth) * 0.5);
    app._mainMenu.resize(1024, 768);
    app._mainMenu.render(new IndexedSurface(1024, 768));
    login.progress(LocalMissionProgress.MissionStarting, 0); const second = app._mainMenu.dialog;
    assert.notEqual(second, first); assert.equal(first.closed, true); assert.ok(second.content.styleText.includes('Initializing.'));
    login.closeProgress(); assert.equal(second.closed, true); assert.equal(app._mainMenu.dialog, null);
    login.startingProgress(); const third = app._mainMenu.dialog;
    const other = { cancel: () => false, fit: () => {}, place: () => {}, screen: {} }; app._mainMenu.setDialog(other);
    login.closeProgress(); assert.equal(third.closed, true); assert.equal(app._mainMenu.dialog, other);
});
