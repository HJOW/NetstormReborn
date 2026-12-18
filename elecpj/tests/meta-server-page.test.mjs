// 서버 페이지 표시와 HTML $Zsend의 제품 확장 결선을 검사한다(2026-12-18 WB04-E2800).
import assert from 'node:assert/strict';
import test from 'node:test';
import { createEditorExtensions } from '../src/platform/editor-runtime.js';
import { displayTextCodec } from '../../webpj/www/assets/display-text.js';

// 편집 장치 문법만 갖춘 호스트다. 확장 함수를 만드는 데 실제 파일 접근은 없다.
function extensions() {
    return createEditorExtensions({ editorFiles: { root: () => '' }, savedState: { path: () => '' }, editorCatalog: { list: () => [] } });
}

// 현재 Client를 기록하는 가짜 앱이다. network가 null이면 메타 Client가 없는 상태다.
function fakeApp(network, opened = []) {
    return { platform: { extensions: { invoke: (name, fallback) => (name === 'network.client' ? network ?? fallback() : fallback()) } },
        _openTell: (name, options) => { opened.push({ name, options }); return true; } };
}

test('창 파서의 $Zsend 인자는 표시 부호화해 현재 Client로 보낸다', () => {
    const sent = [], app = fakeApp({ sendHtmlZsend: (...fields) => sent.push(fields.map(value => displayTextCodec.decode(value))) });
    extensions()['editor.tellHooks'](app, 'ZSEND(ADMIN,GETPLAYER,1X1)').zsend('ADMIN', 'GETPLAYER', '1X1');
    assert.deepEqual(sent, [['ADMIN', 'GETPLAYER', '1X1']]);
    assert.doesNotThrow(() => extensions()['editor.tellHooks'](fakeApp(null), 'x').zsend('a', 'b', 'c')); // 연결이 없으면 보내지 않는다.
});

test('서버 페이지는 본문 그대로 HTML 창으로 연다', () => {
    const opened = [], bytes = displayTextCodec.encode('<h2>길드</h2>\n$Button=OK,Tell,Blank\n');
    const text = String.fromCharCode(...bytes);
    assert.equal(extensions()['presentation.serverPage'](fakeApp(null, opened), text), true);
    assert.deepEqual(opened, [{ name: 'ServerPage', options: { serverBody: '<h2>길드</h2>\n$Button=OK,Tell,Blank\n' } }]);
});
