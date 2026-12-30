// 한국어 Tutorial1 대본의 실행 설정·명령과 영어 대체를 원본과 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { DATA_ROOT, REPO_ROOT, readData, readDataMap } from './helpers.mjs';
import { TaffArchive } from '../www/assets/taff.js';
import { decodeOriginalText } from '../www/assets/text-encoding.js';
import { GameData } from '../www/assets/game-data.js';
import { MissionScript } from '../www/core/mission-script.js';
import { XlatTable } from '../www/assets/xlat.js';
import { displayTextCodec } from '../www/assets/display-text.js';
import { RawMissionAiSettings } from '../www/core/raw-mission-ai-settings.js';
import { KOREAN_CAMPAIGN_MISSIONS } from '../www/assets/korean-assets.js';

// 원본과 동일한 실행 키·단계·명령을 유지하고 안내만 한국어로 출력한다.
test('한국어 Tutorial1: 실행 설정과 단계별 명령은 원본과 같다', () => {
    const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
    const files = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu' || entry.bundle === 'korean').map((entry) => entry.path));
    const source = fs.readFileSync(path.join(REPO_ROOT, 'webpj/translations/Tutorial1.korean'), 'utf8');
    assert.equal(decodeOriginalText(files.get('d/Tutorial1.korean')), source);
    const archive = new TaffArchive(readData('netstorm.tarc')), original = decodeOriginalText(archive.read('\\d\\Tutorial1.english'));
    const header = (text) => text.split('[Options]')[0].split(/\r?\n/).filter((line) => line.trim() && !/^title\s*=/i.test(line)).join('\n');
    assert.equal(header(source), header(original));
    const sections = (text) => [...text.matchAll(/^\[([^\]]+)\]/gm)].map((match) => match[1]); assert.deepEqual(sections(source), sections(original));
    const commands = (text) => [...text.matchAll(/^\$Button=[^,]*,([^\r\n]+)|(<\$[^>]+>)/gm)].map((match) => match[1] ?? match[2]);
    assert.deepEqual(commands(source), commands(original));
    const pictures = (text) => [...text.matchAll(/<!"[^">]+">/g)].map((match) => match[0]); assert.deepEqual(pictures(source), pictures(original));
    const data = GameData.build({ files, language: 'korean' }), mission = new MissionScript(data, 'Tutorial1');
    try { assert.equal(mission.get('loadFort'), 'BridgeTheGap'); assert.equal(mission.get('tutorialNumber'), '1'); assert.match(mission.get('title'), /간극/u); assert.match(mission.section('A.'), /적 사제/u); }
    finally { mission.dispose(); }
});

