// 이식 대응표(webpj/PORT_MAP.tsv)와 도구(tools/port-map.mjs)를 검사한다.
//  1) 형식·규칙: 열 이름, 행마다 분류가 도구 규칙과 같고 메모 접두가 규칙 ID 이며, 상태·웹 모듈·base 조건을 지킨다(git 없이 확인할 수 있는 부분).
//  2) 분류 표본: 단독 경로·경계 판정이 문서(docs/webpj-port-map-20261106.md)와 같은지 대표 단위로 고정한다.
//  3) 완전성: 기준선 cpppj 커밋의 o/·client/·zacket/ 단위와 행이 일대일이고 미분류가 0이며, 모든 웹 모듈이 대응되거나 웹 전용으로 표시된다(git 기록 필요).
//  4) 판정 보존: --write 의 재구성이 사람 칸(web·base·status·메모)을 보존한다.
// (2026-11-06 WB02-G: LEFT_JOBS.webpj.md 3.2절 순서1의 완료 기준을 검사로 고정하기 위해 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { REPO_ROOT } from './helpers.mjs';
import { BASELINE, CLASSES, COLUMNS, RULES, STATUSES, checkMap, classify, formatMap, listUnits, listWebModules, parseMap, readMap, rebuildRows, reviewedBase, splitNote, unitKey } from '../tools/port-map.mjs';

// 현재 대응표이다. (2026-11-06 WB02-G)
const map = readMap();

// 기준선 커밋을 git 기록에서 읽을 수 있는지 본다(얕은 복제 등에서는 완전성 검사를 건너뛴다). (2026-11-06 WB02-G)
function hasBaseline() {
    try {
        execFileSync('git', ['cat-file', '-e', `${BASELINE}^{commit}`], { cwd: REPO_ROOT, stdio: 'ignore' });
        return true;
    } catch {
        return false;
    }
}

// 형식·규칙: git 없이 확인할 수 있는 모든 조건이 지켜진다.
test('이식 대응표: 형식·분류 규칙·상태 조건', () => {
    assert.deepEqual(map.header, [...COLUMNS]);
    assert.ok(map.rows.length > 900, `행 수 ${map.rows.length}`);
    const { errors, counts } = checkMap(map, null);
    assert.deepEqual(errors, []);
    // 다섯 분류와 상태가 모두 정의 안의 값이다.
    assert.deepEqual(Object.keys(counts.class).filter((name) => !CLASSES.includes(name)), []);
    assert.deepEqual(Object.keys(counts.status).filter((name) => !STATUSES.includes(name)), []);
    // 규칙 ID 는 겹치지 않는다.
    const ids = RULES.map((rule) => rule.id);
    assert.equal(new Set(ids).size, ids.length);
});

