// R 전용 ConfigInterface의 읽기/쓰기/경로 치환을 기존 실제 Config/RawFileName에 연결한다. 게임 GameData/Client와 등록부를 공유하지 않는다.
import { Config, ConfigRegistry } from '../../../webpj/www/assets/config.js';
import { decodeOriginalText } from '../../../webpj/www/assets/text-encoding.js';

// 선택된 파일/경로 장치는 최종 main 서버 owner가 제공한다. 생성 시 파일 조회나 IO를 실행하지 않는다.
function need(device, name) { if (typeof device !== 'function') throw new Error('R 설정 저장소의 실제 장치 미연결:' + name); return device; }

// 첫 NUL 뒤 바이트를 파일 이름/인자로 사용하지 않는다.
function cstring(value) { return String(value).split('\0', 1)[0]; }

// 실제 서버 전용 네 객체를 원문 CRT 등록 순서로 소유한다. 파일은 reader/사용자 우선 reader가 바이트로 공급한다.
export class RootConfigStore {
    // 등록부/설정/언어/global/fort의 같은 장기 객체와 파일명 고리·조회 장치다.
    registry; configuration; language; global; fort; names; #devices;
    // Set의 원문 변경 callback이다. Load는 별도로 호출하지 않으며 Startup이 Interpret를 실행한다.
    onChanged = null;
    // 생성은 네 객체와 명시 파일명 고리만 연결한다.
    constructor(names, devices = {}) {
        this.names = names; this.#devices = devices;
        this.registry = new ConfigRegistry({ environment: devices.environment, registryValue: devices.registryValue, loadMission: (config, mission) => this.loadFile(config, this.pathSpec('missionSpec', mission)) });
        this.language = new Config(this.registry); this.configuration = new Config(this.registry); this.global = new Config(this.registry, 'global'); this.fort = new Config(this.registry, 'fort');
    }
    // 같은 실제 FileSpec 조회와 RAII 반납 장치를 빌린다. 플랫폼 경로를 임의 추정하지 않는다.
    query(path) { const result = need(this.#devices.query, 'query')(cstring(path)); if (!result || typeof result.text !== 'string' || typeof result.close !== 'function') throw new TypeError('R FileSpec의 실제 text/close 필요'); return result; }
    // 사용자 파일이 존재하면 빈 바이트도 우선하며 없을 때만 설치/VFS reader를 사용한다.
    loadFile(config, path) {
        const name = cstring(path), user = this.#devices.userRead?.(name);
        const bytes = user === null || user === undefined ? need(this.#devices.read, 'read')(name) : user;
        if (bytes !== null && bytes !== undefined) config.loadBytes(bytes, decodeOriginalText);
    }
    // ARGS→인라인/@파일 전환→파일명 섹션→END 순서다. 파일 부재도 섹션/조회 수명을 보존한다.
    load(args) {
        const config = this.configuration; config.clear(); config.environmentEnabled = true; config.appendSection('ARGS'); let inline = true;
        // 인자를 받은 순서대로 읽고 FileSpec은 같은 파일 읽기가 끝난 뒤 반납한다.
        for (const argument of args) {
            let path = cstring(argument);
            if (path.startsWith('@')) path = path.slice(1);
            else if (inline) { config.appendArguments(path, null, (name) => { if (need(this.#devices.probe, 'probe')(name)) this.loadFile(config, name); }); continue; }
            inline = false; if (!path) continue;
            const spec = this.query(path);
            try { config.appendSection(String(this.names.name(spec.text))); this.loadFile(config, path); } finally { spec.close(); }
        }
        config.appendSection('END');
    }
    // 세 임시 local 인자만 조회 동안 등록하고 예외에서도 같은 객체를 뗀다.
    pathSpec(key, ...args) {
        const local = new Config(this.registry, 'local');
        try {
            // 원문의 세 선택 인자만 순서대로 작성한다.
            for (let index = 0; index < Math.min(3, args.length); index++) if (args[index] !== null && args[index] !== undefined) local.append(`${index + 1}="${args[index]}"`);
            return this.configuration.get(key) ?? '';
        } finally { local.dispose(); }
    }
    // 원문 Set의 변경 callback 실패도 호출자에게 전달한다. 쓰기 접두는 되돌리지 않는다.
    set(key, value) { const existed = this.configuration.set(key, String(value)); if (this.onChanged) this.onChanged(); return existed; }
    // 최종 owner가 파일/수신 callback을 먼저 반납한 뒤 호출한다.
    dispose() { this.onChanged = null; this.fort.dispose(); this.global.dispose(); this.configuration.dispose(); this.language.dispose(); }
}