// 두 번째 튜토리얼도 단계·명령·그림의 원본 순서와 실행 설정을 보존한다.
test('한국어 Tutorial2: 실행 설정과 단계별 명령은 원본과 같다', () => {
    const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
    const files = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu' || entry.bundle === 'korean').map((entry) => entry.path));
    const source = fs.readFileSync(path.join(REPO_ROOT, 'webpj/translations/Tutorial2.korean'), 'utf8');
    assert.equal(decodeOriginalText(files.get('d/Tutorial2.korean')), source);
    const archive = new TaffArchive(readData('netstorm.tarc')), original = decodeOriginalText(archive.read('\\d\\Tutorial2.english'));
    const header = (text) => text.split('[Options]')[0].split(/\r?\n/).filter((line) => line.trim() && !/^title\s*=/i.test(line)).join('\n');
    const sections = (text) => [...text.matchAll(/^\[([^\]]+)\]/gm)].map((match) => match[1]);
    const commands = (text) => [...text.matchAll(/^\$Button=[^,]*,([^\r\n]+)|(<\$[^>]+>)/gm)].map((match) => match[1] ?? match[2]);
    const pictures = (text) => [...text.matchAll(/<!"[^>]+>/g)].map((match) => match[0]);
    assert.equal(header(source), header(original)); assert.deepEqual(sections(source), sections(original));
    assert.deepEqual(commands(source), commands(original)); assert.deepEqual(pictures(source), pictures(original));
    const data = GameData.build({ files, language: 'korean' }), mission = new MissionScript(data, 'Tutorial2');
    try { assert.equal(mission.get('loadFort'), 'SecretWorkshop'); assert.match(mission.get('title'), /워크샾/u); assert.match(mission.section('A.'), /사제/u); }
    finally { mission.dispose(); }
});

// 세 번째 튜토리얼도 단계·명령·그림의 원본 순서와 실행 설정을 보존한다.
test('한국어 Tutorial3: 실행 설정과 단계별 명령은 원본과 같다', () => {
    const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
    const files = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu' || entry.bundle === 'korean').map((entry) => entry.path));
    const source = fs.readFileSync(path.join(REPO_ROOT, 'webpj/translations/Tutorial3.korean'), 'utf8');
    assert.equal(decodeOriginalText(files.get('d/Tutorial3.korean')), source);
    const archive = new TaffArchive(readData('netstorm.tarc')), original = decodeOriginalText(archive.read('\\d\\Tutorial3.english'));
    const header = (text) => text.split('[Options]')[0].split(/\r?\n/).filter((line) => line.trim() && !/^title\s*=/i.test(line)).join('\n');
    const sections = (text) => [...text.matchAll(/^\[([^\]]+)\]/gm)].map((match) => match[1]);
    const commands = (text) => [...text.matchAll(/^\$Button=[^,]*,([^\r\n]+)|(<\$[^>]+>)/gm)].map((match) => match[1] ?? match[2]);
    const pictures = (text) => [...text.matchAll(/<!"[^>]+>/g)].map((match) => match[0]);
    assert.equal(header(source), header(original)); assert.deepEqual(sections(source), sections(original));
    assert.deepEqual(commands(source), commands(original)); assert.deepEqual(pictures(source), pictures(original));
    const data = GameData.build({ files, language: 'korean' }), mission = new MissionScript(data, 'Tutorial3');
    try { assert.equal(mission.get('loadFort'), 'CaptureThePriest'); assert.equal(mission.get('tutorialNumber'), '3'); assert.match(mission.get('title'), /사제 포획/u); assert.match(mission.section('A.'), /골렘/u); assert.match(mission.section('H.'), /튜토리얼/u); }
    finally { mission.dispose(); }
});

// 네번째 튜토리얼도 단계·명령·그림의 원본 순서와 실행 설정을 보존한다. 머리글은 첫 안내 섹션 앞까지(제목 줄 제외) 비교한다. (2026-11-20 WB04-E1109)
test('한국어 Tutorial4: 실행 설정과 단계별 명령은 원본과 같다', () => {
    const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
    const files = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu' || entry.bundle === 'korean').map((entry) => entry.path));
    const source = fs.readFileSync(path.join(REPO_ROOT, 'webpj/translations/Tutorial4.korean'), 'utf8');
    assert.equal(decodeOriginalText(files.get('d/Tutorial4.korean')), source);
    const archive = new TaffArchive(readData('netstorm.tarc')), original = decodeOriginalText(archive.read('\\d\\Tutorial4.english'));
    const header = (text) => text.split(/^\[(?!Header\])/m)[0].split(/\r?\n/).filter((line) => line.trim() && !/^title\s*=/i.test(line)).join('\n');
    const sections = (text) => [...text.matchAll(/^\[([^\]]+)\]/gm)].map((match) => match[1]);
    const commands = (text) => [...text.matchAll(/^\$Button=[^,]*,([^\r\n]+)|(<\$[^>]+>)/gm)].map((match) => match[1] ?? match[2]);
    const pictures = (text) => [...text.matchAll(/<!"[^>]+>/g)].map((match) => match[0]);
    assert.equal(header(source), header(original)); assert.deepEqual(sections(source), sections(original));
    assert.deepEqual(commands(source), commands(original)); assert.deepEqual(pictures(source), pictures(original));
    const data = GameData.build({ files, language: 'korean' }), mission = new MissionScript(data, 'Tutorial4');
    try { assert.equal(mission.get('loadFort'), 'TacticalCombat'); assert.equal(mission.get('tutorialNumber'), '4'); assert.match(mission.get('title'), /전술 전투/u); assert.match(mission.section('A.'), /썬 캐논/u); assert.match(mission.section('I1.'), /튜토리얼/u); }
    finally { mission.dispose(); }
});

// 다섯번째 튜토리얼도 단계·명령·그림의 원본 순서와 실행 설정을 보존한다. 머리글은 첫 안내 섹션 앞까지(제목 줄 제외) 비교한다. (2026-11-20 WB04-E1110)
test('한국어 Tutorial5: 실행 설정과 단계별 명령은 원본과 같다', () => {
    const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
    const files = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu' || entry.bundle === 'korean').map((entry) => entry.path));
    const source = fs.readFileSync(path.join(REPO_ROOT, 'webpj/translations/Tutorial5.korean'), 'utf8');
    assert.equal(decodeOriginalText(files.get('d/Tutorial5.korean')), source);
    const archive = new TaffArchive(readData('netstorm.tarc')), original = decodeOriginalText(archive.read('\\d\\Tutorial5.english'));
    const header = (text) => text.split(/^\[(?!Header\])/m)[0].split(/\r?\n/).filter((line) => line.trim() && !/^title\s*=/i.test(line)).join('\n');
    const sections = (text) => [...text.matchAll(/^\[([^\]]+)\]/gm)].map((match) => match[1]);
    const commands = (text) => [...text.matchAll(/^\$Button=[^,]*,([^\r\n]+)|(<\$[^>]+>)/gm)].map((match) => match[1] ?? match[2]);
    const pictures = (text) => [...text.matchAll(/<!"[^>]+>/g)].map((match) => match[0]);
    assert.equal(header(source), header(original)); assert.deepEqual(sections(source), sections(original));
    assert.deepEqual(commands(source), commands(original)); assert.deepEqual(pictures(source), pictures(original));
    const data = GameData.build({ files, language: 'korean' }), mission = new MissionScript(data, 'Tutorial5');
    try { assert.equal(mission.get('loadFort'), 'SubtleDefense'); assert.equal(mission.get('tutorialNumber'), '5'); assert.match(mission.get('title'), /교묘한 방어/u); assert.match(mission.section('A.'), /썬더 캐논/u); assert.match(mission.section('G.'), /튜토리얼/u); }
    finally { mission.dispose(); }
});

// 여섯번째 튜토리얼도 단계·명령·그림의 원본 순서와 실행 설정을 보존한다. 머리글은 첫 안내 섹션 앞까지(제목 줄 제외) 비교한다. (2026-11-20 WB04-E1111)
test('한국어 Tutorial6: 실행 설정과 단계별 명령은 원본과 같다', () => {
    const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
    const files = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu' || entry.bundle === 'korean').map((entry) => entry.path));
    const source = fs.readFileSync(path.join(REPO_ROOT, 'webpj/translations/Tutorial6.korean'), 'utf8');
    assert.equal(decodeOriginalText(files.get('d/Tutorial6.korean')), source);
    const archive = new TaffArchive(readData('netstorm.tarc')), original = decodeOriginalText(archive.read('\\d\\Tutorial6.english'));
    const header = (text) => text.split(/^\[(?!Header\])/m)[0].split(/\r?\n/).filter((line) => line.trim() && !/^title\s*=/i.test(line)).join('\n');
    const sections = (text) => [...text.matchAll(/^\[([^\]]+)\]/gm)].map((match) => match[1]);
    const commands = (text) => [...text.matchAll(/^\$Button=[^,]*,([^\r\n]+)|(<\$[^>]+>)/gm)].map((match) => match[1] ?? match[2]);
    const pictures = (text) => [...text.matchAll(/<!"[^>]+>/g)].map((match) => match[0]);
    assert.equal(header(source), header(original)); assert.deepEqual(sections(source), sections(original));
    assert.deepEqual(commands(source), commands(original)); assert.deepEqual(pictures(source), pictures(original));
    const data = GameData.build({ files, language: 'korean' }), mission = new MissionScript(data, 'Tutorial6');
    try { assert.equal(mission.get('loadFort'), 'RawPower'); assert.equal(mission.get('tutorialNumber'), '6'); assert.match(mission.get('title'), /순수한 힘/u); assert.match(mission.section('A.'), /퓨리/u); assert.match(mission.section('A1.'), /에어 쉽/u); assert.match(mission.section('F.'), /튜토리얼/u); }
    finally { mission.dispose(); }
});

// 번역 파일이 아직 없는 다음 튜토리얼은 기존 영어 대체 경로를 유지한다.
test('한국어 미션: 번역하지 않은 개발용 미션 huge 는 영어 원문으로 대체한다', () => {
    const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
    const files = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu' || entry.bundle === 'korean').map((entry) => entry.path));
    const data = GameData.build({ files, language: 'korean' }), mission = new MissionScript(data, 'huge');
    try { assert.ok(mission.loaded); assert.equal(mission.get('missionType'), 'Tutorial'); assert.equal(mission.get('myTech'), 'all'); assert.doesNotMatch(mission.get('title') ?? '', /[가-힣]/u); }
    finally { mission.dispose(); }
});

// 공통 명칭과 서식은 사용자 용어표 및 원본 삽입 토큰을 보존한다.
test('한국어 미션 정보: 유닛 이름과 서식 토큰을 보존한다', () => {
    const table = new XlatTable(fs.readFileSync(path.join(REPO_ROOT, 'webpj/translations/xlat.korean'), 'utf8'));
    const names = JSON.parse(fs.readFileSync(path.join(REPO_ROOT, 'assets/unit-names.korean.json'), 'utf8'));
    // 유닛 이름 목록의 한국어 이름이 번역표와 같은지 확인한다.
    for (const [english, korean] of Object.entries(names)) assert.equal(table.translate(english), korean, english);
    assert.equal(table.translate('Production'), '생산'); assert.equal(table.translate('Owner'), '소유자'); assert.equal(table.translate('\nClass: ~i%s~.'), '\n분류: ~i%s~.');
    assert.equal(table.translate('Cost: ~i%d~[IfortGump.3]~.\n'), '비용: ~i%d~[IfortGump.3]~.\n');
    // 사제 건설 메뉴의 번역은 원본 포맷 인자와 그림 명령 순서를 보존한다.
    const priestPatterns = ['Construct Building\n', '%sConstruct~.', '%sTemple', 'Build %s%s', '~[Imana.%d] Build %s%s', ' for %s%d~[IfortGump.3]', 'Player %s\n'];
    // 사제 건설 메뉴 문구의 번역이 %s, %d와 그림 명령을 그대로 보존하는지 확인한다.
    for (const pattern of priestPatterns) {
        const translated = table.translate(pattern); assert.notEqual(translated, pattern, pattern);
        assert.deepEqual(translated.match(/%[sd]/g) ?? [], pattern.match(/%[sd]/g) ?? [], pattern);
        assert.deepEqual(translated.match(/~\[I[^\]]+\]/g) ?? [], pattern.match(/~\[I[^\]]+\]/g) ?? [], pattern);
    }
    // 워크샾 생산 메뉴는 서식 인자와 그림, 줄바꿈을 보존한다.
    const factoryPatterns = ['Current Production\n', 'No Production Yet.\n', 'View Current Production', 'Knowledge Available\n',
        'Production Slots Available: %s\n', 'All Knowledge is in Production', 'Put Knowledge into Production', 'Upgrade costs %s%d~[IfortGump.3]', 'Salvage gains %d~[IfortGump.3]', 'Salvage costs %d~[IfortGump.3]'];
    // 워크샾 메뉴 문구의 번역이 서식 인자와 끝 줄바꿈을 보존하는지 확인한다.
    for (const pattern of factoryPatterns) {
        const translated = table.translate(pattern); assert.notEqual(translated, pattern, pattern);
        assert.deepEqual(translated.match(/%[sd]/g) ?? [], pattern.match(/%[sd]/g) ?? [], pattern);
        assert.deepEqual(translated.match(/~\[I[^\]]+\]/g) ?? [], pattern.match(/~\[I[^\]]+\]/g) ?? [], pattern);
        assert.equal(translated.endsWith('\n'), pattern.endsWith('\n'), pattern);
    }
    assert.equal(table.translate('%sConstruct~.'), '%s건설~.'); assert.equal(table.translate('%sTemple'), '%s신전');
});

// 한국어로 옮긴 캠페인 미션 대본마다 원본과 같은 실행 설정(제목·적 이름만 번역)·섹션 순서·버튼/설정 명령을 유지하고 한국어 미션 설정으로 읽히는지 본다. (2026-11-20 WB04-E1112)
test('한국어 캠페인 미션 대본: 실행 설정·섹션·명령은 원본과 같고 안내·제목·적 이름만 한국어이다', () => {
    const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
    const files = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu' || entry.bundle === 'korean').map((entry) => entry.path));
    const archive = new TaffArchive(readData('netstorm.tarc'));
    const header = (text) => text.split(/^\[(?!Header\])/m)[0].split(/\r?\n/).filter((line) => line.trim() && !/^(title|ai\d*Name)\s*=/i.test(line)).join('\n');
    const sections = (text) => [...text.matchAll(/^\[([^\]]+)\]/gm)].map((match) => match[1]);
    const commands = (text) => [...text.matchAll(/^\$Button=[^,]*,([^\r\n]+)|(<\$[^>]+>)/gm)].map((match) => match[1] ?? match[2]);
    const pictures = (text) => [...text.matchAll(/<!"[^>]+>/g)].map((match) => match[0]);
    // 원문 GuardMyBack 의 ai3Name 은 닫는 따옴표가 없으므로 닫는 따옴표는 있어도 없어도 된다.
    const enemyNames = (text) => [...text.matchAll(/^ai\d*Name\s*=\s*"([^"\r\n]*)"?/gim)].map((match) => match[1]);
    const data = GameData.build({ files, language: 'korean' });
    assert.ok(KOREAN_CAMPAIGN_MISSIONS.length >= 4);
    // 한국어 캠페인 미션마다 배포 파일과 머리글, 섹션 구성을 확인한다.
    for (const name of KOREAN_CAMPAIGN_MISSIONS) {
        const source = fs.readFileSync(path.join(REPO_ROOT, `webpj/translations/${name}.korean`), 'utf8');
        assert.equal(decodeOriginalText(files.get(`d/${name}.korean`)), source, name);
        const original = decodeOriginalText(archive.read(`\\d\\${name}.english`));
        assert.equal(header(source), header(original), `${name} 머리글`); assert.deepEqual(sections(source), sections(original), `${name} 섹션`);
        assert.deepEqual(commands(source), commands(original), `${name} 명령`); assert.deepEqual(pictures(source), pictures(original), `${name} 그림`);
        // 제목과 적 이름은 한국어이고 영어 문자 단어가 남지 않는다.
        const mission = new MissionScript(data, name);
        try {
            assert.match(mission.get('title'), /[가-힣]/u, `${name} 제목`);
            // 적 이름(aiName·aiNName)은 원문과 같은 개수이고 모두 한글이다.
            assert.equal(enemyNames(source).length, enemyNames(original).length, `${name} 적 이름 개수`);
            // 번역본의 적 이름이 모두 한글인지 확인한다.
            for (const enemy of enemyNames(source)) assert.match(enemy, /[가-힣]/u, `${name} 적 이름 ${enemy}`);
            // 원문에 있는 안내 구간(대소문자 무시)마다 한글이 있고 태그·버튼·치환·화면에 영어로 나오는 메뉴 이름(Build Outpost·Shift·NetStorm) 밖에 영어 단어(4글자 이상)가 남지 않는다.
            const present = ['A.', 'Succeeded', 'Failed', 'Demo'].filter((wanted) => sections(original).some((have) => have.toLowerCase() === wanted.toLowerCase()));
            assert.ok(present.length >= 1, `${name} 안내 구간`);
            for (const section of present) { const body = mission.section(section); assert.match(body, /[가-힣]/u, `${name} ${section}`); assert.doesNotMatch(body.replace(/<[^>]*>|\$(?:Button|Timeout)=[^\r\n]*|\{[^}]*\}|Build Outpost|Shift|NetStorm/g, ''), /[A-Za-z]{4,}/u, `${name} ${section} 영어 잔재`); }
            // 단추가 다른 대소문자의 미션 이름(BC6Mows76 등)을 불러도 같은 한국어 대본이 적재된다.
            const other = new MissionScript(data, name.toUpperCase());
            try { assert.match(other.get('title'), /[가-힣]/u, `${name} 대문자 이름`); } finally { other.dispose(); }
        } finally { mission.dispose(); }
    }
});

// 배포할 모든 미션 AI 이름은 실제30BYTE 이름칸의 NUL을 남기고 확장4BYTE 문자 전체가 들어가야 한다.
test('한국어 미션 AI 이름 전수: 29BYTE 제한과 기술 문자열 경계를 지킨다',()=>{
 const directory=path.join(REPO_ROOT,'webpj/translations');let count=0;
 // 실제 번역 원본의 aiName·aiNName을 모두 검사해 특정 미션만 고친 뒤 다른 긴 이름을 놓치지 않는다.
 for(const file of fs.readdirSync(directory).filter(name=>name.endsWith('.korean'))){
  const text=fs.readFileSync(path.join(directory,file),'utf8');
  // 한글 수가 아니라 실제 표시 부호화 BYTE를 기준으로 검사한다.
  for(const match of text.matchAll(/^ai\d*name\s*=\s*"([^"\r\n]*)/gim)){
   const name=match[1],bytes=displayTextCodec.encode(name);assert.ok(bytes.length<=29,file+' AI 이름 '+name+': '+bytes.length+'BYTE');
   assert.equal(displayTextCodec.decode(bytes),name);count++;
   const raw=new Uint8Array(600),settings=new RawMissionAiSettings({stuffRefreshRate:3,startingSp:2500},{get:key=>key==='aiName'?Array.from(bytes,value=>String.fromCharCode(value)).join(''):''});
   settings.initialize(raw);const technology=raw.slice(30,544);settings.apply(raw,-1);
   assert.deepEqual(raw.subarray(0,bytes.length),bytes);assert.equal(raw[bytes.length],0);assert.deepEqual(raw.slice(30,544),technology);
  }
 }
 assert.ok(count>=59,'배포된 전체 미션 AI 이름이 검사되어야 한다');
});
