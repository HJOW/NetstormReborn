// 실제 Gump의 문자/장식/배경/돌 버튼/클립보드에 편집 이름 창 부모를 연결한다. 공유 웹 숫자 창은 변경하지 않는다.
// 사용: new ClientFortNameDialog(root,game,fonts,screen,{text,decoration,background,backgroundType},devices).open(mode,cancel,initial).
// devices는 현재 이름/CRT/경로/존재/이름 변경/ReadFort/Tell과 실제 UI 시계/키/음향/출력을 제공한다. 파일/State 효과는 선택한 확인 부모가 수행한다.
import { FortNameDialog, confirmFortName, cancelFortName } from './fort-name-dialog.js';
import { setModal } from '../../../webpj/www/ui/client-money-dialog.js';
import { ClientTextEntryControls, createMixedGumpTextMeasure } from '../../../webpj/www/ui/client-text-entry-controls.js';
import { createClientTextOutput, createMixedGumpTextDrawer } from '../../../webpj/www/ui/client-text-entry-draw.js';
import { ClientStoneControls } from '../../../webpj/www/ui/client-stone-controls.js';
import { ButtonGumpState } from '../../../webpj/www/ui/button-gump.js';
import { StoneButtonGumpState } from '../../../webpj/www/ui/stone-button-gump.js';
import { ScrollGumpNode, ScrollGumpState, ScrollGumpThumbNode } from '../../../webpj/www/ui/scroll-gump.js';
import { ScrollGumpArrowNode, ScrollGumpWidgets, ScrollGumpWidgetState } from '../../../webpj/www/ui/scroll-gump-widgets.js';
import { TextEntryGumpNode, TextEntryGumpState } from '../../../webpj/www/ui/text-entry-gump.js';
import { SaveFortNameDialogNode } from '../../../webpj/www/ui/save-fort-name-dialog.js';
import { GumpBackgroundNode } from '../../../webpj/www/ui/gump-background-create.js';
import { GumpBackgroundAssets } from '../../../webpj/www/render/gump-background-draw.js';
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';
import { GumpGlyphColorState, decodeGumpTextContext } from '../../../webpj/www/render/gump-text-draw.js';
import { MapListDialog } from './map-list-dialog.js'; // 커스텀 맵 목록 창의 틀이다. (2027-01-01 EL-MAPLIST-1)
import { HtmlInputDialog } from './html-input-dialog.js';
import { confirmHtmlInput } from '../../../webpj/www/ui/html-input-dialog.js';
import { ScenarioInputDialog } from './scenario-input-dialog.js';
import { GUMP_DRAW_CLIP } from '../../../webpj/www/render/gump-draw.js';
import { stoneButtonPalette } from '../../../webpj/www/core/palette-colors.js'; // 돌 단추 세 색(외곽선은 명명 색 55,51,54)을 cpppj ButtonColors와 같게 고른다. (2026-12-23 E2979)

// 입력 테두리 배경 flags(원문 0x03e40000)와 제목 글자 문맥 [flags 2(그림자), font 3, 색, 0, 0, 0, 1, 1]의 앞 두 값이다. (2026-11-22 WB04-E1168)
const BORDER_FLAGS = 0x03e40000;
const TITLE_FLAGS = 2;
const TITLE_FONT = 3;
// Gump 버튼을 누를 때 나는 소리 이름이다(원본 UberGump 의 `button.wav`). 버튼 본체는 인자 없이 소리를 요청하므로 이 이름을 여기서 채운다. (2026-11-22 WB04-E1168)
const BUTTON_SOUND = 'button.wav';
// 돌 버튼 크기(70×18)와 라벨 저장소 크기(원문 64바이트)이다.
const STONE_WIDTH = 70;
const STONE_HEIGHT = 18;
const LABEL_BYTES = 64;

