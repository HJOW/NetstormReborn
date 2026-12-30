// 같은 기록의 전체 Session 차이를 시작 시계·주소 토큰·적 AI 경과와 분리한다. 비교 값을 수정하지 않는다.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseCppTimeTape } from './cpp-time-tape.mjs';
import { parseCppFrameTable } from './cpp-frame-table.mjs';
import { parseSessionDump } from '../../webpj/tools/session-dump-compare.mjs';
import { compareBuildReplay } from './compare-build-replay.mjs';

// 실제 시계 표본의 메인 프레임·추가 펌프·원점·정지 성분을 초 단위로 구분한다.
export function fixedFrameBudget({ advances, starts, wall, game }, milliseconds = 25) {
    if (!Number.isSafeInteger(advances) || !Number.isSafeInteger(starts) || starts < 1 || advances < starts
        || !Number.isFinite(wall) || !Number.isFinite(game) || !Number.isInteger(milliseconds) || milliseconds < 1) throw new Error('실제 고정 시각 계수 오류');
    const main = starts * milliseconds / 1000, pumps = (advances - starts) * milliseconds / 1000;
    const origin = main + pumps - wall, paused = wall - game;
    return { main, pumps, origin, paused, gameOffset: pumps - origin - paused };
}

// double 원문 비트는 산술하기 전에 해석하며 원문 자체는 프레임 표에 그대로 남는다.
function double(bits) { const bytes = Buffer.alloc(8); bytes.writeBigUInt64LE(BigInt(bits)); return bytes.readDoubleLE(); }

// GameWorld 객체의 종류·owner·좌표를 키로 하되 중복을 없애지 않고 모두 짝짓는다.
function objectContext(cpp, web) {
    const groups = new Map(), cppOnly = [], frameChangedByType = {}, stableDifferences = []; let matched = 0;
    const key = row => [row[2], row[4], row[6], row[7]].join(':');
    // 같은 좌표의 여러 실제 객체도 별개 행으로 유지한다.
    for (const row of web.values()) if (row[0] === 'object') { const tag = key(row); if (!groups.has(tag)) groups.set(tag, []); groups.get(tag).push(row); }
    // state·HP는 완화하지 않고, 프레임 선택 차이는 따로 센다.
    for (const row of cpp.values()) {
        if (row[0] !== 'object') continue;
        const other = groups.get(key(row))?.shift();
        if (!other) { cppOnly.push(row); continue; }
        matched++;
        if (row[5] !== other[5]) frameChangedByType[row[2]] = (frameChangedByType[row[2]] ?? 0) + 1;
        if (row[3] !== other[3] || row[8] !== other[8]) stableDifferences.push({ cpp: row, web: other });
    }
    return { matched, frameChangedByType, stableDifferences, cppOnly, webOnly: [...groups.values()].flat() };
}

// Player 전체 바이트 차이에서 재생 이전부터 있던 위치와 새 제단 SID 참조를 구분한다.
function playerContext(cppBefore, webBefore, cppAfter, webAfter) {
    const rows = [];
    // 중립을 포함한 원래 아홉 Player를 모두 검사한다.
    for (let owner = 0; owner < 9; owner++) {
        const key = 'player:' + owner, cb = Buffer.from(cppBefore.get(key)[2], 'hex'), wb = Buffer.from(webBefore.get(key)[2], 'hex'), ca = Buffer.from(cppAfter.get(key)[2], 'hex'), wa = Buffer.from(webAfter.get(key)[2], 'hex');
        const before = [], after = [];
        // 주소 바이트도 지우지 않고 실제 바이트 차이 위치를 보존한다.
        for (let index = 0; index < cb.length; index++) { if (cb[index] !== wb[index]) before.push(index); if (ca[index] !== wa[index]) after.push(index); }
        rows.push({ owner, before, after, added: after.filter(index => !before.includes(index)), removed: before.filter(index => !after.includes(index)),
            factoryTokenBefore: [cb.readUInt32LE(0), wb.readUInt32LE(0)], deckTokenBefore: [cb.readUInt32LE(0x68), wb.readUInt32LE(0x68)] });
    }
    return rows;
}

