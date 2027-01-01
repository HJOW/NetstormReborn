// 원본 메인 메뉴 화면(구름 배경 + 타이틀 GIF + 돌 버튼 두 줄)을 복원하는 모듈이다.
// 원본 주소: 메인 메뉴 Gump 생성 004d0120(버튼 9칸), 배치 004ce940(가상 +0x20), 위치 004d0530, 버튼 사건 004cebf0,
//            타이틀 배경 Gump 배치(UberGump 생성자의 titleMenu 이미지), 구름 파일 00470bb0(CloudFileSpec).
// 배치 규칙(004ce940):
//  1) 모든 버튼을 글자에 맞춰 크기를 정한 뒤(폭=글자 폭+12) 가장 넓은 폭을 모든 버튼에 쓴다.
//  2) 윗줄은 0~3번 칸, 아랫줄은 4번 이후 칸이며, 빈 칸(null)은 건너뛰고 각 줄을 화면 가로 가운데에 놓는다(간격 4).
//  3) 윗줄 y = 화면높이/3 + 55, 아랫줄 y = 화면높이/3 + 78 이다(1024×768 에서 311 / 334).
// 웹 판본은 원본이 CD 없을 때 Intro 칸을 비우는 것과 같은 방식으로 Multiplayer·Edit·Quit 칸을 비운다(웹에서 쓸 수 없거나 구현하지 않는 기능).
// 그 결과 윗줄은 Campaign·Demo·Help 3개, 아랫줄은 Credits·Options 2개이며 각 줄은 가로 가운데에 놓인다.
// 버튼 폭은 cpppj 기본8개 메뉴의 라벨을 함께 측정한다. 긴 멀티플레이어 버튼을 숨겨도 한국어 폭이84에서48로 줄어들지 않게 한다.
// (2026-10-23 WB03-M1: 메인 메뉴 화면 복원, 2026-10-28 WB: Edit 칸을 웹 제외로 변경)
import { paintMenuTitle } from '../render/menu-title-color.js'; // 클릭 전/메인 메뉴가 같은 고해상도 색을 사용한다.
import { StoneButton, ftol, stoneButtonPoint } from './stone-button.js';
import { CURSOR_NORMAL } from './cursor.js';
import { fitImageToHeight } from '../render/indexed-surface.js'; // 메인 메뉴와 클릭 시작 화면이 같은 비율 확대 그림을 공유한다.

