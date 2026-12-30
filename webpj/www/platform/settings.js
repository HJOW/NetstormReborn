// 사용자 설정(옵션 메뉴가 바꾸는 값)을 브라우저 로컬 저장소에 보관하는 모듈이다.
// 원본은 `d\options.cfg` 에 같은 이름의 키로 저장한다(sound·music·playWind·swapLeftRightSpeakers·soundVolume·musicVolume·edgeScroll·autoDemo·tellTips).
// 웹 판본은 같은 키 이름을 쓰되 값을 버전이 있는 JSON 한 덩어리로 로컬 저장소에 쓴다. 저장소를 쓸 수 없거나(개인 정보 보호 창·차단) 내용이 손상됐거나
// 버전이 다르면 기본값으로 시작하고, 값 변경은 메모리에서 계속 동작한다(저장 없는 플레이). 해상도·전체화면·설치 경로는 웹에서 의미가 없어 저장하지 않는다.
// 이 모듈은 DOM 을 직접 쓰지 않는다(저장소 객체는 호출자가 넘긴다). 그래서 Node 에서도 불러와 검사할 수 있다.
// (2026-10-29 WB03-F: Options 펼침 메뉴의 설정 값을 보관하기 위해 추가)

// 저장소 항목 이름이다. 같은 도메인에서 다른 앱과 겹치지 않게 접두어를 둔다. (2026-10-29 WB03-F)
export const SETTINGS_STORAGE_KEY = 'netstorm.settings';

// 저장 형식 버전이다. 형식을 바꾸면 올리고, 다른 버전의 저장 내용은 읽지 않는다. (2026-10-29 WB03-F)
export const SETTINGS_VERSION = 1;

// 음량 단계의 범위이다(원본 옵션 메뉴 Volume 1~5). (2026-10-29 WB03-F)
export const VOLUME_STEP_MIN = 1;
export const VOLUME_STEP_MAX = 5;

// 정수 설정(kind 'integer')이 받는 값의 범위이다(부호 있는 32비트). 원본 설정 값 읽기(ReadInt)가 32비트 정수로 감기므로 같은 범위만 받는다. (2026-10-30 WB03-J)
export const INTEGER_MIN = -2147483648;
export const INTEGER_MAX = 2147483647;

// 네 판본이 공유하는 길게 누르기 기준 시간 선택지다. 메뉴·명령·저장 검사에서 사용한다.
export const LONG_PRESS_MS_CHOICES = Object.freeze([1000, 1500, 2000, 2500, 3000]);