// 분류 표본: 경계 판정을 대표 단위로 고정한다. 규칙을 바꾸면 이 표와 문서 3절을 함께 고친다.
test('이식 대응표: 단독 경로와 웹 제외 경계의 대표 분류', () => {
    const expected = {
        'client/LocalTcpTransport': 'exclude-mp', // LAN TCP
        'client/CompositeMissionTransport': 'port', // 단독도 InternalMission 역할로 바인딩(UberGump.cpp:852)
        'client/ClientCampaignTransport': 'port',
        'client/CampaignTransportServices': 'port',
        'zacket/LocalMissionTransport': 'port', // zlocal 양끝
        'client/RawCampaignSessionLogin': 'port', // .inc 도 별도 행
        'o/RawMissionLogin': 'port', // 단독 미션 로그인
        'o/PacketRegistrationTable': 'port',
        'o/RawMetaZoneCleanup': 'port', // State 정리에서 단독도 호출
        'o/RawOutpostLifecycle': 'port', // 12차 스커미시에서도 사용
        'o/RawSavedStateRead': 'exclude-mp',
        'client/HtmlZsend': 'exclude-mp',
        'client/UberEditor': 'exclude-edit', // UberGump.cpp 가 포함하는 .inc 지만 Edit 전용
        'client/UberHud': 'port',
        'o/RawFortDeckLoad': 'exclude-edit', // 기존 Editor Deck
        'o/RawFortTerritoryRecover': 'port', // 신전 상승도 공유하는004bd600 writer(E588), 회복 본체는 Editor 전용
        'o/RawFortSnapshotParent': 'port', // 캠페인 기술 획득·신전 상승·의식 완료도 전체 snapshot 부모를 공유(E627)
        'o/RawFortSnapshotBasics': 'port', // 같은 캠페인 snapshot의 실제 TypeNames/Deck writer(E628)
        'o/RawFortContentSave': 'port', // 캠페인 기술과 객체의 같은 내용물 writer(E629)
        'o/RawFortObjectSave': 'port', // 같은 캠페인 snapshot의 단일 객체/청크 writer(E630)
        'o/RawFortRegionSave': 'port', // 전체 snapshot의 현재 지도 영역/Chaff 순회(E631)
        'o/RawFortObjectsSave': 'port', // 20개 영역/Temp와 조건부Chaff 전체 부모(E631)
        'o/RawFortTerritorySave': 'port', // 현재 섬/청크와 기존120BYTE를 합치는 캠페인 snapshot(E632)
        'o/RawFortWorldLoad': 'port', // 미션 적재
        'o/RawCampaignWorldLoad': 'port',
        'o/RawFortImage': 'port', // 로그인 sendFort 직렬화
        'client/TellMapMenus': 'exclude-edit',
        'client/GpuPresenter': 'exclude-host',
        'client/CdPresence': 'exclude-host',
        'client/ScreenModeTransition': 'exclude-host',
        'client/Screen': 'adapt',
        'client/ClientMain': 'adapt',
        'o/BaseFile': 'adapt',
        'client/ExternalHelpClient': 'adapt',
        'o/SidPool': 'port',
        'client/ChatWindow': 'port', // 단독 HUD Chat/Console
        'client/RawBattleLeave': 'port', // 단독 LeaveBattle
    };
    const actual = Object.fromEntries(Object.keys(expected).map((key) => [key, classify(key)?.class]));
    assert.deepEqual(actual, expected);
    // 범위 밖·비소스 경로는 단위가 아니다.
    assert.deepEqual([unitKey('cpppj/src/platform/Utf8Path.cpp'), unitKey('cpppj/src/o/CMakeLists.txt'), unitKey('cpppj\\src\\o\\SidPool.h')], [null, null, 'o/SidPool']);
});

// 후보 기준선의 신규 단위를 정확한 경로와 판정 분류로 고정한다. (2026-11-15 WB04-E512)
test('이식 대응표: 후보 신규 단위 경로별 분류', () => {
    const rules = RULES.filter((rule) => rule.id.startsWith('rebaseline-'));
    const entries = rules.flatMap((rule) => rule.keys.map((key) => [key, rule.class]));
    const classified = new Map(entries);
    assert.equal(classified.size, 176);
    assert.equal(entries.length, classified.size);
    assert.deepEqual(Object.fromEntries(rules.map((rule) => [rule.class, rule.keys.length])), {
        port: 101, adapt: 7, 'exclude-edit': 7, 'exclude-mp': 56, 'exclude-host': 5,
    });
    // 후보의 각 경로가 의도한 규칙에 먼저 일치하는지 확인한다.
    // 재기준선 뒤 E1171·E1176 판정으로 멀티/메타 준비 창(NSInfo) 네 단위는 앞선 `mp-nsinfo` 규칙이 먼저 맞아 `exclude-mp` 가 된다(docs/webpj-nsinfo-scope-20261122.md).
    const overridden = new Map(['client/HudNsInfoMeta', 'client/HudPlayerButtonDraw', 'client/NativeNsInfoInput', 'client/NativePlayerInfoInput', 'client/RawNsInfoContext', 'o/RawPacketDelay', 'client/ClientChallengeGlobals', 'client/ClientMetaPacketReceivers', 'client/NativeMetaConnectedState'].map((key) => [key, 'exclude-mp']));
    // Fort CoreData 읽기는 E1204 판정으로 제외한다.
    overridden.set('client/FortCoreDataLoad', 'exclude-mp');
    // 메타·일반 Sprite 표시 갱신 두 단위는 E1203 판정으로 제외한다.
    for (const key of ['client/ClientMetaSpriteRefresh', 'client/NativeMetaSpriteRefresh']) overridden.set(key, 'exclude-mp');
    // 인트로 영상(CD 전용) 다섯 단위는 사용자 결정(E1202)으로 웹 빌드에서 제외한다.
    for (const key of ['client/RawMovieControls', 'client/MoviePlayback', 'client/MoviePcmOutput', 'client/MovieLifecycle', 'client/SmackerDecoder']) overridden.set(key, 'exclude-host');
    // 분류 대상마다 덮어쓴 값 또는 기대 분류와 일치하는지 확인한다.
    for (const [key, expected] of classified) assert.equal(classify(key)?.class, overridden.get(key) ?? expected, key);
    assert.deepEqual(['client/NativeFortSaveVirtual', 'client/ClientMetaSpriteRefresh', 'client/NativeMetaSpriteRefresh', 'client/SkirmishSetup', 'client/UberReconnect', 'client/ClientTimeSource'].map((key) => classify(key)?.class), ['port', 'exclude-mp', 'exclude-mp', 'port', 'port', 'adapt']);
    // 두 기준선을 읽을 수 있으면 목록이 추가 단위 전체와 정확히 같은지 확인한다.
    const previous = listUnits('1f00a25a');
    const candidate = listUnits('225553df');
    if (previous && candidate) {
        assert.deepEqual([...candidate.keys()].filter((key) => !previous.has(key)).sort(), [...classified.keys()].sort());
    }
});

