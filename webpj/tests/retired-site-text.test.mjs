// 도움말·팁의 NetstormHQ 안내를 읽을 때 바꾸는 규칙(retired-site-text.js)과 GameFiles.read 결선을 검사한다.
// 실제 웹 공개 자료 다섯 언어와 원본 아카이브 영어 도움말·팁에서 NetstormHQ가 0건이 되고, 팁 번호·마지막 팁 명령이 남는지 본다. (2026-12-23 E2989, WB-HQ-1)
import assert from 'node:assert/strict';
import fs from 'node:fs';
import test from 'node:test';
import { applyRetiredSiteText, SUPPORT_URL, supportSentence } from '../www/assets/retired-site-text.js';
import { GameFiles } from '../www/assets/game-files.js';
import { TaffArchive } from '../www/assets/taff.js';

// 웹에 복사된 게임 자료 디렉토리 위치이다.
const DATA = new URL('../www/data/d/', import.meta.url);
// 원본 도움말이 담긴 tarc 파일 위치이다.
const ARCHIVE = new URL('../../assets/game-data/netstorm.tarc', import.meta.url);
// 도움말 규칙을 검사할 영어 외 언어 목록이다.
const LANGUAGES = ['korean', 'japanese', 'german', 'french', 'spanish'];
// Latin-1로 펼친 글(규칙과 같은 1:1 대응)이다.
const text = (bytes) => Buffer.from(bytes).toString('latin1');
// 팁 줄의 번호와 본문 목록이다.
const tips = (bytes) => [...text(bytes).matchAll(/^tip([0-9]+)="(.*)"\r?$/gm)].map((match) => [Number(match[1]), match[2]]);
// 지원 팁이 줄째 없어지고 뒤 번호가 당겨졌는지 본다. 마지막 팁은 옛 번호 39에도 남는다. cpppj 1593 시험과 같은 기대값이다. (2026-12-30 E3072)
function checkTips(raw, changed, name) {
    const before = tips(raw), after = tips(changed); assert.equal(before.length, 40, name); assert.deepEqual(after.map(([number]) => number), Array.from({ length: 40 }, (_, index) => index), name);
    assert.deepEqual(after.slice(0, 38).map(([, body]) => body), before.slice(1, 39).map(([, body]) => body), `${name} 뒤 팁의 글은 그대로`);
    assert.match(after[38][1], /<\$Config,tipNumber=0>$/, `${name} 마지막 팁 명령`); assert.equal(after[39][1], after[38][1], `${name} 옛 번호 39`);
    assert.ok(after[0][1].includes('{CText}F2{Text}'), `${name} 첫 팁`); assert.ok(after.every(([, body]) => !body.includes('HJOW')), `${name} 팁의 지원 주소`);
}

test('번역 다섯 언어 도움말·팁에서 NetstormHQ가 0건이 되고 새 주소가 들어가며 지원 팁만 없어진다', () => {
    // 언어마다 도움말과 팁 두 파일을 본다.
    for (const language of LANGUAGES) for (const kind of ['help', 'tell']) {
        const raw = new Uint8Array(fs.readFileSync(new URL(`${kind}.${language}`, DATA))), changed = applyRetiredSiteText(`d/${kind}.${language}`, raw);
        assert.ok(/netstormhq/i.test(text(raw)), `${kind}.${language} 원본에 NetstormHQ`);
        assert.doesNotMatch(text(changed), /netstormhq/i, `${kind}.${language} 바꾼 뒤 NetstormHQ`);
        assert.ok(text(changed).includes('github.com'), `${kind}.${language} 새 주소`);
        if (kind === 'tell') checkTips(raw, changed, `${kind}.${language}`);
        assert.equal(applyRetiredSiteText(`d/${kind}.${language}`, changed), changed, `${kind}.${language} 두 번 적용해도 같다`);
        assert.equal(fs.readFileSync(new URL(`${kind}.${language}`, DATA)).equals(Buffer.from(raw)), true, '원본 바이트 불변');
    }
});

