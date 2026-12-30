// cpppj EditorScenarioModel의 보존형 문서·현재 Config 미리보기·AI 상속/입력 검증을 이식한다.
import { Config, ConfigRegistry, asciiLower, configParseLong } from '../../../webpj/www/assets/config.js';
import { encodeOriginalText } from '../../../webpj/www/assets/text-encoding.js';
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';
import { RawMissionAiSettings, MISSION_AI_SETTINGS_SIZE, configListItem } from '../../../webpj/www/core/raw-mission-ai-settings.js';
import { cStringToDouble } from '../../../webpj/www/core/mission-players.js';
import { ScenarioDocument } from './scenario-document.js';

// 원문 모델의 값 출처 번호다. 문서/공통/owner의 명시 빈 값과 실제 적용 출처는 별개다.
export const ScenarioValueOrigin = Object.freeze({ Default: 0, Document: 1, CommonAi: 2, OwnerAi: 3, CombinedAi: 4 });
// 실제 AI 색과 능력 표이며 새로운 이름이나 순서를 만들지 않는다.
const COLORS = Object.freeze(['none', 'blue', 'red', 'white', 'green', 'purple', 'yellow', 'lightblue', 'orange']);
const ABILITIES = Object.freeze(['FOCUS_ON_THINGS_THAT_ATTACK_BUILDINGS', 'BUILD_BLOCKERS_WHEN_BUILDINGS_HARMED', 'ATTACH_TO_ENEMY_ISLAND', 'STOP_COLLECTING_FROM_DANGEROUS_GEYSERS', 'COLLECT_STORM_POWER', 'ENCIRCLE_ENEMY_ISLAND', 'CONCENTRATE_FIRE', 'REPEAT_SUCCESSFUL_DROPS', 'CAPTURE_ENEMY_PRIEST', 'BUILD_DAIS', 'SACRIFICE_ENEMY_PRIEST', 'USE_PRIEST_TO_COLLECT', 'BUILD_BRIDGES']);
// 모델/후속 컨트롤러가 다루는 원문 키다. myAllyList 같은 미지원 키는 문서에 보존한다.
export const SCENARIO_AI_SUFFIXES = Object.freeze(['Name', 'Tech', 'BridgeDrawRate', 'StuffRefreshRate', 'TimeBetweenMoves', 'StartMoney', 'GeyserAttachments', 'MaxInHand', 'Collectors', 'Enemy', 'NoTemple', 'Off', 'Color', 'AllyList', 'Ability']);
export const SCENARIO_ORDINARY_KEYS = Object.freeze(['title', 'missionType', 'missionNumber', 'tutorialNumber', 'myStartMoney', 'myTech', 'techAllowed', 'moreGeysers', 'denySalvage', 'denyAscend', 'allowAnyCapture', 'randGeysers']);
// 새 rate는 C strtod의 전체 유한 수만 받는다. 기존 값의 접두 해석과 구별한다.
const RATE_LITERAL = /^[ \t\n\v\f\r]*[+-]?(?:0[xX](?:[\da-f]+(?:\.[\da-f]*)?|\.[\da-f]+)(?:p[+-]?\d+)?|(?:\d+(?:\.\d*)?|\.\d+)(?:e[+-]?\d+)?)$/iu;
const FLOAT_MAX = 3.4028234663852886e38; // C++ numeric_limits<float>::max의 정확한 binary32 값이다.