// 원본 메인 메뉴의 버튼 칸 9개(원본 004d0120 의 생성 순서)이다.
//  - label: 원본 라벨(번역 조회 전 원문, 영어 번역표는 원문 그대로)이다.
//  - command: 실행 시 메뉴가 알리는 명령이다. type 은 원본 동작 종류, target 은 원본 Tell 섹션/메뉴 이름이다.
//  - web: 웹 판본에서 버튼을 만드는지 여부다. false 인 칸은 원본의 빈 칸(null)처럼 배치에서 빠진다.
//  - popupDy: menu 명령(펼침 메뉴)의 왼쪽 위 모서리 y 를 버튼 위쪽에서 얼마나 옮길지다. x 는 버튼 가로 가운데(절삭)이다.
//    원본 스크린샷에서 타이틀 그림으로 구한 클라이언트 원점 기준 측정값(1024×768, 8버튼 배치): Help 팝업 (630,311) = 버튼 (593,311) + (37, 0),
//    Options 팝업 (551,294) = 버튼 (514,334) + (37, -40). 두 값 모두 질감 위상까지 일치해(평균 차이 2.5~4.6, 이웃 위치는 20 이상) 확정이다.
//    -40 이 어떤 규칙에서 나오는지는 알 수 없다(두 번째 줄 버튼의 팝업이 17px 행 두 개 반 위에서 시작함). 알려진 두 경우만 측정값을 쓴다.
//  - note: web=false 인 이유다.
// 사용: createMainMenuButtons(MAIN_MENU_SLOTS) 로 칸 배열을 만든다. (2026-10-23 WB03-M1, 2026-10-28 WB: Edit web=false)
export const MAIN_MENU_SLOTS = Object.freeze([
    Object.freeze({ label: 'Campaign', command: Object.freeze({ type: 'tell', target: 'UCampaign' }), web: true }),
    Object.freeze({ label: 'Multiplayer', command: Object.freeze({ type: 'multiplayer' }), web: false, note: '웹 판본은 멀티플레이를 구현하지 않는다(AGENTS.md).' }),
    Object.freeze({ label: 'Demo', command: Object.freeze({ type: 'tell', target: 'Demoville' }), web: true }),
    Object.freeze({ label: 'Help', command: Object.freeze({ type: 'menu', target: 'help' }), web: true, popupDy: 0 }),
    Object.freeze({ label: 'Edit', command: Object.freeze({ type: 'edit' }), web: false, note: '편집 제공자(canEdit)가 연결된 페이지에서만 만든다. 웹 페이지는 platform/web-editor.js 가 제공한다(23차, 2027-01-01 WB04-E3090). 원본 8버튼 비교(includeAll)에서는 항상 만든다.' }),
    Object.freeze({ label: 'Intro', command: Object.freeze({ type: 'intro' }), web: false, note: '원본도 게임 CD 가 있을 때만 만든다(DAT_0054db98).' }),
    Object.freeze({ label: 'Credits', command: Object.freeze({ type: 'tell', target: 'Credits' }), web: true }),
    Object.freeze({ label: 'Options', command: Object.freeze({ type: 'menu', target: 'options' }), web: true, popupDy: -40 }),
    Object.freeze({ label: 'Quit', command: Object.freeze({ type: 'quit' }), web: false, note: '웹에서는 프로그램을 종료할 수 없다.' }),
]);

// 버튼 사이 간격(float 4.0, 원본 상수 00502314)이다. (2026-10-23 WB03-M1)
const BUTTON_GAP = 4;

// 줄 가운데 맞춤 계수(float 0.5, 원본 상수 00500ee4)이다. (2026-10-23 WB03-M1)
const CENTER_FACTOR = 0.5;

// 윗줄에 들어가는 칸 수(0~3번)이다. 나머지 칸은 모두 아랫줄이다. (2026-10-23 WB03-M1)
const FIRST_ROW_SLOTS = 4;

// 화면높이/3 에 더하는 윗줄·아랫줄 y 오프셋(0x37, 0x4e)이다. (2026-10-23 WB03-M1)
// 와이드 보정을 적용하는 화면 높이 한계(이 값을 넘으면 와이드)이다. (2026-11-22 WB04-E1224)
const WIDE_HEIGHT = 800;
const FIRST_ROW_OFFSET = 0x37;
const SECOND_ROW_OFFSET = 0x4e;

// 칸 정의 배열로 버튼 칸 배열을 만든다. includeAll 이 true 면 원본처럼 Intro 를 뺀 8개를, false 면 웹 판본(web=true)만 만든다.
// 빈 칸은 null 로 남겨 배치 규칙이 원본 빈 칸 처리와 같게 동작하게 한다. (2026-10-23 WB03-M1)
// translate(원문)는 번역 함수, encode(문구)는 FontSet 부호화 함수다. canQuit은 실제 종료 제공자가 연결됐을 때만 true이며 웹 기본값은false다.
// (2026-10-31 WB03-N: 한국어 라벨 번역·부호화 추가)
export function createMainMenuButtons(slots = MAIN_MENU_SLOTS, includeAll = false, { translate = (text) => text, encode, canQuit = false, canEdit = false, canMultiplayer = false, canIntro = false } = {}) {
    return slots.map((slot) => {
        // canIntro는 현재 언어의 인트로 영상을 재생할 수 있는 호스트에서만 참이다. (2026-12-26 E3035)
        const enabled = includeAll ? slot.label !== 'Intro' : slot.web || (canQuit && slot.command.type === 'quit') || (canEdit && slot.command.type === 'edit') || (canMultiplayer && slot.command.type === 'multiplayer') || (canIntro && slot.command.type === 'intro');
        return enabled ? new StoneButton({ label: slot.label, command: slot.command, display: translate(slot.label), encode }) : null;
    });
}

