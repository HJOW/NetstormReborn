// Electron 전용 확대 설정의 CPP 호환 파일 형식과 원자 저장을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import * as codec from '../src/host/options-codec.js';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';
import { decodeOriginalText } from '../../webpj/www/assets/text-encoding.js';

// 실제 파일 저장소를 순수 변환기와 결합하며 Electron 창을 열지 않는다.
const require = createRequire(import.meta.url), { OptionsFileStore } = require('../main/options-file-store.js');

test('확대 설정은 기본 꺼짐과 CPP 정수 문법을 읽고 불리언만 쓴다', () => {
    assert.equal(codec.readUpscaleOption(null), false);
    // cfg의 fsr1 원문 값마다 확대 설정 해석 결과가 CPP 정수 문법과 같은지 확인한다.
    for (const [raw, expected] of [['0', false], ['1', true], ['-2', true], ['junk', false], ['4294967296', false]]) {
        const encoded = codec.encodeOptionsText(`mQdsT\r\nfsr1="${raw}"\r\n`); assert.equal(codec.readUpscaleOption(encoded), expected);
    }
    // 불리언이 아닌 값을 쓰면 TypeError가 나는지 확인한다.
    for (const invalid of [0, 1, '1', null, undefined, {}, []]) assert.throws(() => codec.writeUpscaleOption(null, invalid), TypeError);
    assert.equal(codec.readUpscaleOption(codec.writeUpscaleOption(null, true)), true);
    assert.equal(codec.readUpscaleOption(codec.writeUpscaleOption(null, false)), false);
});

test('확대 설정 파일은 다른 내용·원자 실패·초기화 가드를 보존한다', t => {
    const parent = os.tmpdir(), root = fs.mkdtempSync(path.join(parent, 'netstorm-upscale-'));
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-upscale-')); fs.rmSync(root, { recursive: true, force: true }); });
    const store = new OptionsFileStore(root, { codec }), file = path.join(root, 'Saves', 'options.cfg');
    fs.mkdirSync(path.dirname(file)); fs.writeFileSync(file, codec.encodeOptionsText('mQdsT\r\n// keep\r\nSCREENW="1280"\r\nDoneProbe="1"\r\nUnknown="yes"\r\n'));
    assert.equal(store.getUpscale(), false); store.setUpscale(true); assert.equal(new OptionsFileStore(root, { codec }).getUpscale(), true);
    const config = new Config(new ConfigRegistry()); config.loadBytes(fs.readFileSync(file), decodeOriginalText);
    assert.equal(config.getRaw('fsr1'), '1'); assert.equal(config.getRaw('SCREENW'), '1280'); assert.equal(config.getRaw('DoneProbe'), '1'); assert.equal(config.getRaw('Unknown'), 'yes'); assert.match(config.text, /\/\/ keep/u); config.dispose();
    const before = fs.readFileSync(file), io = Object.create(fs); io.renameSync = () => { throw new Error('publish failed'); };
    assert.throws(() => new OptionsFileStore(root, { codec, io }).setUpscale(false), /publish/u); assert.deepEqual(fs.readFileSync(file), before); assert.deepEqual(fs.readdirSync(path.dirname(file)), ['options.cfg']);
    assert.throws(() => store.setUpscale('1'), TypeError); assert.deepEqual(fs.readFileSync(file), before);
    store.setUpscale(false); assert.equal(new OptionsFileStore(root, { codec }).getUpscale(), false); store.resetAll(); assert.throws(() => store.setUpscale(true), /초기화/u);
});
