// C++ options.cfg와 웹 Settings/Progress 문자열 사이의 순수 변환이다. 디스크/Node API는 메인 저장소가 맡는다.
// 사용: readOptions(bytes, 저장키), writeOptions(bytes, 저장키, JSON값). 기존 Config 해석과 인코딩을 공유한다.
import { Config, ConfigRegistry, CONFIG_SIGNATURE, configParseLong } from '../../../webpj/www/assets/config.js';
import { decodeOriginalText, encodeOriginalText } from '../../../webpj/www/assets/text-encoding.js';
import { xorDecode } from '../../../webpj/www/assets/taff.js';
import { SETTING_DEFINITIONS, SETTINGS_VERSION, normalizeSetting } from '../../../webpj/www/platform/settings.js';
import { PROGRESS_VERSION, isProgressKey, normalizeProgressValue } from '../../../webpj/www/platform/progress.js';
// 표시 설정은 웹 Settings 키로 승격하지 않고 native 전용 쌍으로 읽고 쓴다.
import { normalizeResolution, supportedResolution } from '../platform/screen-resolutions.js';
// 전체화면 저장값은 C++와 같은 DIB 호환 비트로 정규화한다.
import { modernScreenMode, screenModeIsLegal } from '../../../webpj/www/render/screen.js';
// 메인 IPC도 같은 허용 목록으로 창 변경 전에 검증한다.
export { supportedResolution };

// 오래된 DirectDraw 플래그도 현대 호환 모드로 읽으며 잘못된 조합은 안전한 기본값으로 복구한다.
export function readScreenModeOptions(bytes) {
    const config = configuration(bytes);
    // Config 정수의 전체 DWORD를 보존하되 정의되지 않은 비트는 화면 장치에 보내지 않는다.
    const mode = (key, fallback) => { const raw = config.getRaw(key), value = raw === null ? fallback : configParseLong(raw) >>> 0; const flags = modernScreenMode(value & 255); return screenModeIsLegal(flags, true) ? flags : modernScreenMode(fallback); };
    try { return { startInFullScreen: Boolean(configParseLong(config.getRaw('startInFullScreen') ?? '0')), workingFullScreenFlags: mode('workingFullScreenFlags', 111) | 1, windowScreenFlags: modernScreenMode(mode('windowScreenFlags', 10) & ~1) }; }
    finally { config.dispose(); }
}

// 확인된 현재 모드만 저장한다. 창 모드에서는 마지막 정상 전체화면 플래그를 보존한다.
export function writeScreenModeOptions(bytes, flags) {
    if (!Number.isInteger(flags) || flags < 0 || flags > 255 || !screenModeIsLegal(modernScreenMode(flags), true)) throw new RangeError('지원하지 않는 화면 모드입니다.');
    const config = configuration(bytes), actual = modernScreenMode(flags);
    try { config.set('startInFullScreen', String(actual & 1)); if (actual & 1) config.set('workingFullScreenFlags', String(actual)); return encodeOptionsText(config.text); }
    finally { config.dispose(); }
}

// CPP와 같은 fsr1 정수 키를 읽는다. 값이 없거나 0이면 기본 꺼짐이다.
export function readUpscaleOption(bytes) {
    const config = configuration(bytes);
    try { return configParseLong(config.getRaw('fsr1') ?? '0') !== 0; }
    finally { config.dispose(); }
}

// 확인된 불리언만 CPP가 읽는 0/1로 저장하고 다른 설정과 주석을 보존한다.
export function writeUpscaleOption(bytes, enabled) {
    if (typeof enabled !== 'boolean') throw new TypeError('업스케일 선택은 불리언이어야 합니다.');
    const config = configuration(bytes);
    try { config.set('fsr1', enabled ? '1' : '0'); return encodeOptionsText(config.text); }
    finally { config.dispose(); }
}

// CPP RawGameMenus·GpuPresenter와 같은 antiAliasing 정수 키를 읽는다. 값이 없거나 0이면 기본 꺼짐이다(8차, E2759).
export function readAntiAliasOption(bytes) {
    const config = configuration(bytes);
    try { return configParseLong(config.getRaw('antiAliasing') ?? '0') !== 0; }
    finally { config.dispose(); }
}

