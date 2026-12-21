// 실제 게임 데이터와 Tell 변환으로 사용자 캠페인 파일의 목록·본문 링크를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { DATA_ROOT, readDataMap } from '../../webpj/tests/helpers.mjs';
import { GameData } from '../../webpj/www/assets/game-data.js';
import { Config } from '../../webpj/www/assets/config.js';
import { buildMenuResources } from '../../webpj/www/assets/menu-assets.js';
import { createTellWindow } from '../../webpj/www/ui/tell-window.js';
import { createUserCampaignTellHooks } from '../src/platform/user-campaign-list.js';
import { createEditorCatalogExtensions } from '../src/platform/editor-catalog.js';

// 출하 메뉴 데이터만 읽으며 사용자 파일은 바이트 입력으로 격리한다.
const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
const files = readDataMap(manifest.files.filter(entry => entry.bundle === 'menu').map(entry => entry.path));
const resources = buildMenuResources(files), encoder = new TextEncoder();
// 선택한 이름·제목·본문으로 실제 Config 형식의 파일을 만든다.
function record(name, title, body = 'Campaign content', language = 'english') { return { path: `d/${name}.${language}`, bytes: encoder.encode(`title="${title}"\n[Overview]\n${body}\n`) }; }
// 각 검사마다 독립된 등록부와 실제 Tell 창을 만든다.
function scene(language, read) {
    const data = GameData.build({ files, language, options: {}, product: true });
    const hooks = createUserCampaignTellHooks(data, read);
    return { data, hooks, tell: (name) => createTellWindow({ gameData: data, resources, name, screen: { width: 1024, height: 768 }, hooks }).window };
}

test('실제 캠페인 Tell은 사용자 행과 파일별 제목·정렬된 링크를 만든다', () => {
    const calls = [], records = [record('GuideZ', 'Zulu', 'Z section'), record('GuideA', 'Alpha', 'A section'), record('GuideSep', '--separator')];
    const { data, tell } = scene('english', language => { calls.push(language); return records; });
    const parent = tell('UCampaign'); assert.ok(parent.menu.items.some(item => item.label === 'User Made Campaigns' && item.command.argument === 'offical6.overview'));
    const list = tell('offical6.overview'); assert.deepEqual(list.links.destinations, ['cmd:Tell,GuideA.overview', 'cmd:Tell,GuideZ.overview']);
    assert.match(list.content.styleText, /Alpha/u); assert.match(list.content.styleText, /Zulu/u); assert.doesNotMatch(list.content.styleText, /separator/u);
    assert.equal(data.findTellSection('GuideA.overview').trim(), 'A section'); assert.deepEqual(calls, ['english']); assert.equal(data.registry.findByName('cur'), null);
});

test('선택 언어 전체 부재만 영어로 대체하고 다시 열 때 자기 파일 객체를 갱신한다', () => {
    const calls = []; let text = 'First';
    const { data, hooks, tell } = scene('korean', language => { calls.push(language); return language === 'english' ? [record('GuideOnly', text)] : []; });
    tell('UCampaign'); const first = tell('offical6.overview'); assert.match(first.content.styleText, /First/u);
    const count = data.registry.objects.length; text = 'Second'; const second = tell('offical6.overview');
    assert.match(second.content.styleText, /Second/u); assert.equal(data.registry.objects.length, count); assert.deepEqual(calls, ['korean', 'english', 'korean', 'english']);
    assert.equal(hooks.inlineList('d/not-allowed.*', 'Tell', '{cur.file}.overview'), null); assert.equal(data.registry.findByName('cur'), null);
});

test('중복 prefix는 첫 항목을 쓰고 다른 소유자의 등록 객체는 덮지 않는다', () => {
    const records = [record('GuideDuplicate', 'First'), record('guideduplicate', 'Second'), record('GuideOther', 'Third')];
    const { data, hooks } = scene('english', () => records), source = data.get('userSpec');
    const existing = new Config(data.registry, 'GuideOther'); existing.append('title="Existing"');
    const html = hooks.inlineList(source, 'Tell', '{cur.file}.overview'); assert.match(html, /First/u); assert.doesNotMatch(html, /Second/u); assert.match(html, /Existing/u);
    assert.equal(data.get('GuideDuplicate.index'), '1'); assert.equal(data.get('GuideOther.title'), 'Existing'); assert.equal(data.get('GuideOther.index'), null);
    assert.throws(() => createUserCampaignTellHooks(data, null), /파일 장치/u);
});