// 한 줄의 전체 폭 누적값을 원본 순서(0.0 부터 각 버튼 폭+4 를 float32 로 더함)로 계산한다. (2026-10-23 WB03-M1)
function rowTotal(buttons) {
    let total = 0;
    // 줄에 속한 버튼마다 폭과 간격을 더한다. 빈 칸은 건너뛴다.
    for (const button of buttons) if (button) total = Math.fround(Math.fround(total + button.baseWidth) + BUTTON_GAP);
    return total;
}

// 한 줄의 버튼들을 가운데 맞춰 붙인다. 시작 x = (화면폭 - (누적값 - 4)) × 0.5 이고, 버튼마다 폭+4 만큼 오른쪽으로 옮긴다. (2026-10-23 WB03-M1)
function placeRow(buttons, screenWidth, y) {
    let x = Math.fround((screenWidth - Math.fround(rowTotal(buttons) - BUTTON_GAP)) * CENTER_FACTOR);
    // 빈 칸을 건너뛰며 버튼을 차례로 붙인다.
    for (const button of buttons) {
        if (!button) continue;
        button.attach(x, y);
        x = Math.fround(Math.fround(x + button.baseWidth) + BUTTON_GAP);
    }
}

// 원본 004ce940 의 메인 메뉴 버튼 배치를 실행한다. buttons 는 칸 배열(null 허용), font 는 측정용 원본 글꼴이다.
// 크기 맞춤 → 최대 폭 통일 → 윗줄(0~3번)·아랫줄(4번 이후) 가운데 배치 순서이며, 위치는 float32 로 저장된다.
// 사용: layoutMainMenuButtons(buttons, font, 1024, 768) 뒤 각 버튼의 bounds() 로 화면 위치를 읽는다. widthReferences는 표시하지 않고 공통 폭만 측정할 기준 버튼이다. (2026-10-23 WB03-M1)
// fonts(FontSet)는 한국어 라벨을 유니코드 글꼴로 잴 때 필요하다(영어 라벨만 있으면 생략 가능). (2026-10-31 WB03-N)
// extras 는 homepage.js 가 더한 버튼 { row, button } 목록이다. 각 줄의 원본 버튼 뒤에 붙고, 문구가 길면 공통 폭도 함께 넓어진다. 비어 있으면 배치는 전과 같다. (2026-12-30 WB04-E3071)
export function layoutMainMenuButtons(buttons, font, screenWidth, screenHeight, fonts = null, widthReferences = [], extras = []) {
    const added = (row) => extras.filter((entry) => entry.row === row).map((entry) => entry.button); // 해당 줄에 더한 버튼이다.
    let widest = 0;
    // 실제 버튼과 cpppj 전체 메뉴의 기준 라벨을 같은 글꼴로 재고 가장 넓은 기본 폭을 찾는다.
    for (const button of [...buttons, ...added(1), ...added(2), ...widthReferences]) {
        if (!button) continue;
        button.fitToText(font, fonts);
        if (widest < button.baseWidth) widest = button.baseWidth;
    }
    // 모든 버튼에 같은 폭을 쓴다(배율 적용 폭도 함께 갱신).
    for (const button of [...buttons, ...added(1), ...added(2)]) if (button) button.setBaseWidth(widest);
    // 원문은 y = 화면높이/3 + 55(윗줄)·+78(아랫줄)이다. 높이 800 이하는 그대로이고, 4차 와이드(높이 800 초과)에서는 같은 식이 버튼을 가운데 타이틀(640×480) 로고 위로 올리므로
    // 그림 기준 같은 위치(((높이-480)/2 + 112) + 55/78)를 쓴다(cpppj RawButtonControls::LayoutMainMenuControls 와 같은 Windows 10/11 와이드 호환 처리). (2026-11-22 WB04-E1224)
    const baseline = screenHeight > WIDE_HEIGHT ? Math.trunc((screenHeight - 480) / 2) + 112 : Math.trunc(screenHeight / 3);
    placeRow([...buttons.slice(0, FIRST_ROW_SLOTS), ...added(1)], screenWidth, baseline + FIRST_ROW_OFFSET);
    placeRow([...buttons.slice(FIRST_ROW_SLOTS), ...added(2)], screenWidth, baseline + SECOND_ROW_OFFSET);
}

