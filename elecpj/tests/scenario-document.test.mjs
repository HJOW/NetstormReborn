// CPP ScenarioDocument 계약과 변경하지 않은 원본32대본을 실제 Config 소비자에 연결해 검사한다. 파일 쓰기/게임 실행은 하지 않는다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import test from 'node:test';
import { ScenarioDocument, ScenarioDocumentEncoding as Encoding, createDefaultEditorScenario } from '../../webpj/www/editor/scenario-document.js';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';
import { xorDecode } from '../../webpj/www/assets/taff.js';
import { GameFiles } from '../../webpj/www/assets/game-files.js';
import { decodeOriginalText } from '../../webpj/www/assets/text-encoding.js';

// 원문 CP1252 시험 바이트를 의미 변경 없이 설치한다.
function plain(text) { return ScenarioDocument.fromBytes(Buffer.from(text, 'latin1')); }
// 독립 실제 Config에서 치환/escape까지 읽어 serializer의 자기 비교로 끝내지 않는다.
function configGet(document, key) { const registry = new ConfigRegistry(), config = new Config(registry, 'mission'); config.assign(document.text); return config.get('mission.' + key) ?? ''; }

test('시나리오 문서: CP1252·XOR·BOM·Buffer 소유와 무변경 바이트 identity', () => {
    const input = '[Header]\r\ntitle="caf\xe9" // raw\n[Repeat]\n$Text={mission.title}\r\n';
    const bytes = Buffer.from(input, 'latin1'), document = ScenarioDocument.fromBytes(bytes);
    assert.equal(document.changed, false); assert.equal(document.encoding, Encoding.Windows1252); assert.equal(configGet(document, 'title'), 'café');
    assert.deepEqual(document.serialize(), new Uint8Array(bytes));
    const saved = document.serialize(); saved.fill(0); bytes.fill(0);
    assert.equal(configGet(document, 'title'), 'café'); assert.deepEqual(document.serialize(), new Uint8Array(Buffer.from(input, 'latin1')));
    const encrypted = xorDecode(Buffer.from('mQdsT\r\n' + input, 'latin1')), restored = ScenarioDocument.fromBytes(encrypted);
    assert.equal(restored.encoding, Encoding.EncodedWindows1252); assert.equal(restored.raw('title'), document.raw('title')); assert.deepEqual(restored.serialize(), encrypted);
    const unicode = ScenarioDocument.fromUtf8('[Header]\nTitle="한글 😀"\n'), reopened = ScenarioDocument.fromBytes(unicode.serialize());
    assert.equal(reopened.encoding, Encoding.Utf8Bom); assert.equal(configGet(reopened, 'title'), '한글 😀'); assert.deepEqual(reopened.serialize(), unicode.serialize());
    const bomBytes = unicode.serialize(), encodedBom = new Uint8Array(5 + bomBytes.length); encodedBom.set(Buffer.from('mQdsT')); encodedBom.set(bomBytes, 5);
    const encodedUnicode = ScenarioDocument.fromBytes(xorDecode(encodedBom)); assert.equal(encodedUnicode.encoding, Encoding.EncodedUtf8Bom); assert.equal(encodedUnicode.raw('title'), '한글 😀');
    const noBomUtf8 = ScenarioDocument.fromBytes(new TextEncoder().encode('title="café"'));
    assert.equal(noBomUtf8.raw('title'), 'cafÃ©');
});

test('시나리오 문서: 첫 값/철자·주석·중복·미지 대본을 보존하고 BOM 평문으로 저장', () => {
    const input = '// unknown comment\r\n[Header]\r\n  MyStartMoney \t==  1000  // keep me\r\nmyStartMoney=999\r\nunknownKey={mission.ai2Tech|sunWalker}\r\nai2Tech="{someGlobal}"\r\n[A.]\r\n<h1>Briefing</h1>\r\n$while={something}\r\n$while={again}\r\n[Repeat]\r\nmyStartMoney=123\r\n';
    const document = plain(input);
    assert.equal(document.setLiteral('myStartMoney', '2000'), true);
    assert.equal(document.text, input.replace('1000', '"2000"')); assert.equal(document.raw('myStartMoney'), '2000  '); assert.equal(configGet(document, 'myStartMoney'), '2000');
    assert.equal(document.changed, true); assert.deepEqual(Array.from(document.serialize().subarray(0, 3)), [239, 187, 191]);
    assert.equal(ScenarioDocument.fromBytes(document.serialize()).text, document.text); assert.equal(document.setLiteral('mystartmoney', '2000'), false);
    const copied = document.clone(); copied.setLiteral('myStartMoney', '3000'); assert.equal(configGet(document, 'myStartMoney'), '2000'); assert.equal(copied.changed, true);
});

