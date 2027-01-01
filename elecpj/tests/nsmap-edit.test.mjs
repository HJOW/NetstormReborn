// 22차 nsmap 편집 모델의 설정·언어·메시지·버튼 편집을 화면 없이 검사한다. cpppj NsmapEditTests와 같은 경우를 본다. (2026-12-31 EL-NSMAP-3)
import assert from 'node:assert/strict';
import test from 'node:test';
import { createNsmapDocument, encodeNsmap, inspectNsmap } from '../../webpj/www/editor/nsmap-document.js';
import { NsmapEdit } from '../../webpj/www/editor/nsmap-edit.js';

// 검사에 쓰는 작은 문서다. 영어가 기본이고 한국어는 일부만 번역했다.
function sample() {
    return createNsmapDocument({ fort: Uint8Array.of(0x46, 0, 2, 0), scenario: '[Header]\ntitle={t:title}\nmyStartMoney=5000 // keep\n[A.]\n{t:a.body1}\n$Button={t:a.button1},DoNothing,0\n$Timeout=30,DoNothing,0\n\n[Failed][GoodTeamDead]\n{t:failed-goodteamdead.body1}\n[END]\n',
        texts: new Map([['english', new Map([['title', 'Map'], ['a.body1', 'Hello'], ['a.button1', 'Go!'], ['failed-goodteamdead.body1', 'Lost']])], ['korean', new Map([['title', '지도']])]]) });
}
// 동작이 거부되고 문서가 그대로인지 본다.
function refused(edit, action) { const before = encodeNsmap(edit.document); assert.throws(action); assert.deepEqual(encodeNsmap(edit.document), before); }

test('설정은 공통 대본에, 이름은 그 언어의 문구로 들어가고 다른 줄은 그대로다', () => {
    const original = sample(), edit = new NsmapEdit(original); assert.ok(!edit.changed); edit.setSetting('myStartMoney', '9000', 'korean'); assert.ok(edit.changed); assert.ok(edit.document.scenario.includes('myStartMoney="9000" // keep\n'));
    edit.setSetting('title', '섬 // "하나" $&', 'korean'); assert.equal(edit.own('title', 'korean'), '섬 // `"하나`" $&'); assert.equal(edit.own('title', 'english'), 'Map'); assert.ok(edit.document.scenario.includes('title="{t:title}"\n'));
    edit.setSetting('ai2Name', '바람', 'korean'); assert.equal(edit.text('ai2.name', 'english'), '바람'); edit.setSetting('ai2Name', 'Wind', 'english'); assert.equal(edit.text('ai2.name', 'korean'), '바람'); assert.equal(edit.text('ai2.name', 'english'), 'Wind');
    edit.setSetting('ai2Name', '', 'korean'); assert.equal(edit.own('ai2.name', 'english'), null); assert.equal(edit.own('ai2.name', 'korean'), null); assert.ok(edit.document.scenario.includes('ai2Name=""'));
    edit.accept(); assert.ok(!edit.changed); refused(edit, () => edit.setSetting('title', 'a\nb', 'english')); assert.deepEqual(encodeNsmap(original), encodeNsmap(sample())); // 받은 문서는 바꾸지 않는다.
});

test('번역을 넣고 지우고 기본 언어를 바꿔도 빠지는 문구가 없다', () => {
    const edit = new NsmapEdit(sample()); assert.deepEqual(edit.languages(), ['english', 'korean']); assert.deepEqual(['korean', 'english', 'german'].map((name) => edit.missing(name)), [3, 0, 4]);
    edit.setText('a.body1', 'korean', '안녕\r\n하세요'); assert.equal(edit.text('a.body1', 'korean'), '안녕\n하세요'); assert.equal(edit.missing('korean'), 2); edit.setText('a.body1', 'korean', ''); assert.equal(edit.text('a.body1', 'korean'), 'Hello');
    for (const [id, language, value] of [['a.body1', 'english', ''], ['a.button1', 'korean', '네, 갑니다'], ['a.button1', 'korean', '가나다라마바사아자차카타파하가나다라마바'], ['a.body1', 'korean', '[Header]\nmyStartMoney=1'], ['a.body1', 'korean', '$Button=X,MissionAbort,1'], ['a.body1', 'korean', '{t:title}']]) refused(edit, () => edit.setText(id, language, value)); // 대본의 구조를 바꾸거나 버퍼를 넘는 문구다.
    refused(edit, () => edit.removeLanguage('english')); edit.setDefaultLanguage('korean'); assert.equal(edit.languages()[0], 'korean'); assert.equal(edit.missing('korean'), 0); assert.equal(edit.text('title', 'korean'), '지도'); assert.equal(edit.text('a.body1', 'korean'), 'Hello');
    edit.removeLanguage('english'); assert.equal(edit.languages().length, 1); assert.equal(edit.text('title', 'english'), '지도'); refused(edit, () => edit.setDefaultLanguage('klingon'));
});

