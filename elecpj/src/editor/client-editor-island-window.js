// 실제 Client Gump에 섬 추가 창의 일곱 자식·21개 그림과 같은 설치 Session을 연결한다.
import { GumpDecoration, GumpDecorationNode, GumpDecorationPixelTarget, bindGumpDecorationAssets } from '../../../webpj/www/ui/gump-decoration.js';
import { createClientDecorationState } from '../../../webpj/www/ui/client-gump-decoration.js';
import { ClientGumpBackground } from '../../../webpj/www/ui/client-gump-background.js';
import { GumpHelp, GumpHelpState } from '../../../webpj/www/ui/gump-help.js';
import { MetaImageGump, MetaImageGumpNode, bindMetaImagePixels } from '../../../webpj/www/ui/meta-image-gump.js';
import { MetaImageList, MetaImageListNode } from '../../../webpj/www/ui/meta-image-list.js';
import { ClientScrollControls } from '../../../webpj/www/ui/client-scroll-controls.js';
import { ClientStoneControls } from '../../../webpj/www/ui/client-stone-controls.js';
import { ClientScrollingText } from '../../../webpj/www/ui/client-scrolling-text.js';
import { ButtonGumpState } from '../../../webpj/www/ui/button-gump.js';
import { StoneButtonGumpState } from '../../../webpj/www/ui/stone-button-gump.js';
import { ScrollGumpState } from '../../../webpj/www/ui/scroll-gump.js';
import { ScrollGumpWidgetState } from '../../../webpj/www/ui/scroll-gump-widgets.js';
import { ScrollingTextGumpWidgetState } from '../../../webpj/www/ui/scrolling-text-gump-widgets.js';
import { createMixedGumpTextMeasure } from '../../../webpj/www/ui/client-text-entry-controls.js';
import { createMixedGumpTextDrawer } from '../../../webpj/www/ui/client-text-entry-draw.js';
import { GumpBackgroundAssets } from '../../../webpj/www/render/gump-background-draw.js';
import { GumpGlyphColorState, decodeGumpTextContext } from '../../../webpj/www/render/gump-text-draw.js';
import { HtmlBodyGump, HtmlBodyGumpNode, HtmlBodyGumpState } from '../../../webpj/www/ui/html-body-gump.js';
import { HtmlTextParser, createHtmlTextParserState, htmlPictureTextRepaired } from '../../../webpj/www/ui/html-text-parser.js';
import { showEmbeddedTellInConfig } from '../../../webpj/www/ui/embedded-tell.js';
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';
import { ChunkMap } from '../../../webpj/www/assets/territory.js';
import { RawImage } from '../../../webpj/www/ui/raw-image.js';
import { setModal } from '../../../webpj/www/ui/client-money-dialog.js';
import { seedFortTerritoryRecord } from '../../../webpj/www/core/raw-fort-territory-save.js';
import { EditorIslandLayout, EditorIslandLayoutFields } from './editor-island-layout.js';
import { EditorIslandDragState, handleEditorIslandDrag } from './editor-island-drag.js';
import { makeSessionEditorIslands } from './session-editor-islands.js';
import { canPlaceIsland } from './raw-island-placement.js';

// 원본0xd98 부모의 지도 Image·독립 지도·입력 자료는 같은 노드에 소유한다.
export class EditorIslandWindowNode extends GumpDecorationNode {
    currentImage = new RawImage(); layout = new EditorIslandLayoutFields(); // 현재 지도 Image와 일곱 자식의 비소유 별칭이다.
    preview = null; interaction = new EditorIslandDragState(); // 생성 순서에 설치할 독립14×14 지도와21행 후보다.
    ready = 0; counted = false; // 갱신 완료 값과 부분 생성/소멸의 참조 수 관문이다.
}

// 창 하나를 같은 Client/Session 수명에 묶는다. open()은 현재 창 재사용, close()는 부분 생성까지 정리한다.
export class ClientEditorIslandWindow {
    #app; #owner; #root; #islands; #background; #decoration; #scroll; #stones; #title; #meta; #list; #layout; #html; // 현재 실제 장치다.
    #current = 0; #references = 0; #owned = new Set(); #images = new Set(); #output = null; #glyphs = new GumpGlyphColorState(); // 소유 토큰·후보 Image·출력 범위다.
    #controls; // 후속 실제 World 드롭 등 선택된 명령에서만 요구하는 장치다.

