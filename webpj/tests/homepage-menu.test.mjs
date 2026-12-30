// 번들 밖 homepage.js 의 메뉴 추가·클릭 변경(ui/homepage-menu.js), 추가한 버튼의 배치, 기본 템플릿과 빌드 설정을 검사한다.
// (2026-12-30 WB04-E3071: WB-HOME-1·2)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import { createRequire } from 'node:module';
import { REPO_ROOT, WEBPJ_ROOT, readDataMap } from './helpers.mjs';
import { MENU_ASSET_PATHS, buildMenuResources } from '../www/assets/menu-assets.js';
import { CURSOR_PATHS } from '../www/ui/cursor.js';
import { HOMEPAGE_READY_EVENT, HomepageMenu } from '../www/ui/homepage-menu.js';
import { MainMenuScreen } from '../www/ui/main-menu.js';
import { IndexedSurface } from '../www/render/indexed-surface.js';

// 음악을 뺀 메인 메뉴 자원 묶음이다(검사마다 공유).
const resources = buildMenuResources(readDataMap([...new Set([...Object.values(MENU_ASSET_PATHS).filter((name) => name !== MENU_ASSET_PATHS.music), ...Object.values(CURSOR_PATHS)])]));

// 설정 객체를 연결한 부품을 만든다. changes 는 구성이 바뀐 횟수, language 는 바꿀 수 있는 현재 언어다.
function connect(homepage, language = 'english') {
    const state = { changes: 0, language, homepage };
    const menu = new HomepageMenu({ source: () => state.homepage, language: () => state.language, changed: () => { state.changes += 1; } });
    return { state, menu };
}

// 검사하는 동안 console.error 를 모은다.
async function collectErrors(action) {
    const original = console.error, errors = [];
    console.error = (...values) => errors.push(values.map(String).join(' '));
    try { await action(); } finally { console.error = original; }
    return errors;
}

test('homepage.js 가 없거나 비어 있으면 아무것도 바꾸지 않는다', () => {
    // homepage.js가 없거나 비어 있는 여러 형태에서 메뉴가 바뀌지 않는지 확인한다.
    for (const homepage of [undefined, null, {}, { setup() {} }]) {
        const { state, menu } = connect(homepage);
        menu.load();
        assert.deepEqual(menu.buttons(), []); assert.equal(state.changes, 0);
        assert.equal(menu.run({ type: 'tell', target: 'Credits' }, 'Credits', () => assert.fail('원래 동작은 호출자가 실행한다')), false);
    }
});

test('setup 은 한 번만 부르고 늦게 도착한 설정도 적용한다', () => {
    let calls = 0;
    const { state, menu } = connect(undefined);
    assert.equal(menu.load(), false);
    state.homepage = { setup() { calls += 1; } };
    assert.equal(menu.load(), true); assert.equal(menu.load(), false); assert.equal(calls, 1);
});

test('버튼을 추가하고 언어별 문구·클릭·되돌리기가 동작한다', () => {
    const clicks = []; let remove;
    const { state, menu } = connect({ setup(api) {
        assert.equal(api.language, 'korean');
        remove = api.addButton({ id: 'news', label: { english: 'News', korean: '소식' }, onClick: () => clicks.push('news') });
        api.addButton({ id: 'forum', label: 'Forum', row: 1, onClick: () => clicks.push('forum') });
        api.addButton({ id: 'only-german', label: { german: 'Neuigkeiten' }, onClick() {} });
    } }, 'korean');
    menu.load();
    assert.deepEqual(menu.buttons().map(({ id, text, row }) => [id, text, row]), [['news', '소식', 2], ['forum', 'Forum', 1], ['only-german', 'Neuigkeiten', 2]]);
    state.language = 'french'; assert.equal(menu.buttons()[0].text, 'News');
    // 앞의 두 버튼을 실행해 추가한 동작이 불리는지 확인한다.
    for (const button of menu.buttons().slice(0, 2)) assert.equal(menu.run(button.command, button.id, () => assert.fail('추가한 버튼에는 원래 동작이 없다')), true);
    assert.deepEqual(clicks, ['news', 'forum']);
    const command = menu.buttons()[0].command; remove(); remove();
    assert.deepEqual(menu.buttons().map((button) => button.id), ['forum', 'only-german']); assert.equal(state.changes, 4);
    // 지운 버튼의 늦은 클릭은 소비하되 아무것도 부르지 않는다.
    assert.equal(menu.run(command, 'news', () => assert.fail()), true); assert.deepEqual(clicks, ['news', 'forum']);
});

test('기존 버튼의 클릭을 바꾸고 원래 동작을 부르거나 되돌린다', () => {
    let defaults = 0, custom = 0, release;
    const { menu } = connect({ setup(api) {
        api.overrideButton('Credits', () => { custom += 1; });
        release = api.overrideButton('Help', (runDefault) => { custom += 1; runDefault(); });
    } });
    menu.load();
    const original = () => { defaults += 1; };
    assert.equal(menu.run({ type: 'tell' }, 'Credits', original), true); assert.deepEqual([custom, defaults], [1, 0]);
    assert.equal(menu.run({ type: 'menu' }, 'Help', original), true); assert.deepEqual([custom, defaults], [2, 1]);
    assert.equal(menu.run({ type: 'menu' }, 'Options', original), false);
    release(); assert.equal(menu.run({ type: 'menu' }, 'Help', original), false);
});