test('메시지 목록은 설정과 [END]를 빼고 본문·버튼·시간을 순서대로 보인다', () => {
    const messages = new NsmapEdit(sample()).messages(); assert.deepEqual(messages.map((message) => message.key), ['[a.]', '[failed][goodteamdead]']);
    assert.deepEqual(messages[0].items.map(({ command, id, argument }) => [command, id, argument]), [['', 'a.body1', ''], ['Button', 'a.button1', 'DoNothing,0'], ['Timeout', '', '30,DoNothing,0']]);
});

test('승리 메시지를 더하면 [END] 앞에 들어가고 지우면 처음 문서로 돌아온다', () => {
    const edit = new NsmapEdit(sample()), before = encodeNsmap(edit.document), index = edit.addMessage(['Succeeded', 'BadTeamDead'], 'korean', '<h2>승리</h2>', '나가기', 'MissionAbort', '1'); assert.equal(index, 2);
    assert.ok(edit.document.scenario.endsWith('[Succeeded][BadTeamDead]\n{t:succeeded-badteamdead.body1}\n$Button={t:succeeded-badteamdead.button1},MissionAbort,1\n\n[END]\n')); assert.equal(edit.text('succeeded-badteamdead.body1', 'english'), '<h2>승리</h2>');
    edit.setText('succeeded-badteamdead.body1', 'english', '<h2>Victory</h2>'); assert.equal(edit.text('succeeded-badteamdead.body1', 'korean'), '<h2>승리</h2>');
    for (const name of [['succeeded', 'badteamdead'], ['Header'], ['a]b']]) refused(edit, () => edit.addMessage(name, 'english', 'x', 'y', 'DoNothing', '0')); // 이미 있거나 쓸 수 없는 조건이다.
    assert.ok(!inspectNsmap(edit.document).some((issue) => issue.error)); edit.removeMessage(index); assert.deepEqual(encodeNsmap(edit.document), before); refused(edit, () => edit.removeMessage(0)); refused(edit, () => edit.removeMessage(9));
});

test('버튼과 본문을 더하고 지울 때 나머지 줄은 바뀌지 않는다', () => {
    const edit = new NsmapEdit(sample()), before = edit.document.scenario; edit.addButton(1, 'english', 'Leave', 'MissionAbort', '0'); assert.ok(edit.document.scenario.endsWith('{t:failed-goodteamdead.body1}\n$Button={t:failed-goodteamdead.button1},MissionAbort,0\n[END]\n'));
    edit.removeItem(1, 1); assert.equal(edit.document.scenario, before); assert.equal(edit.own('failed-goodteamdead.button1', 'english'), null); edit.removeItem(1, 0); assert.equal(edit.messages()[1].items.length, 0);
    edit.addBody(1, 'korean', '졌습니다'); assert.equal(edit.document.scenario, before); assert.equal(edit.text('failed-goodteamdead.body1', 'english'), '졌습니다'); refused(edit, () => edit.addBody(1, 'korean', '또'));
    refused(edit, () => edit.addButton(0, 'english', 'Next', 'MissionBegin', 'two words')); refused(edit, () => edit.addButton(0, 'english', 'a,b', 'DoNothing', '0'));
});