test('제품 편집 확장은 두 캠페인 Tell에만 파일 목록 훅을 제공한다', () => {
    const data = GameData.build({ files, language: 'english', options: {}, product: true }), app = { _gameData: data }, calls = [];
    const catalog = { list: () => ({ rows: [] }), userCampaigns: language => { calls.push(language); return [record('GuideProduct', 'Product')]; } };
    const extensions = createEditorCatalogExtensions({ editorCatalog: catalog });
    // 실제 제품의 Tell 생성기는 현재 대상에 대해 확장의 훅만 빌린다.
    const tell = name => createTellWindow({ gameData: data, resources, name, screen: { width: 1024, height: 768 }, hooks: extensions['editor.tellHooks'](app, name) }).window;
    assert.ok(tell('UCampaign').menu.items.some(item => item.command?.argument === 'offical6.overview'));
    assert.deepEqual(tell('offical6.overview').links.destinations, ['cmd:Tell,GuideProduct.overview']);
    assert.equal(data.findTellSection('GuideProduct.overview').trim(), 'Campaign content'); assert.deepEqual(calls, ['english']);
    assert.deepEqual(extensions['editor.tellHooks'](app, 'Credits'), {});
    const without = createEditorCatalogExtensions({ editorCatalog: { list: catalog.list } });
    assert.deepEqual(without['editor.tellHooks'](app, 'UCampaign'), {});
});

test('긴 캠페인 제목은 원본 표시 버퍼 경계로 자르고 완전한 문자와 링크를 유지한다', () => {
    const records = [record('GuideLong', 'W'.repeat(300)), record('GuideKorean', '한'.repeat(100)), record('GuideMixed', 'a'.repeat(76) + '한끝')];
    const { data, hooks } = scene('korean', () => records);
    const html = hooks.inlineList(data.get('userSpec'), 'Tell', '{cur.file}.overview');
    assert.ok(html.includes('W'.repeat(79))); assert.ok(!html.includes('W'.repeat(80)));
    assert.ok(html.includes('한'.repeat(19))); assert.ok(!html.includes('한'.repeat(20)));
    assert.ok(html.includes('a'.repeat(76) + '</a>')); assert.ok(!html.includes('a'.repeat(76) + '한'));
    assert.match(html, /cmd:Tell,GuideLong\.overview/u); assert.match(html, /cmd:Tell,GuideKorean\.overview/u);
});

// 실제 Electron 파일 목록 훅과 공유 Tell 파서를 통과한 긴 본문의 모든 링크·꼬리·임시 Config 수명을 확인한다.
test('CPP1544 NB08 제품 적응: 실제 사용자 파일 목록의 두 완전한 링크와 긴 본문·꼬리가 Tell에 남는다', () => {
    const records = [record('GuideFirst', 'Alpha'), record('GuideLast', 'Zulu')];
    const { data, hooks } = scene('english', () => records);
    const prefix = 'HEAD ' + 'P'.repeat(128);
    // 실제 Tell 첫 HTML 변환은 평문 LF를 공백으로 접으므로 지시문 경계는 br 태그로 입력한다.
    const rawBody = prefix + '<br>$Menu=%' + data.get('userSpec') + ',Tell,{cur.file}.overview <br>TAIL';
    const result = createTellWindow({ gameData: data, resources, name: 'offical6.overview', rawBody, screen: { width: 1024, height: 768 }, hooks });
    assert.ok(result.window);
    assert.deepEqual(result.window.links.destinations, ['cmd:Tell,GuideFirst.overview', 'cmd:Tell,GuideLast.overview']);
    assert.ok(result.window.content.styleText.includes(prefix));
    assert.ok(result.window.content.styleText.includes('Alpha'));
    assert.ok(result.window.content.styleText.includes('Zulu'));
    assert.match(result.window.content.styleText, /TAIL\n+$/u);
    assert.equal(data.registry.findByName('cur'), null);
    assert.equal(data.registry.findByName('param'), null);
    assert.ok(data.registry.findByName('GuideFirst'));
    assert.ok(data.registry.findByName('GuideLast'));
    result.window.close();
    assert.equal(result.window.closed, true);
});