// 같은 Client Gump 에 편집 이름 입력 창을 만들고 수명을 관리한다. (2026-11-22 WB04-E1168)
export class ClientFortNameDialog {
    // 공통 소유자·입력창/돌 버튼 소유자·원본 입력 창 본체와 지금 열린 창, 직접 할당한 노드 토큰이다.
    #root; #entries; #stones; #dialog; #devices; #current = 0; #owned = new Set();
    // 생성 중 실제 부모와 재진입 관문은 최종 공개한 모달 토큰과 별개다.
    #buildingRoot = 0; #opening = false;
    // 같은 위젯의 Scenario 전용 부모 선택과 현재 다중 줄 Enter 처리 방식이다.
    #mapList = false; #arrows = null; // 맵 목록 창인지와 그 화살표 버튼을 그리는 장치다. (2027-01-01 EL-MAPLIST-1)
    #scenario = false; #multiline = false; #html = false; // HTML 후속 섹션 확인은 원문 공통 확정기를 사용한다.
    // 지금 출력 중인 현재 표면과 글자 색 상태, 장치 묶음이다.
    #glyphColors = new GumpGlyphColorState(); #fonts; #screen; #text; #decoration; #background; #backgroundType; #output = null;
    // 같은 Client 의 Gump 루트·자산·글꼴·팔레트와 이미 조립된 글자·장식·배경 공장을 빌린다.
    constructor(root, game, fonts, screen, parts, devices) {
        const required = ['now', 'poll', 'sound', 'baseHandle', 'translate', 'changed', ...(parts?.mapList ? ['event'] : parts?.scenario ? ['accept', 'cancel'] : parts?.html ? ['tell'] : ['currentName', 'alnum', 'path', 'exists', 'tell'])]; // 선택한 부모가 실제 사용하는 장치만 요구한다.
        if (!root || !game || !fonts || !screen || !parts?.text || !parts?.decoration || !parts?.background || !Number.isInteger(parts.backgroundType) || !devices || required.some((name) => typeof devices[name] !== 'function')) throw new TypeError('편집 입력 창의 실제 장치 누락');
        this.#scenario = Boolean(parts.scenario); this.#html = Boolean(parts.html); this.#mapList = Boolean(parts.mapList);
        this.#root = root; this.#fonts = fonts; this.#screen = screen; this.#text = parts.text; this.#decoration = parts.decoration; this.#background = parts.background; this.#backgroundType = parts.backgroundType; this.#devices = { ...devices };
        const colors = screen.colors(), assets = new GumpBackgroundAssets(game), measureMixed = createMixedGumpTextMeasure(fonts);
        // 입력창·돌 버튼 상태는 생산 메뉴와 같은 원본 전역 값이다.
        const buttonState = new ButtonGumpState(), stoneState = new StoneButtonGumpState(), scrollState = new ScrollGumpState(), widgetState = new ScrollGumpWidgetState(), entryState = new TextEntryGumpState();
        Object.assign(buttonState, { valueEvent: 0x02000070, clickEvent: 0x0200002c, rightEvent: 0x02000012, repeatEvent: 0x0200002f, baseColor: 56 });
        Object.assign(scrollState, { clickEvent: 0x0200002c, repeatEvent: 0x0200002f, stepEvent: 0x0200002e, changeEvent: 0x02000036 });
        stoneState.color = 49; stoneState.palette = stoneButtonPalette(colors); stoneState.backgroundType = parts.backgroundType; stoneState.backgroundFrame = 1; widgetState.defaultType = parts.backgroundType;
        // 원본 SetPalette: 갈색은 이름 색 9, 검정은 기본 0, 노랑은 기본 5 이다.
        if (colors.named.length <= 9) throw new Error('편집 이름 창 실제 갈색 팔레트 없음');
        entryState.brown = colors.named[9].index; entryState.black = colors.basic[0]; entryState.yellow = colors.basic[5];
        const shared = { buttonState, stoneState, scrollState, widgetState, backgroundColor: () => 35, type: (type) => assets.type(type), frame: (...args) => assets.frame(...args),
            output: { fonts, background: parts.background }, now: devices.now, poll: devices.poll, sound: () => devices.sound(BUTTON_SOUND), baseEvent: devices.baseHandle };
        // 돌 버튼 글자 측정은 현재 문맥으로 원본 비트맵 글꼴과 확장(한국어 등) 글꼴을 함께 잰다.
        this.#stones = new ClientStoneControls(root, { ...shared, measure: (token, label, context, output, maximum) => { const [width, height] = measureMixed(label, decodeGumpTextContext(context), maximum | 0); output.width = width; output.height = height; } });
        // 입력창 출력은 출력 시점의 표면으로 매번 새로 만든다(앱의 Gump 출력은 항목마다 표면을 넘긴다).
        this.#entries = new ClientTextEntryControls(root, { ...shared, entryState, fonts, clipboardRead: devices.clipboardRead, clipboardWrite: devices.clipboardWrite,
            drawBackground: (token) => this.#active().drawBackground(token), drawText: (...args) => this.#active().drawText(...args), fill: (...args) => this.#active().fill(...args) });
        const node = (type) => (token) => { const value = root.node(token); return value instanceof type ? value : null; }; // 종류가 맞는 화면 요소만 준다.
        this.#arrows = this.#mapList ? new ScrollGumpWidgets(root.createState(), widgetState, root.factory(), this.#stones.backend(), this.#stones.background(), null, root.lifetime(), { node: node(ScrollGumpNode), arrow: node(ScrollGumpArrowNode), thumb: node(ScrollGumpThumbNode), base: (token) => root.node(token) }) : null; // 스크롤바의 화살표 버튼을 따로 쓴다.
        this.#dialog = this.#mapList ? new MapListDialog(root.createState(), this.#hooks()) : this.#html ? new HtmlInputDialog(root.createState(), this.#hooks()) : this.#scenario ? new ScenarioInputDialog(root.createState(), this.#hooks()) : new FortNameDialog(root.createState(), this.#hooks());
    }
    // 지금 출력 중인 입력창 출력 장치이다(출력 밖에서 불리면 거부).
    #active() { if (!this.#output) throw new Error('편집 이름 창의 현재 출력 표면 누락'); return this.#output; }
    // 직접 할당한 노드 토큰을 소유 목록에 둔다.
    #own(token) { this.#owned.add(token); return token; }
    // 원본 입력 창 본체가 쓰는 실제 장치 묶음이다(cpppj `RawMenuControls::BindSaveFortDialog`).
    #hooks() {
        const root = this.#root, devices = this.#devices, colors = () => this.#screen.colors();
        return {
            node: (token) => { const node = root.node(token); return node instanceof SaveFortNameDialogNode ? node : null; }, base: (token) => root.node(token),
            entry: (token) => { const node = root.node(token); return node instanceof TextEntryGumpNode ? node : null; },
            allocate: (bytes) => {
                if (bytes === 0x110) {
                    const token = this.#entries.allocate(false);
                    root.bindDraw(token, (current, target, clip) => {
                        const previous = this.#output; this.#output = createClientTextOutput(root, this.#fonts, { draw: (value) => this.#background.draw(value, target, clip) }, target, this.#glyphColors);
                        try { this.#entries.backend().draw(current); } finally { this.#output = previous; }
                    });
                    return token;
                }
                if (bytes === 0x170) { const token = this.#stones.allocate(); root.bindDraw(token, (current, target) => this.#stones.backend().draw(current, root.collection(), createMixedGumpTextDrawer(this.#fonts, target, this.#glyphColors), target)); return token; }
                if (bytes === 0xdc || ((this.#scenario || this.#html || this.#mapList) && bytes === 0x128)) { const token = this.#own(this.#decoration.allocate(SaveFortNameDialogNode, (token, event, first, second) => this.#scenario && this.#multiline && (event & 0x03ffffff) === 0x02000038 ? 1 : this.#dialog.handle(token, event, first, second))); this.#buildingRoot = token; return token; }
                if (bytes === 0xb8) {
                    const node = new GumpBackgroundNode(); let token = 0;
                    token = root.allocateDerived(node, (event, first, second) => devices.baseHandle(token, event, first, second), (current, flags) => root.lifetime().deleteScalar(current, flags), null, () => {});
                    root.bindDraw(token, (current, target, clip) => this.#background.draw(current, target, clip)); return this.#own(token);
                }
                if (bytes === 0xa4) return this.#own(this.#text.allocate());
                throw new RangeError('편집 이름 창 실제 할당 크기 오류');
            },
            decoration: (token, width, height) => this.#decoration.construct(token, width, height),
            // HTML 입력의 첫 안내 글(Enter Text/Enter Number)은 현재 언어로 바꿔 표시 BYTE로 넣는다. 이름 창의 초기 이름은 바꾸지 않는다. (2026-12-20: 멀티플레이 입력 창의 영어 안내 글 번역)
            textEntry: (token, width, height, text) => this.#entries.construct(token, width, height, this.#html ? String.fromCharCode(...displayTextCodec.encode(devices.translate(text))) : text, 0, 0, colors().basic[5]),
            excluded: (token, text) => this.#entries.backend().setExcluded(token, text),
            // 같은 문자 편집기의 가로 표시 장치다. 이름 창 생성은 이를 추가 호출하지 않는다.
            horizontal: (token, value) => this.#entries.backend().setHorizontal(token, value),
            background: (token, width, height) => this.#background.construct(token, width, height, BORDER_FLAGS, this.#backgroundType, 0, 1),
            // 제목은 창 기본 폭의 0.8 에 높이 20, 그림자 글꼴 3·밝은 글자 색의 한 조각이다.
            title: (token, text) => {
                const parent = root.node(this.#buildingRoot); if (!parent || parent.title !== token) throw new Error('이름 제목의 실제 생성 부모 미연결');
                const width = Math.trunc(Math.fround(parent.baseWidth * Math.fround(0.8))) | 0;
                this.#text.construct(token, width, 20, TITLE_FONT, colors().basic[7]); root.node(token).textContext[0] = TITLE_FLAGS; this.#text.style(token, text);
            },
            // Scenario 제목은 지정한 실제 폭을 사용하며 원문 이름 창의0.8폭을 변경하지 않는다.
            inputTitle: (token, width, text) => { this.#text.construct(token, width | 0, 20, TITLE_FONT, colors().basic[7]); root.node(token).textContext[0] = TITLE_FLAGS; this.#text.style(token, text); },
            // 맵 목록 창의 한 줄 글자, 화살표 버튼, 글 지우기와 버튼 통지다. (2027-01-01 EL-MAPLIST-1)
            caption: (token, width, text, font) => { this.#text.construct(token, width | 0, 20, font, colors().basic[7]); root.node(token).textContext[0] = TITLE_FLAGS; this.#text.style(token, text); },
            arrow: (direction) => { const token = this.#stones.allocate(new ScrollGumpArrowNode()); root.bindDraw(token, (current, target) => this.#arrows.drawArrow(current, root.collection(), createMixedGumpTextDrawer(this.#fonts, target, this.#glyphColors), target)); return this.#arrows.constructArrow(token, 32, 20, direction, 0, colors().basic[0]); },
            arrowColor: (enabled) => enabled ? colors().basic[7] : colors().named.find((color) => color.red === 47 && color.green === 24 && color.blue === 17)?.index ?? colors().basic[0], // 꺼진 화살표는 누를 수 없는 메뉴 줄과 같은 어두운 갈색이다.
            drop: (token) => root.lifetime().kill(token), event: (...args) => devices.event(...args),
            stone: (token, text) => this.#stones.construct(token, STONE_WIDTH, STONE_HEIGHT, this.#label(text), colors().named[8].index, null),
            fitTitle: (token) => this.#text.fit(token), fitStone: (token) => this.#stones.backend().fitToText(token), push: (token) => root.tree().push(token),
            attach: (token, x, y, parent, mode) => root.attach(token, x, y, parent, mode), depth: (token, delta) => root.tree().addDepth(token, delta >>> 0),
            modal: (token) => { setModal(root, token); devices.changed(); }, kill: (token) => { root.lifetime().kill(token); this.#current = 0; devices.changed(); },
            accept: (token) => {
                if (this.#scenario) {
                    const entry = root.node(root.node(token).entry), buffer = this.#entries.storage().find(entry.buffer);
                    if (!buffer) throw new Error('Scenario 확정의 실제 문자 저장소 없음');
                    return devices.accept(buffer.text()) ? 1 : 0; // 256BYTE scratch 대신 실제 저장소의 전체 현재 표시 문자열을 넘긴다.
                }
                const node = root.node(token), mode = { get value() { return node.fortMode; } };
                if(this.#html)return confirmHtmlInput(mode,node.inputSection,{copyText:(bytes)=>this.#entries.backend().copyText(node.entry,bytes),space:(value)=>value===32||(value>=9&&value<=13),parseLong:(value)=>Number.parseInt(value,10)||0,format:(section,value)=>section+'('+value+')',tell:devices.tell});
                try { return confirmFortName(mode, { copyText: (bytes) => this.#entries.backend().copyText(node.entry, bytes), alnum: devices.alnum,
                    path: devices.path, exists: devices.exists, header: devices.header, setName: devices.setName, tell: devices.tell, readFort: devices.readFort }); }
                catch (error) { if (!devices.reportError) throw error; devices.reportError(error.message); return 0; }
            },
            cancel: (token) => { if (this.#scenario) { devices.cancel(); return 1; } return cancelFortName({ get value() { return root.node(token).canCancel; } }, devices.tell); },
            baseHandle: (token, event, first, second) => devices.baseHandle(token, event, first, second), translate: (text) => devices.translate(text),
        };
    }
    // 돌 버튼 라벨을 원본 64바이트 NUL 종결 바이트 배열로 만든다. 번역된 한국어·일본어 문자는 게임 표시 부호화(선두 0x1f 네 바이트)로 넣어 입력창·Player 이름과 같은 혼합 글자 출력을 쓴다. 63바이트를 넘으면 자른다. (2026-11-22 WB04-E1168)
    #label(text) {
        const encoded = displayTextCodec.encode(text), label = new Uint8Array(LABEL_BYTES); let length = Math.min(encoded.length, LABEL_BYTES - 1);
        // 네 바이트 확장 문자의 중간에서 잘리지 않게 완전한 문자 경계까지만 복사한다.
        for (let at = 0; at < length;) { const step = encoded[at] === 0x1f && at + 4 <= encoded.length ? 4 : 1; if (at + step > length) { length = at; break; } at += step; }
        label.set(encoded.subarray(0, length)); return label;
    }
    // 지금 열려 있는 입력 창 토큰이다(없으면 0). 닫힌(지워진) 창은 0 이다.
    current() { const node = this.#current ? this.#root.node(this.#current) : null; if (!node || (node.flags & 0x10000)) { this.#current = 0; return 0; } return this.#current; }
    // 열린 창의 현재 입력 문자열이다(바이트 문자열). 열린 창이 없으면 null 이다. 시험·진단용이다.
    text() {
        const token = this.current(); if (!token) return null;
        const entry = this.#root.node(this.#root.node(token).entry); return this.#entries.storage().find(entry.buffer)?.text() ?? null;
    }
    // 같은 실제 현재 이름으로 신규/Save as 창을 연다. 초기 빈 문자열과 null은 원문처럼 구분한다.
    open(fortMode, canCancel = 1, initial = null) {
        if (this.#scenario || this.#html || this.#mapList) throw new Error('전용 입력은 openScenario/openHtml로 열어야 합니다');
        if (this.#opening) throw new Error('이름 모달 생성 중 재진입');
        const existing = this.current(); if (existing) return existing;
        // 이전 모달의 실제 삭제 뒤 남은 비소유 토큰만 소유 목록에서 뺀다.
        for (const token of [...this.#owned]) if (!this.#root.node(token)) this.#owned.delete(token);
        this.#opening = true;
        try { this.#current = this.#dialog.showName(fortMode, canCancel, this.#devices.currentName(), initial); this.#devices.changed(); return this.#current; }
        catch (error) { this.#current = 0; this.close(); throw error; }
        finally { this.#buildingRoot = 0; this.#opening = false; }
    }
    // 원문 HTML 안내·모드·후속 섹션으로 공통 모달을 연다. 부분 생성 실패도 같은 소유 목록으로 정리한다.
    // initial은 입력란에 먼저 넣을 글자다(생략 시 빈칸, 2026-12-24 EL-MPIP-1 직접 서버 주소의 마지막 값·거부한 입력).
    openHtml(mode,title,continuation,initial='') {
        if(!this.#html)throw new Error('HTML 입력 전용 부모 필요');if(this.#opening)throw new Error('HTML 입력 생성 중 재진입');const existing=this.current();if(existing)return existing;
        for(const token of [...this.#owned])if(!this.#root.node(token))this.#owned.delete(token); // 이전 지연 삭제의 비소유 토큰만 정리한다.
        this.#opening=true;try{this.#current=this.#dialog.showInput(mode,title,continuation);if(initial){const bytes=displayTextCodec.encode(initial);this.#entries.backend().setText(this.#root.node(this.#current).entry,String.fromCharCode(...bytes)+'\0');}this.#devices.changed();return this.#current;}catch(error){this.#current=0;this.close();throw error;}finally{this.#buildingRoot=0;this.#opening=false;}
    }
    // UTF-8 편집 요청을 같은 실제 표시 바이트 저장소에 설치한다. 생성 실패 시 부분 자식도 반납한다.
    openScenario(request) {
        if (!this.#scenario) throw new Error('이름 입력은 원래 open으로 열어야 합니다');
        if (this.#opening) throw new Error('Scenario 모달 생성 중 재진입');
        const existing = this.current(); if (existing) return existing;
        for (const token of [...this.#owned]) if (!this.#root.node(token)) this.#owned.delete(token); // 이전 지연 삭제가 반납한 별칭만 정리한다.
        this.#opening = true; this.#multiline = Boolean(request.multiline);
        try {
            this.#current = this.#dialog.showInput(request.title, request.maximum, this.#multiline);
            const entry = this.#root.node(this.#root.node(this.#current).entry);
            for (const slider of [entry.horizontalSlider, entry.verticalSlider]) { // 보이는 스크롤 손잡이는 자신의 실제 영역으로 출력 클립을 제한한다.
                const thumb = this.#root.node(this.#root.node(slider).thumb); thumb.flags = (thumb.flags | GUMP_DRAW_CLIP) >>> 0;
            }
            const bytes = displayTextCodec.encode(request.initial); this.#entries.backend().setText(this.#root.node(this.#current).entry, String.fromCharCode(...bytes) + '\0');
            this.#devices.changed(); return this.#current;
        } catch (error) { this.#current = 0; this.close(); throw error; }
        finally { this.#buildingRoot = 0; this.#opening = false; }
    }
    // 맵 목록 창을 연다. 글과 줄 수를 받고 토큰을 준다. (2027-01-01 EL-MAPLIST-1)
    openMapList(options) {
        if (!this.#mapList) throw new Error('맵 목록 전용 부모 필요'); this.#opening = true;
        try { this.#current = this.#dialog.showList(options); return this.#current; } catch (error) { this.#current = 0; this.close(); throw error; } finally { this.#buildingRoot = 0; this.#opening = false; }
    }
    showMapPage(view, empty) { this.#dialog.showPage(this.current(), view, empty); } // 페이지 숫자와 화살표를 바꾼다.
    mapParts() { return this.#dialog.parts(); } // 목록 자리와 화살표 토큰이다.
    // 열린 창과 소유 객체를 정리한다(미션을 떠나거나 부분 생성이 실패한 경우). 이미 정리됐으면 아무것도 하지 않는다.
    close() {
        const root = this.#root, open = this.#current; this.#current = 0; this.#multiline = false;
        if (open && root.node(open) && !(root.node(open).flags & 0x10000)) root.lifetime().kill(open);
        root.lifetime().cleanup();
        // 부모 삭제가 자식을 반납하므로 각 토큰의 현재 상태를 다시 확인한다.
        for (const token of [...this.#owned]) {
            const node = root.node(token); if (!node) { this.#owned.delete(token); continue; }
            if (root.createState().entries[node.id] === token) root.remove(token); else root.discardUnregistered(token);
            this.#owned.delete(token);
        }
        this.#entries.close(); this.#stones.close();
    }
}
