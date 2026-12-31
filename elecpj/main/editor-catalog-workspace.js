// 설치 loose 입력을 최초 이관한 뒤 사용자 작업본만 읽는 편집 workspace다. 삭제된 원본을 되살리지 않는다.
// 사용: new EditorCatalogWorkspace({sourceRoot,workRoot,metadataRoot,archiveOnly}). 앱 수명 끝에 dispose()로 자기 lease를 반납한다.
'use strict';
// 파일/경로·lease 토큰과 이미 검증한 보호 파일 장치를 메인에서만 사용한다.
const fs = require('node:fs');
const path = require('node:path');
const { randomUUID } = require('node:crypto');
const { EditorFiles } = require('./editor-files.js');
// C++의 별도 source identity 장부를 덮지 않도록 Electron 전용 이름을 쓴다. fort/시나리오 바이트는 공통이다.
const EDITOR_LEDGER = 'electron-catalog-v1.json';
const EDITOR_LEASE = 'electron-catalog.lock';
// 같은 사용자 폴더를 쓰는 cpppj·dotnetpj의 이관 장부와 그 8바이트 서명이다. 처음 열 때 읽기만 한다. (2026-12-25 E3022)
const NATIVE_LEDGER = 'catalog-v1.dat', NATIVE_MAGIC = Buffer.from([0x4e, 0x53, 0x45, 0x46, 0x4f, 0x52, 0x54, 1]);
// 원본 이관의 복사 전/완료 상태다. 완료 뒤 부재는 삭제 표식으로 유지한다.
const PENDING = 1, COMPLETED = 2;

// 원본의 ASCII 이름 비교만 접고 플랫폼 구분자를 장부의 /로 통일한다.
function fold(value) { return value.replaceAll('\\', '/').replace(/[A-Z]/gu, (letter) => letter.toLowerCase()); }
// 경로의 같은 접두 문자열을 가진 형제 폴더는 내부가 아니다.
function inside(root, candidate) { const relative = path.relative(root, candidate); return relative === '' || (relative !== '..' && !relative.startsWith('..' + path.sep) && !path.isAbsolute(relative)); }
// 다른 프로세스에 신호를 보내지 않는 생존 조회다. 권한 거부는 살아 있는 소유자로 보수적으로 다룬다.
function processAlive(pid) { try { process.kill(pid, 0); return true; } catch (error) { return error.code !== 'ESRCH'; } }
// 장부는 UTF-8 손상을 정상 대체 문자로 숨기지 않는다.
function json(bytes) { return JSON.parse(new TextDecoder('utf-8', { fatal: true }).decode(bytes)); }
// cpppj 장부에서 이관을 마친 이름만 꺼낸다. 형식은 서명, 길이 붙은 UTF-8 경로 둘, 항목 수, (이름, 상태) 반복이며 모든 정수는 LE uint32다. 형식이 어긋나면 예외다.
// 사용: nativeCompleted(bytes) -> ['d/alerted.fort', ...]. (2026-12-25 E3022)
function nativeCompleted(bytes) {
    if (bytes.length < NATIVE_MAGIC.length || !bytes.subarray(0, NATIVE_MAGIC.length).equals(NATIVE_MAGIC)) throw new Error('cpppj 편집 이관 장부 서명 오류');
    let offset = NATIVE_MAGIC.length; const decoder = new TextDecoder('utf-8', { fatal: true }), names = [];
    const word = () => { const value = bytes.readUInt32LE(offset); offset += 4; return value; };
    const text = () => { const size = word(); if (size > bytes.length - offset) throw new RangeError('cpppj 편집 이관 장부 문자열 범위 오류'); const value = decoder.decode(bytes.subarray(offset, offset + size)); offset += size; return value; };
    text(); text(); // 설치·작업 폴더 경로는 진단용이라 쓰지 않는다.
    for (let left = word(); left > 0; left--) { const name = text(); if (word() === COMPLETED) names.push(name); } // 복사 도중(Pending)인 이름은 이어받지 않는다.
    if (offset !== bytes.length) throw new Error('cpppj 편집 이관 장부 끝 범위 오류');
    return names;
}
// 저장된 루트가 정규화된 절대 경로인지 확인한다. 이전 OS의 경로도 이동 대상이 될 수 있다.
function validIdentity(value) {
    if (typeof value !== 'string' || !value || value.includes('\0') || value !== fold(value)) return false;
    return [path.posix, path.win32].some((format) => format.isAbsolute(value) && fold(format.normalize(value)) === value);
}