// 기존 웹 모듈 대응: 이식을 마친 WB04 모듈과 3.6절 판정 행의 기록을 고정한다.
test('이식 대응표: 기존 웹 모듈 대응과 3.6절 판정 기록', () => {
    const row = (key) => map.rows.find((item) => unitKey(item.cpp) === key);
    // base 는 기준선이거나 그 뒤 변경을 판정한 커밋이다(2026-11-07 WB02-H 에서 9cb0547f 판정). (2026-11-06 WB02-G, 2026-11-07 WB02-H 수정)
    // `port` 이상(port·session·oracle)이면 이식·검사를 통과한 행이다: `session`(앱 수명 연결)으로 오른 행도 같은 판정이다. (2026-11-23 WB04-E1282)
    const portOrAbove = (name) => ['port', 'session', 'oracle'].includes(row(name).status);
    assert.equal(row('o/SidPool').web, 'www/core/sid-pool.js'); assert.ok(portOrAbove('o/SidPool'));
    assert.match(row('o/SidPool').base, /^[0-9a-f]{8,9}$/);
    assert.ok(portOrAbove('o/SquidFactory'));
    // 감시 쌍 생성은 WB04-D5a 에서 옮겼고 Process VT 부착은 기준선도 DependFormHost 에서 명시 오류라 WB04-D5c 에서 port 로 올렸다.
    assert.ok(portOrAbove('o/RawDependCreate'));
    assert.ok(portOrAbove('o/SquidProcess'));
    // 3.6절 9곳은 판정(①/②/③)을 메모에 남겼다.
    const judged = ['o/Config', 'o/ConfigInterface', 'client/TellSection', 'o/RiftTypeTable', 'o/CanonDecoder', 'o/RawTerrainContext', 'o/RawIslandPostPop', 'o/SidPool', 'o/RawSquidContainedUnpop'];
    assert.deepEqual(judged.filter((key) => !/3\.6[①②③]/.test(splitNote(row(key).note).text)), []);
    // 대응표 base 가 fixture-manifest 의 재검토 기준으로 쓰인다.
    assert.equal(reviewedBase('cpppj/src/o/SidPool.h', map), row('o/SidPool').base);
    assert.equal(reviewedBase('cpppj/src/platform/Utf8Path.cpp', map), null);
});