// 설정 키 정의이다. kind 는 'toggle'(0/1)·'volume'(1~5)·'integer'(부호 있는 32비트 정수)·'text'(영숫자·밑줄·쉼표만의 짧은 문자열), fallback 은 기본값이다.
// 기본값은 options.cfg 없는 원본 최초 실행과 cpppj1314의 해석값을 따른다:
//  - 소리·음악·바람 소리·가장자리 스크롤·자동 데모·시작 팁은 켜짐, 좌우 스피커 교환은 꺼짐, 효과음·음악 음량은 모두 5. 기존 저장값은 load에서 우선한다. (2026-11-16 WB04-E616)
//  - welcomeGiven(첫 실행 환영 창을 이미 보여 줬는가, 원본 setup.cfg 기본 0)과 tipNumber(다음에 보일 시작 팁 번호, 원본 setup.cfg 기본 0)는 시작 창이 쓴다. (2026-10-30 WB03-J)
export const SETTING_DEFINITIONS = Object.freeze({
    sound: Object.freeze({ kind: 'toggle', fallback: 1 }),
    music: Object.freeze({ kind: 'toggle', fallback: 1 }),
    playWind: Object.freeze({ kind: 'toggle', fallback: 1 }),
    swapLeftRightSpeakers: Object.freeze({ kind: 'toggle', fallback: 0 }),
    soundVolume: Object.freeze({ kind: 'volume', fallback: 5 }),
    musicVolume: Object.freeze({ kind: 'volume', fallback: 5 }),
    edgeScroll: Object.freeze({ kind: 'toggle', fallback: 1 }),
    autoDemo: Object.freeze({ kind: 'toggle', fallback: 1 }),
    tellTips: Object.freeze({ kind: 'toggle', fallback: 1 }),
    // 물리 왼쪽 누름을 오른쪽 클릭으로 바꾸는 기능이다. 누락·무효 값은 켜짐이며 0만 꺼짐이다.
    longPressRightClick: Object.freeze({ kind: 'unsignedToggle', fallback: 1 }),
    // 길게 누르기 기준 시간이다. 공통 계약의 1.0~3.0초를 0.5초 간격으로만 받는다.
    longPressRightClickMs: Object.freeze({ kind: 'longPressMs', fallback: 1500 }),
    // 섬 소유자 표식 숨김(F7·View 메뉴)이다. 설정에 키가 없으면 원본 Config GetInt 처럼 0(소유자 색 표식을 보임)이다. (2026-11-20 WB04-E1093)
    useBanners: Object.freeze({ kind: 'toggle', fallback: 0 }),
    // 반시계 방향 조각 회전(옵션 메뉴 Counterclockwise Piece Rotation·C 키)이다. 원본 options.cfg 의 rotmode 이며 키가 없으면 0(시계 방향)이다. 저장되지 않아 재시작하면 사라지던 것을 설정 키로 올렸다. (2026-11-21 WB04-E1151)
    rotmode: Object.freeze({ kind: 'toggle', fallback: 0 }),
    // 공통 출력 모드다. 웹은 기본0만 저장/사용하며 향상1·잘못된 값은 기본으로 복구한다.
    frameQuality: Object.freeze({ kind: 'basic', fallback: 0 }),
    // 언어 선택이다. 0 은 자동(?lang, 없으면 브라우저 언어), 1 은 English, 2 는 한국어, 3 은 일본어이며 옵션 메뉴 Language 가 쓰고 다시 불러 적용한다(platform/language-choice.js). (2026-11-20 WB04-E1095)
    language: Object.freeze({ kind: 'integer', fallback: 0 }),
    // 적 AI 난이도다. 1 쉬움·2 보통·3 어려움이며 키가 없거나 0 이면 보통으로 해석한다(core/difficulty-option.js·ai-difficulty.js). 새 미션의 적 AI 생성 때 읽힌다. (2026-11-20 WB04-E1096)
    difficulty: Object.freeze({ kind: 'integer', fallback: 0 }),
    // 공식 캠페인 결과로 누적하는 양끝 난이도 해금이다. Reset All은 기본0으로 돌아간다.
    difficultyVeryEasyUnlocked: Object.freeze({ kind: 'integer', fallback: 0 }),
    difficultyVeryHardUnlocked: Object.freeze({ kind: 'integer', fallback: 0 }),
    welcomeGiven: Object.freeze({ kind: 'toggle', fallback: 0 }),
    tipNumber: Object.freeze({ kind: 'integer', fallback: 0 }),
    // 12차 스커미시 설정이다(core/skirmish-setup.js 의 loadSkirmishSettings 가 읽는 키 이름과 같다): AI 수(1~7), 소유자 2~8 AI 의 난이도(1 쉬움·2 보통·3 어려움)와 동맹(0/1), 금지 유닛 이름 목록(쉼표 구분, 최대 5개). (2026-11-20 WB04-E1102)
    skirmishAiCount: Object.freeze({ kind: 'integer', fallback: 1 }),
    ...Object.fromEntries(Array.from({ length: 7 }, (_, index) => index + 2).flatMap((owner) => [
        [`skirmishAi${owner}Diff`, Object.freeze({ kind: 'integer', fallback: 2 })],
        [`skirmishAi${owner}Ally`, Object.freeze({ kind: 'toggle', fallback: 0 })],
    ])),
    skirmishBans: Object.freeze({ kind: 'text', fallback: '' }),
});

// 'text' 종류가 받는 문자열의 최대 길이이다(금지 유닛 5개의 이름과 쉼표가 충분히 들어간다). (2026-11-20 WB04-E1102)
export const TEXT_MAX_LENGTH = 200;

// 설정 키 이름을 대소문자 무시로 정식 이름(SETTING_DEFINITIONS 의 키)으로 바꾼다. 설정 키가 아니면 null 이다.
// 게임 데이터 설정 층은 키의 대소문자를 가리지 않으므로, 그쪽에서 쓰인 이름(`SOUND` 등)을 이 모듈의 키로 되돌릴 때 쓴다. (2026-10-30 WB03-H)
export function findSettingKey(name) {
    const lower = String(name).toLowerCase();
    return Object.keys(SETTING_DEFINITIONS).find((key) => key.toLowerCase() === lower) ?? null;
}