test('원본 아카이브 영어 도움말·팁도 같은 규칙으로 바뀌고 [TechSupport] 절은 새 문장이 된다', () => {
    const archive = new TaffArchive(new Uint8Array(fs.readFileSync(ARCHIVE)));
    // 영어 두 파일을 아카이브에서 읽는다.
    for (const name of ['help.english', 'tell.english']) {
        const raw = archive.read('\\d\\' + name), changed = applyRetiredSiteText('d/' + name, raw);
        assert.ok(raw && /netstormhq/i.test(text(raw)));
        assert.doesNotMatch(text(changed), /netstormhq/i);
        if (name === 'tell.english') checkTips(raw, changed, name);
    }
    const tell = text(applyRetiredSiteText('d/tell.english', archive.read('\\d\\tell.english')));
    if (tell.includes('[TechSupport]')) assert.ok(tell.includes(supportSentence('english')), '[TechSupport] 새 문장');
});

test('대상이 아닌 파일·바뀐 것이 없는 파일은 같은 배열을 돌려주고, 제품 모드 GameFiles.read만 바꾼 사본을 한 번 만든다', () => {
    const plain = new TextEncoder().encode('tip0="hello"\n');
    assert.equal(applyRetiredSiteText('d/config.english', plain), plain);
    assert.equal(applyRetiredSiteText('d/tell.english', plain), plain);
    const old = new TextEncoder().encode('tip0="<a href=`"http://www.netstormhq.com`">NetstormHQ</a> visit"\r\ntip1="No more tips! More at <a href=`"http://www.netstormhq.com`">NetstormHQ</a>.<$Config,tipNumber=0>"\r\n');
    assert.equal(new GameFiles({ loose: new Map([['d/tell.english', old]]) }).read('d/tell.english'), old, '기본(원본 대조)은 바꾸지 않음');
    const files = new GameFiles({ loose: new Map([['d/tell.english', old], ['d/other.txt', plain]]), retiredSiteText: true });
    const first = files.read('\\D\\tell.english'), second = files.read('d/TELL.english');
    assert.equal(first, second, '같은 원본이면 같은 사본');
    assert.equal(text(first), 'tip0="No more tips!<$Config,tipNumber=0>"\r\ntip1="No more tips!<$Config,tipNumber=0>"\r\n');
    // cpppj RetiredSiteText_SiteTipsAreRemovedAndLaterNumbersMoveUp 과 같은 입력과 기대값이다: 다른 줄·두 줄바꿈·줄바꿈 없는 끝을 지킨다. (2026-12-30 E3072)
    for (const newline of ['\n', '\r\n']) for (const final of [newline, '']) {
        const raw = new TextEncoder().encode(['[TipList]', 'tip0="Visit <a href=`"http://www.netstormhq.com`">NetstormHQ</a>."', 'tip1="One"', 'tipped="x"', 'tip2="Out! More at NetstormHQ.<$Config,tipNumber=0>"'].join(newline) + final), once = applyRetiredSiteText('d/tell.english', raw);
        assert.equal(text(once), ['[TipList]', 'tip0="One"', 'tipped="x"', 'tip1="Out!<$Config,tipNumber=0>"'].join(newline) + (final || '\n') + 'tip2="Out!<$Config,tipNumber=0>"' + final); assert.equal(applyRetiredSiteText('d/tell.english', once), once);
    }
    assert.equal(files.read('d/other.txt'), plain);
    assert.equal(SUPPORT_URL, 'https://github.com/HJOW/NetstormReborn');
});

// cpppj RetiredSiteText_FinalAndImmediatelyFollowingSectionsRemainStable와 같은 입력과 기대값이다(2026-12-26 WB-CP1579-01).
test('[TechSupport]가 마지막 절이거나 본문이 비어도 지원 문구로 한 번만 바뀐다', () => {
    // 두 줄바꿈과 세 가지 끝(줄바꿈 없는 끝·줄바꿈 있는 끝·바로 다음 절)을 각각 본다.
    for (const newline of ['\n', '\r\n']) for (const tail of ['Old support without final newline', 'Old support\n', '[Next]\nKeep this body\n']) {
        const raw = new TextEncoder().encode('[TechSupport]' + newline + '<h2>Support</h2>' + newline + tail);
        const once = applyRetiredSiteText('d/help.english', raw), after = text(once);
        assert.ok(after.includes('HJOW/NetstormReborn')); assert.ok(!after.includes('Old support'));
        assert.equal(after.match(/^\[/gm).length, tail.startsWith('[Next]') ? 2 : 1);
        assert.equal(applyRetiredSiteText('d/help.english', once), once, '두 번 적용해도 같다');
        if (tail.startsWith('[Next]')) assert.ok(after.endsWith(tail));
    }
});
