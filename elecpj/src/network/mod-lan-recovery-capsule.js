// LanRecoveryCapsule.cpp의 NSLCAP01/v1 복구 캡슐 고정 바이트/검증을 옮긴다. 소켓/VM/RNG를 실행하지 않는다.
// 캡슐은 전투 식별·경로·고정 MOD 구성·seed·오류 중지 ID의 값 사본이며 신뢰 실행 원문은 파일에 넣지 않는다.
// 패키지는 오직 현재 신뢰 검증기로 정적 재검증하며 guest 코드를 평가하지 않는다. (2026-12-09 WB04-E1860)
import { MOD_LIMITS } from '../../../webpj/www/modding/mod-api.js';
import { encodeModLanConfig, decodeModLanConfig, makeModLanConfig, modLanSha256, MOD_LAN_MAX_CONFIG_BYTES } from './mod-lan-config.js';
import { freezeModLanSnapshot } from './mod-lan-snapshot.js';
import { LanBattleRoutes } from './lan-battle-routes.js';

// 게임 TCP 입장 magic과 다른 사용자 복구 자료의 표식이다.
const MAGIC = [78, 83, 76, 67, 65, 80, 48, 49]; // 'NSLCAP01'
const VERSION = 1;
// 활성8개 정규화 원문과 제한된 구성/경로/해시의 상한이다. (CPP kLanRecoveryCapsuleMaxBytes)
export const LAN_RECOVERY_CAPSULE_MAX_BYTES = 8 * 1048576 + 8192;
const FAULT_ID_LIMIT = 64;
// 손상/비정규 자료의 원인을 같은 복구 오류 경계로 전달한다.
function invalid(message) { throw new TypeError('LAN 복구 캡슐 계약 위반: ' + message); }
// 이진 문자열은 UTF-8로 해석하지 않고 정확 바이트를 해시한다.
function digestBytes(body) {
    const hex = modLanSha256(body); // 공통 SHA256의 정상64자리 결과다.
    const result = new Uint8Array(32);
    // SHA-256 16진 문자열을 32바이트 배열로 바꾼다.
    for (let index = 0; index < 32; index += 1) result[index] = parseInt(hex.slice(index * 2, index * 2 + 2), 16);
    return result;
}
// 전체 상한을 넘기는 할당 전에 실패하며 암묵적 부호/호스트 정렬을 사용하지 않는다.
class Writer {
    bytes = []; // 아직 SHA256을 붙이지 않은 정규 본문이다.
    put(value) { if (value.length > LAN_RECOVERY_CAPSULE_MAX_BYTES - 32 - this.bytes.length) invalid('크기 상한 초과'); for (const byte of value) this.bytes.push(byte); } // 마지막 digest32BYTE의 공간을 남긴다.
    number(value) { if (!Number.isInteger(value) || value < 0 || value > 0xffffffff) invalid('DWORD 범위 오류'); for (let shift = 0; shift < 32; shift += 8) this.bytes.push((value >>> shift) & 255); } // 정확한 little endian DWORD다.
    text(value, limit) { if (typeof value !== 'string') invalid('UTF-8 문자열 필요'); const bytes = new TextEncoder().encode(value); if (bytes.length > limit) invalid('복구 문자열 크기 상한'); this.number(bytes.length); this.put(bytes); } // NUL/문자 수가 아닌 UTF-8 BYTE 길이다.
    // 본문 뒤에 요약값을 붙인 캡슐 바이트를 만든다.
    finish(body) { const digest = digestBytes(body); const result = new Uint8Array(body.length + 32); result.set(body); result.set(digest, body.length); return result; }
}
// digest를 제외한 검증 입력을 빌리며 길이를 확인하기 전에는 할당하지 않는다.
class Reader {
    bytes; at = 0; // 호출자가 소유한 상한 이내 본문이다.
    // 캡슐 본문을 처음부터 읽도록 보관한다.
    constructor(bytes) { this.bytes = bytes; }
    take(count) { if (count > this.bytes.length - this.at) invalid('잘린 복구 캡슐'); const value = this.bytes.subarray(this.at, this.at + count); this.at += count; return value; } // 남은 범위 안의 값만 반환한다.
    number() { const part = this.take(4); return (part[0] | (part[1] << 8) | (part[2] << 16) | (part[3] << 24)) >>> 0; } // 부호/정렬과 독립적으로 조립한다.
    count(limit) { const value = this.number(); if (value > limit) invalid('복구 개수 상한 초과'); return value; } // 외부 길이/개수 상한을 먼저 확인한다.
    text(limit) { const part = this.take(this.count(limit)); try { return new TextDecoder('utf-8', { fatal: true }).decode(part); } catch { invalid('복구 문자열 UTF-8 오류'); } } // 최대 길이를 검사한 뒤에만 문자열을 만든다.
}
// 로컬 오류 중지는 선언을 줄이지 않으며 고정 구성 안의 ID만 허용한다.
function checkFaults(packages, faultedIds) {
    if (faultedIds.length > packages.length) invalid('복구 오류 ID 과다');
    for (const id of faultedIds) if (!packages.some((entry) => entry.id === id)) invalid('알 수 없는 복구 오류 ID'); // 없는 설치/이전 전투의 ID를 섞지 않는다.
}
// 출전 순서로 정렬한 manifest ID 사본을 돌려주며 고정 원문을 바꾸지 않는다.
function sortedPackages(frozen) {
    return [...frozen.packages].sort((left, right) => {
        const a = left.package.manifest.id, b = right.package.manifest.id;
        return a < b ? -1 : a > b ? 1 : 0;
    });
}