// 타이틀 GIF 의 화면 위치를 구한다. 원본은 float(화면폭/2) - 그림폭×0.5, float(화면높이/2) - 그림높이×0.5 를 쓰고 정수로 절삭한다.
// 1024×768 에서 640×480 타이틀은 (192,144) 에 놓인다. (2026-10-23 WB03-M1)
export function titlePosition(screenWidth, screenHeight, image) {
    const x = Math.fround(Math.trunc(screenWidth / 2) - image.width * CENTER_FACTOR);
    const y = Math.fround(Math.trunc(screenHeight / 2) - image.height * CENTER_FACTOR);
    return { x: ftol(x), y: ftol(y) };
}

// 메뉴 객체가 만들어지기 전에도 같은 구름·확대 타이틀을 그린다. 클릭 시작 관문과 메인 메뉴가 이 경로를 공유한다.
export function drawMainMenuBackground(surface, resources, title, cloudCache = null) {
    if (cloudCache) surface.tile(cloudCache);
    else if (resources.clouds) surface.tile(resources.clouds);
    else surface.fill(0);
    const position = titlePosition(surface.width, surface.height, title); // 화면 높이를 채운 그림의 가로 중앙 위치다.
    surface.drawImage(title, position.x, position.y);
    if (resources.titleColor) paintMenuTitle(surface.pixels, surface.width, surface.height, resources.titleColor, position, title.height, surface.bounds);
}

