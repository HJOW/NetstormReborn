// 메인 메뉴 펼침 메뉴(Help·Options)의 항목 정의를 만드는 모듈이다. 항목 순서·라벨·체크 규칙은 원본 스크린샷(mainMenu - Help/Options*.png)과
// cpppj RawGameMenus::Options(원본 004cc6a0 계열의 항목 작성)·RawGameMenuBar(About 하위)를 따른다.
//  - Options: [Direct Draw / Full Screen, Resolution >] | [Sound On, Play Music, Wind Noise, Speaker Swap L/R, Sound Effect Volume >, Music Volume >]
//             | [Edge Scroll in Fullscreen, Auto-Demo, Tell Tips at Startup, Pause - Shift-F9] | [Pass Server Diagnostic]  (| 는 구분선)
//  - Help:    [General Help - F1, Technical Help, Version]  (구분선 없음)
// 켜짐 표시(파란 점)는 토글 값이 1 일 때와 음량 하위 목록의 현재 단계에만 붙는다(docs/screens/options-menu.md).
// 웹 판본은 원본 항목 중 웹에서 의미가 없는 것을 뺀다(includeAll 이 참이면 모두 만든다. 원본 스크린샷 비교용):
//  - Direct Draw / Full Screen·Resolution(해상도·전체화면 설정은 웹 제외, AGENTS.md), Pass Server Diagnostic(멀티플레이·방화벽 진단),
//    Pause(메인 메뉴에는 멈출 게임이 없음), Technical Help(외부 help.exe 실행).
// 명령은 { name, argument } 이며 Toggle(설정 키 뒤집기)·Volume(`키=단계`)·Tell(대화상자 열기)·F1Help(일반 도움말 창, 2026-10-30 WB03-G 에서 구현) 등이다. (2026-10-29 WB03-F)

import { frameQualityChoices } from '../core/frame-rate-option.js';
import { languageChoices } from '../platform/language-choice.js';
import { difficultyChoices, readDifficultyUnlocks } from '../core/difficulty-option.js';
import { LONG_PRESS_MS_CHOICES } from '../platform/settings.js';
import { MOD_PANEL_TARGET, modPanelTexts } from './mod-panel.js';
import { SETTINGS_LOAD_TARGET, SETTINGS_COPY_TARGET, settingsTransferTexts } from './settings-transfer-panel.js';

// 메뉴 항목 정의 도우미들이다. (2026-10-29 WB03-F)
const command = (name, argument) => Object.freeze({ name, argument });
// 메뉴의 구분선 항목 정의를 만든다.
const separator = () => ({ kind: 'separator' });
// 라벨과 명령, 활성 여부를 가진 글자 메뉴 항목을 만든다.
const text = (label, name, argument, enabled = true) => ({ kind: 'text', label, command: command(name, argument), enabled });
// 라벨·체크 상태·명령을 가진 체크 메뉴 항목을 만든다.
const check = (label, checked, name, argument) => ({ kind: 'check', label, checked: Boolean(checked), command: command(name, argument) });

// 토글 항목이다. 설정 값이 1 이면 켜짐 표시가 붙고, 누르면 설정 키를 뒤집는다. (2026-10-29 WB03-F)
const toggle = (settings, key, label) => check(label, settings.get(key) === 1, 'Toggle', key);

// 음량 하위 목록이다. Volume 1~5 중 현재 단계에 표시가 붙고, 누르면 그 단계가 된다. (2026-10-29 WB03-F)
function volumeItems(settings, key) {
    const items = [];
    // 1~5 단계를 차례로 만든다.
    for (let step = 1; step <= 5; step += 1) items.push(check(`Volume ${step}`, settings.get(key) === step, 'Volume', `${key}=${step}`));
    return items;
}

// 출력 프레임 하위 목록이다. 웹은 기본 체크와 향상 잠금을 실제 입력 가능 여부에 연결한다.
function frameQualityItems() {
    return frameQualityChoices().map((quality) => ({ ...check(quality.label, quality.checked, 'Tell', `Patch1101.SetFrameQuality(${quality.number})`), enabled: quality.enabled }));
}

// 언어(Language) 하위 목록이다. English·한국어 중 현재 언어에 표시가 붙고, 누르면 Tell 대상 `Patch1101.SetLanguage(n)` 이 된다. 이름은 각 언어 자신의 표기라 번역하지 않는다. (2026-11-20 WB04-E1095)
function languageItems(language) {
    return languageChoices(language).map((choice) => check(choice.label, choice.checked, 'Tell', `Patch1101.SetLanguage(${choice.number})`));
}