// 안티앨리어싱 선택도 CPP가 읽는 0/1로 저장하고 다른 설정과 주석을 보존한다(E2759).
export function writeAntiAliasOption(bytes, enabled) {
    if (typeof enabled !== 'boolean') throw new TypeError('안티앨리어싱 선택은 불리언이어야 합니다.');
    const config = configuration(bytes);
    try { config.set('antiAliasing', enabled ? '1' : '0'); return encodeOptionsText(config.text); }
    finally { config.dispose(); }
}

// dotnetpj 18차와 같은 enhancedAssets 정수 키를 읽는다. 값이 없거나 0이면 기본 꺼짐이다(E3015).
export function readEnhancedOption(bytes) {
    const config = configuration(bytes);
    try { return configParseLong(config.getRaw('enhancedAssets') ?? '0') !== 0; }
    finally { config.dispose(); }
}

// 향상된 에셋 사용 여부를 0/1로 저장하고 다른 설정과 주석을 보존한다(E3015).
export function writeEnhancedOption(bytes, enabled) {
    if (typeof enabled !== 'boolean') throw new TypeError('향상된 에셋 선택은 불리언이어야 합니다.');
    const config = configuration(bytes);
    try { config.set('enhancedAssets', enabled ? '1' : '0'); return encodeOptionsText(config.text); }
    finally { config.dispose(); }
}

// CPP·dotnetpj와 같은 intro 정수 키를 읽는다. 0이 아니면 첫 실행 인트로를 이미 본 것이다(E3035).
export function readIntroOption(bytes) {
    const config = configuration(bytes);
    try { return configParseLong(config.getRaw('intro') ?? '0') !== 0; }
    finally { config.dispose(); }
}

// 인트로를 봤다는 표시(intro=1)만 저장하고 다른 설정과 주석을 보존한다. 지우는 것은 전체 초기화가 맡는다(E3035).
export function writeIntroOption(bytes) {
    const config = configuration(bytes);
    try { config.set('intro', '1'); return encodeOptionsText(config.text); }
    finally { config.dispose(); }
}

// 웹 선택 번호와 native currentLanguage 문자열의 명시 대응이다. 자동0은 빈 native 선택이다.
const LANGUAGE_NAMES = Object.freeze(['', 'english', 'korean', 'japanese', 'german', 'french', 'spanish']);
// 저장소에서 이 변환이 맡는 두 키다. 모드 패키지는 별도 JSON에 둔다.
const SETTINGS_KEY = 'netstorm.settings';
const PROGRESS_KEY = 'netstorm.progress';

// 없거나 빈 cfg는 서명과 빈 첫 줄에서 시작한다. 기존 서명 바로 뒤 첫 줄이 가려지는 원문 규칙을 보존한다.
function configuration(bytes) {
    const config = new Config(new ConfigRegistry());
    if (bytes?.length) config.loadBytes(bytes, decodeOriginalText);
    else config.assign(CONFIG_SIGNATURE + '\r\n');
    return config;
}

// SCREENW/SCREENH는 CPP 정수 문법으로 읽는다. 업스케일 허용은 호출자가 명시한 경우에만 적용한다.
export function readDisplayOptions(bytes, upscale = false) {
    if (typeof upscale !== 'boolean') throw new TypeError('업스케일 해상도 허용은 불리언이어야 합니다.');
    const config = configuration(bytes);
    // CPP ReadInt와 같은32비트 해석이며 없는 축은 최초 기본 크기를 유지한다.
    const integer = (key, fallback) => { const raw = config.getRaw(key); return raw === null ? fallback : configParseLong(raw); };
    try { return normalizeResolution(integer('SCREENW', 1024), integer('SCREENH', 768), upscale); }
    finally { config.dispose(); }
}

// 두 축을 한 cfg 게시로 바꾼다. 허용된 큰 출력은 같은 게시에서 확대를 자동으로 켠다.
export function writeDisplayOptions(bytes, width, height, upscale = false) {
    if (typeof upscale !== 'boolean') throw new TypeError('업스케일 해상도 허용은 불리언이어야 합니다.');
    if (!supportedResolution(width, height, upscale)) throw new RangeError('지원하지 않는 화면 해상도입니다.');
    const config = configuration(bytes);
    try { config.set('SCREENW', String(width)); config.set('SCREENH', String(height)); if (width > 1280) config.set('fsr1', '1'); return encodeOptionsText(config.text); }
    finally { config.dispose(); }
}

