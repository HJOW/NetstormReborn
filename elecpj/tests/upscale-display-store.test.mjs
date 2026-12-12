// 큰 해상도와 확대 키의 실제 파일 원자 게시 및 기본 잠금을 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import * as codec from '../src/host/options-codec.js';

// 메인 저장소만 로드하며 실제 게임 창은 열지 않는다.
const { OptionsFileStore } = createRequire(import.meta.url)('../main/options-file-store.js');

test('고해상도 허용은 명시적으로만 쓰며 세 키의 게시 실패는 기존 파일을 보존한다', t => {
    const parent = os.tmpdir(), root = fs.mkdtempSync(path.join(parent, 'netstorm-upscale-display-'));
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-upscale-display-')); fs.rmSync(root, { recursive: true, force: true }); });
    const store = new OptionsFileStore(root, { codec }), file = path.join(root, 'Saves', 'options.cfg'); store.setDisplay(1280, 720); store.setUpscale(false);
    const before = fs.readFileSync(file), io = Object.create(fs); io.renameSync = () => { throw new Error('publish failed'); };
    assert.equal(store.supportsDisplay(3840, 2160), false); assert.equal(store.supportsDisplay(3840, 2160, true), true);
    assert.throws(() => store.setDisplay(3840, 2160), /해상도/u); assert.throws(() => new OptionsFileStore(root, { codec, io }).setDisplay(3840, 2160, true), /publish/u);
    assert.deepEqual(fs.readFileSync(file), before); assert.deepEqual(fs.readdirSync(path.dirname(file)), ['options.cfg']); assert.equal(store.getUpscale(), false);
    store.setDisplay(3840, 2160, true); const reopened = new OptionsFileStore(root, { codec });
    assert.deepEqual(reopened.getDisplay(true), { width: 3840, height: 2160 }); assert.deepEqual(reopened.getDisplay(), { width: 1280, height: 720 }); assert.equal(reopened.getUpscale(), true);
    store.resetAll(); assert.throws(() => store.setDisplay(1920, 1080, true), /초기화/u);
});

test('잘못된 허용 인수는 파일 읽기 전에 거부한다', () => {
    const io = Object.create(fs); io.lstatSync = () => assert.fail('설정 파일 접근');
    const store = new OptionsFileStore(path.join(os.tmpdir(), 'netstorm-upscale-invalid-input'), { codec, io });
    assert.throws(() => store.getDisplay('true'), TypeError); assert.throws(() => store.supportsDisplay(1920, 1080, 1), TypeError); assert.throws(() => store.setDisplay(1920, 1080, 'true'), TypeError);
});
