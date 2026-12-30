// 원본 생산 패널의 실제 자식 배치와 선택 분배를 하나의 Client Gump 트리에 조립한다.
import { synchronizeProductionControlContents } from '../core/client-production-sync.js';
import { GumpCreateNode } from './gump-create.js';

// 생산 유지 상태와 자식 토큰은 같은 루트 노드에서 소유한다.
class ProductionPanelNode extends GumpCreateNode {
    // 원본 예산·세 배경·두 격자·구분선과 실제 생산 유지 상태다.
    budget = 0; top = 0; middle = 0; bottom = 0; bridge = 0; teleport = 0; separator = 0; panel = null;
}

// 장기 Client 물리와 원본 구성 요소를 같은 루트의 수명으로 결합한다.
export class ClientProductionPanel {
    // 현재 소유자·실제 장치·전역과 생성한 루트다.
    #root; #context; #parts; #globals; #panel; #token = 0; #used = false;
    // 기본 화면은 기존 직접 설치 순서를 사용한다. Native 준비 부모만 같은 패널의 명령 분배를 명시적으로 켠다.
    #routeHudMode = false;
    // 이미 생성된 생산 유지 상태와 같은 Client 구성 요소를 빌린다.
    constructor(root, context, parts, globals, panel) {
        if (!root || !context?.storage || !context.gameplay || !context.options || context.options.length < 2 || !parts?.grid || !parts?.background || !parts?.divider || !parts?.budget || !parts?.selection || !globals || !panel || typeof parts.now !== 'function' || typeof parts.technology !== 'function' || typeof parts.changed !== 'function') throw new TypeError('생산 패널의 실제 구성 요소 누락');
        this.#root = root; this.#context = context; this.#parts = parts; this.#globals = globals; this.#panel = panel;
    }
    // 실제 루트와 현재 자식 필드를 호출자에게 빌린다.
    token() { return this.#token; }
    // 현재 토큰에 해당하는 생산 패널 루트 노드를 돌려준다.
    node() { return this.#root.node(this.#token); }
    // 원본 선택·HUD 모드·다리 슬롯 명령을 현재 생산 처리기에 전달한다. HUD는0을 반환해 상위 분배를 이어간다.
    #handle(event, first, second) {
        const code = event & 0x03ffffff;
        if (code === 0x02000008) return this.#parts.selection.choose(first, second);
        if (code === 0x0200003d && this.#routeHudMode) { this.handleHudMode(first); return 0; }
        if (code === 0x020000f4) return this.#parts.selection.shortcut(first);
        return 0;
    }
    // 원본 생산 루트의 기본 부착 뒤 예산·하단·두 번째 격자와 깊이를 재배치한다.
    #attach(token, x, y, parent, mode) {
        const root = this.#root, n = this.node(); root.attachBase(token, x, y, parent, mode);
        root.tree().push(n.budget); root.attach(n.budget, 0, 2, token, 2);
        root.tree().push(n.bottom); const bottom = root.node(n.bottom); bottom.baseHeight = n.baseHeight - bottom.y; bottom.height = Math.fround(bottom.baseHeight * bottom.scale); root.attach(n.bottom, bottom.x, bottom.y, 0, 0);
        root.tree().push(n.teleport); const teleport = root.node(n.teleport), middle = root.node(n.middle); teleport.baseHeight = n.baseHeight - teleport.y; teleport.height = Math.fround(teleport.baseHeight * teleport.scale); root.attach(n.teleport, 0, middle.y + middle.baseHeight, token, 0);
        root.node(n.top).depth += 1; root.node(n.budget).depth = root.node(n.top).depth - 1; middle.depth += 1; bottom.depth += 1;
    }
    // 생산 유지가 갱신한 격자만 원본 순서(텔레포트→다리)로 재부착한다.
    refresh(mask) {
        const root = this.#root, n = this.node();
        // 마스크에 해당하는 순간이동·다리 자식을 다시 부착해 갱신한다.
        for (const [token, bit] of [[n.teleport, 1], [n.bridge, 2]]) if (mask & bit) { root.tree().push(token); const item = root.node(token); root.attach(token, item.x, item.y, 0, 0); }
        this.#parts.changed();
    }
    // 원본 `RawProductionControls::Construct`다. 루트는 폭 40·높이 화면으로 만들고 예산·배경·격자·구분선을 자식으로 붙이되 루트 자체는 트리에 붙이지 않는다.
    // Uber HUD가 이 토큰을 직계 자식으로 붙이고 구분선 도킹이 80폭·하단 80 예약 크기를 정한다. 사용: Uber 루트의 `createProduction` 공장이 호출한다. (2026-11-20 WB04-E1082)
    construct() {
        if (this.#used) throw new Error('생산 패널 중복 생성'); this.#used = true;
        const root = this.#root, parts = this.#parts, globals = this.#globals, n = new ProductionPanelNode();
        this.#token = root.allocateDerived(n, (event, first, second) => this.#handle(event, first, second),
            (token, flags) => root.lifetime().deleteScalar(token, flags), (token, x, y, parent, mode) => this.#attach(token, x, y, parent, mode), () => {});
        root.factory().construct(this.#token, 0, 0, 0, 1); root.bindDraw(this.#token, () => {});
        n.vtable = 0x5069c0; n.command = 44; n.flags |= 0xe00; n.panel = this.#panel; n.baseWidth = n.width = 40; n.baseHeight = n.height = root.createState().screenHeight;
        globals.policyFirst = 0; globals.policyByte = 0;
        n.budget = parts.budget.create(this.#token); globals.budgetSerial = root.node(n.budget).serial;
        n.top = parts.background.create(40, n.baseHeight, 0x02000000, globals.backgroundType, 4); let child = root.node(n.top);
        child.alignFlags |= 1; child.baseHeight = child.height = 23; root.attach(n.top, 0, 0, this.#token, 0);
        // 원본 생성 시각과 같은 옵션 BYTE를 읽어 이후 World 도킹까지 초기 슬롯·기한을 보존한다.
        this.#panel.bridgeUntil = parts.now(); this.#panel.initialized = true;
        const slots = this.#context.options[1] * 2 + 2; this.#panel.slots = slots;
        n.bridge = parts.grid.create(2, slots / 2, 0x40); child = root.node(n.bridge); child.fixed = 1; child.baseHeight = child.height = slots * 18; child.acceptedCursor = 0x40; child.alignFlags |= 1; child.itemScale = Math.fround(0.63); root.attach(n.bridge, 0, 26, this.#token, 0);
        n.middle = parts.background.create(40, n.baseHeight, 0x02000000, globals.backgroundType, globals.panelFrame); child = root.node(n.middle); child.alignFlags |= 1; child.baseHeight = child.height = slots * 18; root.attach(n.middle, 0, 26, this.#token, 0);
        n.teleport = parts.grid.create(1, 6, 8); child = root.node(n.teleport); child.minimumTwoColumns = true; child.baseHeight = child.height = 250; child.acceptedCursor = 8; child.alignFlags |= 1; root.attach(n.teleport, 0, 26 + slots * 18, this.#token, 0);
        n.bottom = parts.background.create(40, n.baseHeight, 0x02000000, globals.backgroundType, globals.panelFrame); child = root.node(n.bottom); child.alignFlags |= 1; child.baseHeight = child.height = 250; root.attach(n.bottom, 0, root.node(n.teleport).y, this.#token, 0);
        n.separator = parts.divider.allocate(); parts.divider.construct(n.separator, 0, 40, 5, 0x02a00000, globals.backgroundType, globals.backgroundFrame); root.node(n.separator).alignFlags |= 1; root.attach(n.separator, 0, 21, this.#token, 0);
        // 원본 RawProductionControls 179~186: 스톰 파워 표시와 생산 창(격자·가운데·아래 배경)의 우클릭 도움말 문구와 주제 이름이다. (2026-11-22 WB04-E1236)
        if (parts.help) { parts.help(n.budget, 'Storm Power Available', 'moneyGump'); for (const token of [n.bridge, n.middle, n.bottom]) parts.help(token, 'Production Window', 'teleportView'); }
        globals.rootSerial = n.serial; return this.#token;
    }
    // State 준비가 현재 옵션을 초기화한 뒤 이미 만든 생산 패널의 다리 칸과 아래 격자를 다시 배치한다.
    syncBridgeSlots() {
        const root = this.#root, n = this.node(), slots = this.#context.options[1] * 2 + 2;
        if (!n) throw new Error('생산 패널의 현재 수명 누락');
        if (this.#panel.slots === slots) return false;
        const bridge = root.node(n.bridge), middle = root.node(n.middle), teleport = root.node(n.teleport), bottom = root.node(n.bottom), height = slots * 18, nextY = 26 + height;
        this.#panel.slots = slots; bridge.minimumRows = slots / 2; bridge.baseHeight = bridge.height = height; middle.baseHeight = middle.height = height;
        teleport.y = nextY; bottom.y = nextY;
        root.tree().push(this.#token); root.attach(this.#token, n.x, n.y, 0, 0);
        root.tree().push(n.bridge); root.attach(n.bridge, bridge.x, bridge.y, 0, 0);
        this.#parts.changed(); return true;
    }
    // 원본 HUD 모드 명령(0200003d)의 생산 패널 처리다. 두 격자를 현재 기술에 연결하고 모드 1이면 현재 내용물을 동기화한다.
    handleHudMode(first) {
        const root = this.#root, n = this.node(), technology = this.#parts.technology();
        root.bindObject(n.bridge, technology); root.bindObject(n.teleport, technology);
        if (first === 1) synchronizeProductionControlContents(this.#context);
    }
    // 원본43ef10 Idle처럼 실제 기술 부모가 바뀐 격자만 Push·Bind·재부착한다. 편집 모드와 미참여/메타 상태는 현재 연결을 보존한다.
    synchronizeTechnologyParent() {
        const root = this.#root, node = this.node(), context = this.#context, mode = context.storage.ownerMode, parent = this.#parts.technology();
        if (!parent || (!mode.fort && !mode.battle) || mode.challenge || context.gameplay.world.editor) return;
        // 원본 순서인 다리·텔레포트 격자 각각의 현재 부모를 확인하며 같은 부모의 Form은 다시 만들지 않는다.
        for (const token of [node.bridge, node.teleport]) {
            const grid = root.node(token);
            if (grid.object === parent) continue;
            root.tree().push(token); root.bindObject(token, parent); root.attach(token, grid.x, grid.y, 0, 0);
        }
    }
    // 준비된 같은 HUD의 원본 명령 분배를 선택한다. 기본 직접 설치/보통 캠페인의 순서는 호출자가 유지한다.
    routeHudModeCommands(enabled) { this.#routeHudMode = Boolean(enabled); }
    // Uber HUD가 도킹을 끝낸 뒤 설치된 현재 내용물을 실제 격자로 다시 부착한다(원본 `Open`의 마지막 단계). (2026-11-20 WB04-E1082)
    // `attachGrids=false`이면 격자 재부착을 프레임 Idle(원문 43ef10)에 맡긴다. 기본(true)은 기존과 같다. (2026-12-22 WB EL-9-76)
    finishInstall({ attachGrids = true } = {}) { this.handleHudMode(3); if (attachGrids) this.refresh(3); }
    // 독립 호출자를 위한 같은 원본 80폭·하단 80 예약 크기로 열고 실제 기술 내용물을 연결한다(원본 `Open`: 생성 → 루트 부착 → 모드 1 → 격자 재부착).
    open() {
        this.construct(); const root = this.#root, n = this.node();
        n.baseWidth = n.width = 80; n.baseHeight = n.height = root.createState().screenHeight - 80;
        root.attach(this.#token, 0, 0); this.handleHudMode(1); this.refresh(3); return this.#token;
    }
    // 화면 높이가 바뀌면 기존 자식·Form을 유지하며 원본 하단 여백으로 다시 배치한다.
    resize(height) {
        if (!this.#token || !Number.isInteger(height) || height <= 80) throw new RangeError('생산 패널 화면 높이 또는 수명 오류');
        const node = this.node(), value = Math.fround(height - 80); if (node.baseHeight === value) return;
        node.baseHeight = node.height = value; this.#root.tree().push(this.#token); this.#root.attach(this.#token, 0, 0, this.#root.createState().collection.root, 0);
    }
    // NSInfo가 같은 메뉴 수명에 속한 실제 글자·스크롤 장치를 빌린다.
    borrowNsInfoParts() { if (!this.#parts.borrowNsInfoParts) throw new Error('NSInfo의 공유 메뉴 미연결'); return this.#parts.borrowNsInfoParts(); }
    // 같은 실제 생산 UI의 객체 안내와 Form을 빌린다.
    showObjectHint(object, x, y, text) { if (typeof this.#parts.showObjectHint !== 'function') throw new Error('객체 안내의 실제 생산 장치 미연결'); return this.#parts.showObjectHint(object, x, y, text); }
    // 같은 공유 메뉴·Chat을 보존하며 현재 실제 World 전용 어댑터를 Ready 시점에 연결한다.
    bindWorld(session, devices) { return this.#parts.bindWorld?.(session, devices) ?? false; }
    // 실제 사제 메뉴 열기 장치는 같은 패널 수명에 연결되어 있다.
    openPriest(sid, event) { return this.#parts.openPriest?.(sid, event) ?? 0; }
    // 공통 객체(발사기 같은 건물) 메뉴 열기도 같은 패널 수명에 전달한다. (2026-11-20 WB04-E1086)
    openObject(sid, event) { return this.#parts.openObject?.(sid, event) ?? 0; }
    // 실제 Factory 메뉴 열기도 같은 패널 수명에 전달한다.
    openFactory(sid, event) { return this.#parts.openFactory?.(sid, event) ?? 0; }
    // 같은 메뉴 작성기가 만든 가로 게임 메뉴막대(ESC)를 돌려준다. 장치가 없으면 null이다. (2026-11-20 WB04-E1084)
    gameMenu() { return this.#parts.gameMenu ?? null; }
    // 같은 메뉴 작성기가 만든 F6 지식 창 장치를 돌려준다. 장치가 없으면 null이다. (2026-11-20 WB04-E1088)
    knowledge() { return this.#parts.knowledge ?? null; }
    // 오른쪽 위 경고·상태 안내(Game Paused! 등) 장치를 돌려준다. 장치가 없으면 null이다. (2026-11-20 WB04-E1089)
    warnings() { return this.#parts.warnings ?? null; }
    // 우클릭 빠른 도움말 팝업 작성기이다(없으면 null). (2026-11-22 WB04-E1236)
    helpMenu() { return this.#parts.helpMenu ?? null; }
    // Player 메뉴의 정적 asksend 토큰 문자열을 돌려준다. 정적 토큰이 아니거나 World 미연결이면 undefined 다. (2026-12-10 WB04-E1875)
    playerStaticText(token) { return this.#parts.playerStaticText?.(token); }
    // Players ▸ Send Money ▸ Send X 숫자 입력 창 장치를 돌려준다. 확정 장치가 없으면 null이다. (2026-11-22 WB04-E1168)
    sendMoney() { return this.#parts.sendMoney ?? null; }
    // 채팅 도우미의 Edit Back/Front Format 입력 창 장치를 돌려준다. 확정 장치가 없으면 null이다. (2026-11-22 WB04-E1179)
    chatFormat() { return this.#parts.chatFormat ?? null; }
    // 미션 화면 아래 채팅 창(F3) 장치를 돌려준다. 장치가 없으면 null이다. (2026-11-22 WB04-E1169)
    chat() { return this.#parts.chat ?? null; }
    // 실제 건설 비용 표시를 같은 Client Gump 수명에 전달한다.
    // 항목 그림의 지역 좌표에 실제 픽셀이 있는지 본다. 상태를 바꾸지 않는다. (2026-12-29 WB04-E3063)
    pictureHit(token, x, y) { return Boolean(this.#parts.pictureHit?.(token, x, y)); }
    // 비용 표시 장치로 지정 위치에 SP 비용을 띄우며 연결이 없으면 오류를 낸다.
    showSp(cost, x, y, reference) { if (!this.#parts.showSp) throw new Error('생산 패널의 실제 비용 표시 미연결'); return this.#parts.showSp(cost, x, y, reference); }
    // 공통 State가 노드를 먼저 삭제했어도 호스트 자식을 반납하고 같은 토큰의 중복 삭제는 하지 않는다.
    close() { this.#parts.close?.(); if (this.#token) { if (this.#root.node(this.#token)) this.#root.remove(this.#token); this.#token = 0; } }
}