// 신뢰 검증 사본의 패키지 순서만 정렬하고 원문/현재 설정을 수정하지 않는다.
export function encodeLanRecoveryCapsule(input = {}) {
    const { routes, frozen, battleId = 0, seed = 0, faultedIds = [] } = input ?? {};
    if (!(routes instanceof LanBattleRoutes) || !routes.entries().length || !frozen || !battleId) invalid('복구 식별/경로 누락');
    if (!Number.isInteger(battleId) || battleId <= 0 || battleId > 0xffffffff) invalid('전투 ID 범위 오류');
    if (!Number.isInteger(seed) || seed < 0 || seed > 0xffffffff) invalid('seed 범위 오류');
    const faults = [...faultedIds];
    const wire = encodeModLanConfig(frozen.config);
    const rebuilt = encodeModLanConfig(makeModLanConfig(frozen.packages, frozen.sources));
    if (rebuilt.length !== wire.length || !rebuilt.every((byte, index) => byte === wire[index])) invalid('변경된 복구 고정 구성');
    if (frozen.packages.length === 0 && seed) invalid('빈 복구에 MOD seed 존재');
    checkFaults(frozen.config.packages, faults);
    const out = new Writer();
    out.put(MAGIC); out.number(VERSION); out.number(battleId); out.number(frozen.packages.length ? 1 : 0); out.number(seed); out.number(routes.entries().length);
    for (const route of routes.entries()) { out.number(route.subscriber); out.number(route.port); } // 이미 검증된 ID 오름차순이며 같은 포트는 허용한다.
    out.number(wire.length); out.put(wire);
    const packages = sortedPackages(frozen); // 입장 선언과 같은 ASCII id 순서다.
    out.number(packages.length);
    // 정렬한 MOD 패키지의 정규화 원문을 차례로 기록한다.
    for (const entry of packages) {
        if (typeof entry.normalized !== 'string') invalid('정규화 원문 필요');
        out.text(entry.normalized, MOD_LIMITS.maxPackageBytes);
    } // WB의 정규화 바이트를 재직렬화하지 않는다.
    faults.sort(); // 고정 구성의 정렬 부분집합이다.
    out.number(faults.length);
    // 오류가 난 MOD의 ID를 차례로 기록한다.
    for (const id of faults) out.text(id, FAULT_ID_LIMIT);
    return out.finish(Uint8Array.from(out.bytes));
}

