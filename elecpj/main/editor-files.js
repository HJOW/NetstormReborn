// 편집기의 파일 장치다. 설치 입력은 읽기 전용, 작업본은 사용자 CustomMaps의 별도 인스턴스로 사용한다.
// 사용: new EditorFiles(작업루트, { protectedRoots:[설치루트,원본루트] }). 읽기·복사·저장 때마다 실제 경계를 재검사한다.
'use strict';
// 파일·경로와 이번 임시 파일의 고유 이름만 다루는 메인 프로세스 내장 장치다.
const fs = require('node:fs');
const path = require('node:path');
const { randomUUID } = require('node:crypto');
// fort의 섹션 최대 크기보다 넉넉한 장치 상한이다. 손상된 대용량 파일의 무제한 적재를 막는다.
const MAX_EDITOR_FILE_BYTES = 16 * 1024 * 1024;

// 원본 이름 비교에 쓰는 ASCII 대문자만 접는다. 한국어·다른 Unicode 문자를 임의 변환하지 않는다.
function asciiLower(value) { return value.replace(/[A-Z]/gu, (letter) => letter.toLowerCase()); }
// 같은 파일을 가리키는 두 경로 표기를 비교할 값으로 바꾼다. Windows와 맥(APFS 기본)은 대소문자를 무시하고 Linux는 실제 파일 시스템 표기를 보존한다.
// 맥은 한글의 조합형/완성형 표기도 같은 이름으로 보므로 완성형으로 맞춘다. 맥에서 CustomMaps/D와 d를 다른 경로로 보아 편집기가 맵을 거부하던 결함 때문에 추가했다. (2027-01-02 E3096, EL-MAC-01)
function identity(value) {
    if (process.platform === 'darwin') return asciiLower(value.normalize('NFC'));
    return process.platform === 'win32' ? asciiLower(value) : value;
}
// 존재하는 가장 가까운 부모의 실제 위치에 아직 없는 자식 요소를 붙인다. 경로 계산만 하며 파일을 만들지 않는다.
function actualPath(value, io) {
    let current = path.resolve(value); const missing = [];
    for (;;) { // 부재한 자식만 보관하고 권한/손상 오류를 부재로 숨기지 않는다.
        let present = true;
        try { io.lstatSync(current); }
        catch (error) {
            if (error.code !== 'ENOENT') throw error;
            present = false;
        }
        if (present) return path.join((io.realpathSync.native ?? io.realpathSync)(current), ...missing.reverse()); // native 실제 표기로 기존 폴더의 대소문자도 보존한다. 끊어진 링크 실패는 부재로 숨기지 않는다.
        const parent = path.dirname(current); if (parent === current) throw new Error('편집 경로의 실제 부모가 없습니다.');
        missing.push(path.basename(current)); current = parent;
    }
}
// 경로 요소의 경계까지 검사한다. 같은 접두 문자열을 가진 형제 폴더는 내부로 보지 않는다.
function contains(root, candidate) { const relative = path.relative(root, candidate); return relative === '' || (!relative.startsWith('..' + path.sep) && relative !== '..' && !path.isAbsolute(relative)); }
// 쓰기 입력은 복사 가능한 바이트 열과 정해진 상한만 허용한다. 텍스트 인코딩은 시나리오 소유자가 결정한다.
function validateBytes(bytes) { if (!(bytes instanceof Uint8Array) || bytes.byteLength > MAX_EDITOR_FILE_BYTES) throw new TypeError('편집 파일 바이트의 종류 또는 크기가 올바르지 않습니다.'); }

