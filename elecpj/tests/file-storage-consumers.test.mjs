// 공유 Settings·Progress·ModStore·초기화가 같은 파일 저장 계약으로 재실행/복구되는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import { createFileStorage } from '../src/platform/file-storage.js';
import { Settings } from '../../webpj/www/platform/settings.js';
import { Progress } from '../../webpj/www/platform/progress.js';
import { resetGameStorage } from '../../webpj/www/platform/reset-storage.js';
import { ModStore } from '../../webpj/www/modding/mod-store.js';
import { readModPackage } from '../../webpj/www/modding/mod-package.js';
// 시험 대상인 파일 기반 키-값 저장소이다.
const { FileKeyValueStore } = createRequire(import.meta.url)('../main/key-value-store.js');
// 실제 공통 패키지 분석기는 webpj와 같은 Acorn을 주입한다. 모드 엔트리는 실행하지 않는다.
const { parse } = createRequire(new URL('../../webpj/package.json', import.meta.url))('acorn');
// acorn으로 모드 패키지 글을 분석해 검증하는 함수이다.
const validate = (text) => readModPackage(text, { parse });

test('설정·진행·모드의 실제 파일 왕복과 Reset All은 다른 키를 손실시키지 않는다', async (t) => {
    const prefix = path.join(os.tmpdir(), 'netstorm-storage-consumers-'), root = fs.mkdtempSync(prefix);
    t.after(() => { assert.ok(path.resolve(root).startsWith(path.resolve(prefix))); fs.rmSync(root, { recursive: true, force: true }); });
    const storage = createFileStorage({ storage: new FileKeyValueStore(root) });
    const settings = new Settings({ storage }), progress = new Progress({ storage });
    settings.set('sound', 0); settings.set('language', 2); progress.set('DoneTheWarBegins', 1);
    const mods = new ModStore({ storage, validatePackage: validate }); await mods.load();
    const text = fs.readFileSync(new URL('../../shared/modding/v0/conformance/core-probe.nsmod.json', import.meta.url), 'utf8');
    const pkg = validate(text); await mods.install(text); await mods.setEnabled(pkg.manifest.id, true);
    // 새 어댑터/저장소 인스턴스로 실제 디스크 내용을 다시 읽는다.
    const reloaded = createFileStorage({ storage: new FileKeyValueStore(root) });
    assert.equal(new Settings({ storage: reloaded }).get('sound'), 0);
    assert.equal(new Settings({ storage: reloaded }).get('language'), 2);
    assert.equal(new Progress({ storage: reloaded }).get('donethewarbegins'), '1');
    const reloadedMods = new ModStore({ storage: reloaded, validatePackage: validate }); await reloadedMods.load();
    assert.equal(reloadedMods.list()[0].enabled, true);
    resetGameStorage(reloaded);
    assert.equal(new Settings({ storage: reloaded }).get('sound'), 1);
    assert.equal(new Progress({ storage: reloaded }).get('DoneTheWarBegins'), undefined);
    await reloadedMods.load(); assert.deepEqual(reloadedMods.list(), []);
});
