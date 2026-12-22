// CPP 목록/정규화와 native 파일/창 실패 복구를 검사한다. 실제 창 검사는 smoke-display.mjs가 맡는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import * as codec from '../src/host/options-codec.js';
import { SCREEN_RESOLUTIONS, UPSCALE_RESOLUTIONS, normalizeResolution, logicalResolution, supportedResolution } from '../src/platform/screen-resolutions.js';
import { createDisplayExtensions } from '../src/platform/display-modes.js';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';
import { decodeOriginalText } from '../../webpj/www/assets/text-encoding.js';
import { XlatTable } from '../../webpj/www/assets/xlat.js';
// Node 파일 경계와 IPC 처리기만 불러오므로 Electron은 시작하지 않는다.
const require = createRequire(import.meta.url), { OptionsFileStore } = require('../main/options-file-store.js'), { makeDisplayHandler } = require('../main/display-ipc.js');

test('CPP의 일반7/업스케일12 목록과32비트 설정 정규화를 그대로 쓴다', () => {
    const source = fs.readFileSync(new URL('../../cpppj/src/client/ScreenResolutions.h', import.meta.url), 'utf8');
    // C++ 헤더의 각 독립 배열에서 숫자 쌍을 직접 추출해 기대값으로 쓴다.
    for (const [name, actual] of [['kScreenResolutionChoices', SCREEN_RESOLUTIONS], ['kFsrScreenResolutionChoices', UPSCALE_RESOLUTIONS]]) {
        const body = source.match(new RegExp(name + '\\{\\{(.*?)\\}\\};'))?.[1];
        const expected = [...body.matchAll(/\{(\d+),(\d+)\}/gu)].map((match) => ({ width: Number(match[1]), height: Number(match[2]) }));
        assert.deepEqual(actual, expected);
    }
    assert.deepEqual(normalizeResolution(1920, 1080), { width: 1280, height: 720 });
    assert.deepEqual(normalizeResolution(1920, 1200), { width: 1280, height: 800 });
    assert.deepEqual(normalizeResolution(1600, 1200), { width: 1280, height: 960 });
    assert.deepEqual(normalizeResolution(1280, 900), { width: 1024, height: 768 });
    assert.deepEqual(logicalResolution({ width: 3840, height: 3072 }), { width: 1280, height: 1024 });
    assert.equal(supportedResolution(1920,1080), false); assert.equal(supportedResolution(1920,1080,true), true);
    const encoded = codec.encodeOptionsText('mQdsT\r\nSCREENW="4294968576junk"\r\nSCREENH="800"\r\n'); // 원문32비트 감김과 숫자 접두를 함께 검사한다.
    assert.deepEqual(codec.readDisplayOptions(encoded), { width: 1280, height: 800 });
    assert.deepEqual(codec.readDisplayOptions(null), { width: 1024, height: 768 });
});

test('실제 cfg의 해상도 두 축은 원자 게시하고 다른 그룹/주석/초기화 가드를 보존한다', (t) => {
    const parent = os.tmpdir(), root = fs.mkdtempSync(path.join(parent, 'netstorm-display-')); // 시험이 소유한 임시 루트다.
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-display-')); fs.rmSync(root, { recursive: true, force: true }); });
    const store = new OptionsFileStore(root, { codec }), file = path.join(root,'Saves','options.cfg');
    fs.mkdirSync(path.dirname(file)); fs.writeFileSync(file, codec.encodeOptionsText('mQdsT\r\n// keep\r\nDoneProbe="1"\r\ncurrentLanguage="korean"\r\nUnknown="yes"\r\n'));
    store.setDisplay(1280,800); assert.deepEqual(new OptionsFileStore(root, { codec }).getDisplay(), { width: 1280, height: 800 });
    const config = new Config(new ConfigRegistry()); config.loadBytes(fs.readFileSync(file), decodeOriginalText);
    assert.equal(config.getRaw('SCREENW'), '1280'); assert.equal(config.getRaw('SCREENH'), '800'); assert.equal(config.getRaw('fsr1'), null);
    assert.equal(config.getRaw('DoneProbe'), '1'); assert.equal(config.getRaw('currentLanguage'), 'korean'); assert.equal(config.getRaw('Unknown'), 'yes'); assert.match(config.text,/\/\/ keep/u); config.dispose();
    store.setUpscale(true); store.setDisplay(640,480); assert.equal(store.getUpscale(), true); // 해상도를 바꿔도 선택을 잃지 않는다.
    const before = fs.readFileSync(file), io = Object.create(fs); // 교체 실패가 두 축 일부만 게시하지 않아야 한다.
    io.renameSync = () => { throw new Error('publish failed'); };
    assert.throws(() => new OptionsFileStore(root, { codec, io }).setDisplay(640,480), /publish/);
    assert.deepEqual(fs.readFileSync(file), before); assert.deepEqual(fs.readdirSync(path.dirname(file)), ['options.cfg']);
    assert.throws(() => store.setDisplay(1920,1080), /해상도/); assert.deepEqual(fs.readFileSync(file), before);
    store.resetAll(); assert.throws(() => store.setDisplay(800,600), /초기화/);
});

