// nsmap 문서 모듈을 공통 표본(shared/nsmap)과 저장소의 원본 맵으로 검사한다. 기대값은 tools/nsmap_check.py가 만든 파일이다. (2026-12-31 EL-NSMAP-1)
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import test from 'node:test';
import { cloneNsmapDocument, compareText, convertNsmap, decodeNsmap, encodeNsmap, expandNsmap, inspectNsmap, legacyScriptText, normalizeNsmapNewlines, NSMAP_LANGUAGES, NsmapError, nsmapDisplayBytes, nsmapScriptBytes, tokenizeNsmapScenario } from '../../webpj/www/editor/nsmap-document.js';

const ROOT = path.resolve(import.meta.dirname, '../..'), SAMPLES = path.join(ROOT, 'shared/nsmap'), ORIGINALS = path.join(ROOT, 'assets/game-data/d'); // 공통 표본과 원본 맵 사본의 자리다.
// 표본 JSON 하나를 읽는다.
function json(file) { return JSON.parse(fs.readFileSync(file, 'utf8')); }
// 표본 폴더에서 확장자가 맞는 파일 이름을 준다.
function names(folder, extension) { return fs.readdirSync(path.join(SAMPLES, folder)).filter((name) => name.endsWith(extension)); }
// 구역 뒤에 남는 바이트가 없는 가장 작은 지도다.
const FORT = Uint8Array.from([0x46, 0, ...Array.from({ length: 35 }, () => [2, 0]).flat()]);

test('공통 표본의 여섯 언어 대본·저장 검사·저장 바이트가 기대값과 같다', () => {
    const files = names('valid', '.nsmap'); assert.ok(files.length >= 4);
    for (const file of files) { // 열려야 하는 파일마다 확인한다.
        const base = path.join(SAMPLES, 'valid', file.slice(0, -6)), expected = json(base + '.expected.json'), document = decodeNsmap(fs.readFileSync(base + '.nsmap'));
        assert.equal(document.defaultLanguage, expected.default, file);
        for (const [language, text] of Object.entries(expected.scripts)) { // 언어마다 푼 대본과 로더에 넘길 바이트를 비교한다.
            assert.equal(expandNsmap(document, language), text, file + ' ' + language);
            assert.equal(new TextDecoder('utf-8', { ignoreBOM: true }).decode(nsmapScriptBytes(document, language)), '\ufeff' + text.replaceAll('\n', '\r\n'));
        }
        assert.deepEqual(inspectNsmap(document).map((issue) => [issue.error ? 'error' : 'warning', issue.code, issue.language, issue.where]), expected.issues, file);
        assert.equal(Buffer.compare(Buffer.from(encodeNsmap(document)), fs.readFileSync(base + '.saved.nsmap.txt')), 0, file);
    }
});

test('잘못된 표본은 정해 둔 오류 코드로 거부한다', () => {
    const cases = json(path.join(SAMPLES, 'invalid/cases.json')), files = names('invalid', '.nsmap'); assert.equal(files.length, Object.keys(cases).length);
    for (const file of files) assert.throws(() => decodeNsmap(fs.readFileSync(path.join(SAMPLES, 'invalid', file))), (error) => { assert.ok(error instanceof NsmapError, file + ': ' + error); assert.equal(error.code, cases[file], file); return true; }); // 파일마다 코드까지 확인한다.
});

test('기존 언어별 파일을 합친 결과와 합치지 못한 구역이 기대값과 같다', () => {
    const folders = fs.readdirSync(path.join(SAMPLES, 'convert')); assert.ok(folders.length >= 4);
    for (const folder of folders) { // 변환 표본마다 있는 언어만 모아 합친다.
        const at = (name) => path.join(SAMPLES, 'convert', folder, name), scripts = new Map(NSMAP_LANGUAGES.filter((language) => fs.existsSync(at('map.' + language))).map((language) => [language, legacyScriptText(fs.readFileSync(at('map.' + language)))]));
        const { document, issues } = convertNsmap(fs.readFileSync(at('map.fort')), scripts); assert.equal(Buffer.compare(Buffer.from(encodeNsmap(document)), fs.readFileSync(at('expected.nsmap'))), 0, folder);
        assert.deepEqual(issues.map((issue) => [issue.language, issue.section, issue.occurrence, issue.reason]), json(at('expected.issues.json')), folder);
    }
});

