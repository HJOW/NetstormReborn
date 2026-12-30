// LanRecoveryStore.cpp의 NSLREC01/v1 복구 기록 고정 바이트와 사용자 파일 거래를 옮긴다. World/VM/RNG를 시작하지 않는다.
// 기록은 완료 Native 세대(Native976B+digest)와 내부 NSLCAP01 자료를 묶으며, 신뢰 JS/파일 경로는 저장하지 않는다.
// (2026-12-09 WB04-E1861)
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { LAN_RECOVERY_CAPSULE_MAX_BYTES, encodeLanRecoveryCapsule } from './mod-lan-recovery-capsule.js';
import { modLanSha256 } from './mod-lan-config.js';
import { makeSavedStateFileWriteHooks } from './saved-state-file-writer.js';

// 완료 기록이다. NSLCAP01과 Native976B를 구별하는 표식이다.
const RECORD_MAGIC = [78, 83, 76, 82, 69, 67, 48, 49]; // 'NSLREC01'
const CAPSULE_MAGIC = [78, 83, 76, 67, 65, 80, 48, 49]; // 내부 자료 표식 'NSLCAP01' (CPP NSLCAP01/v1)
const RECORD_VERSION = 1;
// 헤더72B/마지막SHA32B를 포함한다. (CPP kRecordMax)
export const LAN_RECOVERY_RECORD_MAX_BYTES = LAN_RECOVERY_CAPSULE_MAX_BYTES + 104;
// 0은 Native 열기 전 무효화이며 1/2/3만 976B와 결합된 완료 기록이다.
export const LAN_RECOVERY_KINDS = Object.freeze({ Pending: 0, Ordinary: 1, LanEmpty: 2, LanMods: 3 });
// 손상/비정규 자료의 원인을 같은 복구 오류 경계로 전달한다.
function invalid(message) { throw new TypeError('LAN 복구 저장소 계약 위반: ' + message); }
// 기록/Native digest는 공통 SHA256의 정확한 32BYTE다.
export function lanRecoveryDigest(body) {
    const hex = modLanSha256(body); const result = new Uint8Array(32);
    // SHA-256 16진 문자열을 32바이트 배열로 바꾼다.
    for (let index = 0; index < 32; index += 1) result[index] = parseInt(hex.slice(index * 2, index * 2 + 2), 16);
    return result;
}
// little endian DWORD와 제한 본문을 조립한다.
class Writer {
    bytes = []; // 마지막 digest 이전의 본문이다.
    put(value) { if (value.length > LAN_RECOVERY_RECORD_MAX_BYTES - 32 - this.bytes.length) invalid('복구 기록 상한 위반'); for (const byte of value) this.bytes.push(byte); } // 할당 전 전체 상한을 검사한다.
    number(value) { if (!Number.isInteger(value) || value < 0 || value > 0xffffffff) invalid('DWORD 범위 오류'); for (let shift = 0; shift < 32; shift += 8) this.bytes.push((value >>> shift) & 255); } // 호스트 정렬에 의존하지 않는다.
    // 본문 뒤에 SHA-256 요약값을 붙인 기록 바이트를 만든다.
    finish() { const body = Uint8Array.from(this.bytes), digest = lanRecoveryDigest(body); const result = new Uint8Array(body.length + 32); result.set(body); result.set(digest, body.length); return result; }
}
// 수신 사본을 빌리며 검사하지 않은 길이로 할당하지 않는다.
class Reader {
    bytes; at = 0; // 전체 본문과 마지막 확인 위치다.
    // 읽을 본문 바이트를 보관한다.
    constructor(bytes) { this.bytes = bytes; }
    take(count) { if (count > this.bytes.length - this.at) invalid('잘린 복구 기록'); const value = this.bytes.subarray(this.at, this.at + count); this.at += count; return value; } // 검증 범위 밖은 읽지 않는다.
    number() { const part = this.take(4); return (part[0] | (part[1] << 8) | (part[2] << 16) | (part[3] << 24)) >>> 0; } // 네 BYTE를 정확히 조립한다.
}
// 알려진 내부 상태를 정규 이진 기록으로 조립하고 마지막 전체 digest를 붙인다.
export function encodeLanRecoveryRecord(record = {}) {
    const { kind = 0, nonce = new Uint8Array(16), nativeBytes = 0, nativeHash = new Uint8Array(32), capsule = new Uint8Array(0) } = record ?? {};
    if (!Number.isInteger(kind) || kind < 0 || kind > 3) invalid('복구 기록 상태 오류');
    if (!(nonce instanceof Uint8Array) || nonce.length !== 16) invalid('복구 세대 값 오류');
    if (!(nativeHash instanceof Uint8Array) || nativeHash.length !== 32) invalid('복구 Native digest 오류');
    if (!(capsule instanceof Uint8Array)) invalid('복구 내부 자료 오류');
    const out = new Writer();
    out.put(RECORD_MAGIC); out.number(RECORD_VERSION); out.number(kind); out.put(nonce); out.number(nativeBytes); out.put(nativeHash); out.number(capsule.length); out.put(capsule);
    return out.finish();
}
// 부분/교차 버전/비정규 필드 조합을 값으로 공개하지 않는다.
export function decodeLanRecoveryRecord(bytes) {
    if (!(bytes instanceof Uint8Array) || bytes.length < 104 || bytes.length > LAN_RECOVERY_RECORD_MAX_BYTES) invalid('복구 기록 길이 오류');
    const body = bytes.subarray(0, bytes.length - 32), digest = lanRecoveryDigest(body);
    // 기록 끝의 요약값이 본문 해시와 같은지 확인한다.
    for (let index = 0; index < 32; index += 1) if (digest[index] !== bytes[bytes.length - 32 + index]) invalid('복구 기록 digest(SHA256) 불일치');
    const input = new Reader(body), magic = input.take(8);
    if (!RECORD_MAGIC.every((byte, index) => magic[index] === byte) || input.number() !== RECORD_VERSION) invalid('지원하지 않는 복구 기록');
    const kind = input.number(); if (kind > 3) invalid('복구 기록 상태 오류');
    const nonce = Uint8Array.from(input.take(16)), nativeBytes = input.number(), nativeHash = Uint8Array.from(input.take(32)), length = input.number();
    if (length > LAN_RECOVERY_CAPSULE_MAX_BYTES) invalid('복구 내부 자료 상한 위반');
    const capsule = Uint8Array.from(input.take(length));
    if (input.at !== body.length
        || (kind === LAN_RECOVERY_KINDS.Pending && (nativeBytes !== 0 || length !== 0 || !nativeHash.every((byte) => byte === 0)))
        || (kind !== LAN_RECOVERY_KINDS.Pending && nativeBytes !== 976)
        || (kind === LAN_RECOVERY_KINDS.Ordinary && length !== 0)
        || (kind >= LAN_RECOVERY_KINDS.LanEmpty && length === 0)) invalid('복구 기록 필드 조합 오류');
    return { kind, nonce, nativeBytes, nativeHash, capsule };
}
// 현재 Native writer가 출력하는 구조의 최소 안전 조건을 확인한다. bare Legacy에는 강제하지 않는다.
export function checkLanRecoveryNative(bytes) {
    if (!(bytes instanceof Uint8Array) || bytes.length !== 976) invalid('복구 Native 저장은 정확976B여야 합니다');
    const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
    const number = (at) => view.getUint32(at, true); // Native 비정렬 DWORD를 조립한다.
    if (number(0) !== 0x0a004e || number(260) < 1 || number(260) > 8) invalid('복구 Native 버전/owner 오류');
    if (!bytes.subarray(4, 260).includes(0)) invalid('복구 Native Fort 이름 오류');
    for (let owner = 1; owner <= 8; owner += 1) if (number(272 + (owner - 1) * 86) !== owner) invalid('복구 Native Player 순서 오류'); // 같은 8행의 고정 index를 확인한다.
}
// 시스템 공급자의 nonce만 사용하며 Native/모드 RNG 상태와 무관하다.
export function randomLanRecoveryNonce() { return Uint8Array.from(crypto.randomBytes(16)); }
// 동일 디렉터리의 명시 메타데이터 이름만 만든다.
function metadataPath(nativeFile, suffix) { return nativeFile + suffix; }
// 없음과 권한/장치 실패를 구별한다.
function attributes(file) {
    try { return fs.statSync(file); }
    catch (error) { if (error?.code === 'ENOENT' || error?.code === 'ENOTDIR') return null; throw error; }
}
// 링크/디렉터리를 일반 파일로 읽거나 덮지 않는다.
function fileExists(file) {
    const status = attributes(file); if (!status) return false;
    if (status.isDirectory() || status.isSymbolicLink()) throw new Error('복구 일반 파일 종류 오류: ' + file);
    return true;
}
// 명시 Reset All/삭제만 사용하는 정확한 이름이다.
export function lanRecoveryMetadataPaths(nativeFile) {
    assertNativeFile(nativeFile);
    return [metadataPath(nativeFile, '.lan'), metadataPath(nativeFile, '.lan.next'), metadataPath(nativeFile, '.lan.prev'), metadataPath(nativeFile, '.lan.lock')];
}
// 복구 Native 경로가 절대 파일 경로인지 검사한다.
function assertNativeFile(nativeFile) {
    if (typeof nativeFile !== 'string' || !nativeFile || !path.isAbsolute(nativeFile) || !path.basename(nativeFile)) throw new TypeError('복구 Native 경로는 절대 파일 이름이어야 합니다');
}
// 삭제 대상은 명시한 일반 파일 하나이며 부재는 정상이다.
function removeFile(file) { if (!fileExists(file)) return; fs.unlinkSync(file); }
// 파일 길이를 확인한 뒤 한정된 사본만 할당한다.
function readFileBytes(file, limit) {
    if (!fileExists(file)) throw new Error('복구 파일 부재: ' + file);
    const descriptor = fs.openSync(file, 'r');
    try {
        const status = fs.fstatSync(descriptor);
        if (status.isDirectory() || status.isSymbolicLink()) throw new Error('복구 핸들 종류 오류: ' + file);
        if (status.size < 0 || status.size > limit) throw new Error('복구 파일 길이 상한 위반: ' + file);
        const bytes = new Uint8Array(status.size); let at = 0;
        // 파일 전체를 읽을 때까지 반복하며 짧게 읽히면 예외를 낸다.
        while (at < bytes.length) { const count = fs.readSync(descriptor, bytes, at, bytes.length - at, null); if (count <= 0) throw new Error('복구 파일 부분 읽기: ' + file); at += count; }
        return bytes;
    } finally { fs.closeSync(descriptor); }
}
// 부모 이름/잠금 파일은 Native 본문 완료까지 유지한다. 같은 프로세스의 재진입과 다른 프로세스의 Native 쓰기를 함께 직렬화한다.
// (CPP DiskLock의 JS 대응이다. 잠금 파일은 exclusive 생성으로 잡고 반납 때 닫고 지운다. 강제 종료로 남는 stale 잠금은 다음 거래가 거부하므로 수동 정리가 필요하다.)
class DiskLock {
    // 잠금 부모 디렉터리, 잠금 파일 경로, 열린 파일 번호이다.
    #directory; #lockPath; #descriptor = null;
    // 부모 폴더와 복구 파일 종류를 검사한 뒤 잠금 파일을 잡는다.
    constructor(nativeFile) {
        const directory = path.dirname(nativeFile);
        const status = attributes(directory);
        if (!status || !status.isDirectory()) throw new Error('복구 부모 고정 실패: ' + directory);
        for (const suffix of ['.lan', '.lan.next', '.lan.prev']) fileExists(nativeFile + suffix); // 종류 검사는 파일 열기 전에 수행한다.
        this.#directory = directory; this.#lockPath = nativeFile + '.lan.lock';
        try { this.#descriptor = fs.openSync(this.#lockPath, 'wx', 0o600); }
        catch (error) { throw new Error('다른 저장이 진행 중이거나 복구 잠금을 열 수 없습니다: ' + this.#lockPath, { cause: error }); }
    }
    // 잠금 파일을 닫고 지워 거래를 반납한다.
    dispose() {
        if (this.#descriptor !== null) { try { fs.closeSync(this.#descriptor); } finally { this.#descriptor = null; try { fs.unlinkSync(this.#lockPath); } catch { /* 반납 뒤 잔여 잠금은 다음 거래의 stale 검사 대상이다. */ } } }
        void this.#directory;
    }
}
// 같은 Uint8Array 내용인지 순서대로 비교한다.
function equalBytes(left, right) { return left.length === right.length && left.every((byte, index) => byte === right[index]); }
// 중간 실패의 next/prev는 보존하여 metadata 부재를 Legacy로 오인하지 않게 한다. 호출자가 DiskLock을 보유한다.
export function writeLanRecoveryRecord(nativeFile, record) {
    const main = nativeFile + '.lan', next = nativeFile + '.lan.next', previous = nativeFile + '.lan.prev';
    fileExists(main); fileExists(next); fileExists(previous);
    const bytes = encodeLanRecoveryRecord(record);
    const descriptor = fs.openSync(next, 'w');
    try { fs.writeFileSync(descriptor, bytes); fs.fsyncSync(descriptor); }
    finally { fs.closeSync(descriptor); }
    if (!equalBytes(fs.readFileSync(next), bytes)) throw new Error('복구 임시 기록 재조회 불일치');
    removeFile(previous); // 새 marker가 존재한 뒤에만 이전 backup을 반납한다.
    if (fileExists(main)) { fs.renameSync(main, previous); fs.renameSync(next, main); }
    else fs.renameSync(next, main);
    if (!equalBytes(fs.readFileSync(main), bytes)) throw new Error('복구 게시 기록 재조회 불일치');
    removeFile(previous); // 정상 완료만 잔여물을 없앤다.
}
// 같은 부모의 미완료 artifact가 하나라도 있으면 완료 기록을 채택하지 않는다.
export function hasLanRecoveryArtifacts(nativeFile) { return fileExists(nativeFile + '.lan.next') || fileExists(nativeFile + '.lan.prev'); }
// Native 사본을 함께 반환해 후속 reader가 검증한 checkpoint를 다른 파일 재조회와 섞지 않게 한다.
export function readLanRecoveryCheckpoint(nativeFile, store = null) {
    assertNativeFile(nativeFile);
    const result = { kind: 'Blocked', nativeImage: new Uint8Array(0), capsule: new Uint8Array(0), error: '' };
    if (store?.disposed) { result.error = '반납한 복구 Store'; return result; }
    try {
        const native = fileExists(nativeFile), main = fileExists(nativeFile + '.lan'), artifacts = hasLanRecoveryArtifacts(nativeFile);
        if (!native && !main && !artifacts) { result.kind = 'Absent'; return result; }
        const disk = new DiskLock(nativeFile);
        try {
            if (hasLanRecoveryArtifacts(nativeFile)) throw new Error('복구 파일 교체의 미완료 next/prev 자료가 있습니다');
            if (!fileExists(nativeFile + '.lan')) { result.kind = native ? 'Legacy' : 'Absent'; return result; }
            const record = decodeLanRecoveryRecord(readFileBytes(nativeFile + '.lan', LAN_RECOVERY_RECORD_MAX_BYTES));
            if (record.kind === LAN_RECOVERY_KINDS.Pending) throw new Error('Native 저장 완료 전 pending 복구 세대입니다');
            const image = readFileBytes(nativeFile, 976); checkLanRecoveryNative(image);
            if (!lanRecoveryDigest(image).every((byte, index) => byte === record.nativeHash[index])) throw new Error('Native 저장/별도 복구 digest가 다릅니다');
            result.nativeImage = image; result.capsule = record.capsule;
            if (record.kind === LAN_RECOVERY_KINDS.Ordinary) { result.kind = 'Ordinary'; return result; }
            if (record.capsule.length < 60) throw new Error('복구 내부 capsule 길이 오류');
            const body = record.capsule.subarray(0, record.capsule.length - 32), digest = lanRecoveryDigest(body);
            // 복구 캡슐 끝의 요약값이 본문 해시와 같은지 확인한다.
            for (let index = 0; index < 32; index += 1) if (digest[index] !== record.capsule[record.capsule.length - 32 + index]) throw new Error('복구 내부 capsule digest(SHA256) 불일치');
            if (!CAPSULE_MAGIC.every((byte, index) => body[index] === byte)) throw new Error('복구 내부 capsule header 오류');
            const view = new DataView(body.buffer, body.byteOffset, body.byteLength);
            if (view.getUint32(8, true) !== 1 || view.getUint32(12, true) === 0) throw new Error('복구 내부 capsule header 오류');
            const hasMods = view.getUint32(16, true);
            if (hasMods > 1 || hasMods !== (record.kind === LAN_RECOVERY_KINDS.LanMods ? 1 : 0)) throw new Error('복구 capsule 실행 자산 선언 불일치');
            result.kind = hasMods ? 'LanMods' : 'LanEmpty'; return result;
        } finally { disk.dispose(); }
    } catch (error) { result.kind = 'Blocked'; result.nativeImage = new Uint8Array(0); result.capsule = new Uint8Array(0); result.error = error?.message ?? '복구 읽기의 비표준 예외'; return result; }
}
// 반납 뒤 명시 메타데이터만 삭제하며 Native976B에는 손대지 않는다.
export function removeLanRecoveryMetadata(nativeFile) {
    assertNativeFile(nativeFile);
    if (!attributes(path.dirname(nativeFile))) return;
    const disk = new DiskLock(nativeFile);
    try { removeFile(nativeFile + '.lan'); removeFile(nativeFile + '.lan.next'); removeFile(nativeFile + '.lan.prev'); }
    finally { disk.dispose(); } // 자기 lock 파일은 닫을 때 지우므로 목록에서 뺀다.
}
// 같은 잠금 아래 원래 삭제/Reset을 실행하고 Native 부재 때만 metadata를 지운다.
export function deleteLanRecoveryCheckpoint(nativeFile, deleteNative) {
    if (typeof deleteNative !== 'function') throw new TypeError('Native 삭제 callback 없음');
    assertNativeFile(nativeFile);
    if (!attributes(path.dirname(nativeFile))) return deleteNative();
    const disk = new DiskLock(nativeFile);
    try {
        fileExists(nativeFile + '.lan'); fileExists(nativeFile + '.lan.next'); fileExists(nativeFile + '.lan.prev'); // Native 삭제 전에 metadata 종류까지 모두 확인한다.
        const result = deleteNative();
        if (!fileExists(nativeFile)) { removeFile(nativeFile + '.lan'); removeFile(nativeFile + '.lan.next'); removeFile(nativeFile + '.lan.prev'); } // 실패하여 Native가 남으면 같은 복구 구성도 보존한다.
        return result;
    } finally { disk.dispose(); }
}
// 같은 Native Session은 전투/seed/원문/경로를 바꾸지 않고 오류 중지만 추가한다.
function capsuleIdentity(capsule) {
    if (!capsule || typeof capsule !== 'object') invalid('복구 캡슐 계약 위반');
    return {
        battleId: capsule.battleId >>> 0, seed: capsule.seed >>> 0,
        routes: capsule.routes.entries().map((entry) => [entry.subscriber, entry.port]),
        config: capsule.frozen.config.sha256,
    };
}
// 이전과 현재 복구 구성의 식별 정보가 같은지 확인한다.
export function checkLanRecoveryContinuity(previous, current) {
    const defined = (value) => value !== null && value !== undefined;
    if (defined(previous) !== defined(current)) throw new TypeError('같은 Native Session의 일반/LAN 구성 변경');
    if (!current) return;
    const left = JSON.stringify(capsuleIdentity(previous)), right = JSON.stringify(capsuleIdentity(current));
    if (left !== right || !previous.faultedIds.every((id) => current.faultedIds.includes(id))) throw new TypeError('같은 Native Session의 전투/seed/원문/경로 또는 오류 중지 변경');
}
// LanRecoveryStore의 파일 거래·세대·진단 수명이다. Native FILE/World/게임 RNG를 소유하지 않는다.
export class LanRecoveryStore {
    #native; #serial = 0; #disposed = false; #failure = ''; #onFailure; // 실패 진단과 별도로 실제 호스트의 선택적 로그 장치를 보유한다.
    // 절대 Native 이름만 고정하며 아직 경로를 만들지 않는다.
    constructor(nativeFile, onFailure = null) {
        assertNativeFile(nativeFile);
        if (onFailure !== null && typeof onFailure !== 'function') throw new TypeError('복구 Store 로그 장치는 함수여야 합니다.');
        this.#native = nativeFile; this.#onFailure = onFailure;
    }
    // 복구 기록이 딸린 Native 파일 경로를 돌려준다.
    get nativeFile() { return this.#native; }
    // 저장소가 반납됐는지 알려 준다.
    get disposed() { return this.#disposed; }
    // 마지막 저장 실패의 순수 진단 사본이다. 파일/세대를 바꾸지 않는다.
    lastFailure() { return this.#failure; }
    // Reset All/종료 전에 호출하며 이후 파일 생성/게시를 금지한다.
    dispose() { this.#disposed = true; } // 현재 Native I/O의 OS 잠금은 해당 Session 완료/소멸까지 유지한다.
    // 실제 실패만 기록하고 성공 시 빈 문자열로 진단을 지운다. 로그 실패가 복구 거래를 가리지 않게 한다.
    failed(text) { this.#failure = String(text); if (this.#failure) { try { this.#onFailure?.(this.#failure); } catch { /* 기록 장치 실패도 원래 거래의 결과를 유지한다. */ } } }
    // 새 Session의 게시 권한을 등록한다. 이전 등록의 게시 권한은 반납된다.
    newSession(capture = null) {
        if (this.#disposed) throw new Error('반납한 복구 Store의 세션 등록');
        if (capture !== null && typeof capture !== 'function') throw new TypeError('복구 고정 공급자 계약 위반');
        this.#serial = (this.#serial + 1) >>> 0; if (this.#serial === 0) throw new Error('복구 Session 세대 소진');
        return new LanRecoverySession(this, this.#serial, capture);
    }
    // 세션 전용 현재 세대 일치 판정이다.
    ownsSession(serial) { return !this.#disposed && this.#serial === serial; }
}

// 같은 Session에서 별도 Hooks가 거절돼도 원래 Native 거래를 완료/반납하지 못하게 한다.
function newBinding() { return { attempt: 0 }; }
// LanRecoveryStore의 파일 거래에 실제 Native writer를 묶는 Session 수명이다. 같은 Store의 세대만 guard/완료 게시를 수행한다. (CPP LanRecoverySession)
export class LanRecoverySession {
    // 소속 저장소, 세대 번호, 복구 context 공급자, 폐기·준비 중 상태이다.
    #store; #serial; #capture; #retired = false; #preparing = false;
    // 진행 중인 연결 시도와 잡고 있는 디스크 잠금을 담는다.
    #binding = null; #bindingAttempt = 0; #disk = null;
    // 대기·수집·마지막 저장 내용을 담는 필드이다.
    #pending = null; #captured = null; #last = null; #lastCapsule = null;
    // Store 등록 외의 생성은 허용하지 않는다. 생성만으로 디스크를 읽지 않는다.
    constructor(store, serial, capture) { this.#store = store; this.#serial = serial; this.#capture = capture ?? null; }
    // Session의 세대 번호를 돌려준다.
    get serial() { return this.#serial; }
    // 이 Session이 폐기됐는지 알려 준다.
    get retired() { return this.#retired; }
    // 이전 World/반납의 callback은 이후 어떤 파일도 만들거나 게시하지 않는다.
    retire() { this.#retired = true; this.#capture = null; this.#last = null; this.#lastCapsule = null; this.#captured = null; } // 닫힌 메인 lease 장부가 큰 MOD 원문 사본을 계속 붙잡지 않는다. 자기 잠금은 완료 관찰이 반납한다.
    // Native 준비 전에 같은 Session의 고정 context 공급자를 설치한다.
    setCapture(capture) {
        const store = this.#store;
        if (this.#retired || store.disposed || !store.ownsSession(this.#serial) || this.#disk || this.#preparing || this.#last) throw new Error('반납/진행 중/저장 뒤 복구 context 변경');
        if (capture !== null && typeof capture !== 'function') throw new TypeError('복구 고정 공급자 계약 위반');
        this.#capture = capture ?? null;
    }
    // 실제 C1 파일 장치와 같은 observer/guard에 이 Session 수명을 캡처한다. hooks마다 별도 binding을 소유한다.
    hooks({ fileNames, device, currentFort } = {}) {
        if (typeof fileNames?.format !== 'function' || typeof fileNames?.device !== 'function') throw new TypeError('복구 hooks의 실제 이름 장치 누락');
        if (typeof device?.openWrite !== 'function' || typeof device?.write !== 'function' || typeof device?.error !== 'function' || typeof device?.close !== 'function' || typeof device?.path !== 'function') throw new TypeError('복구 hooks의 실제 파일 장치 누락');
        if (typeof currentFort !== 'function') throw new TypeError('복구 hooks의 실제 Fort 이름 장치 누락');
        const { binding, selection } = this.writerSelection();
        const hooks = makeSavedStateFileWriteHooks(fileNames, device, currentFort, selection);
        return { binding, hooks };
    }
    // 메인 IPC도 같은 guard/관찰자를 사용하되 Native 파일은 기존 보호 장치에 남긴다. 호출마다 독립 writer binding을 만든다.
    writerSelection() {
        const binding = newBinding();
        return { binding, selection: { observer: report => this.#observe(report, binding), guard: spec => this.#beforeOpen(spec, binding), guardReady: () => this.#guardReady(binding) } };
    }
    // 파일이나 공급자를 읽기 전의 실제 owner/binding 관문이다. IPC 사전 조회와 기존 guard가 같은 판정을 사용한다.
    #guardReady(binding) {
        const store = this.#store;
        if (store.disposed || this.#retired || !store.ownsSession(this.#serial) || this.#disk || this.#preparing) return false;
        if (!binding.attempt) throw new Error('Native writer의 begin 관측 없음');
        return true;
    }
    // 같은 factory의 pending 게시 뒤에만 Native 열기를 허용한다.
    #beforeOpen(spec, binding) {
        const store = this.#store;
        if (!this.#guardReady(binding)) return false;
        if (path.normalize(String(spec)) !== path.normalize(store.nativeFile)) throw new Error('복구 Native 실제 경로 불일치');
        const capture = this.#capture;
        this.#preparing = true;
        try {
            const captured = typeof capture === 'function' ? capture() : null;
            if (captured) encodeLanRecoveryCapsule(captured); // 잘못된 원문/seed/오류 선언은 디스크를 건드리기 전에 실패한다.
            this.#preparing = false;
            if (store.disposed || this.#retired || !store.ownsSession(this.#serial)) return false;
            if (this.#last) checkLanRecoveryContinuity(this.#lastCapsule, captured);
            fs.mkdirSync(path.dirname(store.nativeFile), { recursive: true });
            this.#binding = binding; this.#bindingAttempt = binding.attempt; this.#disk = new DiskLock(store.nativeFile);
            const pending = { kind: LAN_RECOVERY_KINDS.Pending, nonce: randomLanRecoveryNonce(), nativeBytes: 0, nativeHash: new Uint8Array(32), capsule: new Uint8Array(0) };
            writeLanRecoveryRecord(store.nativeFile, pending);
            this.#pending = pending; this.#captured = captured ?? null;
            return true;
        } catch (error) {
            this.#preparing = false; this.#pending = null; this.#captured = null;
            if (this.#disk) { try { this.#disk.dispose(); } finally { this.#disk = null; } }
            this.#binding = null;
            if (store === this.#store && !store.disposed && !this.#retired && store.ownsSession(this.#serial)) store.failed('Native 저장 준비 차단: ' + (error?.message ?? error));
            return false;
        }
    }
    // 완료는 같은 잠금/nonce와 현재 실제 파일/성공 관측이 일치해야 게시한다.
    #observe(report, binding) {
        if (!report.finished) { binding.attempt = report.attempt; return; }
        const store = this.#store;
        if (!this.#disk || this.#binding !== binding || this.#bindingAttempt !== report.attempt) return;
        const current = !store.disposed && !this.#retired && store.ownsSession(this.#serial);
        try {
            if (current && this.#pending && report.success) {
                if (hasLanRecoveryArtifacts(store.nativeFile)) throw new Error('Native 완료 전 복구 교체 잔여물 존재');
                const actual = decodeLanRecoveryRecord(readFileBytes(store.nativeFile + '.lan', LAN_RECOVERY_RECORD_MAX_BYTES));
                if (actual.kind !== LAN_RECOVERY_KINDS.Pending || !actual.nonce.every((byte, index) => byte === this.#pending.nonce[index])) throw new Error('Native 완료의 복구 세대 불일치');
                const native = readFileBytes(store.nativeFile, 976);
                checkLanRecoveryNative(native);
                if (native.length !== report.image.length || !native.every((byte, index) => byte === report.image[index])) throw new Error('Native 완료 이미지/실제 파일 불일치');
                const completed = { ...this.#pending, nativeBytes: 976, nativeHash: lanRecoveryDigest(native), kind: LAN_RECOVERY_KINDS.Ordinary };
                let nextCapsule = null;
                if (this.#captured) { completed.capsule = encodeLanRecoveryCapsule(this.#captured); completed.kind = this.#captured.frozen.packages.length === 0 ? LAN_RECOVERY_KINDS.LanEmpty : LAN_RECOVERY_KINDS.LanMods; nextCapsule = this.#captured; }
                writeLanRecoveryRecord(store.nativeFile, completed);
                this.#last = completed; this.#lastCapsule = nextCapsule; store.failed('');
            } else if (current && this.#pending) store.failed('Native 저장이 전체976B 정상 완료 조건을 만족하지 않아 pending 기록을 유지합니다.');
        } catch (error) { if (current) store.failed('Native 완료 게시 실패: ' + (error?.message ?? error)); }
        this.#pending = null; this.#captured = null;
        if (this.#disk) { try { this.#disk.dispose(); } finally { this.#disk = null; } }
        this.#binding = null;
    }
    // 실제 owner/거래/마지막 캡슐 관문만 조회한다. 거절된 lease의 공급자를 다시 읽지 않는다.
    refreshReady() {
        const store = this.#store;
        return !store.disposed && !this.#retired && store.ownsSession(this.#serial) && !this.#disk && !this.#preparing && Boolean(this.#last && this.#lastCapsule);
    }
    // 새 Native 쓰기 없이 마지막 checkpoint의 로컬 오류 중지만 단조 추가한다.
    refresh() {
        const store = this.#store;
        if (!this.refreshReady()) return false;
        try {
            const fresh = typeof this.#capture === 'function' ? this.#capture() : null;
            if (!fresh) throw new Error('일반 저장으로 복구 오류 상태를 덮을 수 없습니다');
            checkLanRecoveryContinuity(this.#lastCapsule, fresh);
            if ([...fresh.faultedIds].sort().join('\0') === [...this.#lastCapsule.faultedIds].sort().join('\0')) return true;
            const disk = new DiskLock(store.nativeFile);
            try {
                if (hasLanRecoveryArtifacts(store.nativeFile)) throw new Error('복구 refresh의 미완료 교체 자료가 있습니다');
                const current = decodeLanRecoveryRecord(readFileBytes(store.nativeFile + '.lan', LAN_RECOVERY_RECORD_MAX_BYTES));
                if (current.nonce.some((byte, index) => byte !== this.#last.nonce[index]) || !equalBytes(current.capsule, this.#last.capsule) || current.kind !== this.#last.kind) throw new Error('복구 refresh checkpoint 세대 변경');
                const native = readFileBytes(store.nativeFile, 976);
                checkLanRecoveryNative(native);
                if (!lanRecoveryDigest(native).every((byte, index) => byte === current.nativeHash[index])) throw new Error('복구 refresh Native digest 변경');
                const pending = { kind: LAN_RECOVERY_KINDS.Pending, nonce: randomLanRecoveryNonce(), nativeBytes: 0, nativeHash: new Uint8Array(32), capsule: new Uint8Array(0) };
                writeLanRecoveryRecord(store.nativeFile, pending);
                const completed = { ...current, nonce: pending.nonce, capsule: encodeLanRecoveryCapsule(fresh) };
                writeLanRecoveryRecord(store.nativeFile, completed);
                this.#last = completed; this.#lastCapsule = fresh; store.failed('');
                return true;
            } finally { disk.dispose(); }
        } catch (error) { store.failed('복구 오류 상태 갱신 실패: ' + (error?.message ?? error)); return false; }
    }
}