// 난이도(Difficulty) 하위 목록이다. Easy·Normal·Hard 중 현재 난이도(없으면 보통)에 표시가 붙고, 누르면 Tell 대상 `Patch1101.SetDifficulty(n)` 이 된다. 라벨은 번역 대상이다. (2026-11-20 WB04-E1096)
function difficultyItems(settings, language) {
    return difficultyChoices(settings.get('difficulty'), readDifficultyUnlocks((key) => settings.get(key)), language).map((choice) => check(choice.label, choice.checked, 'Tell', `Patch1101.SetDifficulty(${choice.number})`));
}

// 해상도 하위 목록(원본 세 값)이다. 웹에서는 만들지 않으며 스크린샷 비교(includeAll)에서만 쓴다. 현재 값은 1024 by 768 이다. (2026-10-29 WB03-F)
function resolutionItems() {
    return [
        check('640 by 480', false, 'Tell', 'SETSIZE(640,480)'),
        check('800 by 600', false, 'Tell', 'SETSIZE(800,600)'),
        check('1024 by 768', true, 'Tell', 'SETSIZE(1024,768)'),
    ];
}

// 빈 묶음을 빼고 묶음 사이에 구분선을 넣어 한 줄 배열로 합친다. (2026-10-29 WB03-F)
function joinGroups(groups) {
    const items = [];
    // 비어 있지 않은 묶음마다 앞에 구분선을 넣는다(첫 묶음 제외).
    for (const group of groups.filter((entry) => entry.length > 0)) {
        if (items.length > 0) items.push(separator());
        items.push(...group);
    }
    return items;
}

// Options 펼침 메뉴의 항목 정의를 만든다. settings 는 Settings(platform/settings.js)이다.
// includeAll 이 참이면 원본 항목(Direct Draw·Resolution·Pause·Pass Server Diagnostic)도 만든다. 원본 메인 메뉴 상태: 서버 진단 미통과, 일시정지 아님. (2026-10-29 WB03-F)
// resolutions는 실제 표시 제공자의 선택 목록이다. 기본 빈 목록은 웹의 기존 메뉴를 유지한다.
export function buildOptionsItems(settings, { includeAll = false, language = 'english', resolutions = [], screenMode = null, hostOptions = [] } = {}) {
    return joinGroups([
        // 호스트가 실제 전체화면 장치를 제공할 때만 현재 모드에 맞는 행을 만든다.
        screenMode ? [text(screenMode.fullScreen ? 'Window Mode' : 'Direct Draw / Full Screen', 'Tell', screenMode.fullScreen ? 'Patch1101.WindowMode' : 'DirectDrawManager')] : [],
        resolutions.length ? [{ kind: 'submenu', label: 'Resolution', items: resolutions.map((size) => check(size.label, size.checked, 'Tell', `SETSIZE(${size.width},${size.height})`)) }] : [],
        // 호스트가 실제로 제공한 선택 행만 추가하며 기본 웹의 목록은 바꾸지 않는다.
        hostOptions.map((option) => ({ ...check(option.label, option.checked, 'Tell', option.target), enabled: option.enabled !== false })),
        includeAll ? [text('Direct Draw / Full Screen', 'Tell', 'DirectDrawManager'), { kind: 'submenu', label: 'Resolution', items: resolutionItems() }] : [{ kind: 'submenu', label: 'Language', items: languageItems(language) }, { kind: 'submenu', label: 'Frame Output', items: frameQualityItems() }, { kind: 'submenu', label: 'Difficulty', items: difficultyItems(settings, language) }],
        [
            toggle(settings, 'sound', 'Sound On'),
            toggle(settings, 'music', 'Play Music'),
            toggle(settings, 'playWind', 'Wind Noise'),
            toggle(settings, 'swapLeftRightSpeakers', 'Speaker Swap L/R'),
            { kind: 'submenu', label: 'Sound Effect Volume', items: volumeItems(settings, 'soundVolume') },
            { kind: 'submenu', label: 'Music Volume', items: volumeItems(settings, 'musicVolume') },
        ],
        [
            toggle(settings, 'edgeScroll', 'Edge Scroll in Fullscreen'),
            toggle(settings, 'autoDemo', 'Auto-Demo'),
            toggle(settings, 'tellTips', 'Tell Tips at Startup'),
            // 추가 설정은 현대 메인 Options에서만 제공하며 원본 비교/ESC 메뉴에는 넣지 않는다.
            ...(includeAll ? [] : [
                check('Long Press Right Click', settings.get('longPressRightClick') !== 0, 'Tell', `Patch1101.SetLongPress(${settings.get('longPressRightClick') === 0 ? 1 : 0})`),
                { kind: 'submenu', label: 'Long Press Time', items: LONG_PRESS_MS_CHOICES.map(milliseconds => check(`${(milliseconds / 1000).toFixed(1)} sec`, settings.get('longPressRightClickMs') === milliseconds, 'Tell', `Patch1101.SetLongPressMs(${milliseconds})`)) },
            ]),
            ...(includeAll ? [check('Pause - ~iShift-F9~.', false, 'Pause', '0')] : []),
        ],
        includeAll ? [check('Pass Server Diagnostic ', false, 'Tell', 'ChangeFirewall')] : [],
        // 마지막 행은 초기화를 직접 실행하지 않고 게임 안 확인 창(Tell `Patch1101.ResetAll`)을 연다(cpppj 15차). 확정은 그 창의 단추가 한다. (2026-11-23 WB04-E1251)
        includeAll ? [] : [text(modPanelTexts(language).menu, 'Tell', MOD_PANEL_TARGET), text('Reset All', 'Tell', 'Patch1101.ResetAll'), text(settingsTransferTexts(language).load, 'Tell', SETTINGS_LOAD_TARGET), text(settingsTransferTexts(language).copy, 'Tell', SETTINGS_COPY_TARGET)],
    ]);
}