// 메인 메뉴 화면이다. 구름 배경·타이틀·버튼을 8비트 표면에 그리고, 왼쪽 버튼 입력을 원본 돌 버튼 규칙으로 처리한다.
// 사용: new MainMenuScreen({ resources, onCommand, onButtonSound }) → resize(w, h) → render(surface).
// 입력은 pointerDown/pointerMove/pointerUp/cancel 에 논리 좌표(정수)를 넘긴다. 키보드는 원본처럼 버튼에 영향을 주지 않는다.
// resources: { font, clouds, title, texture, textureMetrics, shadeMaps, buttonPalette, textContexts }. (2026-10-23 WB03-M1)
export class MainMenuScreen {
    // 화면 자원과 콜백으로 메뉴를 만든다. includeAllButtons 는 원본 비교용으로 8개 버튼을 모두 만들지 여부다.
    constructor({ resources, onCommand = null, onButtonSound = null, includeAllButtons = false, cloudSource = null, canQuit = false, canEdit = false, canMultiplayer = false, canIntro = false, translate = resources.translate }) {
        // 그리기에 쓰는 원본 자원 묶음이다.
        this.resources = resources;
        // 메인 메뉴 배경(Kencloud 구름 캐시)을 주는 콜백이다: `() => { width, height, pixels } | null`. 없거나 null 을 돌려주면 구름 GIF 를 그대로 깐다. (2026-11-24 WB04-E1298)
        this.cloudSource = cloudSource;
        // 버튼을 실행했을 때 명령 객체와 라벨을 받는 콜백이다.
        this.onCommand = onCommand;
        // 버튼을 누르는 순간 button.wav 를 내기 위한 콜백이다.
        this.onButtonSound = onButtonSound;
        // 버튼 칸 배열(빈 칸은 null)이다.
        // 라벨은 자원 묶음의 번역 함수(한국어면 번역표 조회, 영어는 원문)와 글꼴 묶음의 부호화로 만든다. (2026-10-31 WB03-N)
        // 종료 제공자가 연결된 호스트만 Quit 칸을 추가한다. 기본 웹은 기존5버튼을 유지한다.
        this.slots = createMainMenuButtons(MAIN_MENU_SLOTS, includeAllButtons, { translate, encode: (text) => resources.fonts.encode(text), canQuit, canEdit, canMultiplayer, canIntro });
        // cpppj 기본8개 라벨의 폭 측정 전용 버튼이다. 부착·그리기·입력·명령 실행에는 등록하지 않는다.
        this.widthReferenceSlots = createMainMenuButtons(MAIN_MENU_SLOTS, true, { translate, encode: (text) => resources.fonts.encode(text) });
        // homepage.js 가 더한 버튼 { row, button } 목록이다. 기본은 비어 있다. (2026-12-30 WB04-E3071)
        this.extras = [];
        // 화면 가로 크기(논리 픽셀)다.
        this.width = 0;
        // 화면 세로 크기(논리 픽셀)다.
        this.height = 0;
        // 현재 화면 높이에 맞춘 타이틀이다. 원본 자산은 바꾸지 않고 resize에서만 다시 만든다.
        this.titleImage = resources.title;
        // 화면을 다시 합성해야 하는지 여부다. 그림이 바뀔 때 켜고 render 가 끈다.
        this.dirty = true;
        // 열려 있는 Tell 대화상자(TellWindow)다. 없으면 null. 대화상자가 열려 있는 동안에는 메인 메뉴 돌 버튼을 숨기고 입력을 대화상자가 독점한다.
        // (원본 스크린샷: Credits·Campaign·Demo 창이 열리면 메인 메뉴 버튼 두 줄이 보이지 않는다.) (2026-10-28 WB03-D)
        this.dialog = null;
        // 열려 있는 펼침 메뉴(PopupMenu: Help·Options)이다. 없으면 null. 열려 있는 동안 포인터 입력은 모두 펼침 메뉴가 받고(메뉴 밖 누름은 메뉴만 닫음),
        // 메인 메뉴 돌 버튼은 그대로 보인다(원본 스크린샷: 버튼 위에 펼침 메뉴가 겹쳐 보임). (2026-10-29 WB03-F)
        this.popup = null;
    }

    // 펼침 메뉴를 열거나(PopupMenu) 닫는다(null). 바뀌는 순간 진행 중인 돌 버튼 누름은 실행 없이 취소한다. (2026-10-29 WB03-F)
    setPopup(popup) {
        this.cancel();
        this.popup = popup;
        this.dirty = true;
    }

    // 열려 있는 펼침 메뉴를 닫는다(Esc). 열려 있었으면 true 이다. (2026-10-29 WB03-F)
    closePopup() {
        if (!this.popup) return false;
        this.popup = null;
        this.dirty = true;
        return true;
    }

    // 대화상자를 열거나(TellWindow) 닫는다(null). 바뀌는 순간 진행 중인 돌 버튼 누름은 실행 없이 취소하고 현재 화면 크기에 맞춰 대화상자를 다시 맞춘다. (2026-10-28 WB03-D)
    // 대화상자가 열리면 펼침 메뉴는 닫는다. (2026-10-29 WB03-F)
    setDialog(dialog) {
        this.cancel();
        this.popup = null;
        this.dialog = dialog;
        if (dialog) this._fitDialog();
        this.dirty = true;
    }

    // 대화상자를 현재 논리 화면 크기에 맞춰 다시 배치한다(화면 크기가 바뀌었거나 방금 열린 경우). (2026-10-28 WB03-D)
    // 대화상자가 자기 보기 영역의 왼쪽 위 모서리(`screen.left`·`screen.top`, 미션의 지도 영역처럼 HUD 를 뺀 영역)를 이미 갖고 있으면 그 모서리를 지키고 오른쪽·아래 끝만 현재 논리 화면 끝에 맞춘다.
    // 이렇게 하지 않으면 열리는 순간마다 영역이 화면 전체로 되돌아간다. (2026-11-21 WB04-E1131)
    _fitDialog() {
        if (!this.dialog || this.width === 0) return;
        const area = this.dialog.screen, left = area?.left ?? 0, top = area?.top ?? 0;
        this.dialog.screen = left || top ? { left, top, width: this.width - left, height: this.height - top } : { width: this.width, height: this.height };
        this.dialog.fit();
        this.dialog.place();
    }

