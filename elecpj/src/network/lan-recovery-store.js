// LanRecoveryStore.cpp의 NSLREC01/v1 복구 기록 고정 바이트와 사용자 파일 거래를 옮긴다. World/VM/RNG를 시작하지 않는다.
// 기록은 완료 Native 세대(Native976B+digest)와 내부 NSLCAP01 자료를 묶으며, 신뢰 JS/파일 경로는 저장하지 않는다.
// 관찰자/세션 묶음(guard 게시·완료·refresh)은 EL-9e3a 후속에서 연결한다. (2026-12-09 WB04-E1861)
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { LAN_RECOVERY_CAPSULE_MAX_BYTES } from './mod-lan-recovery-capsule.js';
import { modLanSha256 } from './mod-lan-config.js';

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
    for (let index = 0; index < 32; index += 1) result[index] = parseInt(hex.slice(index * 2, index * 2 + 2), 16);
    return result;
}
// little endian DWORD와 제한 본문을 조립한다.
class Writer {
    bytes = []; // 마지막 digest 이전의 본문이다.
    put(value) { if (value.length > LAN_RECOVERY_RECORD_MAX_BYTES - 32 - this.bytes.length) invalid('복구 기록 상한 위반'); for (const byte of value) this.bytes.push(byte); } // 할당 전 전체 상한을 검사한다.
    number(value) { if (!Number.isInteger(value) || value < 0 || value > 0xffffffff) invalid('DWORD 범위 오류'); for (let shift = 0; shift < 32; shift += 8) this.bytes.push((value >>> shift) & 255); } // 호스트 정렬에 의존하지 않는다.
    finish() { const body = Uint8Array.from(this.bytes), digest = lanRecoveryDigest(body); const result = new Uint8Array(body.length + 32); result.set(body); result.set(digest, body.length); return result; }
}
// 수신 사본을 빌리며 검사하지 않은 길이로 할당하지 않는다.
class Reader {
    bytes; at = 0; // 전체 본문과 마지막 확인 위치다.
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
        while (at < bytes.length) { const count = fs.readSync(descriptor, bytes, at, bytes.length - at, null); if (count <= 0) throw new Error('복구 파일 부분 읽기: ' + file); at += count; }
        return bytes;
    } finally { fs.closeSync(descriptor); }
}
// 부모 이름/잠금 파일은 Native 본문 완료까지 유지한다. 같은 프로세스의 재진입과 다른 프로세스의 Native 쓰기를 함께 직렬화한다.
// (CPP DiskLock의 JS 대응이다. 잠금 파일은 exclusive 생성으로 잡고 반납 때 닫고 지운다. 강제 종료로 남는 stale 잠금은 다음 거래가 거부하므로 수동 정리가 필요하다.)
class DiskLock {
    #directory; #lockPath; #descriptor = null;
    constructor(nativeFile) {
        const directory = path.dirname(nativeFile);
        const status = attributes(directory);
        if (!status || !status.isDirectory()) throw new Error('복구 부모 고정 실패: ' + directory);
        for (const suffix of ['.lan', '.lan.next', '.lan.prev']) fileExists(nativeFile + suffix); // 종류 검사는 파일 열기 전에 수행한다.
        this.#directory = directory; this.#lockPath = nativeFile + '.lan.lock';
        try { this.#descriptor = fs.openSync(this.#lockPath, 'wx', 0o600); }
        catch (error) { throw new Error('다른 저장이 진행 중이거나 복구 잠금을 열 수 없습니다: ' + this.#lockPath, { cause: error }); }
    }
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
export function checkLanRecoveryContinuity(previous, current) {
    const defined = (value) => value !== null && value !== undefined;
    if (defined(previous) !== defined(current)) throw new TypeError('같은 Native Session의 일반/LAN 구성 변경');
    if (!current) return;
    const left = JSON.stringify(capsuleIdentity(previous)), right = JSON.stringify(capsuleIdentity(current));
    if (left !== right || !previous.faultedIds.every((id) => current.faultedIds.includes(id))) throw new TypeError('같은 Native Session의 전투/seed/원문/경로 또는 오류 중지 변경');
}
// LanRecoveryStore의 파일 거래·세대·진단 수명이다. Native FILE/World/게임 RNG를 소유하지 않는다.
export class LanRecoveryStore {
    #native; #disposed = false; #failure = '';
    // 절대 Native 이름만 고정하며 아직 경로를 만들지 않는다.
    constructor(nativeFile) {
        assertNativeFile(nativeFile);
        this.#native = nativeFile;
    }
    get nativeFile() { return this.#native; }
    get disposed() { return this.#disposed; }
    // 마지막 저장 실패의 순수 진단 사본이다. 파일/세대를 바꾸지 않는다.
    lastFailure() { return this.#failure; }
    // Reset All/종료 전에 호출하며 이후 파일 생성/게시를 금지한다.
    dispose() { this.#disposed = true; } // 현재 Native I/O의 OS 잠금은 해당 Session 완료/소멸까지 유지한다.
    failed(text) { this.#failure = String(text); }
}