// 값을 키의 종류에 맞게 정리한다. toggle 은 참/거짓을 1/0 으로, volume 은 1~5 의 정수만, integer 는 부호 있는 32비트 범위의 정수(또는 `-` 가 붙을 수 있는 십진 문자열)만 받는다.
// 맞지 않으면 null 이다. (2026-10-29 WB03-F, 2026-10-30 WB03-J: integer 종류 추가)
export function normalizeSetting(key, value) {
    const definition = SETTING_DEFINITIONS[key];
    if (!definition) return null;
    if (definition.kind === 'unsignedToggle' || definition.kind === 'longPressMs') {
        // CPP ParseLongPressConfigInt처럼 문자열 전체가 부호 없는 십진수인 경우에만 읽는다.
        const number = typeof value === 'string' && /^[0-9]+$/u.test(value) ? Number(value) : value;
        if (!Number.isInteger(number) || number < 0 || number > INTEGER_MAX) return null;
        if (definition.kind === 'unsignedToggle') return number === 0 ? 0 : 1;
        return LONG_PRESS_MS_CHOICES.includes(number) ? number : null;
    }
    if (definition.kind === 'basic') return 0; // 저장·불러오기·직접 설정이 향상 잠금을 우회하지 않게 한다.
    if (definition.kind === 'toggle') {
        if (value === true || value === 1 || value === '1') return 1;
        if (value === false || value === 0 || value === '0') return 0;
        return null;
    }
    if (definition.kind === 'text') return typeof value === 'string' && value.length <= TEXT_MAX_LENGTH && /^[A-Za-z0-9_,]*$/u.test(value) ? value : null;
    if (definition.kind === 'integer') {
        const integer = typeof value === 'string' && /^-?\d+$/.test(value) ? Number(value) : value;
        return Number.isInteger(integer) && integer >= INTEGER_MIN && integer <= INTEGER_MAX ? integer : null;
    }
    const number = typeof value === 'string' && /^\d+$/.test(value) ? Number(value) : value;
    return Number.isInteger(number) && number >= VOLUME_STEP_MIN && number <= VOLUME_STEP_MAX ? number : null;
}

// 브라우저 문서의 로컬 저장소를 안전하게 얻는다. 접근만 해도 예외가 나는 환경(차단·개인 창)에서는 null 이다. view 는 문서의 window 이다. (2026-10-29 WB03-F)
export function getLocalStorage(view) {
    try {
        return view?.localStorage ?? null;
    } catch (error) {
        return null;
    }
}

// 길게 누르기 Tell의 정확한0/1 또는 시간 선택지만 읽는다. 부호·공백·선행0은 거부한다.
export function parseLongPressTarget(target) {
    const match = /^patch1101\.setlongpress(ms)?\((0|1|1000|1500|2000|2500|3000)\)$/iu.exec(String(target ?? '')); // 명령 전체를 검증한다.
    if (!match) return null;
    const value = Number(match[2]); // 숫자 문법이 검증된 설정값이다.
    if (match[1]) return LONG_PRESS_MS_CHOICES.includes(value) ? { key: 'longPressRightClickMs', value } : null;
    return value <= 1 ? { key: 'longPressRightClick', value } : null;
}

// 설정 모음이다. 모든 키는 항상 값을 가진다(저장된 값이 없으면 기본값).
// 사용: const settings = new Settings({ storage: getLocalStorage(window) }); settings.get('sound'); settings.toggle('music'); settings.set('soundVolume', 4).
// set·toggle 은 값이 바뀌면 저장하고 onChange(키, 새 값, 이전 값)를 부른다. 저장에 실패해도 값은 바뀐다(persisted 가 false 가 된다). (2026-10-29 WB03-F)
export class Settings {
    // storage 는 getItem/setItem 을 가진 저장소(없으면 null: 저장 없음)이고, onChange 는 변경 통지 콜백이다.
    constructor({ storage = null, key = SETTINGS_STORAGE_KEY, onChange = null } = {}) {
        // 저장소 객체이다. 없으면 저장하지 않는다.
        this.storage = storage;
        // 저장소 항목 이름이다.
        this.key = key;
        // 변경 통지 콜백이다.
        this.onChange = onChange;
        // 키 → 현재 값이다.
        this.values = {};
        // 마지막 저장(또는 불러오기)이 성공했는지 여부이다. 저장소가 없으면 false 이다.
        this.persisted = false;
        // 불러오면서 버린 내용이 있는지(손상·다른 버전·잘못된 값) 알리는 사유이다. 없으면 null.
        this.loadProblem = null;
        // 파일 저장소에서는 선택한 길게 누르기 값만 기존 설정에 반영한다.
        this._longPressWrites = new Set();
        this._reset();
        this.load();
    }

    // 모든 값을 기본값으로 되돌린다(저장하지 않음). (2026-10-29 WB03-F)
    _reset() {
        // 모든 설정 항목의 값을 정의된 기본값으로 바꾼다.
        for (const [key, definition] of Object.entries(SETTING_DEFINITIONS)) this.values[key] = definition.fallback;
    }