test('저장소의 원본 맵 전체가 기준 도구와 같은 바이트로 바뀌고 다시 풀면 원래 대본이 된다', () => {
    const prints = json(path.join(SAMPLES, 'originals.json')), entries = fs.readdirSync(ORIGINALS), groups = new Map();
    for (const name of entries) { const dot = name.lastIndexOf('.'), stem = name.slice(0, dot).toLowerCase(); if (!groups.has(stem)) groups.set(stem, new Map()); groups.get(stem).set(name.slice(dot + 1).toLowerCase(), name); } // 이름별로 지도와 언어 파일을 묶는다.
    let compared = 0;
    for (const [stem, files] of groups) { // 지도와 대본이 모두 있는 이름만 바꾼다.
        const scripts = new Map(NSMAP_LANGUAGES.filter((language) => files.has(language)).map((language) => [language, legacyScriptText(fs.readFileSync(path.join(ORIGINALS, files.get(language))))])); if (!files.has('fort') || !scripts.size) continue;
        const { document } = convertNsmap(fs.readFileSync(path.join(ORIGINALS, files.get('fort'))), scripts), bytes = encodeNsmap(document), key = Object.keys(prints).find((name) => name.toLowerCase() === stem || name.toLowerCase() === stem + '.fort');
        assert.ok(key, stem); assert.equal(createHash('sha256').update(bytes).digest('hex').slice(0, 16), prints[key], stem);
        const [first] = scripts.keys(); assert.equal(expandNsmap(decodeNsmap(bytes), first), scripts.get(first), stem); compared++;
    }
    assert.equal(compared, Object.keys(prints).length);
});

test('모르는 항목은 정수 자릿수와 실수 표기까지 cpppj와 같게 남는다', () => {
    const text = (extra) => new TextEncoder().encode('{"format":"netstorm-map","formatVersion":1.0,"defaultLanguage":"english","map":{"encoding":"base64","data":"' + Buffer.from(FORT).toString('base64') + '"},"scenario":["a"],"texts":{"english":{}},"z":' + extra + '}');
    const saved = (extra) => { const out = new TextDecoder().decode(encodeNsmap(decodeNsmap(text(extra)))); return out.slice(out.indexOf('"z": ') + 5, -3); }; // 저장한 파일에서 z 값만 꺼낸다.
    assert.equal(saved('9007199254740993'), '9007199254740993'); assert.equal(saved('-0'), '0'); assert.equal(saved('5.0'), '5'); assert.equal(saved('1e5'), '1e+05'); assert.equal(saved('0.0001'), '1e-04'); assert.equal(saved('0.25'), '0.25');
    assert.equal(saved('{"__proto__":1,"\\ud83d\\ude00":2,"\\uffee":3,"1":4}'), '{\n    "1": 4,\n    "__proto__": 1,\n    "\uffee": 3,\n    "\u{1f600}": 2\n  }');
    for (const bad of ['1e999', '"\\ud800"', '['.repeat(70) + ']'.repeat(70)]) assert.throws(() => decodeNsmap(text(bad)), { code: 'badJson' }); // 너무 큰 수, 짝 없는 대리 문자, 지나친 깊이다.
});

test('조각을 이으면 원래 대본이 되고 표시 바이트와 정렬 규칙이 맞다', () => {
    const script = 'title=a // b\n[A.] x\n hi $Button= Go! ,Tell,B$Timeout=5,DoNothing,0\n  [B][c]\n$Menu=*LIST*,X,0'; assert.equal(tokenizeNsmapScenario(script).map((token) => token.text).join(''), script);
    assert.equal(nsmapDisplayBytes('aé€가😀'), 3 + 8); assert.equal(normalizeNsmapNewlines('a\r\nb\rc'), 'a\nb\nc'); assert.ok(compareText('\u{1f600}', '\uffee') > 0); assert.equal(compareText('a', 'a'), 0);
    const document = decodeNsmap(fs.readFileSync(path.join(SAMPLES, 'valid/basic.nsmap'))), copy = cloneNsmapDocument(document); copy.texts.get('english').clear(); assert.ok(document.texts.get('english').size); // 복사본을 고쳐도 원본은 그대로다.
});