// 파일에서 온 신뢰 JS는 없으며 패키지는 오직 현재 신뢰 검증기로 정적 검증한다.
export function decodeLanRecoveryCapsule(bytes, { validatePackage = null, trusted = null } = {}) {
    if (!(bytes instanceof Uint8Array) || bytes.length < 32 || bytes.length > LAN_RECOVERY_CAPSULE_MAX_BYTES) invalid('복구 캡슐 크기 오류');
    const body = bytes.subarray(0, bytes.length - 32), digest = digestBytes(body);
    // 캡슐 끝의 요약값을 본문 해시와 바이트 단위로 대조한다.
    for (let index = 0; index < 32; index += 1) if (digest[index] !== bytes[bytes.length - 32 + index]) invalid('복구 캡슐 digest 불일치');
    const input = new Reader(body);
    const magic = input.take(MAGIC.length);
    if (!MAGIC.every((byte, index) => magic[index] === byte) || input.number() !== VERSION) invalid('지원하지 않는 복구 캡슐');
    const battleId = input.number(); if (!battleId) invalid('복구 전투 ID 누락');
    const hasMods = input.count(1), seed = input.number();
    const routeCount = input.count(8); if (!routeCount) invalid('복구 경로 누락');
    const routes = []; let previousRoute = 0; // 정렬/중복은 축소 변환 전에 검사한다.
    // 구독자 ID와 포트 쌍을 읽으며 오름차순인지 검사한다.
    for (let index = 0; index < routeCount; index += 1) {
        const subscriber = input.number(), port = input.number();
        if (!subscriber || subscriber <= previousRoute) invalid('비정규 복구 경로');
        routes.push([subscriber, port]); previousRoute = subscriber;
    } // 실제 advertised 포트 범위는 불변 목록 생성자가 검사한다.
    const wire = input.take(input.count(MOD_LAN_MAX_CONFIG_BYTES));
    const declared = decodeModLanConfig(wire);
    const count = input.count(MOD_LIMITS.maxInstalledMods);
    if (count !== declared.packages.length || hasMods !== (count === 0 ? 0 : 1) || (!hasMods && seed)) invalid('복구 MOD 선언 충돌');
    let validator = null; // 빈 구성은 신뢰 자산도 검증기/JS runtime도 만들지 않는다.
    if (hasMods) {
        if (typeof validatePackage !== 'function' || !trusted || typeof trusted.api !== 'string' || !trusted.api || typeof trusted.math !== 'string' || !trusted.math) invalid('신뢰 복구 자료 누락/충돌');
        validator = validatePackage;
    }
    const packages = []; // 전체 성공 뒤에만 공개할 정적 재검증 원문이다.
    // 패키지 원문을 검증기로 다시 검사해 정규 형태인지 확인한다.
    for (let index = 0; index < count; index += 1) {
        const normalized = input.text(MOD_LIMITS.maxPackageBytes);
        const result = validator(normalized);
        if (result && typeof result.then === 'function') invalid('복구 검증기는 동기 호출이어야 합니다.');
        if (!result || !result.succeeded || result.normalized !== normalized || result.package?.manifest?.id !== declared.packages[index].id) invalid('무효/비정규 복구 패키지');
        packages.push(result);
    } // entry/default/최상위 guest 코드는 평가하지 않는다.
    const faultCount = input.count(MOD_LIMITS.maxInstalledMods);
    const faultedIds = []; let previousFault = ''; // 중복을 set에 넣어 숨기기 전에 정규 순서를 확인한다.
    // 오류 MOD ID를 읽으며 정렬 순서와 중복을 검사한다.
    for (let index = 0; index < faultCount; index += 1) {
        const id = input.text(FAULT_ID_LIMIT);
        if (!id || (previousFault && id <= previousFault)) invalid('비정규 복구 오류 ID');
        previousFault = id; faultedIds.push(id);
    } // 파일의 로컬 오류 중지를 그대로 보존한다.
    if (input.at !== body.length) invalid('복구 캡슐 뒤따름 자료');
    checkFaults(declared.packages, faultedIds);
    const frozen = freezeModLanSnapshot(packages, hasMods ? trusted : {});
    const rewired = encodeModLanConfig(frozen.config);
    if (rewired.length !== wire.length || !rewired.every((byte, index) => byte === wire[index])) invalid('복구 패키지/실행 구성 불일치');
    return { routes: new LanBattleRoutes(routes), frozen, battleId, seed, faultedIds };
}