test('잘못된 사용과 실행 오류는 콘솔에 남고 게임으로 돌아온다', async () => {
    const wrong = [
        (api) => api.addButton(), (api) => api.addButton({ id: '', label: 'A', onClick() {} }), (api) => api.addButton({ id: 'a', onClick() {} }), (api) => api.addButton({ id: 'a', label: 'A', row: 3, onClick() {} }),
        (api) => api.addButton({ id: 'a', label: 'A' }), (api) => api.addButton({ id: 'Credits', label: 'A', onClick() {} }), (api) => api.overrideButton('크레딧', () => {}), (api) => api.overrideButton('Credits'),
    ];
    // 잘못된 setup마다 버튼이 생기지 않고 오류가 하나 기록되는지 확인한다.
    for (const setup of wrong) {
        const { menu } = connect({ setup });
        const errors = await collectErrors(() => menu.load());
        assert.equal(errors.length, 1, String(setup)); assert.match(errors[0], /^homepage\.js: setup/u); assert.deepEqual(menu.buttons(), []);
    }
    const { menu } = connect({ setup(api) {
        api.addButton({ id: 'bad', label: 'Bad', onClick() { throw new Error('클릭 오류'); } });
        api.overrideButton('Demo', async () => { throw new Error('비동기 오류'); });
        throw new Error('뒤쪽 오류');
    } });
    const errors = await collectErrors(async () => {
        menu.load();
        assert.equal(menu.run(menu.buttons()[0].command, 'bad', () => assert.fail()), true);
        assert.equal(menu.run({ type: 'tell' }, 'Demo', () => assert.fail()), true);
        await new Promise((resolve) => setImmediate(resolve));
    });
    assert.deepEqual(errors.map((text) => /뒤쪽 오류|클릭 오류|비동기 오류/u.exec(text)?.[0]), ['뒤쪽 오류', '클릭 오류', '비동기 오류']);
});

test('2차 메뉴: 항목·구분선·하위 메뉴·체크·비활성을 지금 언어와 상태로 만들고 고른 항목만 부른다', () => {
    const clicks = []; let sound = true;
    const { state, menu } = connect({ setup(api) {
        api.addButton({ id: 'more', label: 'More', items: [
            { label: { english: 'Notice', korean: '공지 ~1' }, onClick: (given) => clicks.push(['notice', given.language]) }, { separator: true },
            { label: 'Sound', checked: () => sound, onClick() { sound = !sound; } }, { label: 'Closed', enabled: () => false, onClick: () => clicks.push('closed') },
            { label: 'Links', items: [{ label: 'One', onClick: () => clicks.push('one') }, { label: 'Deep', items: [{ label: 'Two', onClick() { throw new Error('항목 오류'); } }] }] },
        ] });
        api.addButton({ id: 'plain', label: 'Plain', onClick: () => clicks.push('plain') });
    } }, 'korean');
    menu.load(); const [more, plain] = menu.buttons(); let items = menu.popupItems(more.command);
    assert.deepEqual(items.map(({ kind, label, checked, enabled }) => [kind, label, checked, enabled]), [['text', '공지 ~~1', undefined, true], ['separator', undefined, undefined, undefined], ['check', 'Sound', true, true], ['text', 'Closed', undefined, false], ['submenu', 'Links', undefined, undefined]]);
    assert.equal(menu.popupItems(plain.command), null); assert.equal(menu.popupItems({ type: 'menu', target: 'help' }), null);
    menu.runItem(items[0].command.argument); menu.runItem(items[4].items[0].command.argument); menu.runItem(items[2].command.argument); assert.deepEqual(clicks, [['notice', 'korean'], 'one']);
    state.language = 'english'; items = menu.popupItems(more.command); assert.equal(items[0].label, 'Notice'); assert.equal(items[2].checked, false);
    return collectErrors(() => { menu.runItem(items[4].items[1].items[0].command.argument); menu.runItem('999'); }).then((errors) => { assert.equal(errors.length, 1); assert.match(errors[0], /메뉴 'Two' .*항목 오류/u); });
});

test('2차 메뉴의 잘못된 정의는 버튼을 추가하지 않고 위치를 알린다', async () => {
    const entry = { label: 'A', onClick() {} }, loop = []; loop.push({ label: 'Loop', items: loop });
    const wrong = [[[], /비어 있지/u], [{}, /배열/u], [[null], /1번째 항목/u], [[entry, { label: 'B' }], /2번째 항목.*하나만/u], [[{ ...entry, items: [entry] }], /하나만/u], [[{ onClick() {} }], /label/u], [Array(41).fill(entry), /40개/u], [loop, /5단계/u]];
    // 잘못된 하위 항목 목록마다 거부 사유 오류가 나는지 확인한다.
    for (const [items, expected] of wrong) {
        const { menu } = connect({ setup: (api) => api.addButton({ id: 'x', label: 'X', items }) }), errors = await collectErrors(() => menu.load());
        assert.equal(errors.length, 1); assert.match(errors[0], expected); assert.deepEqual(menu.buttons(), []);
    }
    const { menu } = connect({ setup: (api) => api.addButton({ id: 'x', label: 'X', onClick() {}, items: [entry] }) }); assert.match((await collectErrors(() => menu.load()))[0], /하나만/u);
});

