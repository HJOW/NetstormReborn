// 웹 판의 커스텀 맵 파일을 메모리에만 두는 동기 파일 장치다. 편집 모듈이 기대하는 파일 묶음(elecpj createEditorFiles와 같은 모양)을 준다.
// 사용: const maps = new MemoryMapFiles(); maps.put('d/MYMAP.nsmap', bytes); new NetstormEditorMaps(app, maps.files()). clear()로 모두 비운다.
// 탭을 닫으면 사라진다. 브라우저 저장소나 네트워크를 쓰지 않는다. 이름은 Windows 판처럼 대소문자를 구별하지 않고, 처음 쓴 표기를 남긴다. (2027-01-01 WB04-E3090, WB-CMAP-3)

const ROOT = '/netstorm-maps'; // 메모리 안의 가상 폴더다. 실제 경로가 아니며 편집 모듈이 절대 경로인지 가릴 때만 쓴다.
const MAXIMUM_BYTES = 16 * 1024 * 1024; // 한 파일의 최대 크기다. elecpj 파일 장치와 같다.

// ASCII 대문자만 접는다. 한글 같은 다른 글자는 바꾸지 않는다.
function fold(path) { return path.replace(/[A-Z]/gu, (letter) => letter.toLowerCase()); }

// 메모리 안의 맵 파일을 소유한다. 바이트는 넣고 꺼낼 때마다 복사해 밖에서 고쳐도 내용이 바뀌지 않는다.
export class MemoryMapFiles {
    // 접은 경로로 찾는 파일이다. 값은 { path, bytes }다.
    #files = new Map();

    // 설정 경로를 가상 폴더의 절대 경로로 바꾼다. 이미 절대 경로면 그대로 정리한다. 원본 설정의 `\D\이름.fort`처럼 구분자로 시작하면 게임 폴더 기준이다.
    // 폴더 밖이나 파일 이름에 쓸 수 없는 글자는 거부한다.
    resolve(path) {
        if (typeof path !== 'string' || !path || path.includes('\0')) throw new TypeError('맵 파일 경로가 올바르지 않습니다.');
        let name = path.replaceAll('\\', '/'); if (name === ROOT) return ROOT; name = (name.startsWith(ROOT + '/') ? name.slice(ROOT.length) : name).replace(/^\/+/u, '');
        const parts = name.split('/').filter((part) => part !== '.' && part !== '');
        if (parts.some((part) => part === '..' || /[:*?"<>|]/u.test(part) || /[. ]$/u.test(part)) || [...name].some((letter) => letter.charCodeAt(0) < 32)) throw new Error('맵 파일 경로가 폴더 밖이거나 쓸 수 없는 이름입니다: ' + path);
        return parts.length ? ROOT + '/' + parts.join('/') : ROOT;
    }
    // 파일의 바이트 사본이다. 없으면 null이다.
    read(path) { const file = this.#files.get(fold(this.resolve(path))); return file ? Uint8Array.from(file.bytes) : null; }
    // 파일 전체를 바꾼다. 있던 파일이면 처음 표기한 이름을 남긴다.
    put(path, bytes) {
        if (!(bytes instanceof Uint8Array) || bytes.length > MAXIMUM_BYTES) throw new TypeError('맵 파일 내용의 종류 또는 크기가 올바르지 않습니다.');
        const name = this.resolve(path), key = fold(name); if (name === ROOT) throw new Error('맵 파일 이름이 없습니다.');
        this.#files.set(key, { path: this.#files.get(key)?.path ?? name, bytes: Uint8Array.from(bytes) });
    }
    // 파일을 지운다. 지웠으면 참이고 없었으면 거짓이다.
    remove(path) { return this.#files.delete(fold(this.resolve(path))); }
    // 모든 파일을 지운다. 새 맵을 만들거나 다른 맵을 불러오기 전에 쓴다.
    clear() { this.#files.clear(); }
    // 지금 있는 파일의 경로다. 넣은 순서다.
    paths() { return [...this.#files.values()].map((file) => file.path); }

    // 원본 Template의 r+b 저장처럼 앞부분만 바꾸고 기존 뒷부분을 남긴다.
    #writeTemplate(path, bytes) { const old = this.read(path), image = new Uint8Array(Math.max(old?.length ?? 0, bytes.length)); if (old) image.set(old); image.set(bytes); this.put(path, image); }

    // 편집 모듈에 넘길 파일 묶음이다. 게임 폴더의 원래 맵이 없으므로 source와 peek도 이 메모리만 본다.
    files() {
        const resolve = (path) => this.resolve(path), read = (path) => this.read(path), exists = (path) => this.#files.has(fold(this.resolve(path)));
        const work = Object.freeze({ root: ROOT, resolvePath: resolve, ensureDirectory: resolve, read, tryRead: read, exists, existsReadable: (path) => exists(path) ? 5 : 0, // 5는 원본 fopen(rb) 조회의 있음이다.
            readOnly: (path) => { if (!exists(path)) throw new Error('편집 파일이 없습니다.'); return false; }, // 문구는 elecpj 장치와 같다. 편집 모듈이 이 문구로 부재를 가린다.
            prepare: (path, bytes) => { if (!exists(path)) this.put(path, bytes); return resolve(path); }, remove: (path) => this.remove(path),
            writer: () => ({ permissions: (path) => { resolve(path); }, write: (path, bytes) => this.#writeTemplate(path, bytes) }), writeAtomic: (path, bytes) => this.put(path, bytes) });
        return Object.freeze({ work, source: Object.freeze({ tryRead: read }), resolve, prepare: resolve, deleted: () => false, peek: read });
    }
}

// 다시 접속할 전투의 저장 파일이 없는 웹의 저장 상태 장치다. 편집기의 시작 검사와 삭제가 「파일 없음」으로 끝난다.
export const ABSENT_SAVED_STATE = Object.freeze({ path: () => ROOT + '/!state.dat', exists: () => 0, remove: () => -1, open: () => { throw new Error('웹 판에는 전투 저장 상태가 없습니다.'); } });