// source/work/metadata를 서로 다른 실제 namespace로 고정하고 한 owner의 장부를 유지한다.
class EditorCatalogWorkspace {
    // 실제 파일 장치와 archive-only 읽기 제공자, lease 생존 조회 장치다.
    #source; #files; #metadata; #archive; #io; #alive;
    // 현재 장부·복사 배치·명시 실패/반납과 자기 lease 소유 토큰이다.
    #entries = new Map(); #loaded = false; #poisoned = false; #closed = false; #depth = 0; #dirty = false; #token = null;
    // 생성은 경로만 검사한다. 첫 실제 읽기/이관 전에는 디렉터리·lease·장부를 만들지 않는다.
    constructor({ sourceRoot, workRoot, metadataRoot = workRoot + '-state', protectedRoots = [], archiveOnly = null, io = fs, isAlive = processAlive }) {
        if (archiveOnly !== null && typeof archiveOnly !== 'function' || typeof isAlive !== 'function') throw new TypeError('편집 이관의 archive/lease 장치가 올바르지 않습니다.');
        this.#source = new EditorFiles(sourceRoot, { readOnly: true, io }); this.#files = new EditorFiles(workRoot, { protectedRoots: [sourceRoot, ...protectedRoots], io });
        this.#metadata = new EditorFiles(metadataRoot, { protectedRoots: [sourceRoot, workRoot, ...protectedRoots], io }); this.#archive = archiveOnly; this.#io = io; this.#alive = isAlive;
    }
    // Native 저장/삭제 소유자가 같은 작업 장치를 빌린다. IPC에는 이 객체를 노출하지 않는다.
    get files() { return this.#files; }
    // 고정 metadata 위치는 진단/검사에서만 사용한다.
    get metadataRoot() { return this.#metadata.root; }
    // 상대 또는 명시 source/work 내부 절대 경로를 전체 물리 키로 바꾼다. 첫 점/파일명으로 축약하지 않는다.
    #key(configured, pattern = false) {
        if (typeof configured !== 'string' || !configured || configured.includes('\0')) throw new TypeError('편집 이관 경로가 올바르지 않습니다.');
        // 원본 FileSpec의 단일 선행 역슬래시는 게임 root다. 드라이브/UNC·POSIX 실제 절대 경로와 구별한다.
        const gameRelative = configured.startsWith('\\') && !configured.startsWith('\\\\'), selected = gameRelative ? configured.replaceAll('\\', '/').replace(/^\/+/u, '') : configured; // 새 파일에 사용자가 쓴 대소문자가 남게 접지 않는다. 같은 이름의 비교는 장부와 #physical이 맡는다. (2026-12-31 EL-NSMAP-2)
       
        const input = selected.replaceAll('\\', path.sep).replaceAll('/', path.sep); let relative = input;
        if (path.isAbsolute(input)) {
            if (inside(this.#files.root, input)) relative = path.relative(this.#files.root, input);
            else if (inside(this.#source.root, input)) relative = path.relative(this.#source.root, input);
            else throw new Error('편집 이관 경로가 source/work 밖에 있습니다.');
        }
        const candidate = path.resolve(this.#files.root, relative), key = path.relative(this.#files.root, candidate);
        if (!inside(this.#files.root, candidate) || !key) throw new Error('편집 이관 경로가 작업 루트 밖이거나 파일명이 없습니다.');
        if (pattern) { if (/[*?]/u.test(path.dirname(key))) throw new Error('편집 이관 폴더 패턴 범위'); this.#files.resolvePath(path.dirname(key)); }
        else this.#files.resolvePath(key);
        return key.split(path.sep).join('/');
    }
    // Linux/macOS에서도 원본 ASCII 대소문자 별칭을 현재 실제 파일에 대응시킨다. 중복 별칭은 임의 선택하지 않는다.
    #physical(files, key) {
        if (process.platform === 'win32') return path.relative(files.root, files.resolvePath(key.split('/').join(path.sep))) || '.'; // Windows native 실제 표기로 대응해 파일마다 폴더 전체를 다시 열거하지 않는다.
        let current = '.';
        for (const part of key.split('/')) { // 각 부모와 선택한 항목을 파일 장치의 링크 검사에 다시 통과시킨다.
            let names;
            try { names = this.#io.readdirSync(files.resolvePath(current)); } catch (error) { if (error.code !== 'ENOENT') throw error; names = []; }
            const matches = names.filter((name) => fold(name) === fold(part)); if (matches.length > 1) throw new Error('편집 파일의 대소문자 별칭이 중복됩니다.');
            current = path.join(current, matches[0] ?? part); files.resolvePath(current);
        }
        return current;
    }
    // 고유 lease 파일은 Node owner끼리 배타 생성한다. 종료된 PID의 동일한 낡은 lease만 회수한다.
    #acquire() {
        if (this.#token) return; this.#metadata.ensureDirectory(); const lease = this.#metadata.resolvePath(EDITOR_LEASE);
        for (let attempt = 0; attempt < 2; attempt++) { // 낡은 lease 한 번 회수 뒤 배타 생성을 다시 시도한다.
            let descriptor, created = false;
            try {
                descriptor = this.#io.openSync(lease, 'wx', 0o600); created = true; const token = randomUUID();
                this.#io.writeFileSync(descriptor, JSON.stringify({ pid: process.pid, token })); this.#io.fsyncSync(descriptor); this.#io.closeSync(descriptor); descriptor = undefined; this.#token = token; return;
            } catch (error) {
                if (created || error.code !== 'EEXIST') throw error;
                const before = this.#metadata.read(EDITOR_LEASE), owner = before && json(before);
                if (!owner || !Number.isInteger(owner.pid) || owner.pid <= 0 || typeof owner.token !== 'string') throw new Error('편집 이관 lease가 손상되었습니다.', { cause: error });
                if (this.#alive(owner.pid)) throw new Error('편집 이관 장부가 다른 owner에서 사용 중입니다.', { cause: error });
                if (!before.equals(this.#metadata.read(EDITOR_LEASE))) throw new Error('편집 이관 lease 소유자가 바뀌었습니다.', { cause: error });
                this.#metadata.remove(EDITOR_LEASE);
            } finally {
                if (descriptor !== undefined) { try { this.#io.closeSync(descriptor); } finally { if (created) this.#metadata.remove(EDITOR_LEASE); } }
            }
        }
        throw new Error('편집 이관 lease 획득에 실패했습니다.');
    }
    // 전체 장부 서명/identity/키/단계를 검사한 뒤에만 현재 상태로 채택한다.
    #load() {
        if (this.#closed) throw new Error('반납한 편집 이관 owner입니다.'); if (this.#poisoned) throw new Error('편집 이관 장부 갱신 실패 owner의 재사용 금지'); if (this.#loaded) return;
        this.#acquire(); const bytes = this.#metadata.read(EDITOR_LEDGER);
        if (bytes === null) { this.#entries = this.#adoptNative(); this.#loaded = true; return; }
        try {
            const record = json(bytes), next = new Map();
            if (!record || record.version !== 1 || !validIdentity(record.source) || !validIdentity(record.work) || !Array.isArray(record.entries)) throw new Error('편집 이관 장부 버전/root identity 손상');
            for (const entry of record.entries) { // 모든 항목을 검증하기 전에는 부분 장부를 공개하지 않는다.
                if (!Array.isArray(entry) || entry.length !== 2 || typeof entry[0] !== 'string' || ![PENDING, COMPLETED].includes(entry[1]) || fold(this.#key(entry[0])) !== entry[0] || next.has(entry[0])) throw new Error('편집 이관 장부 항목 손상');
                next.set(entry[0], entry[1]);
            }
            // 전체 검증 후에만 현재 위치를 원자적으로 게시한다. 실패하면 기존 장부와 owner 거부 상태를 유지한다.
            if (record.source !== fold(this.#source.root) || record.work !== fold(this.#files.root)) this.#persist(next);
            else { this.#entries = next; this.#loaded = true; }
        } catch (error) { this.#poisoned = true; throw error; }
    }
    // 이 판본을 처음 켠 사용자 폴더면 cpppj·dotnetpj에서 이미 이관한 이름을 이어받는다. 거기서 지운 맵이 되살아나지 않게 한다. 남의 장부는 고치지 않으며, 읽을 수 없으면 없는 것으로 보고 새로 이관한다. (2026-12-25 E3022)
    #adoptNative() {
        try {
            const bytes = this.#metadata.read(NATIVE_LEDGER), names = bytes === null ? [] : nativeCompleted(bytes);
            return new Map(names.filter((name) => fold(this.#key(name)) === name).map((name) => [name, COMPLETED]));
        } catch (error) { console.warn('cpppj 편집 이관 장부를 읽지 못해 새로 이관합니다.', error); return new Map(); }
    }
    // durable 게시 실패 owner는 중간 메모리로 계속 성공할 수 없다. 기존 장부는 파일 장치가 보존한다.
    #persist(next) {
        const record = { version: 1, source: fold(this.#source.root), work: fold(this.#files.root), entries: [...next].sort(([left], [right]) => left < right ? -1 : left > right ? 1 : 0) };
        this.#loaded = false; this.#poisoned = true; this.#metadata.writeAtomic(EDITOR_LEDGER, Buffer.from(JSON.stringify(record), 'utf8'));
        this.#entries = next; this.#loaded = true; this.#poisoned = false;
    }
    // 목록 배치는 한 번 durable 게시하고 명시 단일 복사는 전후 상태를 즉시 게시한다.
    #state(key, stage) {
        const folded = fold(key); if (this.#depth) { this.#entries.set(folded, stage); this.#dirty = true; return; }
        const next = new Map(this.#entries); next.set(folded, stage); this.#persist(next);
    }
    // 완료된 missing은 삭제이며 원본/아카이브를 조회하지 않는다. Pending missing은 명시 오류다.
    #import(key, archive = null) {
        this.#load(); const target = this.#physical(this.#files, key), stage = this.#entries.get(fold(key)), exists = this.#files.exists(target);
        if (stage !== undefined) { if (stage === COMPLETED) return false; if (!exists) throw new Error('편집 이관 중단 Pending 항목의 작업본이 없습니다: ' + key); this.#state(key, COMPLETED); return false; }
        if (exists) { this.#state(key, COMPLETED); return false; }
        const source = this.#physical(this.#source, key), present = this.#source.exists(source); if (!present && archive === null) return false;
        this.#state(key, PENDING);
        if (present) this.#files.copyMissing(this.#source, source, target); else this.#files.prepare(target, archive);
        this.#state(key, COMPLETED);
        return true;
    }
    // 현재 source 패턴을 원래 OS 순서로 열거한다. 진행률과 동기 목록은 같은 경로 규칙을 사용한다.
    #sourceNames(pattern) { return this.#source.enumerate(path.join(this.#physical(this.#source, path.dirname(pattern).split(path.sep).join('/')), path.basename(pattern))); }
    // 장부의 완료 삭제는 복구하지 않는다. 잠금/손상 검증만 수행하며 복사나 장부 등록은 하지 않는다.
    needsImport(configuredPattern) {
        const pattern = this.#key(configuredPattern, true); this.#load();
        return this.#sourceNames(pattern).some((name) => this.#entries.get(fold(name)) !== COMPLETED);
    }
    // 정상 완료/예외/생성기 return 모두 같은 배치를 반납한다. 복사 원인이 먼저면 게시 오류로 덮지 않고 최초 오류를 전파한다.
    #finishImport(failure) {
        this.#depth--;
        if (!this.#depth && this.#dirty) { try { this.#persist(new Map(this.#entries)); this.#dirty = false; } catch (error) { failure ??= error; } }
        if (failure) throw failure;
    }
    // 같은 OS snapshot을 같은 순서로 이관하고 실제 복사 4개마다 양보한다. return()/실패도 기존 배치 장부를 한 번 게시한다.
    *importSteps(configuredPattern, progress = true) {
        const pattern = this.#key(configuredPattern, true); this.#load();
        const names = this.#sourceNames(pattern); let total = 0, completed = 0, failure = null;
        if (progress) {
            // 기존 작업본·Pending·완료·디렉터리는 복사 분모에서 제외한다. 사전 조회 오류는 원래 이관 순서에서 다시 발생시킨다.
            for (const name of names) {
                try {
                    const key = name.split(path.sep).join('/');
                    if (this.#entries.has(fold(key)) || this.#files.exists(this.#physical(this.#files, key))) continue;
                    const file = this.#source.resolvePath(this.#physical(this.#source, key));
                    if (this.#io.statSync(file).isFile()) total++;
                } catch { /* 권한/경로 실패가 앞선 항목의 부분 이관을 없애지 않는다. */ }
            }
        }
        this.#depth++;
        try {
            // 표시 대기 동안에도 같은 배치/장부를 유지하며 다음 호출은 중단한 OS 위치에서 이어진다.
            for (const name of names) {
                if (this.#import(name.split(path.sep).join('/'))) {
                    completed++;
                    if (progress && (completed % 4 === 0 || completed === total)) yield { completed, total };
                }
            }
        } catch (error) { failure = error; }
        finally { this.#finishImport(failure); }
    }
    // 동기 소비자는 양보 지점 없이 같은 배치를 완료하고 합성 append 대신 실제 work OS 순서를 반환한다.
    enumerate(configuredPattern) {
        const pattern = this.#key(configuredPattern, true);
        // 기존 목록 경로는 진행률 사전 조회를 추가하지 않는다.
        for (const progress of this.importSteps(configuredPattern, false)) { void progress; }
        return this.#files.enumerate(path.join(this.#physical(this.#files, path.dirname(pattern).split(path.sep).join('/')), path.basename(pattern)));
    }
    // 직접 편집 진입은 archive-only 자료도 명시 작업본으로 설치한다. 완료 삭제에는 archive를 조회하지 않는다.
    prepare(configured) {
        const key = this.#key(configured); this.#import(key);
        if (this.#entries.has(fold(key)) || this.#files.exists(this.#physical(this.#files, key))) return this.resolve(key);
        const archive = this.#archive?.(key) ?? null; if (archive !== null) this.#import(key, archive); return this.resolve(key);
    }
    // 일반 읽기는 미이관 archive-only를 가상으로 읽되 loose 목록/장부에는 등록하지 않는다.
    read(configured) {
        const key = this.#key(configured); this.#import(key); const bytes = this.#files.read(this.#physical(this.#files, key));
        if (this.#entries.has(fold(key)) || bytes !== null) return bytes;
        return this.#archive?.(key) ?? null;
    }
    // read와 달리 게임 폴더의 파일을 사용자 폴더로 옮기지 않고 사용자 폴더, 게임 폴더, 아카이브 순서로 읽기만 한다. 사용자가 지운 이름은 되살리지 않는다.
    // 사용: 열기만 한 맵이 파일을 만들지 않게 할 때 쓴다. cpppj EditorCatalogWorkspace::Peek와 같다. (2026-12-31 EL-NSMAP-2)
    peek(configured) {
        const key = this.#key(configured); this.#load(); const bytes = this.#files.read(this.#physical(this.#files, key)); if (bytes !== null) return bytes;
        if (this.#entries.get(fold(key)) === COMPLETED) return null; return this.#source.read(this.#physical(this.#source, key)) ?? this.#archive?.(key) ?? null;
    }
    // 경로 해석은 이관/장부 생성을 하지 않으며 원본 source 절대 경로도 사용자 작업 위치로 대응한다.
    resolve(configured) { const key = this.#key(configured); return this.#files.resolvePath(this.#physical(this.#files, key)); }
    // 시나리오 자동 생성도 사용자가 지운 완료 파일을 원본으로 부활시키지 않게 한다.
    deleted(configured) { const key = this.#key(configured); this.#load(); return this.#entries.get(fold(key)) === COMPLETED && !this.#files.exists(this.#physical(this.#files, key)); }
    // 자기 토큰의 lease만 지운다. 장부·작업본·원본 파일은 반납 시 보존한다.
    dispose() {
        if (this.#closed) return; this.#closed = true;
        if (this.#token) { const bytes = this.#metadata.read(EDITOR_LEASE); if (bytes && json(bytes).token === this.#token) this.#metadata.remove(EDITOR_LEASE); this.#token = null; }
    }
}

module.exports = { EditorCatalogWorkspace, EDITOR_LEDGER, EDITOR_LEASE };