    // 현재 Native HUD의 공유 글자/버퍼를 빌리며 아직 창·그림·난수 효과를 실행하지 않는다.
    constructor(app, owner, controls = {}) {
        this.#app = app; this.#owner = owner; this.#controls = { ...controls }; this.#root = app._clientGump; this.#islands = makeSessionEditorIslands(owner);
        const root = this.#root, game = app._gameAssets, fonts = app._resources.fonts, screen = app._clientPaletteScreen, sharedText = app._clientChatWindows?.uiOwner;
        if (!sharedText || sharedText.root !== root || sharedText.game !== game || !sharedText.devices) throw new Error('섬 창의 같은 실제 HUD 글자/버퍼 미연결');
        const help = new GumpHelp(root.createState(), new GumpHelpState(), { node: (token) => root.node(token) }), base = (...args) => help.handle(...args), colors = screen.colors(), type = game.find('fortGump').block + 70;
        this.#background = new ClientGumpBackground(root, game, () => 35, () => screen.shadeMaps(), () => screen.colors(), base);
        const decorationHooks = { node: (token) => root.node(token), base: (token) => root.node(token), invalidate: (rect) => app._clientRenderer.invalidate(rect, 0),
            shape: (...args) => this.#active().raster.shape(...args) };
        bindGumpDecorationAssets(decorationHooks, game);
        this.#decoration = new GumpDecoration(root.createState(), createClientDecorationState(type), { construct: (token, w, h, flags, _mode, t, frame) => this.#background.construct(token, w, h, flags, t, frame) },
            { draw: (token) => this.#background.draw(token, this.#active().target, this.#active().clip) }, root.collection(), root.lifetime(), decorationHooks);
        const assets = new GumpBackgroundAssets(game), buttonState = new ButtonGumpState(), stoneState = new StoneButtonGumpState(), scrollState = new ScrollGumpState(), widgetState = new ScrollGumpWidgetState();
        Object.assign(buttonState, { valueEvent: 0x02000070, clickEvent: 0x0200002c, rightEvent: 0x02000012, repeatEvent: 0x0200002f, baseColor: 56 });
        Object.assign(scrollState, { clickEvent: 0x0200002c, repeatEvent: 0x0200002f, stepEvent: 0x0200002e, changeEvent: 0x02000036 });
        Object.assign(stoneState, { color: 49, palette: { black: colors.basic[0], white: colors.basic[7], edge: colors.basic[8] }, backgroundType: type, backgroundFrame: 1 }); widgetState.defaultType = type;
        const devices = { buttonState, stoneState, scrollState, widgetState, backgroundColor: () => 35, type: (t) => assets.type(t), frame: (...args) => assets.frame(...args), output: { fonts, background: this.#background },
            now: () => app._gameClock.wallSeconds(), poll: (code) => app._clientInputPoll.poll(code), sound: () => app._audio?.playSound('button.wav'), baseEvent: base };
        this.#scroll = new ClientScrollControls(root, devices);
        const measure = createMixedGumpTextMeasure(fonts);
        this.#stones = new ClientStoneControls(root, { ...devices, measure: (_token, label, context, out, maximum) => { [out.width, out.height] = measure(label, decodeGumpTextContext(context), maximum | 0); } });
        const titleState = new ScrollingTextGumpWidgetState(); Object.assign(titleState, { changeEvent: 0x02000036, stepEvent: 0x0200002e });
        this.#title = new ClientScrollingText(root, fonts, sharedText.text, sharedText.buffers, this.#scroll, sharedText.markup, titleState, (number) => { app._campaignCursor = number >>> 0; app._applyCursor(); });
        this.#meta = new MetaImageGump(root.factory(), { node: (token) => root.node(token), attach: (...args) => root.attachBase(...args), position: (token) => root.collection().position(token) });
        this.#list = new MetaImageList(root.factory(), { node: (token) => root.node(token), image: (token) => root.node(token), createImage: (image) => this.#createMeta(image),
            attach: (...args) => root.attach(...args), baseAttach: (...args) => root.attachBase(...args), push: (token) => root.tree().push(token), kill: (token) => root.lifetime().kill(token),
            bounds: (token) => root.collection().bounds(token), redraw: (token, erase) => root.redraw(token, erase), notify: (...args) => root.events().bubble(...args) });
        this.#layout = new EditorIslandLayout({ fields: (token) => root.node(token).layout, node: (token) => root.node(token), image: (token) => root.node(token), resizeImage: (token) => this.#meta.resize(token),
            baseAttach: (...args) => root.attachBase(...args), push: (token) => root.tree().push(token), attach: (...args) => root.attach(...args), bounds: (token) => root.collection().bounds(token),
            position: (token) => root.collection().position(token), root: () => root.createState().entries[0], canPlace: (record) => this.#canPlace(record), assertion: (text) => { throw new Error('섬 창 원문 진단:' + text); } });
        const information = colors.named.find((color) => color.red === 219 && color.green === 213 && color.blue === 203); // 원문005b5dc8의 실제 설명 색이다.
        if (!information) throw new Error('섬 창의 실제 설명 팔레트 없음');
        this.#html = new HtmlBodyGump(new HtmlBodyGumpState(app._layout.logicalWidth, app._layout.logicalHeight, 20, information.index), { node: (token) => root.node(token), base: (token) => root.node(token),
            constructBase: (...args) => root.factory().construct(...args), allocate: () => this.#own(this.#title.allocate()), constructText: (...args) => this.#title.construct(...args), kill: (token) => root.lifetime().kill(token),
            push: (token) => root.tree().push(token), attach: (...args) => root.attach(...args), baseAttach: (...args) => root.attachBase(...args), styled: (token, bytes) => this.#title.style(token, displayTextCodec.decode(Uint8Array.from(bytes, (c) => c.charCodeAt(0)))),
            scroll: (...args) => this.#title.requestScroll(...args), slider: (...args) => this.#title.setSlider(...args), scrollable: (...args) => this.#title.setScrollable(...args) });
    }
    // 출력 밖에서 장식/그림의 현재 표면을 임의로 만들지 않는다.
    #active() { if (!this.#output) throw new Error('섬 창의 현재 출력 표면 없음'); return this.#output; }
    // 부분 생성 중 미부착 자식도 정리 목록에 포함한다.
    #own(token) { this.#owned.add(token); return token; }
    // 같은 MetaImage 가상 부착/출력과 비소유 Image 주소를 연결한다.
    #createMeta(image) {
        const root = this.#root;
        const token = this.#own(root.allocateDerived(new MetaImageGumpNode(), () => 0, (current, flags) => root.lifetime().deleteScalar(current, flags), (...args) => this.#meta.attach(...args), () => {}));
        this.#meta.construct(token, image);
        root.bindDraw(token, (current, target) => {
            const hooks = bindMetaImagePixels({ node: (t) => root.node(t), position: (t) => root.collection().position(t) }, target, new Uint8Array(256), this.#app._clientChatWindows.uiOwner.colors.maps[2]);
            new MetaImageGump(root.factory(), hooks).draw(current);
        }); return token;
    }
    // 실제 PlacingIslands 내장 Tell을 같은 설정 조회·HtmlBody·다중 줄 자식으로 만든다.
    #tell() {
        const app = this.#app, root = this.#root;
        const serial = showEmbeddedTellInConfig('PlacingIslands', app._gameData, null, { missing: (name) => { throw new Error('섬 창 내장 설명 없음:' + name); },
            construct: () => { const token = this.#own(root.allocateDerived(new HtmlBodyGumpNode(), () => 0, (current, flags) => root.lifetime().deleteScalar(current, flags), (...args) => this.#html.attach(...args), () => {})); this.#html.construct(token); root.bindDraw(token, () => {}); return token; },
            setHtml: (token, source) => this.#html.setHtml(token, source, (input, body) => {
                const parser = new HtmlTextParser(createHtmlTextParserState(), app._clientHtml.text, { picture: (_state, raw) => htmlPictureTextRepaired(raw) });
                const bytes = app._resources.fonts.encode(app._gameData.substitute(input)), text = parser.parse(Array.from(bytes, (byte) => String.fromCharCode(byte)).join(''));
                if (text.length >= body.length) throw new RangeError('섬 창 내장 설명8192BYTE 한도');
                // 원문 파서가 만든 스타일 BYTE와 마지막 NUL만 같은 본문에 쓴다.
                for (let index = 0; index < text.length; index += 1) body[index] = text.charCodeAt(index);
                body[text.length] = 0;
            }), serial: (token) => root.node(token).serial });
        const token = Array.from(root.createState().entries).find((t) => t && root.node(t)?.serial === serial); if (!token) throw new Error('섬 창 내장 설명 serial 조회 실패'); return token;
    }
    // 현재 실제 창만 돌려준다. 지연 삭제/반납한 창은 재사용하지 않는다.
    current() { const node = this.#root.node(this.#current); return node && !(node.flags & 0x10000) ? this.#current : 0; }
    // 원문432×412 부모와 생성 순서대로 일곱 자식을 조립하고 가운데 부착/모달로 공개한다.
    open() {
        if (this.current()) return this.#current;
        if (this.#owned.size) this.close(); // Done 뒤 이미 반납한 부모의 후보/미부착 소유물도 다음 창 전에 정리한다.
        if (this.#references) throw new Error('섬 창 원문 refCount == 0 진단');
        const root = this.#root, app = this.#app, node = new EditorIslandWindowNode(), colors = app._clientPaletteScreen.colors(); let token = 0;
        try {
            token = this.#own(root.allocateDerived(node, (code, x, y) => this.#handle(token, { code, x, y }), (current, flags) => this.#destroy(current, flags), (...args) => this.#layout.attach(...args), () => {}, (current) => this.#idle(current))); this.#current = token;
            root.bindDraw(token, (current, target, clip) => { const previous = this.#output; this.#output = { target, clip, raster: new GumpDecorationPixelTarget(target, app._gameAssets).hooks({}) }; try { this.#decoration.draw(current); } finally { this.#output = previous; } });
            root.bindRedraw(token, (current, erase) => this.#decoration.redraw(current, erase)); this.#decoration.construct(token, 432, 412); node.vtable = 0x50d308; node.currentImage.destroy(); node.preview = new ChunkMap(14, 14);
            this.#references += 1; node.counted = true; node.command = 4; node.layout.image = node.currentImage; node.layout.interaction = node.interaction;
            node.interaction.sharedFlags = { get value() { return node.flags; }, set value(value) { node.flags = value >>> 0; } };
            const fields = node.layout; fields.background = this.#own(this.#background.create(1, 1, 0x03e40000, 127, 0)); fields.map = this.#createMeta(node.currentImage); root.node(fields.map).alignFlags |= 12;
            fields.hidden = this.#own(this.#title.allocate()); this.#title.construct(fields.hidden, 0, 0, 0, 0);
            fields.title = this.#own(this.#title.allocate()); this.#title.construct(fields.title, 0, 0, 0, 0);
            let list = 0; list = this.#own(root.allocateDerived(new MetaImageListNode(), (event, x, y) => this.#list.handle(list, event, x, y), (current, flags) => root.lifetime().deleteScalar(current, flags), (...args) => this.#list.attach(...args), () => {})); fields.list = list; this.#list.construct(list, 4);
            root.bindDraw(list, (current, target) => new MetaImageList(root.factory(), { node: (t) => root.node(t), bounds: (t) => root.collection().bounds(t), green: () => colors.basic[2], fill: (rect, color) => target.fill(rect, color, true) }).draw(current));
            fields.done = this.#own(this.#stones.allocate()); const label = new Uint8Array(64), encoded = app._resources.fonts.encode(app._resources.translate('Done')); label.set(encoded.subarray(0, 63));
            this.#stones.construct(fields.done, 0, 0, label, colors.named[9].index); this.#stones.backend().fitToText(fields.done);
            root.bindDraw(fields.done, (current, target) => this.#stones.backend().draw(current, root.collection(), createMixedGumpTextDrawer(app._resources.fonts, target, this.#glyphs), target)); fields.tell = this.#tell();
            root.node(fields.hidden).textContext.set([2, 0, colors.basic[7], 0, 0, colors.basic[3], 1, 1]); this.#title.replaceText(fields.hidden, new Uint8Array(1)); this.#title.requestScroll(fields.hidden, 0); root.node(fields.hidden).flags &= ~1;
            this.#title.replaceText(fields.title, new Uint8Array(1)); root.node(fields.title).textContext.set([2, 3, colors.basic[7], 0, 0, 0, 1, 1]); this.#title.style(fields.title, app._resources.translate('Place New Islands\n')); this.#title.requestScroll(fields.title, 0); this.#title.fit(fields.title); root.node(fields.title).alignFlags |= 4;
            // 원문 최초 부착은 실제 창의 최종 배치보다 먼저 자식 소유 관계를 확정한다.
            for (const child of [fields.title, fields.background, fields.map, fields.hidden, fields.list, fields.done, fields.tell]) root.attach(child, 0, 0, child === fields.map ? fields.background : token, 0);
            root.node(fields.done).alignFlags |= 4; node.flags = ((node.flags & ~0x200) | 0x800) >>> 0; root.lifetime().setIdle(token, true); node.alignFlags |= 12; root.tree().addDepth(token, (-80 - node.depth) >>> 0);
            root.attach(token, 0, 0, root.createState().entries[0], 2); setModal(root, token); app._displayDirty = true; return token;
        } catch (error) { this.close(); throw error; }
    }
    // manager 관문 뒤 현재 지도와21행 후보를 원문 순서대로 교체한다. 부분 실패의 앞선 효과를 되돌리지 않는다.
    refresh(token = this.current()) {
        const root = this.#root, node = root.node(token); if (!(node instanceof EditorIslandWindowNode)) throw new Error('섬 창 실제 부모 없음'); node.ready = 0;
        if (!this.#islands.managerAvailable()) return;
        node.currentImage.destroy(); const map = this.#islands.buildMapShape(node.preview); if (!map) throw new Error('섬 창 지도 생성 중 manager 소실'); node.currentImage.copyFrom(map); map.destroy();
        if (!node.currentImage.shape().length) throw new Error('섬 창 원문 currentImage.shape != NULL 진단');
        // 현재 첫 이미지를 두 번 Destroy한 뒤 목록 Kill/압축을 수행한다.
        while (root.node(node.layout.list).count > 0) { const image = this.#list.image(node.layout.list, 0); if (image) { image.destroy(); image.destroy(); this.#images.delete(image); } this.#list.remove(node.layout.list, 0); }
        // 각 후보마다 seed→실제 Image→crop1→목록 Add를 유지한다.
        for (let index = 0; index < 21; index += 1) {
            const record = node.interaction.choices.subarray(index * 6, index * 6 + 6); if (!(record[1] & 1)) seedFortTerritoryRecord(record, index, (limit) => this.#owner.random.next(limit));
            const image = this.#islands.buildChoiceShape(record); this.#images.add(image); if (!image.shape().length) throw new Error('섬 창 원문 im->shape != NULL 진단'); this.#list.add(node.layout.list, image, index); node.ready = 1;
        }
        root.tree().push(token); root.attach(token, node.x, node.y, 0, 0);
    }
    // shape가 생긴 뒤 dirty를 지우며 원문 기본 pulse ID0의 실제 Uber 루트 관문을 확인한다.
    #idle(token) {
        const node = this.#root.node(token); if (!node.interaction.dirty) return; this.refresh(token);
        if (node.currentImage.shape().length) { this.#root.redraw(token, false); node.interaction.dirty = 0; }
        if (node.ready) { const uber = this.#root.root(); if (uber.vtable !== 0x51503c || !(uber.minimapDivider || uber.vertical || (uber.minimap & 0x10))) throw new Error('섬 창 점멸 대상의 실제 Uber 자식 미연결'); }
    }
    // 현재 독립 지도/프레임/piece와 원문14×14 bounds로 읽기 전용 판정만 한다.
    #canPlace(record) { const node = this.#root.node(this.current()); return canPlaceIsland(node.preview, this.#owner.core.frames.map((table) => table.codes), () => this.#owner.piece, { bounds: { left: 0, top: 0, right: 14, bottom: 14 } }, record, (text) => { throw new Error('섬 창 배치 진단:' + text); }); }
    // 닫기·선택·취소는 같은 실제 목록/드래그 부모를 쓰며 World 변경은 선택된 실제 장치만 허용한다.
    #handle(token, event) {
        const root = this.#root, node = root.node(token), bounds = (t) => { const b = root.collection().bounds(t); return [b.left, b.top, b.right, b.bottom]; };
        const handled = handleEditorIslandDrag(node.interaction, event, { closeSerial: () => root.node(node.layout.done).serial, killParent: () => root.lifetime().kill(token), pushParent: () => { if (!root.lifetimeState().focus) root.lifetimeState().focus = token; },
            assertion: (text) => { throw new Error('섬 창 원문 진단:' + text); }, image: (index) => this.#list.image(node.layout.list, index), selection: () => root.node(node.layout.list).selection, recordIndex: (index) => this.#list.id(node.layout.list, index),
            createDrag: (image) => this.#createMeta(image), adjustDrag: (drag) => this.#meta.resize(drag), killDrag: (drag) => root.lifetime().kill(drag), size: (drag) => [root.node(drag).baseWidth, root.node(drag).baseHeight],
            attachDrag: (drag, x, y) => { root.attach(drag, x, y, root.createState().entries[0], 0); root.node(drag).depth = 0xffffff9c; }, parentBounds: () => bounds(token), listBounds: () => bounds(node.layout.list), mapBounds: () => bounds(node.layout.map), mapSize: () => [node.preview.xLength, node.preview.yLength],
            drop: (record) => { if (typeof this.#controls.drop !== 'function') throw new Error('섬 창의 실제 World 드롭 미연결'); return this.#controls.drop(node.preview, record); }, camera: this.#controls.camera,
            releaseImage: (image) => { image.destroy(); this.#images.delete(image); }, remove: (index) => this.#list.remove(node.layout.list, index), clearSelectionAndUpdate: () => { root.node(node.layout.list).selection = -1; root.redraw(node.layout.list, false); }, incrementRevision: this.#controls.revision });
        this.#app._displayDirty = true; return handled ? 1 : 0;
    }
    // 원문 Motion 가상 호출은 드래그 중에만 배치 미리보기를 갱신한다.
    motion(x, y) { const token = this.current(); if (token && this.#root.node(token).interaction.drag) { this.#layout.motion(token, x, y); this.#app._displayDirty = true; } }
    // 부모의 두 Image Destroy와 참조 수 감소를 공통 기본 소멸보다 먼저 수행한다.
    #destroy(token, flags) { const node = this.#root.node(token); node.vtable = 0x50d308; node.currentImage.destroy(); if (node.counted) { this.#references -= 1; node.counted = false; } node.currentImage.destroy(); return this.#root.lifetime().deleteScalar(token, flags); }
    // 창 이탈·생성 실패는 같은 실제 지연 삭제를 마친 뒤 미부착 토큰/후보 버퍼까지 반납한다.
    close() {
        const root = this.#root, token = this.current(); this.#current = 0; if (token) root.lifetime().kill(token); root.lifetime().cleanup();
        // 부모 삭제가 자식도 반납하므로 각 방문마다 현재 등록 여부를 다시 확인한다.
        for (const owned of this.#owned) { const node = root.node(owned); if (!node) continue; if (root.createState().entries[node.id] === owned) root.remove(owned); else root.discardUnregistered(owned); }
        this.#owned.clear(); this.#scroll.close(); this.#stones.close();
        // MetaImage는 Image를 소유하지 않으므로 마지막 소유 버퍼는 창 장치가 반납한다.
        for (const image of this.#images) image.destroy(); this.#images.clear();
    }
}