test('추가한 버튼은 해당 줄 끝에 붙고 눌러 실행되며, 지우면 화면이 처음과 같다', () => {
    const received = [], screen = new MainMenuScreen({ resources, onCommand: (command, label) => received.push([command, label]) });
    const picture = () => { const surface = new IndexedSurface(1024, 768); screen.render(surface); return Buffer.from(surface.pixels); };
    screen.resize(1024, 768); const before = picture(), widths = screen.buttons.map((button) => button.baseWidth);
    const command = Object.freeze({ type: 'homepage', target: 'news' });
    screen.setExtraButtons([{ id: 'news', text: 'News', row: 2, command }, { id: 'forum', text: 'Forum', row: 1, command: { type: 'homepage', target: 'forum' } }]);
    const rects = Object.fromEntries(screen.buttons.map((button) => [button.label, button.bounds()]));
    assert.equal(rects.forum.top, rects.Help.top); assert.equal(rects.forum.left, rects.Help.right + 4);
    assert.equal(rects.news.top, rects.Options.top); assert.equal(rects.news.left, rects.Options.right + 4);
    assert.ok(screen.buttons.every((button) => button.baseWidth === widths[0]), '짧은 문구는 공통 폭을 바꾸지 않는다');
    assert.ok(!picture().equals(before));
    assert.equal(screen.pointerDown(rects.news.left + 5, rects.news.top + 5), true); screen.pointerUp(rects.news.left + 5, rects.news.top + 5);
    assert.deepEqual(received, [[command, 'news']]);
    screen.setExtraButtons([{ id: 'long', text: 'A very long homepage button', row: 2, command }]);
    assert.ok(screen.buttons[0].baseWidth > widths[0]); assert.equal(new Set(screen.buttons.map((button) => button.baseWidth)).size, 1);
    screen.setExtraButtons([]); assert.ok(picture().equals(before), '빈 목록의 화면은 처음과 같다');
});

test('기본 템플릿 두 개는 메뉴를 바꾸지 않고 자리만 마련한다', () => {
    // 배포 템플릿 두 개의 setup이 메뉴를 추가하거나 바꾸지 않는지 확인한다.
    for (const file of [path.join(WEBPJ_ROOT, 'www', 'dist', 'homepage.js'), path.join(REPO_ROOT, 'elecpj', 'app', 'homepage.js')]) {
        const source = fs.readFileSync(file, 'utf8'), window = {};
        vm.runInNewContext(source, { window });
        assert.equal(typeof window.netstormHomepage.setup, 'function', file);
        window.netstormHomepage.setup({ language: 'korean', addButton: () => assert.fail('추가하면 안 된다'), overrideButton: () => assert.fail('바꾸면 안 된다') });
        assert.equal((source.match(/여기에 코드를 넣는다 -----/gu) ?? []).length, 2, file);
        // 주석으로 적은 예시 두 줄은 실제로 쓸 수 있는 코드여야 한다.
        const examples = [...source.matchAll(/\/\/ 예\) (.+)$/gmu)].map((match) => match[1]); assert.equal(examples.length, 3, file);
        const { menu } = connect({ setup: (api) => vm.runInNewContext(examples.join('\n'), { menu: api, window: {}, console: { info() {} } }) }, 'korean');
        menu.load(); assert.equal(menu.buttons()[0].text, '소식'); assert.equal(menu.run({ type: 'tell' }, 'Credits', () => {}), true);
        assert.equal(menu.popupItems(menu.buttons()[1].command).map((item) => `${item.kind}:${item.label ?? ''}`).join(' '), 'text:공지 separator: submenu:Links', file);
    }
});

test('homepage.js 는 번들에 들어가지 않고 빌드의 폴더 비우기에서 빠진다', () => {
    const config = createRequire(import.meta.url)('../webpack.config.js')({}, { mode: 'production' });
    assert.ok(config.output.clean.keep.test('homepage.js')); assert.ok(!config.output.clean.keep.test('old.bundle.js'));
    const bundle = fs.readFileSync(path.join(WEBPJ_ROOT, 'www', 'dist', 'netstorm.bundle.js'), 'utf8'); assert.ok(!bundle.includes('여기에 코드를 넣는다'));
    // 두 HTML 페이지가 homepage.js와 준비 이벤트를 싣는지 확인한다.
    for (const page of ['index.html', 'debug.html']) { const html = fs.readFileSync(path.join(WEBPJ_ROOT, 'www', page), 'utf8'); assert.ok(html.includes('dist/homepage.js'), page); assert.ok(html.includes(`'${HOMEPAGE_READY_EVENT}'`), page); }
});