// Help 펼침 메뉴의 항목 정의를 만든다. includeAll 이 참이면 외부 도움말 실행 항목(Technical Help)도 만든다. (2026-10-29 WB03-F)
// 메인 메뉴의 Help 목록은 구분선 없이 세 행이 붙어 있다(스크린샷 높이 51 = 3×17). 게임 안 맨 위 메뉴 막대의 About 하위에는 Technical Help 와 Version 사이에 구분선이 있다.
// technicalHelpAvailable 은 Technical Help 행의 활성 여부이다. 원본은 기술 도움말 프로그램이 설치돼 있을 때만 활성으로 만든다(cpppj ClientTechnicalHelpAvailable).
// 기본값 true 는 원본 스크린샷(설치본, 활성)과 비교할 때이고, cpppj 오라클과 비교하는 원본 비교 모드는 웹에 그 프로그램이 없으므로 false 를 넘긴다. (2026-11-07 WB02-H)
// knowledge 가 참이면 일반 도움말 바로 아래에 지식(Knowledge) 행을 넣는다. 원본에 없는 행이라 원본 비교용 목록(includeAll)에서는 기본으로 뺀다. 기술 도움말이 있는 호스트는 두 값을 모두 참으로 넘긴다. (2026-12-30 WB04-E3072)
export function buildHelpItems({ includeAll = false, technicalHelpAvailable = true, knowledge = !includeAll } = {}) {
    return joinGroups([
        [text('General Help - ~iF1~.', 'F1Help', '0'), ...(knowledge ? [text('Knowledge', 'Knowledge', '0')] : []), ...(includeAll ? [text('Technical Help', 'TechnicalHelp', '0', technicalHelpAvailable)] : []), text('Version', 'Tell', 'About')],
    ]);
}

// 항목 정의의 라벨을 번역 함수로 바꾼 새 목록을 만든다(하위 목록도 같게). 구분선과 명령은 그대로 둔다.
// 원본은 메뉴 라벨을 번역표로 조회한 뒤 메뉴에 넣는다(영어는 원문 그대로). 번역 키는 `~i` 같은 글자 모양 표시까지 포함한 원문 전체이다. (2026-10-31 WB03-N)
function translateItems(items, translate) {
    // 항목마다 라벨을 번역하고 하위 목록이 있으면 안쪽도 번역한다.
    return items.map((item) => {
        if (item.kind === 'separator') return item;
        const translated = { ...item, label: translate(item.label) };
        if (item.items) translated.items = translateItems(item.items, translate);
        return translated;
    });
}

// 메인 메뉴 버튼의 menu 대상 이름('help'·'options')으로 항목 정의를 만든다. 모르는 이름이면 null 이다. (2026-10-29 WB03-F)
// options.translate(원문) 가 있으면 모든 라벨을 번역한다(한국어 번역표 조회). 생략하면 영어 원문이다. (2026-10-31 WB03-N)
export function buildPopupItems(target, settings, options = {}) {
    let items = null;
    if (target === 'options') items = buildOptionsItems(settings, options);
    else if (target === 'help') items = buildHelpItems(options);
    if (items && options.translate) return translateItems(items, options.translate);
    return items;
}