// 실제 owner1~8만 받으며 문자열의 숫자나 중립0을 AI owner로 추측하지 않는다.
function checkOwner(owner) { if (!Number.isInteger(owner) || owner < 1 || owner > 8) throw new RangeError('시나리오 owner는 1~8이어야 합니다'); }
// ASCII 대소문자만 접고 원문 철자의 지원 키/owner를 반환한다.
function describe(key) {
    const lower = asciiLower(key), ordinary = SCENARIO_ORDINARY_KEYS.find((value) => asciiLower(value) === lower);
    if (ordinary) return { canonical: ordinary, suffix: '', owner: 0 };
    if (lower.startsWith('ai')) {
        let suffix = key.slice(2), owner = 0; // 공통 ai*와 정확히 한 자리 owner만 구별한다.
        if (/^\d/u.test(suffix)) { owner = Number(suffix[0]); checkOwner(owner); suffix = suffix.slice(1); }
        const supported = SCENARIO_AI_SUFFIXES.find((value) => asciiLower(value) === asciiLower(suffix));
        if (supported) return { canonical: 'ai' + (owner || '') + supported, suffix: supported, owner };
    }
    throw new TypeError('편집을 지원하지 않는 시나리오 키입니다: ' + key);
}
// 백틱 다음 한 글자는 치환식 시작으로 보지 않는다. 실제 해석은 현재 Config에 맡긴다.
function dynamic(value) {
    for (let at = 0; at < value.length; at++) { // 원문의 전방 검사와 같은 escape/중괄호 순서다.
        if (value[at] === '`' && at + 1 < value.length) at++; else if (value[at] === '{') return true;
    }
    return false;
}
// 새 입력만 전체 signed32로 제한하며 기존 문서의 atol prefix/wrap은 그대로 둔다.
function checkInteger(value) {
    if (value[0] === '+' && ['+', '-'].includes(value[1])) throw new TypeError('시나리오 정수의 부호가 중복되었습니다');
    if (!/^[+-]?\d+$/u.test(value)) throw new TypeError('새 시나리오 수치는 signed32 정수여야 합니다');
    const integer = BigInt(value);
    if (integer < -2147483648n || integer > 2147483647n) throw new RangeError('새 시나리오 수치는 signed32 정수여야 합니다');
}
// MSVC strtod의 NaN payload/부호와 긴16진 가수의 binary64 반올림을 보존한다. 십진 접두는 기존 몸체를 쓴다.
function parseRate(value) {
    const nan = /^[ \t\n\v\f\r]*([+-]?)nan(?:\(([\da-z_]*)\))?/iu.exec(value);
    if (nan) {
        const payload = asciiLower(nan[2] ?? ''), negative = payload === 'ind' || nan[1] === '-', canonical = ['ind', 'snan'].includes(payload), bits = new DataView(new ArrayBuffer(8));
        bits.setBigUint64(0, canonical ? (negative ? 0xfff8000000000000n : 0x7ff8000000000000n) : (negative ? 0xffffffffffffffffn : 0x7fffffffffffffffn), true);
        return bits.getFloat64(0, true);
    }
    const hex = /^[ \t\n\v\f\r]*([+-]?)0x((?:[\da-f]+(?:\.([\da-f]*))?|\.([\da-f]+)))(?:p([+-]?\d+))?/iu.exec(value);
    if (!hex) return cStringToDouble(value);
    const negative = hex[1] === '-', mantissa = BigInt('0x' + hex[2].replace('.', '')), fraction = hex[3] ?? hex[4] ?? '', requested = Number(hex[5] ?? 0);
    if (!mantissa) return negative ? -0 : 0;
    if (!Number.isSafeInteger(requested)) return requested < 0 ? (negative ? -0 : 0) : (negative ? -Infinity : Infinity);
    const power = requested - fraction.length * 4, exponent = power + mantissa.toString(2).length - 1;
    if (exponent > 1023) return negative ? -Infinity : Infinity;
    if (exponent < -1075) return negative ? -0 : 0;
    const quantum = Math.max(-1074, exponent - 52), shift = power - quantum;
    let rounded = mantissa; // 유효53비트 또는 subnormal 양자 단위에서 한 번만 짝수 반올림한다.
    if (shift >= 0) rounded <<= BigInt(shift);
    else {
        const denominator = 1n << BigInt(-shift), remainder = rounded % denominator; rounded /= denominator;
        if (remainder * 2n > denominator || (remainder * 2n === denominator && (rounded & 1n))) rounded++;
    }
    const magnitude = Number(rounded) * 2 ** quantum; return negative ? -magnitude : magnitude;
}
// C++ 검사처럼 double 값이 실제 유한 float 최대 범위 안인지 확인한다.
function checkRate(value) { const number = parseRate(value); if (!RATE_LITERAL.test(value) || !Number.isFinite(number) || Math.abs(number) > FLOAT_MAX) throw new TypeError('새 AI rate는 유한 float 범위의 숫자여야 합니다'); }
// 새 기술 목록의 순서/빈 항목/원문512BYTE 경계와 호출자가 공급한 실제 타입 이름을 검사한다.
function checkTechnology(value, allowed, context) {
    if (encodeOriginalText(value).length >= 512) throw new RangeError('새 기술 목록은 원문 임시 버퍼 512BYTE 미만이어야 합니다');
    const count = value.split(';').length;
    for (let index = 0; index < count; index++) { // 빈 항목 뒤 숨은 새 입력도 통과시키지 않는다.
        const item = configListItem(value, index), lower = asciiLower(item);
        if (!item) throw new TypeError('새 기술 목록에 빈 항목이 있습니다');
        if (lower !== 'all' && !(allowed && ['allow', 'deny'].includes(lower)) && !context.knownTechnology?.(item)) throw new TypeError('실제 타입 표에서 확인되지 않은 새 기술 이름입니다: ' + item);
    }
}
// byte 단위 AI 설정 문자열을 NUL까지 실제 표시 codec으로 읽는다.
function readText(bytes, at) { const end = bytes.indexOf(0, at); if (end < 0) throw new TypeError('시나리오 AI 설정 문자열의 NUL이 없습니다'); return displayTextCodec.decode(bytes.subarray(at, end)); }
// binary32의 정확한 유리수에서 C++ std::to_string의 소수6자리/짝수 반올림을 계산한다.
function formatRate(bits) {
    const negative = Boolean(bits >>> 31), exponent = (bits >>> 23) & 255, fraction = bits & 0x7fffff;
    if (exponent === 255) return fraction ? (negative ? (fraction === 0x400000 ? '-nan(ind)' : '-nan') : 'nan') : (negative ? '-inf' : 'inf');
    const power = exponent ? exponent - 150 : -149, mantissa = BigInt(fraction + (exponent ? 0x800000 : 0));
    let scaled = mantissa * 1000000n; // IEEE 유효숫자를 정수로 유지해 큰 수/정확한 절반도 잃지 않는다.
    if (power >= 0) scaled <<= BigInt(power);
    else {
        const denominator = 1n << BigInt(-power), remainder = scaled % denominator; scaled /= denominator;
        if (remainder * 2n > denominator || (remainder * 2n === denominator && (scaled & 1n))) scaled++;
    }
    const digits = scaled.toString().padStart(7, '0'); return (negative ? '-' : '') + digits.slice(0, -6) + '.' + digits.slice(-6);
}