// native 파일에 실제로 쓰인 진행 키를 대소문자 무시/첫 일치 규칙으로 모은다. 원문 Config가 값의 주석/따옴표를 해석한다.
function progressValues(config) {
    const values = {}, seen = new Set();
    // 각 줄에서 키만 모으며 중복 값 해석은 기존 Config에 위임한다.
    for (const line of (config.text || '').split('\n')) {
        const key = /^[\t ]*([^=\t \r]+)[\t ]*=/u.exec(line)?.[1];
        if (!isProgressKey(key) || seen.has(key.toLowerCase())) continue;
        seen.add(key.toLowerCase());
        const value = normalizeProgressValue(config.getRaw(key)?.trim());
        if (value !== null) values[key] = value;
    }
    return values;
}

// cpppj가 options.cfg에서 읽는 LAN 키 묶음의 저장 키와 포트 키 이름이다. 주소만 다시 쓰고 포트는 읽기만 한다. (2026-12-22 EL-9-40)
const LAN_KEY = 'netstorm.lan', LAN_PORT_KEYS = ['gameServerPort', 'lanLobbyPort'];

// native 파일에 있는 LAN 키만 돌려준다. 없거나 1~65535 밖인 포트는 빼서 호출자의 현재값을 보존한다. (2026-12-22 EL-9-40)
function lanValues(config) {
    const values = {}, address = config.getRaw('lanServerAddress')?.trim();
    // 두 포트 키를 cpppj ReadInt와 같은 정수 문법으로 읽는다.
    for (const name of LAN_PORT_KEYS) {
        const raw = config.getRaw(name), port = raw === null ? 0 : configParseLong(raw);
        if (port > 0 && port <= 65535) values[name] = port;
    }
    if (address && address.length <= 255) values.lanServerAddress = address;
    // 직접 서버 접속의 마지막 유효 주소다. cpppj·dotnetpj와 같은 options.cfg 키를 읽는다(2026-12-24 EL-MPIP-1).
    const meta = config.getRaw('multiplayerServerAddress')?.trim();
    if (meta && meta.length < 80) values.multiplayerServerAddress = meta;
    return values;
}

// 확인한 서버 주소 한 값만 cfg에 쓴다. 포트를 비롯한 다른 키는 그대로 둔다. (2026-12-22 EL-9-40)
function writeLanOptions(bytes, json) {
    const parsed = json === null ? { version: 1, values: {} } : JSON.parse(json), values = parsed?.values;
    if (!parsed || parsed.version !== 1 || !values || typeof values !== 'object' || Array.isArray(values) || Object.keys(values).some(name => name !== 'lanServerAddress' && name !== 'multiplayerServerAddress')) throw new Error('LAN 설정 JSON 형식이 올바르지 않습니다.');
    const address = values.lanServerAddress, meta = values.multiplayerServerAddress; // 직접 서버 주소도 같은 묶음으로 쓴다(2026-12-24 EL-MPIP-1).
    if (meta !== undefined && (typeof meta !== 'string' || meta.length >= 80 || /[\0\r\n]/u.test(meta))) throw new Error('멀티플레이어 서버 주소 값이 올바르지 않습니다.');
    if (address !== undefined && (typeof address !== 'string' || address.length > 255 || /[\0\r\n]/u.test(address))) throw new Error('LAN 서버 주소 값이 올바르지 않습니다.');
    const config = configuration(bytes);
    try { if (address !== undefined) config.set('lanServerAddress', address); if (meta !== undefined) config.set('multiplayerServerAddress', meta); return encodeOptionsText(config.text); }
    finally { config.dispose(); }
}

