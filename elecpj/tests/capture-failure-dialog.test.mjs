// 캠페인에서 경고가 억제되어도 쓸 수 있는 녹화 실패 Tell 본문의 실제 파서 계약이다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { captureFailureBody, openCaptureFailure } from '../src/platform/capture-failure-dialog.js';
import { prepareDialogContent } from '../../webpj/www/ui/html-text.js';

// 여섯 언어가 실제 Tell 파서에서 비어 있지 않은 안내와 단일 닫기 명령을 만든다.
for (const language of ['english', 'korean', 'japanese', 'german', 'french', 'spanish']) {
    test(`녹화 오류 창: ${language}의 실제 본문/닫기 단추`, () => {
        const content = prepareDialogContent(captureFailureBody(language), { substitute: text => text });
        assert.equal(content.empty, false); assert.ok(content.styleText.length > 20); assert.equal(content.directives.buttons.length, 1);
        assert.equal(content.directives.buttons[0].command.name, 'DoNothing'); assert.equal(content.directives.buttons[0].command.argument, '0');
    });
}
test('녹화 오류 창: 미지원 언어는 영어이며 UI 준비 전에는 빈 창을 만들지 않는다', () => {
    assert.equal(captureFailureBody('unknown'), captureFailureBody('english')); assert.equal(openCaptureFailure(null), false); assert.equal(openCaptureFailure({ _mainMenu: {} }), false);
});
