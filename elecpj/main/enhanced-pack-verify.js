// 18차 향상된 에셋 묶음(DN-UPTOOL-1 형식 명세 3.1절 manifest.json)을 메인 프로세스에서 검증한다(elecpj 전용).
// 사용: const result = verifyEnhancedPack(packDirectory, gameDataRoot);
//   result = { usable, reason, scale, outputs:[{ path, bytes }], sources:{ 목록 경로: 실제 경로 } }. 모든 출력 파일의 SHA-256과 크기가 manifest와 같고,
//   셰이프 원천의 SHA-256이 현재 게임 데이터와 같을 때만 usable=true 이다. sources 에는 현재 게임 데이터와 같은 원천만 담는다. 하나라도 다르면 usable=false 와 사유를 돌려주며
//   호출자는 원본 자산으로 돌아간다(형식 명세의 "하나라도 다르면 원본 자산으로 복구"). 렌더러에는 경로·Node 객체를 주지 않는다.
// 원본에 없는 11.01 기능이며 webpj 배포물에는 들어가지 않는다(AGENTS 18차, EL-14). (2026-12-23 E2960 EL-14-01에서 추가)
'use strict';
// 기록 파일을 읽고 쓰는 Node 파일 시스템 모듈이다.
const fs = require('node:fs');
// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
// 원본 파일과 묶음 파일의 해시를 계산하는 함수이다.
const { createHash } = require('node:crypto');

// 지원하는 manifest 형식 버전과 배율 범위다. (2026-12-23 E2960)
const FORMAT_VERSION = 1, MAX_SCALE = 8;
// 묶음에 반드시 맞아야 하는 원천이다. 목록에 없으면 쓰지 않는다. (2026-12-25 E3015)
const SHAPES_SOURCE = 'd/_shapes.shp';
// manifest 자체의 크기 상한이다(손상 파일로 큰 JSON을 읽지 않는다). (2026-12-23 E2960)
const MAX_MANIFEST_BYTES = 4 * 1024 * 1024;

// 묶음 기준 상대 경로를 검사해 폴더 밖으로 나가는 경로·절대 경로·역슬래시를 거부한다. (2026-12-23 E2960)
function inside(root, relative) {
    if (typeof relative !== 'string' || !relative || relative.includes('\\') || relative.startsWith('/') || /^[A-Za-z]:/u.test(relative) || relative.split('/').some(part => part === '..' || part === '' || part === '.')) return null;
    const resolved = path.resolve(root, ...relative.split('/'));
    return resolved.startsWith(path.resolve(root) + path.sep) ? resolved : null;
}
// 데이터 폴더의 파일을 대소문자와 상관없이 찾아 실제 상대 경로를 돌려준다. 묶음 목록은 소문자 표기지만 실제 파일은 `cursors/RT_CURSOR_10.bin` 처럼 대문자를 쓰므로 대소문자를 구분하는 OS 에 필요하다. 없으면 null 이다. (2026-12-25 E3015)
function actualPath(root, relative, listings) {
    let directory = path.resolve(root); const found = [];
    // 폴더 단계마다 목록을 한 번만 읽고 같은 이름을 찾는다.
    for (const part of relative.split('/')) {
        let names = listings.get(directory);
        if (!names) { try { names = new Map(fs.readdirSync(directory).map(name => [name.toLowerCase(), name])); } catch { return null; } listings.set(directory, names); }
        const name = names.get(part.toLowerCase());
        if (name === undefined) return null;
        found.push(name); directory = path.join(directory, name);
    }
    return found.join('/');
}
// 파일 하나의 SHA-256(소문자 16진)과 크기를 읽는다. 없으면 null 이다. (2026-12-23 E2960)
function digest(file) {
    let bytes;
    try { bytes = fs.readFileSync(file); } catch (error) { if (error.code === 'ENOENT') return null; throw error; }
    return { sha256: createHash('sha256').update(bytes).digest('hex'), bytes: bytes.length };
}

// 묶음 폴더와 현재 게임 데이터 폴더로 검증한다. 예외 대신 usable/reason 으로 알려 시작을 막지 않는다. (2026-12-23 E2960)
function verifyEnhancedPack(packDirectory, gameDataRoot) {
    const fail = reason => ({ usable: false, reason, scale: 0, outputs: [], sources: {} });
    const manifestFile = path.join(packDirectory, 'manifest.json');
    let text;
    try { const stat = fs.statSync(manifestFile); if (stat.size > MAX_MANIFEST_BYTES) return fail('manifestTooLarge'); text = fs.readFileSync(manifestFile, 'utf8'); }
    catch (error) { return fail(error.code === 'ENOENT' ? 'absent' : 'manifestUnreadable'); }
    let manifest;
    try { manifest = JSON.parse(text); } catch { return fail('manifestInvalidJson'); }
    if (manifest?.formatVersion !== FORMAT_VERSION) return fail('unsupportedFormat');
    if (!Number.isInteger(manifest.scale) || manifest.scale < 2 || manifest.scale > MAX_SCALE) return fail('invalidScale');
    if (!Array.isArray(manifest.sources) || !Array.isArray(manifest.outputs) || !manifest.outputs.length) return fail('invalidLists');
    // 셰이프 원천은 현재 게임 데이터와 같아야 한다(다른 판본 자료에 만든 묶음을 쓰지 않는다). 그 밖의 원천은 없거나 다르면 그 그림만 쓰지 않는다.
    // elecpj 자료에는 원본의 일부 안내 그림이 없으므로(웹에서 쓰지 않음) 모두를 요구할 수 없다. dotnetpj 와 같은 규칙이다. (2026-12-25 E3015에서 바꿈)
    const sources = {}, listings = new Map(); // 목록 표기 → 실제 파일 표기다. 렌더러가 같은 파일을 읽을 때 쓴다.
    // manifest의 원본 목록마다 경로와 해시를 검증해 실제 파일 표기를 모은다.
    for (const source of manifest.sources) {
        if (!inside(gameDataRoot, source?.path) || typeof source.sha256 !== 'string') return fail('invalidSource');
        const relative = actualPath(gameDataRoot, source.path, listings), actual = relative === null ? null : digest(path.join(gameDataRoot, relative));
        if (actual?.sha256 === source.sha256.toLowerCase()) sources[source.path] = relative;
        else if (source.path === SHAPES_SOURCE) return fail('sourceMismatch:' + source.path);
    }
    if (!sources[SHAPES_SOURCE]) return fail('sourceMissing:' + SHAPES_SOURCE);
    const outputs = [];
    // 모든 출력 파일의 SHA-256·크기가 manifest와 같아야 한다.
    for (const output of manifest.outputs) {
        const file = inside(packDirectory, output?.path);
        if (!file || typeof output.sha256 !== 'string' || !Number.isInteger(output.bytes)) return fail('invalidOutput');
        const actual = digest(file);
        if (!actual) return fail('outputMissing:' + output.path);
        if (actual.sha256 !== output.sha256.toLowerCase() || actual.bytes !== output.bytes) return fail('outputMismatch:' + output.path);
        outputs.push({ path: output.path, bytes: actual.bytes });
    }
    return { usable: true, reason: 'ok', scale: manifest.scale, outputs, sources };
}

module.exports = { verifyEnhancedPack };