    // 시간 경과를 알린다(초). 대화상자의 Timeout 기한을 확인한다. 명령이 실행되어 그림이 바뀔 수 있다. (2026-10-28 WB03-D)
    update(nowSeconds) {
        if (this.dialog?.update(nowSeconds)) this.dirty = true;
    }

    // 실제로 만들어진 버튼 목록(빈 칸 제외)이다. homepage.js 가 더한 버튼은 뒤에 온다.
    get buttons() {
        return [...this.slots.filter((button) => button !== null), ...this.extras.map((entry) => entry.button)];
    }

    // homepage.js 가 더한 버튼을 바꿔 넣고 이미 배치한 화면이면 다시 배치한다. definitions 는 HomepageMenu.buttons() 의 목록이다. 진행 중인 누름은 실행 없이 취소한다.
    // 펼침 메뉴와 대화상자는 그대로 둔다. (2026-12-30 WB04-E3071)
    setExtraButtons(definitions) {
        this.cancel();
        this.extras = definitions.map(({ id, text, row, command }) => ({ row, button: new StoneButton({ label: id, command, display: text, encode: (value) => this.resources.fonts.encode(value) }) }));
        if (this.width > 0) this._layoutButtons();
        this.dirty = true;
    }

    // 현재 화면 크기로 원본 버튼과 더한 버튼을 함께 배치한다. (2026-12-30 WB04-E3071: resize 에서 분리)
    _layoutButtons() {
        layoutMainMenuButtons(this.slots, this.resources.font, this.width, this.height, this.resources.fonts, this.widthReferenceSlots, this.extras);
    }

    // 화면 크기에 맞춰 버튼을 다시 배치한다. 진행 중인 누름은 실행 없이 취소한다.
    resize(width, height) {
        this.cancel();
        this.width = width;
        this.height = height;
        this.titleImage = fitImageToHeight(this.resources.title, height);
        // 화면 크기가 바뀌면 펼침 메뉴의 위치 기준이 사라지므로 닫는다. (2026-10-29 WB03-F)
        if (this.popup) this.popup.resize({ width, height });
        this.popup = null;
        this._layoutButtons();
        this._fitDialog();
        this.dirty = true;
    }

    // 화면을 합성한다: 구름 타일(화면 (0,0) 기준) → 타이틀 → 버튼 순서다. 합성 뒤 dirty 를 끈다.
    // 구름 그림이 없으면(원본 크기 검사 실패) 색 번호 0 으로 채운다.
    renderBackground(surface) {
        // 원본 메인 메뉴 배경은 Kencloud 구름 캐시이다. 앱이 `cloudSource` 로 캐시를 주면 그것을 깔고(팔레트 전환이 만든 현재 모양), 아직 없거나 장치가 없으면 구름 GIF 그대로 깐다. (2026-11-24 WB04-E1298)
        drawMainMenuBackground(surface, this.resources, this.titleImage, this.cloudSource?.() ?? null);
    }

    // 같은 확대 배경 위에 현재 버튼·대화창·펼침 메뉴를 그린다. 시작 클릭 화면은 배경만 빌린다.
    render(surface) {
        this.renderBackground(surface);
        // 대화상자가 없을 때만 모든 버튼을 칸 순서대로 그린다(대화상자가 열리면 버튼이 사라진다).
        if (!this.dialog) for (const button of this.buttons) button.draw(surface, this.resources);
        else this.dialog.draw(surface);
        // 펼침 메뉴는 버튼 위에 겹쳐 그린다. (2026-10-29 WB03-F)
        this.popup?.draw(surface);
        this.dirty = false;
    }