    // 저장소에서 값을 읽는다. 읽을 수 없거나 형식·버전이 맞지 않으면 기본값으로 시작한다. 알 수 없는 키·잘못된 값은 그 항목만 버린다. (2026-10-29 WB03-F)
    load() {
        this.loadProblem = null;
        if (!this.storage) return;
        let text = null;
        try {
            text = this.storage.getItem(this.key);
        } catch (error) {
            this.loadProblem = '저장소를 읽을 수 없습니다';
            return;
        }
        this.persisted = true;
        if (text === null || text === undefined) return;
        let parsed = null;
        try {
            parsed = JSON.parse(text);
        } catch (error) {
            this.loadProblem = '저장된 설정이 손상되었습니다';
            return;
        }
        if (!parsed || typeof parsed !== 'object' || parsed.version !== SETTINGS_VERSION || !parsed.values || typeof parsed.values !== 'object') {
            this.loadProblem = '저장된 설정의 버전이 맞지 않습니다';
            return;
        }
        // 알려진 키만 정리해 받아들인다.
        for (const key of Object.keys(SETTING_DEFINITIONS)) {
            const value = normalizeSetting(key, parsed.values[key]);
            if (value !== null) this.values[key] = value;
            else if (key in parsed.values) this.loadProblem = `저장된 '${key}' 값이 올바르지 않아 기본값을 씁니다`;
        }
        // 옛 FPS 키를 저장소에서도 버리고 잠긴 향상/무효 모드는 기본으로 이행한다. 다른 설정·진행은 유지한다.
        if (Object.hasOwn(parsed.values, 'maxFPS') || (Object.hasOwn(parsed.values, 'frameQuality') && parsed.values.frameQuality !== 0)) this.save();
    }

    // 현재 값을 저장소에 쓴다. 성공하면 true 이다(저장소가 없거나 쓰기가 막히면 false). (2026-10-29 WB03-F)
    save() {
        if (!this.storage) {
            this.persisted = false;
            return false;
        }
        try {
            const values = { ...this.values }; // 저장소에 전달할 현재 값의 독립 사본이다.
            if (this.storage.selectiveLongPressWrites) {
                // 명시 선택하지 않은 키는 파일 저장소가 기존 원문이나 키 부재를 유지한다.
                for (const key of ['longPressRightClick', 'longPressRightClickMs']) if (!this._longPressWrites.has(key)) delete values[key];
            }
            this.storage.setItem(this.key, JSON.stringify({ version: SETTINGS_VERSION, values }));
            this._longPressWrites.clear();
            this.persisted = true;
        } catch (error) {
            this.persisted = false;
        }
        return this.persisted;
    }

    // 키의 현재 값이다. 모르는 키는 undefined 이다.
    get(key) {
        return this.values[key];
    }

    // 값을 바꾼다. 알 수 없는 키·잘못된 값이면 false, 같은 값이면 저장하지 않고 false, 바뀌면 저장하고 통지한 뒤 true 이다.
    // persist 가 false 이면 저장하지 않고 메모리에서만 바꾼다(호스트가 준 임시 값). (2026-10-29 WB03-F)
    set(key, value, { persist = true } = {}) {
        const next = normalizeSetting(key, value);
        if (next === null) return false;
        const previous = this.values[key];
        if (next === previous) return false;
        this.values[key] = next;
        if (persist && (key === 'longPressRightClick' || key === 'longPressRightClickMs')) this._longPressWrites.add(key);
        if (persist) this.save();
        try {
            this.onChange?.(key, next, previous);
        } catch (error) {
            console.error('Netstorm: 설정 변경 통지에서 예외가 발생했습니다.', error);
        }
        return true;
    }

    // 메뉴에서 현재 기본값을 직접 선택해도 파일에 선택 사실을 기록한다.
    setExplicit(key, value) {
        const next = normalizeSetting(key, value); // 저장할 수 있는 선택지인지 먼저 확인한다.
        if (next === null) return false;
        if (this.storage?.selectiveLongPressWrites && (key === 'longPressRightClick' || key === 'longPressRightClickMs') && this.values[key] === next) {
            this._longPressWrites.add(key); this.save(); return false;
        }
        return this.set(key, next);
    }

    // toggle 키를 뒤집는다. 바뀐 새 값(0/1)을 돌려주며, toggle 이 아니면 null 이다. (2026-10-29 WB03-F)
    toggle(key) {
        if (SETTING_DEFINITIONS[key]?.kind !== 'toggle') return null;
        this.set(key, this.values[key] ? 0 : 1);
        return this.values[key];
    }

    // 모든 값의 사본이다(원본 options.cfg 의 키 이름 그대로). 게임 데이터 설정 층에 넣을 때 쓴다. (2026-10-29 WB03-F)
    snapshot() {
        return { ...this.values };
    }
}