// 게임 형식의 직렬화와 별개인 보호 파일 장치다. 원본/CD 경로는 읽기 전용 인스턴스로만 연다.
class EditorFiles {
    // 고정된 실제 루트·보호 루트·읽기 전용 정책과 검사에서 실패를 주입할 수 있는 fs 장치다.
    #root; #protected; #readOnly; #io;
    // 생성은 경로만 검사하며 사용자 폴더나 파일을 생성하지 않는다.
    constructor(root, { protectedRoots = [], readOnly = false, io = fs } = {}) {
        if (typeof root !== 'string' || !root || root.includes('\0') || !Array.isArray(protectedRoots) || typeof readOnly !== 'boolean') throw new TypeError('편집 파일 루트/정책이 올바르지 않습니다.');
        this.#io = io; this.#root = actualPath(root, io); this.#readOnly = readOnly;
        this.#protected = protectedRoots.map((entry) => { if (typeof entry !== 'string' || !entry || entry.includes('\0')) throw new TypeError('편집 보호 루트가 올바르지 않습니다.'); return actualPath(entry, io); });
        for (const protectedRoot of this.#protected) { // 쓰기 루트가 원본의 자식/부모/동일 폴더가 되는 배치를 모두 거부한다.
            if (contains(protectedRoot, this.#root) || contains(this.#root, protectedRoot)) throw new Error('편집 작업 루트가 보호 루트와 겹칩니다.');
        }
    }
    // 메인 조립/장부가 같은 실제 루트를 빌린다. 렌더러 IPC에 임의 경로 권한을 주는 API가 아니다.
    get root() { return this.#root; }
    // 읽기 전용 설치 입력에 대한 쓰기는 디렉터리 생성보다 먼저 거부한다.
    #writable() { if (this.#readOnly) throw new Error('읽기 전용 편집 입력에는 쓸 수 없습니다.'); }
    // 상대 또는 자기 루트 안 절대 경로만 허용한다. NTFS ADS/구분자 혼동·원본·내부 링크를 매번 차단한다.
    resolvePath(configured = '.') {
        if (typeof configured !== 'string' || !configured || configured.includes('\0')) throw new TypeError('편집 파일 경로가 올바르지 않습니다.');
        const candidate = path.resolve(this.#root, configured), relative = path.relative(this.#root, candidate);
        const invalidComponent = relative.split(path.sep).some((part) => /[. ]$/u.test(part) || /^(?:con|prn|aux|nul|com[1-9]|lpt[1-9])(?:\.|$)/u.test(asciiLower(part)));
        if (!contains(this.#root, candidate) || /[:*?"<>|]/u.test(relative) || [...relative].some((letter) => letter.charCodeAt(0) < 32) || invalidComponent || (process.platform !== 'win32' && relative.includes('\\'))) throw new Error('편집 파일 경로가 작업 루트 밖이거나 허용하지 않은 이름입니다.');
        const actual = actualPath(candidate, this.#io);
        if (identity(actual) !== identity(candidate)) throw new Error('편집 파일의 링크/실제 경로가 다릅니다.');
        for (const protectedRoot of this.#protected) { // 루트 생성 뒤 원본을 향하도록 경로가 바뀌어도 다시 거부한다.
            if (contains(protectedRoot, actual)) throw new Error('편집 파일이 보호 루트 안에 있습니다.');
        }
        return actual;
    }
    // 부재만 null이다. 디렉터리·링크·권한·과대 파일을 정상 부재로 처리하지 않는다.
    #status(configured) {
        const file = this.resolvePath(configured); let status;
        try { status = this.#io.lstatSync(file); } catch (error) { if (error.code === 'ENOENT') return null; throw error; }
        if (!status.isFile() || status.isSymbolicLink() || status.size > MAX_EDITOR_FILE_BYTES) throw new Error('편집 파일 종류 또는 크기가 올바르지 않습니다.');
        return status;
    }
    // 일반 읽기는 새 바이트 소유자를 돌려주고 기존 파일을 변경하지 않는다.
    read(configured) { if (!this.#status(configured)) return null; return this.#io.readFileSync(this.resolvePath(configured)); }
    // 현재 실제 파일의 존재만 조회하며 링크·잘못된 종류 오류는 전파한다.
    exists(configured) { return this.#status(configured) !== null; }
    // 원문 fopen rb 존재 조회다. 자기 fd를 즉시 닫고 파일 부재/읽기 권한 실패만0으로 돌려준다.
    existsReadable(configured) {
        const file = this.resolvePath(configured); let descriptor;
        try { if (!this.#status(configured)) return 0; descriptor = this.#io.openSync(file, 'r'); return 5; }
        catch (error) { if (['ENOENT', 'EACCES', 'EPERM'].includes(error.code)) return 0; throw error; }
        finally { if (descriptor !== undefined) this.#io.closeSync(descriptor); }
    }
    // 원문 TryRead의 파일 부재/권한 실패만 null이며 보호 경로/손상/다른 장치 오류는 숨기지 않는다.
    tryRead(configured) { try { return this.read(configured); } catch (error) { if (['ENOENT', 'EACCES', 'EPERM'].includes(error.code)) return null; throw error; } }
    // OS 권한 비트를 조회한다. 읽기 전용 설치 정책은 실제 파일 속성과 별개다.
    readOnly(configured) { const status = this.#status(configured); if (!status) throw new Error('편집 파일이 없습니다.'); return this.#readOnly || (status.mode & 0o200) === 0; }
    // 쓰기 루트 안 필요한 폴더만 만들고 생성 직후 같은 경계를 다시 검사한다.
    ensureDirectory(configured = '.') { this.#writable(); const directory = this.resolvePath(configured); this.#io.mkdirSync(directory, { recursive: true }); return this.resolvePath(configured); }
    // 마지막 요소의 *·?만 처리하고 파일명을 OS 열거 순서 그대로 돌려준다. 50개 상한을 두지 않는다.
    enumerate(pattern = '*.fort') {
        if (typeof pattern !== 'string' || !pattern || pattern.includes('\0')) throw new TypeError('편집 목록 패턴이 올바르지 않습니다.');
        const parent = path.dirname(pattern), leaf = path.basename(pattern);
        if (/[*?]/u.test(parent)) throw new Error('편집 폴더 와일드카드는 허용하지 않습니다.');
        const directory = this.resolvePath(parent); let entries;
        try { entries = this.#io.readdirSync(directory, { withFileTypes: true }); } catch (error) { if (error.code === 'ENOENT') return []; throw error; }
        const expression = new RegExp('^' + asciiLower(leaf).replace(/[.+^${}()|[\]\\]/gu, '\\$&').replace(/\*/gu, '.*').replace(/\?/gu, '.') + '$');
        const result = [];
        for (const entry of entries) { // 일치한 각 항목도 접근 시점의 링크/파일 경계를 검사한다.
            if (!expression.test(asciiLower(entry.name))) continue;
            const name = path.join(parent, entry.name); this.resolvePath(name);
            if (entry.isSymbolicLink()) throw new Error('편집 목록의 링크는 허용하지 않습니다.');
            if (entry.isFile()) result.push(name);
        }
        return result;
    }
    // 최초 작업본만 배타 생성한다. 이미 있는 사용자의 내용/속성은 덮지 않는다.
    prepare(configured, bytes) {
        this.#writable(); validateBytes(bytes); if (this.exists(configured)) return this.resolvePath(configured);
        this.ensureDirectory(path.dirname(configured)); const file = this.resolvePath(configured); let descriptor, created = false, complete = false;
        try {
            descriptor = this.#io.openSync(file, 'wx'); created = true; this.#io.writeFileSync(descriptor, bytes); this.#io.fsyncSync(descriptor);
            const closing = descriptor; descriptor = undefined; this.#io.closeSync(closing); complete = true;
            return this.resolvePath(configured);
        } catch (error) {
            if (error.code === 'EEXIST' && this.exists(configured)) return this.resolvePath(configured);
            throw error;
        } finally {
            try { if (descriptor !== undefined) this.#io.closeSync(descriptor); }
            finally { if (created && !complete) this.#io.unlinkSync(this.resolvePath(configured)); }
        }
    }
    // 명시된 다른 파일 장치의 원문/권한을 배타 복사한다. 원본에는 쓰기 요청을 보내지 않고 기존 작업본을 보존한다.
    copyMissing(source, sourceName, configured = sourceName) {
        this.#writable(); if (!(source instanceof EditorFiles)) throw new TypeError('편집 원본 파일 장치가 필요합니다.');
        if (this.exists(configured)) return this.resolvePath(configured);
        if (!source.#status(sourceName)) throw new Error('복사할 편집 원본 파일이 없습니다.');
        this.ensureDirectory(path.dirname(configured));
        try { this.#io.copyFileSync(source.resolvePath(sourceName), this.resolvePath(configured), fs.constants.COPYFILE_EXCL); }
        catch (error) { if (error.code !== 'EEXIST' || !this.exists(configured)) throw error; }
        return this.resolvePath(configured);
    }
    // 같은 폴더의 고유 임시 파일을 flush/닫기 뒤 교체한다. 실패하면 기존 대상은 보존한다.
    writeAtomic(configured, bytes) {
        this.#writable(); validateBytes(bytes); this.#status(configured); this.ensureDirectory(path.dirname(configured));
        const file = this.resolvePath(configured), temporary = path.join(path.dirname(file), '.netstorm-map-' + randomUUID() + '.tmp'); let descriptor, pending = false;
        try {
            descriptor = this.#io.openSync(this.resolvePath(temporary), 'wx'); pending = true; this.#io.writeFileSync(descriptor, bytes); this.#io.fsyncSync(descriptor);
            const closing = descriptor; descriptor = undefined; this.#io.closeSync(closing);
            this.resolvePath(configured); this.#io.renameSync(this.resolvePath(temporary), file); pending = false;
        } finally {
            try { if (descriptor !== undefined) this.#io.closeSync(descriptor); }
            finally { if (pending) this.#io.unlinkSync(this.resolvePath(temporary)); }
        }
    }
    // 원문 chmod0x180의 파일 쓰기 허용 요청이다. 보호 경계는 먼저 검사하고 OS 실패 반환은 쓰기를 막지 않는다.
    makeWritable(configured, mode) {
        this.#writable(); if (mode !== 0x180) throw new TypeError('편집 파일 장치의 미지원 원본 권한 모드');
        const file = this.resolvePath(configured); this.#status(configured);
        try { const current = this.#io.statSync(file).mode; this.#io.chmodSync(file, process.platform === 'win32' ? 0o600 : (current & 0o7777) | 0o600); }
        catch (error) { if (!error.code) throw error; } // CRT chmod 실패처럼 파일 쓰기 장치가 뒤에서 실제 결과를 판정한다.
    }
    // 제한된 Template 저장 부모의 권한/쓰기 callback이다. 임의 파일 장치는 노출하지 않는다.
    writer() { return { permissions: (name, mode) => this.makeWritable(name, mode), write: (name, bytes) => this.writeTemplate(name, bytes) }; }
    // 원문 Template r+b 저장처럼 앞부분만 바꾸고 기존 tail을 보존한다. 신규 파일은 요청한 이미지와 같다.
    writeTemplate(configured, bytes) {
        this.#writable(); validateBytes(bytes); const previous = this.read(configured), image = Buffer.alloc(Math.max(previous?.length ?? 0, bytes.length));
        if (previous) image.set(previous); image.set(bytes); this.writeAtomic(configured, image);
    }
    // 자기 작업본의 일반 파일만 삭제한다. 부재는 false이며 원본/폴더/링크는 삭제할 수 없다.
    remove(configured) { this.#writable(); if (!this.#status(configured)) return false; this.#io.unlinkSync(this.resolvePath(configured)); return true; }
}

module.exports = { EditorFiles, MAX_EDITOR_FILE_BYTES };