// native 키의 값을 읽고 웹 저장 계약의 버전 있는 JSON으로 변환한다. 모르는 native 키는 파일 안에 남는다.
export function readOptions(bytes, key) {
    const config = configuration(bytes);
    try {
        if (key === PROGRESS_KEY) return JSON.stringify({ version: PROGRESS_VERSION, values: progressValues(config) });
        if (key === LAN_KEY) return JSON.stringify({ version: 1, values: lanValues(config) });
        if (key !== SETTINGS_KEY) throw new Error('설정 변환이 지원하지 않는 저장 키입니다.');
        const values = {};
        // 알려진 옵션만 공개한다. 디스플레이/경로 등 다른 native 키는 렌더러에 전달하지 않는다.
        for (const name of Object.keys(SETTING_DEFINITIONS)) {
            // 두 길게 누르기 키는 C++ ReadString처럼 치환한 전체 문자열을 공백 제거 없이 검사한다.
            const raw = name === 'language' ? LANGUAGE_NAMES.indexOf(config.getRaw('currentLanguage')?.trim()) : (name === 'longPressRightClick' || name === 'longPressRightClickMs') ? config.get(name) ?? undefined : config.getRaw(name)?.trim();
            if (raw === undefined || (name === 'language' && raw < 0)) continue;
            const value = normalizeSetting(name, raw);
            if (value !== null) values[name] = value;
        }
        return JSON.stringify({ version: SETTINGS_VERSION, values });
    } finally { config.dispose(); }
}

// C++ EncodeClientOptions와 같이 CP1252를 우선하고 표현 불가 문자가 있을 때 서명 뒤 UTF-8 BOM을 쓴다.
export function encodeOptionsText(text) {
    let bytes;
    try { bytes = encodeOriginalText(text); }
    catch (error) {
        if (!text.startsWith(CONFIG_SIGNATURE) || /[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(?<![\uD800-\uDBFF])[\uDC00-\uDFFF]/u.test(text)) throw error;
        bytes = new TextEncoder().encode(CONFIG_SIGNATURE + '\uFEFF' + text.slice(CONFIG_SIGNATURE.length).replace(/^\uFEFF/u, ''));
    }
    return xorDecode(bytes);
}

// JSON은 버전/알려진 키/값을 모두 검사한 후에만 cfg를 바꾼다. null은 그 그룹만 지우며 다른 그룹과 미지 키는 보존한다.
export function writeOptions(bytes, key, json) {
    if (key === LAN_KEY) return writeLanOptions(bytes, json);
    if (key !== SETTINGS_KEY && key !== PROGRESS_KEY) throw new Error('설정 변환이 지원하지 않는 저장 키입니다.');
    const parsed = json === null ? { version: 1, values: {} } : JSON.parse(json);
    if (!parsed || parsed.version !== 1 || !parsed.values || typeof parsed.values !== 'object' || Array.isArray(parsed.values)) throw new Error('설정/진행 JSON 형식이 올바르지 않습니다.');
    const entries = [];
    // 쓰기 전에 입력 전체를 검사하므로 일부 키만 반영된 cfg를 만들지 않는다.
    for (const [name, raw] of Object.entries(parsed.values)) {
        const validKey = key === SETTINGS_KEY ? Object.hasOwn(SETTING_DEFINITIONS, name) : isProgressKey(name);
        const value = key === SETTINGS_KEY ? normalizeSetting(name, raw) : normalizeProgressValue(raw);
        if (!validKey || value === null || (name === 'language' && !Object.hasOwn(LANGUAGE_NAMES, value))) throw new Error('설정/진행 값이 올바르지 않습니다: ' + name);
        entries.push([name === 'language' ? 'currentLanguage' : name, name === 'language' ? LANGUAGE_NAMES[value] : String(value)]);
    }
    const config = configuration(bytes);
    try {
        if (json === null) {
            const names = key === SETTINGS_KEY ? Object.keys(SETTING_DEFINITIONS).map((name) => name === 'language' ? 'currentLanguage' : name) : Object.keys(progressValues(config));
            // 제거는 해당 그룹의 알려진 키만 대상으로 한다.
            for (const name of names) config.removeKey(name);
        }
        // 입력한 값만 교체하며 미지 키·주석·다른 그룹은 유지한다.
        for (const [name, value] of entries) config.set(name, value);
        const text = config.text.startsWith(CONFIG_SIGNATURE) ? config.text : CONFIG_SIGNATURE + '\r\n' + config.text;
        return encodeOptionsText(text);
    } finally { config.dispose(); }
}