test('IPC는 자기 창만 즉시 변경하고 저장/창 변경 실패 때 이전 크기와 최대화를 복구한다', () => {
    const calls = [], current = { width: 1024, height: 768 }; let failSave = false, failResize = false, maximized = true; // 실패 지점을 독립적으로 주입한다.
    const store = { supportsDisplay: supportedResolution, setDisplay: (width,height) => { calls.push(['save',width,height]); if (failSave) throw new Error('disk'); } };
    const bounds = { x: 10, y: 20, width: 1040, height: 807 };
    const window = { isDestroyed: () => false, isMaximized: () => maximized, isFullScreen: () => false, getNormalBounds: () => ({ ...bounds }), unmaximize: () => { calls.push('unmaximize'); maximized=false; }, maximize: () => { calls.push('maximize'); maximized=true; }, setContentSize: (width,height) => { calls.push(['resize',width,height]); if (failResize) throw new Error('window'); }, getContentSize: () => calls.at(-1).slice(1), setBounds: (value) => calls.push(['restore',value]) };
    const handle = makeDisplayHandler({ store, current, getWindow: () => window, isTrustedSender: (event) => event.trusted });
    // 다른 프레임/잘못된 인수/미지원 크기는 디스크와 창에 접근하기 전에 막는다.
    for (const [trusted, args] of [[false,[{op:'read'}]],[true,[{op:'apply',width:1920,height:1080}]],[true,[{op:'read',path:'x'}]],[true,[{op:'read'},1]],[true,[{op:'apply',width:'640',height:480}]]]) { const event={trusted}; handle(event,...args); assert.equal(event.returnValue.ok,false); }
    assert.deepEqual(calls,[]);
    const event={trusted:true}; handle(event,{op:'apply',width:800,height:600}); assert.deepEqual(current,{width:800,height:600}); assert.deepEqual(event.returnValue,{ok:true,value:current});
    assert.deepEqual(calls.slice(0,3),['unmaximize',['resize',800,600],['save',800,600]]);
    for (const kind of ['disk','window']) { // 두 실패 모두 현재 논리 해상도를 바꾸지 않는다.
        calls.length=0; maximized=true; failSave=kind==='disk'; failResize=kind==='window'; handle(event,{op:'apply',width:640,height:480});
        assert.equal(event.returnValue.ok,false); assert.deepEqual(current,{width:800,height:600}); assert.deepEqual(calls.at(-2),['restore',bounds]); assert.equal(calls.at(-1),'maximize');
        if (failResize) assert.equal(calls.some((call)=>Array.isArray(call)&&call[0]==='save'),false);
    }
});

test('메인 응답 성공만 현재 논리 크기에 반영하고 목록/오류 안내는6언어로 제공한다', () => {
    let fail = false; const extensions=createDisplayExtensions({display:{read:()=>Object.freeze({width:1024,height:768}),apply:(width,height)=>{if(fail)throw new Error('disk');return Object.freeze({width,height});}}});
    extensions['display.applySize'](640,480); assert.deepEqual(extensions['display.logicalSize'](),{width:640,height:480});
    assert.equal(extensions['display.resolutions']().filter((size)=>size.checked).length,1);
    fail=true; assert.throws(()=>extensions['display.applySize'](1280,720),/disk/); assert.deepEqual(extensions['display.logicalSize'](),{width:640,height:480});
    for(const language of ['english','korean','japanese','german','french','spanish']) assert.ok(extensions['presentation.displayFailure'](language)); // 모든 게임 언어에 고정 안내가 있다.
});

// 해상도 하위 메뉴의 라벨은 펼침 메뉴가 xlat 로 번역하므로, 일반·업스케일 19개 크기 모두 배포 번역표(webpj/www/data/d)에 있어야 한다.
// 영어는 원문 `폭 by 높이` 를 그대로 보이며 나머지 다섯 언어는 각 표의 표기(`폭 × 높이` 또는 독일어 `폭 mal 높이` 등)이다. 2026-12-23 WB-L13-06: 공통 번역에 더한 11행의 웹 사본과 한국어 행 누락을 고정한다.
test('해상도 라벨 19개는 다섯 번역 언어 모두에서 번역된다', () => {
    // 언어마다 배포 번역표를 읽어 모든 해상도 라벨을 조회한다.
    for (const language of ['korean', 'japanese', 'german', 'french', 'spanish']) {
        const table = new XlatTable(fs.readFileSync(new URL(`../../webpj/www/data/d/xlat.${language}`, import.meta.url), 'utf8'));
        // 일반 7개와 업스케일 12개를 함께 확인한다.
        for (const { width, height } of [...SCREEN_RESOLUTIONS, ...UPSCALE_RESOLUTIONS]) {
            const source = `${width} by ${height}`, label = table.translate(source);
            assert.notEqual(label, source, `${language} ${width}x${height}`);
            assert.match(label, new RegExp(`^${width}\\s*\\S+\\s*${height}$`), `${language} ${width}x${height}`);
        }
    }
});