// 문서와 문맥은 값으로 소유한다. 미리보기는 게임 상태/파일/AI 프로세스를 생성하지 않는다.
export class EditorScenarioModel {
    // 원시 주석/미지 키/반복/본문과 외부 현재 문맥의 명시 콜백이다.
    #document; #context;
    // C++ 값 인자처럼 입력 문서를 복사하고 현재 로컬 owner만 즉시 검사한다.
    constructor(document, context = {}) {
        if (!(document instanceof ScenarioDocument)) throw new TypeError('시나리오 모델의 실제 문서 필요');
        this.#document = document.clone(); this.#context = { localOwner: 1, startingSp: 2500, stuffRefreshRate: 3, ...context }; checkOwner(this.#context.localOwner);
    }
    // 외부 resolver가 없으면 파일/환경/레지스트리 훅이 없는 독립 mission Config만 사용한다.
    #resolve(key) {
        if (this.#context.resolve) { const value = this.#context.resolve(this.#document, key); if (typeof value !== 'string') throw new TypeError('시나리오 현재 문맥 resolver의 문자열 필요'); return value; }
        const config = new Config(new ConfigRegistry(), 'mission');
        try { config.assign(this.#document.text); return config.get('mission.' + key) ?? ''; } finally { config.dispose(); }
    }
    // 원시 미지정/빈 값/동적 식과 실제 현재 치환값을 함께 읽는다.
    field(key) {
        const kind = describe(key), raw = this.#document.raw(kind.canonical);
        return { raw, commonRaw: null, effective: this.#resolve(kind.canonical), origin: raw !== null ? ScenarioValueOrigin.Document : ScenarioValueOrigin.Default, dynamic: raw !== null && dynamic(raw) };
    }
    // 로컬 시작 SP는 실제 ParseLong→float이며 편집 화면의 고정 SP와 섞지 않는다.
    player() { const money = this.field('myStartMoney'), technology = this.field('myTech'); return { owner: this.#context.localOwner, money, technology, startingMoney: Math.fround(configParseLong(money.effective)) }; }
    // 같은 실제600BYTE 설정 몸체로 기본→공통→owner 값을 누적하고 출처와 표시값을 별도로 만든다.
    ai(owner) {
        checkOwner(owner);
        const settings = new Uint8Array(MISSION_AI_SETTINGS_SIZE), diagnostics = [], fields = new Map(), view = new DataView(settings.buffer);
        const hooks = { get: (key) => { const value = this.#resolve(key), bytes = asciiLower(key).endsWith('name') ? displayTextCodec.encode(value) : encodeOriginalText(value); return String.fromCharCode(...bytes); }, parseFloat: parseRate, unknownAbilityLog: (value) => diagnostics.push('기존 원문의 미등록 AI 능력: ' + value) };
        new RawMissionAiSettings({ startingSp: this.#context.startingSp, stuffRefreshRate: this.#context.stuffRefreshRate }, hooks).prepare(settings, owner);
        for (const suffix of SCENARIO_AI_SUFFIXES) { // raw/공통값은 보존하고 실제로 적용한 층만 선택한다.
            const key = 'ai' + owner + suffix, commonKey = 'ai' + suffix, raw = this.#document.raw(key), commonRaw = this.#document.raw(commonKey), own = this.#resolve(key), common = this.#resolve(commonKey);
            const applies = (value) => suffix === 'Color' ? COLORS.slice(1).some((color) => asciiLower(color) === asciiLower(value)) : value !== '';
            const ownApplies = applies(own), commonApplies = applies(common);
            let origin = ownApplies ? ScenarioValueOrigin.OwnerAi : commonApplies ? ScenarioValueOrigin.CommonAi : ScenarioValueOrigin.Default;
            if (['AllyList', 'Ability'].includes(suffix) && ownApplies && commonApplies) origin = ScenarioValueOrigin.CombinedAi;
            fields.set(suffix, { raw, commonRaw, effective: '', origin, dynamic: (raw !== null && dynamic(raw)) || (commonRaw !== null && dynamic(commonRaw)) });
        }
        fields.get('Name').effective = readText(settings, 0); fields.get('Tech').effective = readText(settings, 0x1e);
        for (const [suffix, at] of [['BridgeDrawRate', 0x220], ['StuffRefreshRate', 0x224], ['TimeBetweenMoves', 0x228]]) fields.get(suffix).effective = formatRate(view.getUint32(at, true)); // 실제 float32 비트를 소수6자리로 표시한다.
        for (const [suffix, at] of [['StartMoney', 0x22c], ['GeyserAttachments', 0x230], ['MaxInHand', 0x238], ['Collectors', 0x234], ['Enemy', 0x240], ['NoTemple', 0x244], ['Off', 0x254]]) fields.get(suffix).effective = String(view.getInt32(at, true)); // 실제 signed32 필드를 읽는다.
        const allyMask = view.getUint32(0x23c, true), abilityMask = view.getUint32(0x248, true), color = view.getUint32(0x250, true);
        if (color >= COLORS.length) throw new RangeError('시나리오 AI 설정 색의 실제 표 범위'); // 긴 기존 문자열이 설정을 덮은 경우도 C++ 배열 경계를 숨기지 않는다.
        fields.get('AllyList').effective = String(allyMask); fields.get('Ability').effective = String(abilityMask); fields.get('Color').effective = COLORS[color];
        return { owner, fields, settings, allyMask, abilityMask, diagnostics };
    }
    // 변경한 지원 필드만 검증한다. 기존 불규칙 값과 미지원 필드는 열기/다른 변경으로 손상시키지 않는다.
    set(key, value) {
        const kind = describe(key); ScenarioDocument.validateUtf8(value); const name = kind.suffix || kind.canonical;
        if (value !== '') {
            if (['myTech', 'Tech', 'techAllowed'].includes(name)) checkTechnology(value, name === 'techAllowed', this.#context);
            else if (name === 'Color') { if (!COLORS.some((color) => asciiLower(color) === asciiLower(value))) throw new TypeError('등록되지 않은 새 AI 색입니다'); }
            else if (['Ability', 'AllyList'].includes(name)) {
                const count = value.split(';').length; if (count > 10) throw new RangeError('새 AI 목록은 원문 소비 상한인 10항목 이하여야 합니다');
                for (let index = 0; index < count; index++) { // 새 목록은 빈 항목까지 검사하며 기존 가산 의미는 바꾸지 않는다.
                    let item = configListItem(value, index); if (!item) throw new TypeError('새 AI 목록에 빈 항목이 있습니다');
                    if (name === 'AllyList') { checkInteger(item); const owner = configParseLong(item); if (owner < 1 || owner > 8) throw new RangeError('새 동맹 owner는 1~8이어야 합니다'); }
                    else { if (item[0] === '!') item = item.slice(1); if (!ABILITIES.some((ability) => asciiLower(ability) === asciiLower(item))) throw new TypeError('등록되지 않은 새 AI 능력입니다'); }
                }
            } else if (name === 'Name') { if (displayTextCodec.encode(value).length > 29) throw new RangeError('새 AI 이름은 한글4BYTE를 포함해 원문 Tech 영역 앞의29BYTE 이하여야 합니다'); }
            else if (['BridgeDrawRate', 'StuffRefreshRate', 'TimeBetweenMoves'].includes(name)) checkRate(value);
            else if (name === 'missionType') { if (!['tutorial', 'battle'].includes(asciiLower(value))) throw new TypeError('새 미션 유형은 실제 Tutorial/Battle이어야 합니다'); }
            else if (name !== 'title') checkInteger(value);
        }
        return this.#document.setLiteral(kind.canonical, value);
    }
    // 명시 빈 owner override를 기록하며 공통 동맹/능력의 가산 효과는 제거하지 않는다.
    inheritAi(owner, suffix) { checkOwner(owner); return this.set('ai' + owner + suffix, ''); }
    // 첫 A. 브리핑 본문만 보존형 문서에 저장한다.
    setBriefing(value) { return this.#document.setSection('A.', value); }
    // UI 선택 목록은 원문의 실제 순서/읽기 전용 표다.
    static aiColors() { return COLORS; }
    // AI 능력 선택 목록의 원문 순서 표를 돌려준다.
    static aiAbilities() { return ABILITIES; }
    // 호출자는 원문 const 참조처럼 읽기 전용으로 빌린다. 파일 저장은 바깥 owner가 담당한다.
    document() { return this.#document; }
}