test('시나리오 문서: Header 밖 첫 정의·Header 끝 삽입과 CR 단독 보존', () => {
    const outside = plain('[A.]\nmyTech=all\n[Header]\nmyTech=sunWalker\n'); outside.setLiteral('myTech', 'windBattery');
    assert.equal(outside.text, '[A.]\nmyTech="windBattery"\n[Header]\nmyTech=sunWalker\n');
    const document = plain('[Header]\nunknown=1\n[Header]\nunchanged=2\n[A.]\nbody\n'); document.setLiteral('myStartMoney', '5000');
    assert.equal(document.text, '[Header]\nunknown=1\nmyStartMoney="5000"\n[Header]\nunchanged=2\n[A.]\nbody\n');
    const cr = plain('ignored=1\rmyStartMoney=7\n[A.]\ntext'); assert.equal(cr.raw('myStartMoney'), null); cr.setLiteral('myStartMoney', '9');
    assert.equal(configGet(cr, 'myStartMoney'), '9'); assert.ok(cr.text.startsWith('ignored=1\rmyStartMoney=7'));
    const empty = ScenarioDocument.fromUtf8(''); empty.setLiteral('title', 'Empty'); assert.equal(empty.text, 'title="Empty"\n');
});

test('시나리오 문서: quote·백틱·주석·매크로 literal을 실제 Config 치환으로 왕복', () => {
    const document = plain('[Header]\ntitle=old // comment\n[A.]\nbody\n');
    // 원문 CPP의 서로 다른 escape/상위 문자 입력을 순서대로 적용한다.
    for (const value of ['한글/é 😀', 'quote " // {mission.missing}', 'path`', 'two``', '`"{x}//']) {
        assert.equal(document.setLiteral('title', value), true); assert.equal(configGet(document, 'title'), value);
        assert.ok(document.text.includes('// comment\n[A.]\nbody\n')); assert.equal(configGet(ScenarioDocument.fromBytes(document.serialize()), 'title'), value);
    }
});

test('시나리오 문서: 손상 바이트/고립 서로게이트·선택한 잘못된 quote를 거부하고 나머지는 보존', () => {
    assert.throws(() => plain('a=1\0hidden=2'), /NUL/);
    // 최단 표현/서로게이트/범위/잘린 UTF-8·암호 서명의 독립 손상 입력이다.
    for (const bytes of [[239, 187, 191, 192, 175], [239, 187, 191, 237, 160, 128], [239, 187, 191, 244, 144, 128, 128], [239, 187, 191, 226, 130], [0, 120, 0]]) assert.throws(() => ScenarioDocument.fromBytes(Uint8Array.from(bytes)));
    assert.throws(() => ScenarioDocument.fromUtf8('\ud800'), /서로게이트/); assert.throws(() => ScenarioDocument.fromUtf8('\udc00'), /서로게이트/);
    const document = plain('[Header]\nmyTech="unfinished\nunknown={external}\n[A.]\n$while=...\n'), before = document.serialize();
    assert.throws(() => document.setLiteral('myTech', 'all'), /따옴표/); assert.deepEqual(document.serialize(), before);
    document.setLiteral('myStartMoney', '3'); assert.ok(document.text.includes('myTech="unfinished\nunknown={external}'));
    assert.throws(() => document.setLiteral('x\ncommand', '1'), /설정 키/); assert.throws(() => document.setLiteral('title', 'x\n$command'), /줄바꿈/);
});