// 새 기준선에 등록한 기존 이식분과 아직 데이터만 있는 시간 동기화를 구분한다. (2026-11-15 WB04-E514)
test('이식 대응표: 기존 모듈 재판정과 시간 동기화 적응 판정', () => {
    const expected = {
        'client/ClientHelpWord': ['www/core/client-help-word.js', 'port'],
        'client/ClientTimeSource': ['www/core/client-time-source.js', 'port'],
        'client/SystemNewsTime': ['www/core/system-news-time.js', 'port'],
        // C++ UCRT 순서 고정의 플랫폼 적응으로 닫았다. 원본 구형 CRT 미관측은 E1317 기록에 보존한다.
        'o/RawClockSynchronization': ['www/core/raw-clock-synchronization.js;www/core/ucrt-clock-sort.js', 'port'],
        'o/RawDaisDeletion': ['www/core/raw-dais-deletion.js', 'port'],
        'o/RawFactoryRegular': ['www/core/raw-factory-regular.js', 'port'],
        'o/RawPacketCopy': ['www/core/raw-packet-copy.js', 'port'],
        'o/RawResidenceRegular': ['www/core/raw-residence-regular.js', 'port'],
        'o/RawRitualRegular': ['www/core/raw-ritual-regular.js', 'port'],
    };
    // 각 행은 현재 기준선으로 검토한 웹 모듈과 정확한 상태를 갖는다.
    for (const [key, [web, status]] of Object.entries(expected)) {
        const row = map.rows.find((item) => unitKey(item.cpp) === key);
        assert.ok(row, key);
        // 기대 상태가 port 이면 session·oracle 로 오른 행도 받아들인다(승격은 `tools/port-map-session.mjs`). (2026-11-23 WB04-E1282)
        assert.equal(row.web, web, key);
        assert.ok(status === 'port' ? ['port', 'session', 'oracle'].includes(row.status) : row.status === status, `${key}: ${row.status}`);
        assert.match(row.base, /^[0-9a-f]{8,9}$/, key);
        assert.match(row.note, /WB04-E514/, key);
    }
});

// 완전성: 기준선 단위와 행이 일대일이고 모든 웹 모듈이 대응된다(git 기록이 있을 때).
test('이식 대응표: 기준선 단위 완전성과 웹 모듈 대응', { skip: !hasBaseline() && `git 기록에 기준선 ${BASELINE} 없음` }, () => {
    const units = listUnits();
    assert.ok(units && units.size === map.rows.length, `기준선 단위 ${units?.size}, 행 ${map.rows.length}`);
    assert.deepEqual(checkMap(map, units).errors, []);
    // 모든 단위가 규칙으로 분류된다(미분류 0).
    assert.deepEqual([...units.keys()].filter((key) => !classify(key)), []);
    assert.ok(listWebModules().length > 80);
});

// 판정 보존: 재구성은 사람 칸을 바꾸지 않고, 규칙 접두만 다시 쓴다.
test('이식 대응표: --write 재구성이 사람 칸을 보존한다', { skip: !hasBaseline() && `git 기록에 기준선 ${BASELINE} 없음` }, () => {
    const units = listUnits();
    const { rows, dropped } = rebuildRows(units, map.rows);
    assert.deepEqual(dropped, []);
    // 다시 만든 글이 현재 파일과 같다(현재 파일이 --write 결과 그대로).
    assert.equal(formatMap(rows), formatMap(map.rows));
    // 접두가 틀린 메모도 규칙 ID 로 고쳐지고 사람 메모는 남는다.
    const sample = { ...map.rows.find((item) => unitKey(item.cpp) === 'o/SidPool'), note: '[wrong] 사람 메모' };
    const rebuilt = rebuildRows(new Map([['o/SidPool', units.get('o/SidPool')]]), [sample]).rows[0];
    assert.deepEqual([rebuilt.note, rebuilt.web, rebuilt.status], ['[o-default] 사람 메모', sample.web, sample.status]);
    // 파서는 CRLF 와 머리말 주석을 받아들인다.
    assert.equal(parseMap(`# 주석\r\n${COLUMNS.join('\t')}\r\na\tport\t\t\ttodo\t[o-default]\r\n`).rows[0].cpp, 'a');
});