    // 왼쪽 버튼 누름을 처리한다. 버튼이 받으면 눌린 모양으로 바꾸고 button.wav 를 낸다. 처리했으면 true.
    pointerDown(x, y) {
        // 펼침 메뉴가 열려 있으면 누름을 모두 펼침 메뉴가 받는다(메뉴 밖 누름은 메뉴만 닫고 버튼에는 전달하지 않음). 행 명령은 누르는 즉시 실행된다. (2026-10-29 WB03-F)
        if (this.popup) {
            this._usePopup((popup) => popup.pointerDown(x, y));
            return true;
        }
        // 대화상자가 열려 있으면 입력을 모두 대화상자가 받는다(모달).
        if (this.dialog) {
            const handled = this.dialog.pointerDown(x, y);
            this.dirty = true;
            return handled;
        }
        // 정수 화면 사각형이 누름 위치를 포함하는 첫 버튼에 누름을 전달한다(버튼끼리는 겹치지 않는다).
        for (const button of this.buttons) {
            if (button.pointerDown(x, y)) {
                this.dirty = true;
                this.onButtonSound?.();
                return true;
            }
        }
        return false;
    }

    // 펼침 메뉴에 조작 하나를 하고 뒤처리를 한다. 명령이 새 대화상자·펼침 메뉴를 열었을 수 있으므로 닫혀 있고 아직 같은 객체이면 비운다. (2026-12-30 WB04-E3074: pointerDown 에서 분리)
    _usePopup(action) {
        const popup = this.popup;
        if (!popup) return;
        action(popup);
        if (this.popup === popup && !popup.isOpen) this.popup = null;
        this.dirty = true;
    }

    // 키보드로 버튼 하나를 누른다(접근성 층). 마우스로 눌렀다 뗀 것과 같은 소리와 명령을 낸다. 펼침 메뉴가 열려 있으면 메뉴만 닫고, 대화상자가 열려 있으면 아무 일도 하지 않는다. (2026-12-30 WB04-E3074)
    activate(button) {
        if (this.dialog || !this.buttons.includes(button) || this.closePopup()) return;
        const rect = button.bounds();
        this.cancel(); this.dirty = true; this.onButtonSound?.();
        this.onCommand?.(button.command, button.label, ['menu', 'homepage'].includes(button.command.type) ? this.popupAnchor(button) : { x: Math.trunc((rect.left + rect.right) / 2), y: Math.trunc((rect.top + rect.bottom) / 2) });
    }

    // 키보드로 펼침 메뉴의 한 행을 누르거나, 단계 level 부터 닫는다(접근성 층). (2026-12-30 WB04-E3074)
    activatePopup(level, row) { this._usePopup((popup) => popup.activate(level, row)); }
    // 펼침 메뉴를 지정한 단계부터 닫는다.
    closePopupLevel(level) { this._usePopup((popup) => popup.closeLevel(level)); }

    // 포인터 이동을 처리한다. 붙잡힌 버튼은 포인터가 안에 있을 때만 눌린 모양을 보인다.
    pointerMove(x, y) {
        if (this.popup) {
            if (this.popup.pointerMove(x, y)) this.dirty = true;
            return;
        }
        if (this.dialog) {
            if (this.dialog.pointerMove(x, y)) this.dirty = true;
            return;
        }
        // 붙잡힌 버튼의 눌린 모양을 현재 위치로 갱신한다.
        for (const button of this.buttons) if (button.broadcast(x, y)) this.dirty = true;
    }