// 실제 PID가 가진 Form 종류와 부모 객체의 의미를 읽는다. 서로 다른 주소 번호 자체는 결과에 보존한다.
function processContext(cpp, web) {
    const result = [];
    // PID 항목이 가리키는 처리의 타입과 부모 객체 정보를 모아 역할을 만든다.
    const role = (rows, item) => {
        const raw = Buffer.from(rows.get('slot:' + item[2])[2], 'hex'), parent = rows.get('object:' + item[3]);
        return { formType: raw[10], parent: parent ? [parent[2], parent[4], parent[6], parent[7]] : ['reserved', item[3]] };
    };
    // 각 실제 PID를 원래 순서대로 조사한다. 누락 PID는 같은 역할이라고 판정하지 않는다.
    for (const [key, row] of cpp) if (row[0] === 'process') {
        const other = web.get(key);
        result.push({ pid: Number(row[1]), cpp: row, web: other ?? null, cppRole: role(cpp, row), webRole: other ? role(web, other) : null });
    }
    return result;
}

// 실제 E2296 자료만 읽고 전체 차이를 숨기지 않은 채 비교 전제의 다른 원인을 기록한다.
export function buildReplayContext(cppRoot, webRoot) {
    const read = (root, file) => parseSessionDump(fs.readFileSync(path.join(root, file), 'utf8')).rows;
    const cb = read(cppRoot, 'before.session.tsv'), wb = read(webRoot, 'before.session.tsv'), ca = read(cppRoot, 'after.session.tsv'), wa = read(webRoot, 'settled.session.tsv');
    const time = fs.readFileSync(path.join(cppRoot, 'UserData/Diagnostics/lan-scene-time.dat'));
    const table = parseCppFrameTable(fs.readFileSync(path.join(cppRoot, 'UserData/Diagnostics/lan-scene-frames.tsv'), 'utf8'), time), tape = parseCppTimeTape(time);
    const targets = new Map(table.rows.filter(row => row.phase === 0).map(row => [row.offset, row]));
    let calls = 0, advances = 0, starts = 0; const points = [];
    // 압축한 관측 호출을 원래 순서대로 모두 세며 별도 펌프 전진을 메인 프레임으로 세지 않는다.
    for (const segment of tape.segments) for (let repeat = 0; repeat < segment.count; repeat++) for (const event of [segment.first, segment.second]) {
        if (!event) continue;
        calls++; if (event.kind === 3) advances++;
        if (event.kind === 4 && event.value === 0) {
            starts++; const row = targets.get(calls);
            if (!row) throw new Error('실제 시작 프레임/시각 위치 누락');
            const input = { advances, starts, wall: double(row.wallBits), game: double(row.gameBits) };
            points.push({ frame: row.frame, ticks: row.gameTicks, ...input, ...fixedFrameBudget(input) });
        }
    }
    const beforeObjects = objectContext(cb, wb), afterObjects = objectContext(ca, wa), players = playerContext(cb, wb, ca, wa);
    const comparison = compareBuildReplay(cppRoot, webRoot);
    const foreignBridge = row => row[2] === '82' && row[4] === '2';
    const beforeEnemy = row => row[4] === '2' && ['82', '158'].includes(row[2]);
    const regular = comparison.differences.after.filter(value => value.key.startsWith('regular:'));
    const processes = processContext(ca, wa);
    const graphs = { before: comparison.differences.before.filter(value => value.key.startsWith('graph:')), after: comparison.differences.after.filter(value => value.key.startsWith('graph:')) };
    const made = comparison.differences.after.filter(value => value.key.startsWith('totalmade:'));
    const sameSpExceptZero = (left, right) => left.every((value, index) => index === 3 || value === right[index]);
    const factoryDeltas = players.map(row => row.factoryTokenBefore[0] - row.factoryTokenBefore[1]);
    const verdict = {
        replayPathMatches: comparison.pathEquivalent,
        fixedClockOriginStable: points.every(row => Math.abs(row.origin - 0.05) < 1e-9 && row.ticks === 0),
        pumpCountPresent: advances - starts > 0,
        stableObjectStateAndHp: beforeObjects.stableDifferences.length === 0 && afterObjects.stableDifferences.length === 0,
        initialUnmatchedAreEnemyMotion: beforeObjects.cppOnly.every(beforeEnemy) && beforeObjects.webOnly.every(beforeEnemy),
        finalUnmatchedAreEnemyBridges: afterObjects.cppOnly.every(foreignBridge) && afterObjects.webOnly.every(foreignBridge),
        newPlayerDifferencesAreDaisReferences: players.every(row => row.added.length === 0 || (row.owner === 1 && row.added.every(offset => [0x8c, 0x90, 0x94, 0x98].includes(offset)))),
        priorFactoryAllocationGeneration: factoryDeltas[0] > 0 && factoryDeltas[0] % 0x1000 === 0 && factoryDeltas.every(value => value === factoryDeltas[0]),
        spDifferenceIsUnchangedOwnerZero: sameSpExceptZero(cb.get('sp'), wb.get('sp')) && sameSpExceptZero(ca.get('sp'), wa.get('sp'))
            && cb.get('sp')[3] === ca.get('sp')[3] && wb.get('sp')[3] === wa.get('sp')[3],
        regularEventsPreserved: regular.every(row => row.expected && row.actual && row.expected[2] === row.actual[2]),
        processRolesPreserved: processes.every(row => row.web && JSON.stringify(row.cppRole) === JSON.stringify(row.webRole)),
        graphDifferencesAlreadyPresent: graphs.after.every(row => graphs.before.some(value => value.key === row.key)),
        madeDifferenceOnlyEnemyBridgeCount: made.every(row => row.key === 'totalmade:82' && Number(row.expected[4]) - Number(row.actual[4]) === afterObjects.cppOnly.length - afterObjects.webOnly.length),
    };
    return { scope: '전체 Session을 동일하다고 판정하지 않음. 서로 다른 시작/시각·할당/AI 경과의 차이 분류.',
        contextMismatchExplained: Object.values(verdict).every(Boolean), verdict,
        clocks: { calls, advances, starts, pumpAdvances: advances - starts, checkpoints: points.filter(row => [1, 2, 10, 110, 180, 200, 950].includes(row.frame)), webBefore: wb.get('frame'), webAfter: wa.get('frame') },
        beforeObjects, afterObjects, players, factoryAllocationBlockDelta: factoryDeltas[0] / 0x1000, localDeckAllocationDelta: (players[1].deckTokenBefore[0] - players[1].deckTokenBefore[1]) / 352,
        regularDifferences: regular, processes, graphs, made, wholeSession: comparison.wholeSession };
}

// 새 파일에만 실제 차이 분류를 쓰며 형식 오류나 설명 조건 미충족은 실패로 알린다.
if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
    // 명령 인수로 받은 CPP 폴더, Electron 폴더, 출력 JSON 경로이다.
    const [cppRoot, webRoot, output] = process.argv.slice(2);
    if (!cppRoot || !webRoot || !output) throw new Error('사용법: build-replay-context.mjs CPP폴더 Electron폴더 새JSON');
    // 두 폴더의 재생 기록을 비교해 만든 차이 분류 결과이다.
    const result = buildReplayContext(path.resolve(cppRoot), path.resolve(webRoot));
    fs.writeFileSync(output, JSON.stringify(result, null, 2) + '\n', { flag: 'wx' });
    console.log(JSON.stringify({ output, explained: result.contextMismatchExplained, verdict: result.verdict, clocks: result.clocks, beforeObjects: result.beforeObjects, afterObjects: result.afterObjects }));
    if (!result.contextMismatchExplained) process.exitCode = 1;
}
