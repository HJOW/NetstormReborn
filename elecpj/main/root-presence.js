// 내장 Root의 실제 worker 존재를 같은 사용자 루트의 로컬 IPC로 조회한다. TCP 포트나 PID의 존재를 서버로 간주하지 않는다.
'use strict';
const fs = require('node:fs'); // 고정 Presence 디렉터리와 자기 등록 파일만 다룬다.
const path = require('node:path'); // 외부 입력 없이 사용자 루트 아래 IPC 이름을 만든다.
const net = require('node:net'); // Windows named pipe 또는 Unix domain socket만 사용한다.
const { randomBytes, createHash } = require('node:crypto'); // 충돌 없는 이름과 사용자 루트별 pipe 범위를 만든다.

// 고정 요청/응답은 경로·명령·Node 객체를 전달하지 않는다.
const REQUEST = 'NETSTORM_ROOT_PRESENT_V1\n';
// IPC의 무응답을 부재로 바꾸지 않도록 양쪽 연결을 제한한다.
const TIMEOUT = 5000;

// 기존 디렉터리의 링크 이탈도 확인한다. 조회만 할 때에는 파일을 만들지 않는다.
function directory(userRoot, create) {
    if (typeof userRoot !== 'string' || !path.isAbsolute(userRoot)) throw new TypeError('Root 존재 조회의 절대 사용자 루트가 필요합니다.');
    const base = path.resolve(userRoot), result = path.join(base, 'Server', 'Presence'); // 모든 자동 생성물은 사용자 데이터 아래에 둔다.
    if (create) fs.mkdirSync(base, { recursive: true });
    try {
        const realBase = fs.realpathSync(base); // 이동한 사용자 폴더 자체는 허용하되 그 아래의 이탈은 거부한다.
        // 부모부터 확인해 이탈한 Server 링크를 통해 Presence를 생성하지 않는다.
        for (const current of [path.join(base, 'Server'), result]) {
            if (create) { try { fs.mkdirSync(current, { mode: 0o700 }); } catch (error) { if (error.code !== 'EEXIST') throw error; } }
            const relative = path.relative(realBase, fs.realpathSync(current)); // 같은 사용자 루트의 실물 경로만 허용한다.
            if (relative.startsWith('..') || path.isAbsolute(relative)) throw new Error('Root 존재 IPC가 사용자 루트를 벗어났습니다.');
            if (!fs.statSync(current).isDirectory()) throw new Error('Root 존재 IPC 디렉터리가 아닙니다.');
        }
        return fs.realpathSync(result); // 같은 실제 사용자 폴더의 junction/별칭도 같은 pipe 이름을 사용한다.
    } catch (error) { if (!create && error.code === 'ENOENT') return null; throw error; }
}

// 파일 목록의 고정 128비트 이름만 endpoint로 바꾼다. 임의 파일 내용이나 renderer 주소를 사용하지 않는다.
function endpoint(root, name) {
    if (!/^[0-9a-f]{32}$/u.test(name)) throw new TypeError('Root 존재 IPC 이름이 올바르지 않습니다.');
    if (process.platform === 'win32') return '\\\\.\\pipe\\netstorm-root-' + createHash('sha256').update(root.toLowerCase()).digest('hex').slice(0, 20) + '-' + name;
    const result = path.join(root, name); // Unix는 socket 자체가 등록 항목이다.
    if (Buffer.byteLength(result) > 103) throw new RangeError('사용자 Root 존재 IPC의 Unix 경로가 너무 깁니다.');
    return result;
}

