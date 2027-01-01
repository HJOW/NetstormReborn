// webpj와 elecpj가 함께 쓰는 커스텀 맵 편집 모듈(www/editor)의 경계를 본다.
// 사용: node --test tests/editor-shared.test.mjs. 편집 동작의 시험은 지금 elecpj/tests에 있으므로 이 폴더를 고치면 두 판본의 검사를 모두 돌린다.
// (2027-01-01 WB04-E3089: 편집 모듈을 elecpj에서 옮기면서 추가, WB-CMAP-2)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const WWW_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', 'www'); // 웹 공개 루트다.
const EDITOR_ROOT = path.join(WWW_ROOT, 'editor'); // 공유 편집 모듈의 폴더다.
// 편집을 시작하는 모듈이다. 나머지는 모두 여기서 닿아야 한다.
const ENTRIES = ['solo-editor-runtime.js', 'solo-editor-state.js', 'netstorm-editor-name-ui.js', 'netstorm-editor-maps.js'];
// LAN과 Electron 호스트에만 필요해 elecpj에 남긴 모듈의 이름이다. 같은 이름이 이 폴더에 생기면 경계가 무너진 것이다.
const HOST_ONLY = ['netstorm-editor-state.js', 'editor-runtime.js', 'editor-catalog.js', 'netstorm-multiplayer-fort-ui.js', 'netstorm-multiplayer-fort-state.js', 'netstorm-lan-choice.js', 'map-list-dialog.js', 'map-list-model.js', 'netstorm-map-list-ui.js', 'host-display-shadow.js'];

// 한 파일이 정적·동적으로 import하는 상대 경로를 절대 경로로 준다.
function imports(file) {
    return [...fs.readFileSync(file, 'utf8').matchAll(/(?:\bfrom|\bimport)\s*\(?\s*['"](\.[^'"]+)['"]/gu)].map((match) => path.resolve(path.dirname(file), match[1]));
}

// 시작 파일들에서 import로 닿는 파일을 모두 모은다. 값은 처음 닿은 길이다.
function reach(files) {
    const found = new Map(files.map((file) => [file, [file]])), queue = [...files];
    while (queue.length) { const file = queue.shift(); for (const next of imports(file)) if (!found.has(next)) { found.set(next, [...found.get(file), next]); queue.push(next); } } // 새로 닿은 파일이 없을 때까지 따라간다.
    return found;
}
// 길을 www 기준의 짧은 이름으로 적는다.
const route = (files) => files.map((file) => path.relative(WWW_ROOT, file).replaceAll('\\', '/')).join(' -> ');

test('공유 편집 모듈은 www 안에서만 import하고 호스트 전용 모듈을 들이지 않는다', () => {
    const files = fs.readdirSync(EDITOR_ROOT), found = reach(files.map((name) => path.join(EDITOR_ROOT, name))); assert.ok(files.length > 90, '검사 대상이 너무 적다: ' + files.length);
    assert.deepEqual([...found].filter(([file]) => !file.startsWith(WWW_ROOT + path.sep) || !fs.existsSync(file)).map(([, files]) => route(files)), []); // www 밖이나 없는 파일로 가는 길이 없다.
    assert.deepEqual(files.filter((name) => HOST_ONLY.includes(name)), []);
    const used = reach(ENTRIES.map((name) => path.join(EDITOR_ROOT, name))); assert.deepEqual(files.filter((name) => !used.has(path.join(EDITOR_ROOT, name))), []); // 편집에서 쓰지 않는 파일이 배포물에 남지 않는다.
});

test('공유 편집 모듈은 모두 브라우저 전용 전역 없이 적재된다', async () => {
    for (const name of fs.readdirSync(EDITOR_ROOT)) assert.ok(Object.keys(await import(pathToFileURL(path.join(EDITOR_ROOT, name)).href)).length > 0, name); // 적재만으로 화면이나 저장소를 쓰지 않고, 내보내는 것이 있다.
});

test('웹 시작점은 편집 모듈을 모두 적재하고 www 밖이나 호스트 전용 모듈은 들이지 않는다', () => {
    for (const start of ['bootstrap.js', 'platform/web-editor.js']) { // 번들 시작점과, 번들 없는 debug.html이 따로 적재하는 연결 모듈이다. (2027-01-01 WB04-E3090)
        const found = reach([path.join(WWW_ROOT, start)]); assert.ok(found.size > 500, start + '의 길이 너무 짧다: ' + found.size);
        assert.deepEqual(fs.readdirSync(EDITOR_ROOT).filter((name) => !found.has(path.join(EDITOR_ROOT, name))), [], start);
        assert.deepEqual([...found].filter(([file]) => HOST_ONLY.includes(path.basename(file)) || !file.startsWith(WWW_ROOT + path.sep)).map(([, files]) => route(files)), [], start); // LAN과 Electron 코드는 웹 배포물에 없다.
    }
    for (const page of ['bootstrap.js', 'debug.html']) assert.match(fs.readFileSync(path.join(WWW_ROOT, page), 'utf8'), /new Netstorm\(\{ accessibility: true, platform: createWebEditorPlatform\(\) \}\)/u, page); // 두 페이지의 기능이 같다.
});
