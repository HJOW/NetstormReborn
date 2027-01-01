// 시작 질문의 실제 CRT 참조/표시 BYTE와 같은 Html 창/No 명령을 검사한다. 게임 창/프레임 루프는 실행하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { createRequire } from 'node:module';
import { formatStartupButtons, formatStartupWarning } from '../../webpj/www/editor/startup-text-format.js';
import { makeNetstormStartupUi } from '../../webpj/www/editor/netstorm-startup-ui.js';
import { checkStartupState } from '../../webpj/www/editor/startup-state-check.js';
import { makeClientSavedStateReader } from '../../webpj/www/editor/client-saved-state-reader.js';
import { RawFileName } from '../../webpj/www/core/raw-file-name.js';
import { createGamePlatform } from '../../webpj/www/platform/game-platform.js';
import { createEditorExtensions } from '../src/platform/editor-runtime.js';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { savedStateImage } from './saved-state-read-support.mjs';

// 실제 고정 파일 장치다. 질문/버튼 서식은 같은 시작 상태 부모가 제공한다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js');

test('질문 f/s 서식은 현재 Windows CRT의 독립 참조102행과 부호/정밀도/폭까지 일치한다', () => {
    const text = fs.readFileSync(new URL('./fixtures/startup-text-msvcrt-20261202.tsv', import.meta.url), 'utf8').replace(/\r\n/gu, '\n'), metadata = JSON.parse(fs.readFileSync(new URL('./fixtures/startup-text-msvcrt-20261202.tsv.json', import.meta.url), 'utf8'));
    assert.equal(crypto.createHash('sha256').update(text).digest('hex'), metadata.sha256); const rows = text.split('\n').filter((line) => line && !line.startsWith('#')); assert.equal(rows.length, 102);
    // 입력 비트/서식만 실행하고 독립 CRT 출력과 비교한다. 기대 출력으로 문자열을 조립하지 않는다.
    for (const row of rows) { const [bits, pattern, expected] = row.split('\t'); assert.equal(formatStartupWarning(pattern, Buffer.from(bits, 'hex').readFloatLE(), 'Buttons'), Buffer.from(expected, 'hex').toString('utf8'), row); }
});

test('서식은 두 인자 종류/%%와 실제 표시 부호화256/8192BYTE·끝 NUL 공간을 지킨다', () => {
    assert.equal(formatStartupButtons('%% %s %s', 'Yes', 'No'), '% Yes No'); assert.equal(formatStartupWarning('%2.1f %s', 1.25, 'No'), '1.3 No');
    assert.equal(formatStartupButtons('%s%s', '예'.repeat(31), '아'.repeat(31)).length, 62); assert.throws(() => formatStartupButtons('%s%s', '예'.repeat(32), '아'.repeat(32)), /BYTE 상한/);
    assert.equal(formatStartupWarning('%2.1f%s', 1.5, 'x'.repeat(8188)).length, 8191); assert.throws(() => formatStartupWarning('%2.1f%s', 1.5, 'x'.repeat(8189)), /BYTE 상한/);
    // 원문이 공급하지 않은 종류/개수나 동적 폭을 해석하지 않는다.
    for (const pattern of ['%s%f', '%f', '%f%s%s', '%n%s', '%*f%s', '%f%s%']) assert.throws(() => formatStartupWarning(pattern, 1.5, 'Buttons'), /서식/);
    assert.throws(() => formatStartupWarning('%f%s', Infinity, ''), /유한 실수/);
});

test('미선택 시작 UI 장치는 메뉴/자원이나 파일을 요구하지 않는다', () => {
    const ui = makeNetstormStartupUi({}); assert.equal(checkStartupState({ ...ui, configInt: () => 0 }), 0); assert.throws(() => ui.tell('body', 0, 0), /실제 메뉴/);
});

test('실제 사용자 reader의 최근 기록은 같은 Html/돌 단추를 만들고 No가 실제 큐에서 파일만 삭제한다', (t) => {
    const { app } = netstormEditorClientScene(t), io = editorFileIpcScene(t), savedState = new SavedStateFile(io.metadataRoot); t.after(() => savedState.dispose());
    const extensions = createEditorExtensions({ ...io.host, savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } }); app._gameData.set('startupStateCheck', 1);
    const file = savedState.path(), now = app._gameClock.wallSeconds(), saved = ((Math.floor(now) - 90) | 0) || 1; fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, savedStateImage(0, 2, 0, saved));
    const reader = makeClientSavedStateReader({ local: app._clientLocal, coreData: app._clientCoreData, players: app._clientPlayers, fort: app._clientFort, gameplay: app._clientGameplay, fileNames: new RawFileName(), device: savedState });
    const paused = app._gameClock.paused(), ui = makeNetstormStartupUi(app);
    assert.equal(checkStartupState({ ...ui, configInt: (key) => app._gameData.readInt(key, 0).value, readSavedState: () => reader.read(), wallSeconds: () => app._gameClock.wallSeconds() }), 1);
    const dialog = app._mainMenu.dialog; assert.equal(dialog, app._tellDialog); assert.equal(app._tellBriefing, false); assert.equal(app._gameClock.paused(), paused); assert.ok(dialog.controlPoint('Yes')); assert.ok(dialog.controlPoint('No')); assert.equal(dialog.buttons.length, 2);
    assert.equal(dialog.buttons[0].command.name, 'StateReconnect'); assert.equal(dialog.buttons[1].command.name, 'DelStateFile'); app._mainMenu.render(app._surface); assert.ok(app._surface.pixels.some((value) => value !== 0));
    const blocks = app._clientLocal.state(), before = Object.fromEntries(Object.entries(blocks).map(([name, bytes]) => [name, bytes.slice()])), no = dialog.controlPoint('No'); dialog.pointerDown(no.x, no.y); dialog.pointerUp(no.x, no.y);
    assert.equal(app._mainMenu.dialog, null); assert.equal(fs.existsSync(file), true); assert.equal(app._clientInputQueue.peek().code, 0x020000ac); assert.equal(extensions['input.frame'](app), true); assert.equal(fs.existsSync(file), false); assert.equal(app._campaignWorld, null); assert.deepEqual(blocks, before);
});
