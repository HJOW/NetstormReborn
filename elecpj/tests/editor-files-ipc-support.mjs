// 실제 main/preload/renderer 경계를 창 없이 사용하는 공통 보호 파일 시험 장면이다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import vm from 'node:vm';
import { createRequire } from 'node:module';
import { createEditorFiles } from '../src/platform/editor-files.js';

// 같은 실제 목록 owner와 요청 검증기를 사용한다. 렌더러에는 Node를 노출하지 않는다.
const require = createRequire(import.meta.url), { EditorCatalogDevice } = require('../main/editor-catalog-ipc.js'), { makeEditorFilesHandler } = require('../main/editor-files-ipc.js');
// 원본 사본은 보호 source에 두고 IPC 복제/반납과 안전한 임시 루트 정리를 제공한다.
export function editorFileIpcScene(t) {
    const parent = path.resolve(os.tmpdir()), base = fs.mkdtempSync(path.join(parent, 'netstorm-editor-file-ipc-')), sourceRoot = path.join(base, 'install'), workRoot = path.join(base, '사용자', 'CustomMaps'), metadataRoot = path.join(base, '사용자', 'Editor'), original = fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort', import.meta.url)); fs.mkdirSync(path.join(sourceRoot, 'd'), { recursive: true }); fs.writeFileSync(path.join(sourceRoot, 'd/TEST01.fort'), original);
    const device = new EditorCatalogDevice({ sourceRoot, workRoot, metadataRoot }), handler = makeEditorFilesHandler({ getCatalog: () => device, isTrustedSender: (event) => event.trusted }); let host;
    const ipcRenderer = { sendSync: (channel, input) => { assert.equal(channel, 'netstorm:editor-files'); const event = { trusted: true }; handler(event, structuredClone(input)); return structuredClone(event.returnValue); } }; // 실제 IPC처럼 realm을 바꾸고 Buffer를 Uint8Array로 복사한다.
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js', import.meta.url), 'utf8'), { require: () => ({ ipcRenderer, contextBridge: { exposeInMainWorld: (name, value) => { assert.equal(name, 'netstormHost'); host = value; } } }), console });
    // 이 도우미는 editor-files 채널만 연결한다. 공용 preload에 추가된 미설치 복구·인트로 영상 채널을 제품 기능으로 광고하지 않는다. 인트로를 빼 두면 영상이 없던 CPP 수집과 같은 State 39 경로를 지난다. (2026-12-26 E3035)
    const scopedHost = Object.freeze({ ...host, lanRecovery: undefined, intro: undefined });
    const files = createEditorFiles(scopedHost); t.after(() => { device.dispose(); assert.equal(path.dirname(base), parent); assert.ok(path.basename(base).startsWith('netstorm-editor-file-ipc-')); fs.rmSync(base, { recursive: true }); }); return { base, sourceRoot, workRoot, metadataRoot, original, device, host: scopedHost, files };
}