test('시나리오 문서: 기본 Tutorial은 실제 Config/브리핑에서 안전한 유한 시작값을 제공', () => {
    const title = '새 맵 <A>&{literal}`', document = createDefaultEditorScenario(title);
    assert.deepEqual(['missionType', 'tutorialNumber', 'myStartMoney', 'myTech', 'title'].map((key) => configGet(document, key)), ['Tutorial', '0', '5000', 'all', title]);
    assert.equal(document.raw('loadFort'), null); assert.equal(document.raw('ai2Name'), null); assert.equal(document.section('Succeeded'), null);
    const registry = new ConfigRegistry(), config = new Config(registry); config.loadBytes(document.serialize(), decodeOriginalText);
    assert.equal(config.get('title'), title); assert.ok(config.substitute(config.section('A.')).includes('<h2>새 맵 &lt;A&gt;&amp;{literal}`</h2>')); assert.ok(document.text.includes('$Button=Go!,DoNothing,0'));
});

test('시나리오 문서: 선택한 브리핑만 변경하고 빈 END 앞 삽입·다른 대본/중복을 보존', () => {
    const document = ScenarioDocument.fromUtf8('[Header]\nunknown={script}\n[A.]\nold\n[Won.]\nDoNotChange\n[END]\n');
    document.setSection('A.', '새 안내\n$Button=Go!,DoNothing,0\n'); assert.ok(document.text.endsWith('[Won.]\nDoNotChange\n[END]\n')); assert.equal(document.raw('unknown'), '{script}');
    assert.equal(document.setSection('A.', '새 안내\n$Button=Go!,DoNothing,0\n'), false);
    const before = document.serialize(); assert.throws(() => document.setSection('A.', '[Won.]\nnew'), /새 섹션/); assert.deepEqual(document.serialize(), before);
    const missing = ScenarioDocument.fromUtf8('[Header]\nunknown=keep\n[END]\n'); missing.setSection('A.', 'brief\n');
    assert.equal(missing.section('A.'), 'brief\n'); assert.ok(missing.text.endsWith('[END]\n'));
    const duplicate = ScenarioDocument.fromUtf8('[A.]\r\nfirst\r\n[A.]\r\nsecond\r\n[END]\r\n'); duplicate.setSection('A.', 'new');
    assert.equal(duplicate.text, '[A.]\r\nnew\r\n[A.]\r\nsecond\r\n[END]\r\n');
    assert.throws(() => duplicate.setSection('x]', 'text'), /이름 범위/);
});

test('시나리오 문서: 원본 loose/TAFF32대본의 전체 바이트가 무변경 왕복에서 같다', () => {
    const names = ['TEST01', 'Duel', 'BC3Acid_Bar', 'Tutorial1', 'Tutorial2', 'Tutorial3', 'Tutorial4', 'Tutorial5', 'Tutorial6', 'TheWarBegins', 'SaveTheIsland', 'MasterOfWhirligigs', 'BreakingThrough', 'EnemyTerritory', 'FinalConfrontation', 'FragileFortune', 'RunForIt', 'ThunderingPower', 'DissolvedAlliance', 'GuardMyBack', 'DemoStormRages', 'BC1Menu', 'BC2Bridging', 'BC4Bow_Rush', 'BC5Walkers', 'BC8Mows', 'BC9Sun_Bars', 'BCSSun_Bars', 'BCFury', 'GuideBattle', 'GuideFW1', 'TpVsetup'];
    const loose = new Map();
    // 기존 원본의 느슨한 파일만 읽으며 없으면 같은 TAFF 조회로 넘긴다.
    for (const name of names) { const file = new URL('../../assets/original-maps/d/' + name + '.english', import.meta.url); if (fs.existsSync(file)) loose.set('d/' + name + '.english', new Uint8Array(fs.readFileSync(file))); }
    const files = new GameFiles({ loose }); files.addArchive(new Uint8Array(fs.readFileSync(new URL('../../assets/game-data/netstorm.tarc', import.meta.url))));
    // CPP와 같은32개 명시 이름을 그대로 사용하며 실제 대본 명령은 실행하지 않는다.
    for (const name of names) {
        const bytes = files.read('d/' + name + '.english'); assert.ok(bytes, name);
        const document = ScenarioDocument.fromBytes(bytes); assert.equal(document.changed, false, name); assert.deepEqual(document.serialize(), bytes, name); assert.ok(document.text.includes('['), name);
    }
    assert.equal(names.length, 32);
});
