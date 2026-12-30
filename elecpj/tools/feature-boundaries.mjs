// 웹 경계 표지(주석 포함)와 직접 throw의 실제 목록을 구분해 기록한다. 코드 실행 없이 Acorn AST를 검사한다.
// 사용: node elecpj/tools/feature-boundaries.mjs --write / --check. 결과는 HOST_BOUNDARIES.json이다.
import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

// 저장소와 검사 파일의 고정 위치다. 렌더러/배포 데이터에는 넣지 않는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const webRoot = path.join(root, 'webpj', 'www');
export const BOUNDARY_FILE = path.join(root, 'elecpj', 'HOST_BOUNDARIES.json');
const { parse } = createRequire(path.join(root, 'webpj', 'package.json'))('acorn');

// 생성 번들·복사 자산을 뺀 작성 모듈만 파일명 순서로 읽는다.
function sources(directory) {
    const result = [];
    // 폴더별 파일을 한 번만 수집한다.
    for (const entry of fs.readdirSync(directory, { withFileTypes: true })) {
        if (entry.name === 'dist' || entry.name === 'data') continue;
        const filename = path.join(directory, entry.name);
        if (entry.isDirectory()) result.push(...sources(filename));
        else if (entry.name.endsWith('.js') || entry.name.endsWith('.mjs')) result.push(filename);
    }
    return result.sort();
}

// 직접 throw 인수에 ‘웹’ 표지가 있는 실제 문장만 수집한다. 주석의 throw 예시는 오류 개수에 넣지 않는다.
export function directBoundaries(source, module) {
    // Git의 OS별 줄바꿈 변환이 식/행 목록을 바꾸지 않게 같은 LF로 검사한다.
    source = source.replace(/\r\n?/gu, '\n');
    const stack = [parse(source, { ecmaVersion: 'latest', sourceType: 'module', locations: true })], result = [];
    // 재귀 호출 스택 대신 명시 목록으로 큰 생성 함수도 검사한다.
    while (stack.length) {
        const node = stack.pop();
        if (node.type === 'ThrowStatement') {
            const argument = source.slice(node.argument.start, node.argument.end);
            if (argument.includes('웹')) result.push({ module, line: node.loc.start.line, expression: argument });
        }
        // AST 자식만 순회하고 위치/문자 범위 보조 객체는 생략한다.
        for (const [key, value] of Object.entries(node)) {
            if (key === 'loc') continue;
            // AST 노드의 자식 노드를 탐색 스택에 넣으며 위치 정보는 건너뛴다.
            if (Array.isArray(value)) { for (const child of value) if (child && typeof child.type === 'string') stack.push(child); }
            else if (value && typeof value.type === 'string') stack.push(value);
        }
    }
    return result.sort((left, right) => left.line - right.line);
}

// 표지 파일의 원문 해시와 직접 오류 목록을 함께 저장한다. 표지 수를 기능/완료 수로 환산하지 않는다.
export function collectBoundaries() {
    const markedFiles = [], throws = [];
    // 작성 모듈을 전수 읽되 ‘웹’이 없는 모듈은 구문 분석을 생략한다.
    for (const filename of sources(webRoot)) {
        const source = fs.readFileSync(filename, 'utf8').replace(/\r\n?/gu, '\n'), module = path.relative(root, filename).replaceAll(path.sep, '/');
        if (/웹[^\r\n]*(?:범위|제외)/u.test(source)) markedFiles.push({ module, sha256: createHash('sha256').update(source).digest('hex') });
        if (source.includes('웹')) throws.push(...directBoundaries(source, module));
    }
    return { format: 'netstorm-host-boundaries', version: 1, markedFiles, throws };
}

// 작성/검사 모드의 종료 코드다. 오류 목록이 바뀌면 사람 판정과 함께 --write로 명시 갱신한다.
function main(args) {
    const current = collectBoundaries(), text = JSON.stringify(current, null, 2) + '\n';
    if (args.includes('--write')) fs.writeFileSync(BOUNDARY_FILE, text, 'utf8');
    else if (!fs.existsSync(BOUNDARY_FILE) || fs.readFileSync(BOUNDARY_FILE, 'utf8').replace(/\r\n?/gu, '\n') !== text) { console.error('호스트 경계 목록이 현재 소스와 다릅니다. 검토 후 --write로 갱신하십시오.'); return 1; }
    console.log(`웹 경계 표지 ${current.markedFiles.length}파일, 직접 throw ${current.throws.length}곳/${new Set(current.throws.map((item) => item.module)).size}파일`);
    return 0;
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) process.exitCode = main(process.argv.slice(2));