// 사용: open() 후 실제 worker 소유 여부를 active에서 제공하고, worker exit 뒤 close()한다.
class RootPresence {
    #userRoot; #active; #onError; // 실제 서비스 수명과 오류 기록 장치를 빌린다.
    #server = null; #file = null; #identity = null; #clients = new Set(); #closing = null; #listening = null; #directory = null; // 자기 endpoint와 진행 연결만 반납한다.
    // 사용자 루트, 서버 동작 여부 조회 함수, 오류 기록 함수를 보관한다.
    constructor(userRoot, active, onError = () => {}) { if (typeof active !== 'function') throw new TypeError('실제 Root worker 조회 장치가 필요합니다.'); this.#userRoot = userRoot; this.#active = active; this.#onError = onError; }
    // 실제 listen 완료 뒤 등록을 공개한다. 생성 실패도 정상 서버 존재로 처리하지 않는다.
    async open() {
        if (this.#server || this.#closing) throw new Error('Root 존재 IPC의 중복 open입니다.');
        const root = directory(this.#userRoot, true), name = randomBytes(16).toString('hex'), address = endpoint(root, name); // 프로세스마다 별도 endpoint를 소유한다.
        this.#directory = root;
        const server = net.createServer((socket) => this.#accept(socket)); // 현재 연결은 제한된 문자열만 받는다.
        this.#server = server;
        try {
            this.#file = path.join(root, name);
            if (process.platform === 'win32') { fs.writeFileSync(this.#file, '', { flag: 'wx', mode: 0o600 }); this.#identity = fs.lstatSync(this.#file); } // 대기 전에 자기 등록을 두어 다른 owner의 빈 디렉터리 반납과 충돌하지 않는다.
            this.#listening = new Promise((resolve, reject) => { server.once('error', reject); server.listen(address, () => { server.removeListener('error', reject); resolve(); }); });
            await this.#listening;
            if (this.#closing) throw new Error('Root 존재 IPC 준비 중 반납됐습니다.');
            server.on('error', (error) => this.#onError(error));
            if (process.platform !== 'win32') this.#identity = fs.lstatSync(this.#file);
        } catch (error) { await this.close(); throw error; }
    }
    // 각 접속의 고정 요청만 읽고 현재 worker 상태를 응답한다. 읽기 크기·수명 모두 제한한다.
    #accept(socket) {
        if (this.#closing || this.#clients.size >= 64) { socket.destroy(); return; }
        this.#clients.add(socket); socket.setTimeout(TIMEOUT, () => socket.destroy());
        let input = ''; // 현재 연결에서 받은 짧은 ASCII 요청만 보유한다.
        socket.on('data', (bytes) => {
            input += bytes.toString('ascii');
            if (input.length > REQUEST.length || !REQUEST.startsWith(input)) { socket.destroy(); return; }
            if (input === REQUEST) { try { socket.end(this.#active() === true ? '1\n' : '0\n'); } catch (error) { this.#onError(error); socket.destroy(); } }
        });
        socket.on('error', () => {}); // peer의 종료는 서비스 실패가 아니며 해당 연결만 반납한다.
        socket.once('close', () => this.#clients.delete(socket));
    }
    // 자기 연결/서버를 닫고 바뀌지 않은 자기 Windows 등록만 지운다. 다른 인스턴스·stale 파일은 보존한다.
    close() {
        if (this.#closing) return this.#closing;
        this.#closing = (async () => {
            const server = this.#server; this.#server = null; // 새 요청을 이 owner에 붙이지 않는다.
            await this.#listening?.catch(() => {}); // listen 대기 중 반납도 늦게 열린 자기 socket을 남기지 않는다.
            for (const socket of this.#clients) socket.destroy(); // 자기 조회 연결만 반납한다.
            if (server?.listening) await new Promise((resolve, reject) => server.close((error) => error ? reject(error) : resolve()));
            if (process.platform === 'win32' && this.#file && this.#identity) {
                try { const current = fs.lstatSync(this.#file); if (current.isFile() && !current.isSymbolicLink() && current.ino === this.#identity.ino && current.dev === this.#identity.dev && current.size === 0) fs.unlinkSync(this.#file); }
                catch (error) { if (error.code !== 'ENOENT') throw error; }
            }
            this.#file = this.#identity = null;
            if (this.#directory) { try { fs.rmdirSync(this.#directory); } catch (error) { if (!['ENOENT', 'ENOTEMPTY', 'EEXIST'].includes(error.code)) throw error; } }
        })();
        return this.#closing;
    }
}

// 실제 짧은 응답만 true/false로 판정한다. 죽은 endpoint만 부재이고 시간 초과·권한·프로토콜 오류는 전파한다.
function query(address) {
    return new Promise((resolve, reject) => {
        const socket = net.createConnection(address); let output = '', settled = false; // OS가 만든 로컬 스트림 하나만 소유한다.
        const finish = (error, value) => { if (settled) return; settled = true; socket.destroy(); if (error) reject(error); else resolve(value); }; // 모든 결과에서 자기 소켓을 반납한다.
        socket.setTimeout(TIMEOUT, () => finish(new Error('Root 존재 IPC 응답 기한을 초과했습니다.')));
        socket.on('connect', () => socket.write(REQUEST));
        socket.on('data', (bytes) => { output += bytes.toString('ascii'); if (output.length > 2) finish(new Error('Root 존재 IPC 응답 형식이 올바르지 않습니다.')); });
        socket.once('end', () => output === '1\n' ? finish(null, true) : output === '0\n' ? finish(null, false) : finish(new Error('Root 존재 IPC 응답 형식이 올바르지 않습니다.')));
        socket.once('error', (error) => ['ENOENT', 'ECONNREFUSED'].includes(error.code) ? finish(null, false) : finish(error));
        socket.once('close', () => { if (!settled) finish(new Error('Root 존재 IPC가 응답 전에 종료했습니다.')); });
    });
}

// 같은 사용자 루트의 다른 실행본도 실제 worker 응답으로 확인한다. 등록 파일 내용/PID/포트 listen만으로 성공을 합성하지 않는다.
async function findElectronRoot(userRoot) {
    const root = directory(userRoot, false); if (root === null) return false; // 미생성 사용자 폴더는 실제 등록 없음이다.
    const names = fs.readdirSync(root).filter((name) => /^[0-9a-f]{32}$/u.test(name)); // 외부 주소·임의 파일명을 endpoint로 만들지 않는다.
    if (names.length > 512) throw new Error('Root 존재 IPC 등록이 512개를 초과했습니다.');
    for (const name of names) { // 죽은 등록은 건너뛰되 다른 실행본의 파일을 삭제하지 않는다.
        const file = path.join(root, name); let stat; // 확인과 접속 사이 자연 종료가 생길 수 있다.
        try { stat = fs.lstatSync(file); } catch (error) { if (error.code === 'ENOENT') continue; throw error; }
        if (stat.isSymbolicLink() || (process.platform === 'win32' ? !stat.isFile() || stat.size !== 0 : !stat.isSocket())) throw new Error('Root 존재 IPC 등록 형식이 올바르지 않습니다.');
        if (await query(endpoint(root, name))) return true;
    }
    return false;
}

module.exports = { RootPresence, findElectronRoot }; // main 보호 경계만 이 로컬 IPC를 사용한다.