    // 왼쪽 버튼 뗌을 처리한다. 붙잡힌 버튼 안에서 뗐으면 그 버튼의 명령을 실행(onCommand)하고 true 를 돌려준다.
    pointerUp(x, y) {
        // 펼침 메뉴는 누르는 순간 처리했으므로 뗌에는 할 일이 없다. (2026-10-29 WB03-F)
        if (this.popup) return false;
        if (this.dialog) {
            // 명령이 대화상자를 닫거나 바꿀 수 있으므로 뗌 처리 뒤에는 항상 다시 그린다.
            this.dialog.pointerUp(x, y);
            this.dirty = true;
            return false;
        }
        let activated = null;
        // 붙잡힌 버튼을 찾아 붙잡기를 풀고 실행 여부를 받는다.
        for (const button of this.buttons) {
            const wasCaptured = button.captured;
            if (button.pointerUp(x, y)) activated = button;
            if (wasCaptured) this.dirty = true;
        }
        // 세 번째 인자는 펼침 메뉴의 왼쪽 위 기준점이다(menu 명령과 homepage.js 가 더한 버튼일 때, 뒤쪽은 2026-12-30 WB04-E3073). 그 밖의 명령에서는 버튼을 뗀 위치이다. (2026-10-29 WB03-F)
        if (activated) this.onCommand?.(activated.command, activated.label, ['menu', 'homepage'].includes(activated.command.type) ? this.popupAnchor(activated) : { x, y });
        return activated !== null;
    }

    // 버튼이 여는 펼침 메뉴의 왼쪽 위 기준점(논리 좌표)을 구한다: x = 버튼 왼쪽 + 폭의 절반(절삭), y = 버튼 위쪽 + 칸 정의의 popupDy.
    // 원본 측정값(Help (630,311), Options (551,294))과 같은 규칙이다. 칸 정의에 없는 버튼은 popupDy 0 이다. (2026-10-29 WB03-F)
    popupAnchor(button) {
        const rect = button.bounds();
        const slot = MAIN_MENU_SLOTS.find((entry) => entry.command === button.command);
        return { x: rect.left + ftol(button.width * CENTER_FACTOR), y: rect.top + (slot?.popupDy ?? 0) };
    }

    // 라벨로 현재 입력을 받는 조작부의 가운데 화면 좌표를 찾는다. 펼침 메뉴 → 대화상자 → 메인 메뉴 돌 버튼 순서이며(cpppj UberGump::ControlPoint 가
    // 열린 메뉴/HTML 창을 먼저 보고 그다음 메인 버튼을 보는 순서), 펼침 메뉴나 대화상자가 열려 있으면 가려진 메인 버튼은 찾지 않는다. 없으면 null 이다.
    // 자동 검사(tools/headless.mjs)의 라벨 클릭 전용이며 게임 동작에는 쓰지 않는다. (2026-11-07 WB02-H)
    controlPoint(label) {
        if (this.popup) return this.popup.controlPoint(label);
        if (this.dialog) return typeof this.dialog.controlPoint === 'function' ? this.dialog.controlPoint(label) : null;
        return stoneButtonPoint(this.buttons, label);
    }

    // 화면 좌표 위에서 보일 커서 번호를 돌려준다. 펼침 메뉴가 열려 있으면 기본 화살표, 대화상자가 열려 있으면 대화상자가 고르고(링크 위 손·스크롤 가능한 본문 위 상하 화살표),
    // 그 밖(돌 버튼 위 포함)은 기본 화살표이다. 대화상자는 cursorAt 이 없으면 기본이다. 사용: const number = menu.cursorAt(pointer.x, pointer.y); (2026-10-31 WB03-L)
    cursorAt(x, y) {
        if (this.popup || !this.dialog || typeof this.dialog.cursorAt !== 'function') return CURSOR_NORMAL;
        return this.dialog.cursorAt(x, y);
    }

    // 진행 중인 누름을 실행 없이 취소한다(포커스 상실·탭 숨김·화면 크기 변경).
    cancel() {
        // 모든 버튼의 붙잡기와 눌린 모양을 푼다.
        for (const button of this.buttons) if (button.cancel()) this.dirty = true;
        if (this.dialog?.cancel()) this.dirty = true;
        // 펼침 메뉴는 열어 둔 채 강조만 지운다. (2026-10-29 WB03-F)
        if (this.popup?.pointerLeave()) this.dirty = true;
    }
}
