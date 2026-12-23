// CPP RawMenuMultiplayer의 실제 창 생성/현재 라벨/부착/serial 입력을 같은 Client Gump에 연결한다.
import {GumpCreateNode} from '../../../webpj/www/ui/gump-create.js';
import {ClientStoneControls} from '../../../webpj/www/ui/client-stone-controls.js';
import {ClientTextEntryControls,createMixedGumpTextMeasure} from '../../../webpj/www/ui/client-text-entry-controls.js';
import {createClientTextOutput,createMixedGumpTextDrawer} from '../../../webpj/www/ui/client-text-entry-draw.js';
import {ButtonGumpState} from '../../../webpj/www/ui/button-gump.js';
import {StoneButtonGumpState} from '../../../webpj/www/ui/stone-button-gump.js';
import {ScrollGumpState} from '../../../webpj/www/ui/scroll-gump.js';
import {ScrollGumpWidgetState} from '../../../webpj/www/ui/scroll-gump-widgets.js';
import {TextEntryGumpState} from '../../../webpj/www/ui/text-entry-gump.js';
import {GumpBackgroundAssets} from '../../../webpj/www/render/gump-background-draw.js';
import {GumpGlyphColorState,decodeGumpTextContext} from '../../../webpj/www/render/gump-text-draw.js';
import {setModal} from '../../../webpj/www/ui/client-money-dialog.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js'; // 번역한 돌 버튼 라벨의 확장 문자 4BYTE 부호화다.
import { stoneButtonPalette } from '../../../webpj/www/core/palette-colors.js'; // 돌 단추 세 색(외곽선은 명명 색 55,51,54)을 cpppj ButtonColors와 같게 고른다. (2026-12-23 E2979)

// 네 행과 두 하단 버튼의 실제 callback 번호다. TCP/IP 행과 Sub ID는 별도 무효과 입력이다.
export const MultiplayerOptionsAction=Object.freeze({ChooseFort:0,ChooseName:1,ChooseServer:2,ChooseProtocol:3,Connect:4,Cancel:5});
// 원문 미부착 편집 자식의 첫 VT 문자열과 돌 버튼 라벨 물리64BYTE다.
const NATIVE_THIS=String.fromCharCode(0x88,0x5c,0x51),LABEL_BYTES=64;
// 두 float 덧셈의 각 원문 저장 폭을 유지한다.
function add(a,b) { return Math.fround(Math.fround(a)+Math.fround(b)); }
// C문자열의 첫 NUL과 C locale의 ASCII 대소문자만 비교한다.
function cLower(value) { const at=value.indexOf('\0');return (at<0?value:value.slice(0,at)).replace(/[A-Z]/gu,(char)=>String.fromCharCode(char.charCodeAt(0)+32)); }

// 원문0xe0 파생의 실제 자식 토큰이며 entry는 생성해도 트리에 부착하지 않는다.
export class MultiplayerOptionsWindowNode extends GumpCreateNode {
    decoration=0;title=0;entry=0; // +a0/+a4/+b8의 장식/제목/숨은 편집 자식이다.
    labels=[0,0,0,0];arrows=[0,0,0,0]; // 현재 네 정보 행과 그 상대 선택 버튼이다.
    connect=0;cancel=0;subscriber=0; // Connect!/Cancel/Sub ID의 독립 serial 입력 자식이다.
}

// 여러 옵션 창과 부분 생성/미부착 자식을 같은 Client 수명에 소유한다. 생성자는 창을 열지 않는다.
export class ClientMultiplayerOptionsWindow {
    #root;#fonts;#screen;#parts;#devices;#shared;#entryDevices;#entries=null;#stones; // 같은 실제 UI/자산 장치와 장기 편집/돌 버튼 소유자다.
    #contexts=new Map();#owned=new Set();#disposed=false; // 창별 현재 callback과 부분 생성 노드의 소유권이다.
    #output=null;#glyphs=new GumpGlyphColorState(); // 편집 자식이 출력 중에만 빌리는 표면/현재 글자 색이다.
    // parts는 기존 text/decoration/background/backgroundType이며 devices는 현재 시각/입력/음향/기본 Help다.
    constructor(root,game,fonts,screen,parts,devices) {
        if(!root||!game||!fonts||!screen||!parts?.text||!parts.decoration||!parts.background||!Number.isInteger(parts.backgroundType)||['now','poll','sound','baseHandle'].some((name)=>typeof devices?.[name]!=='function'))throw new TypeError('Multiplayer Options의 같은 실제 Client UI 장치 필요');
        this.#root=root;this.#fonts=fonts;this.#screen=screen;this.#parts=parts;this.#devices=devices;
        const colors=screen.colors(),assets=new GumpBackgroundAssets(game),measure=createMixedGumpTextMeasure(fonts),buttonState=new ButtonGumpState(),stoneState=new StoneButtonGumpState(),scrollState=new ScrollGumpState(),widgetState=new ScrollGumpWidgetState(),entryState=new TextEntryGumpState();
        Object.assign(buttonState,{valueEvent:0x02000070,clickEvent:0x0200002c,rightEvent:0x02000012,repeatEvent:0x0200002f,baseColor:56});Object.assign(scrollState,{clickEvent:0x0200002c,repeatEvent:0x0200002f,stepEvent:0x0200002e,changeEvent:0x02000036});
        Object.assign(stoneState,{color:49,defaultContext:Uint32Array.of(0,0,0,0,0,0,1,1),palette: stoneButtonPalette(colors),backgroundType:parts.backgroundType,backgroundFrame:1});widgetState.defaultType=parts.backgroundType; // 실제 RawButtonControls의 현재 기본 문맥 꼬리1/1도 빌린다.
        Object.assign(entryState,{brown:colors.named[9].index,black:colors.basic[0],yellow:colors.basic[5]});
        this.#shared={buttonState,stoneState,scrollState,widgetState,backgroundColor:()=>35,type:(type)=>assets.type(type),frame:(...args)=>assets.frame(...args),output:{fonts,background:parts.background},now:devices.now,poll:devices.poll,sound:()=>devices.sound('button.wav'),baseEvent:devices.baseHandle};
        this.#stones=new ClientStoneControls(root,{...this.#shared,measure:(_token,label,context,out,maximum)=>{[out.width,out.height]=measure(label,decodeGumpTextContext(context),maximum|0);}});
        this.#entryDevices={...this.#shared,entryState,fonts,drawBackground:(token)=>this.#active().drawBackground(token),drawText:(...args)=>this.#active().drawText(...args),fill:(...args)=>this.#active().fill(...args)};
    }
    // 최종 소유자 반납 뒤 늦은 요청은 이전 Client의 노드를 재사용하지 못한다.
    #live() { if(this.#disposed)throw new Error('반납한 Multiplayer Options 소유자'); }
    // 실제 편집 출력 밖에서 표면을 새로 만들지 않는다.
    #active() { if(!this.#output)throw new Error('Multiplayer Options 편집 자식의 현재 출력 없음');return this.#output; }
    // 최초 편집 장치의 필수 시각을 창 생성 전에 검사하고 clipboard는 실제 선택까지 미룬다.
    #enableEntry(editor) { if(this.#entries)return;if(typeof editor?.now!=='function')throw new Error('Multiplayer Options 편집 시각 장치 미연결');this.#entries=new ClientTextEntryControls(this.#root,{...this.#entryDevices,now:editor.now,clipboardRead:editor.clipboardRead,clipboardWrite:editor.clipboardWrite}); }
    // 같은 현재 창만 조회하며 다른 파생/해제된 토큰으로 대체하지 않는다.
    #node(token) { const node=this.#root.node(token);if(!(node instanceof MultiplayerOptionsWindowNode)||!this.#contexts.has(token))throw new Error('Multiplayer Options의 실제 창 미등록');return node; }
    // 원문 할당 크기마다 기존 실제 파생 공장을 사용하고 부분 생성도 소유 목록에 둔다.
    #allocate(bytes) {
        const root=this.#root;let token;
        if(bytes===0x110){token=this.#entries.allocate(false);root.bindDraw(token,(current,target,clip)=>{const previous=this.#output;this.#output=createClientTextOutput(root,this.#fonts,{draw:(value)=>this.#parts.background.draw(value,target,clip)},target,this.#glyphs);try{this.#entries.backend().draw(current);}finally{this.#output=previous;}});}
        else if(bytes===0x170){token=this.#stones.allocate();root.bindDraw(token,(current,target)=>this.#stones.backend().draw(current,root.collection(),createMixedGumpTextDrawer(this.#fonts,target,this.#glyphs),target));}
        else if(bytes===0xc4)token=this.#parts.decoration.allocate();
        else if(bytes===0xa4)token=this.#parts.text.allocate();
        else if(bytes===0xe0){token=root.allocateDerived(new MultiplayerOptionsWindowNode(),(event,first,second)=>this.handle(token,event,first,second),(current,flags)=>{root.lifetime().deleteScalar(current,flags);if(flags&1){this.#contexts.delete(current);this.#owned.delete(current);}},(...args)=>this.attach(...args),()=>{});root.bindDraw(token,()=>{});}
        else throw new RangeError('Multiplayer Options 실제 할당 크기 범위');
        this.#owned.add(token);return token;
    }
    // 현재 스타일 체인을 먼저 지우고 같은 노드 문맥으로 실제 문자를 파싱한다.
    #text(token,value) { this.#parts.text.clear(token);this.#parts.text.style(token,value); }
    // 번역 뒤 현재 값을 읽고 첫 %s 한 곳에만 문자열을 그대로 삽입한다.
    #label(context,pattern,value) { if(typeof context.translate!=='function'||typeof value!=='function')throw new Error('Multiplayer Options 현재 번역/값 미연결');const text=context.translate(pattern),current=value(),at=text.indexOf('%s');if(at<0)throw new Error('Multiplayer Options 번역의 실제 %s 누락');return text.slice(0,at)+current+text.slice(at+2); }
    // 원문 돌 버튼 라벨의 실제64BYTE와 마지막 NUL을 보존한다. 번역한 한국어·일본어 글자는 게임 표시 부호화(선두 0x1f 네 BYTE)로 넣어 다른 돌 버튼과 같은 혼합 글자 출력을 쓴다.
    // (2026-12-20: 유니코드 글꼴의 UTF-16 코드를 BYTE 배열에 잘라 넣어 한국어 `취소`가 깨지던 결함 수정)
    #stone(token,text) { const bytes=displayTextCodec.encode(text);if(bytes.length>=LABEL_BYTES)throw new RangeError('Multiplayer Options 돌 버튼64BYTE 라벨 범위');const label=new Uint8Array(LABEL_BYTES);label.set(bytes);this.#stones.construct(token,0,0,label,this.#screen.colors().named[8].index,null);this.#stones.backend().fitToText(token); }
    // 250×145와 현재 자식 높이/폭으로 매번 라벨/설정을 읽고 원문 Move/MoveRelative를 실행한다.
    attach(token,x,y,parent,mode) {
        this.#live();const root=this.#root,node=this.#node(token),context=this.#contexts.get(token);node.width=Math.fround(node.scale*250);node.height=Math.fround(node.scale*145);node.baseWidth=250;node.baseHeight=145;
        root.tree().move(node.decoration,0,0,token);root.tree().move(node.title,0,5,token);
        if(['fortName','playerName','serverName','rememberFort'].some((name)=>typeof context[name]!=='function'))throw new Error('Multiplayer Options 현재 이름/설정 장치 미연결');
        this.#text(node.labels[0],this.#label(context,'~ySave Game: ~w%s',context.fortName));context.rememberFort(context.fortName());this.#text(node.labels[1],this.#label(context,'~yPlayer Name: ~w%s',context.playerName));this.#text(node.labels[2],this.#label(context,'~yServer: ~w%s',context.serverName));this.#text(node.labels[3],this.#label(context,'~yProtocol: ~w%s',()=> 'TCP/IP'));
        root.node(node.arrows[3]).flags&=~1;root.tree().move(node.labels[0],10,30,token);
        for(let index=1;index<4;index++)root.tree().moveRelative(node.labels[index],node.labels[index-1],0,3,4,token); // 이전 행의 현재 높이 뒤3픽셀이다.
        for(let index=0;index<4;index++)root.tree().moveRelative(node.arrows[index],node.labels[index],10,-4,8,token); // 현재 행 오른쪽 끝에서 배치한다.
        const bottom=(child)=>Math.fround((node.baseHeight|0)-(root.node(child).baseHeight|0)-10); // 각 높이의 원문 정수부만 뺀다.
        root.tree().move(node.connect,10,bottom(node.connect),token);root.tree().move(node.cancel,add(add(10,root.node(node.connect).baseWidth),10),bottom(node.cancel),token);
        if(context.special&&context.special())root.node(node.subscriber).flags|=1;else root.node(node.subscriber).flags&=~1;
        root.tree().move(node.subscriber,add(add(add(10,root.node(node.connect).baseWidth),root.node(node.cancel).baseWidth),20),bottom(node.subscriber),token);root.attachBase(token,x,y,parent,mode);
        // 번역표가 생기기 전에 저장한 영어 `Unnamed`도 이름 없음으로 본다. (2026-12-20: 한국어 `이름 없음` 번역 추가에 따른 이름 입력 유지)
        const unnamed=context.translate('Unnamed'),name=cLower(context.playerName());if(name===cLower(unnamed)||name===cLower('Unnamed'))context.action(MultiplayerOptionsAction.ChooseName);
    }
    // 공장 생성 순서와 미부착 entry·제목/버튼 맞춤·하단 정렬/깊이/모달을 그대로 실행한다.
    show(input={}) {
        this.#live();const context={...input,editor:{...input.editor}};this.#enableEntry(context.editor);if(typeof context.translate!=='function'||typeof context.action!=='function')throw new Error('Multiplayer Options 실제 생성 문맥 누락');
        const token=this.#allocate(0xe0);this.#contexts.set(token,context);const root=this.#root,node=this.#node(token);root.factory().construct(token,0,0,0,1);node.vtable=0x00515c88;node.flags|=0x800;node.command=61;
        node.decoration=this.#allocate(0xc4);this.#parts.decoration.construct(node.decoration,0,0);root.node(node.decoration).alignFlags|=3;root.node(node.decoration).secondaryDepth=1;
        node.title=this.#allocate(0xa4);this.#parts.text.construct(node.title,0,0,0,0);this.#text(node.title,context.translate('~w~3~EMultiplayer Options'));this.#parts.text.fit(node.title);root.node(node.title).alignFlags|=4;
        node.entry=this.#allocate(0x110);this.#entries.construct(node.entry,Math.trunc(Math.fround(node.baseWidth*Math.fround(0.8))),24,NATIVE_THIS,0,0,this.#screen.colors().basic[5]);root.node(node.entry).maxLength=0x29;root.node(node.entry).multiline=0;
        for(let index=0;index<4;index++){node.labels[index]=this.#allocate(0xa4);this.#parts.text.construct(node.labels[index],200,17,0,0);} // 네 한 줄 자식은 실제200×17이다.
        for(let index=0;index<4;index++){node.arrows[index]=this.#allocate(0x170);this.#stone(node.arrows[index],'>');} // 생성 serial 순서를 유지한다.
        node.connect=this.#allocate(0x170);this.#stone(node.connect,context.translate('Connect!'));node.cancel=this.#allocate(0x170);this.#stone(node.cancel,context.translate('Cancel'));
        const width=Math.fround(Math.trunc(Math.max(root.node(node.connect).baseWidth,root.node(node.cancel).baseWidth)));for(const button of [node.connect,node.cancel]){const child=root.node(button);child.baseWidth=width;child.width=Math.fround(width*child.scale);} // 두 현재 버튼 폭의 최대 정수부만 맞춘다.
        node.subscriber=this.#allocate(0x170);this.#stone(node.subscriber,'Sub ID');node.alignFlags|=0x20;this.attach(token,0,0,root.createState().entries[0],2);root.tree().addDepth(token,((node.depth|0)-80)>>>0);setModal(root,token);return token;
    }
    // 닫힌/다른 창은 무효과이며 원문 Push 뒤 같은 위치에서 현재 값을 다시 부착한다.
    refresh(token) { this.#live();const node=this.#root.node(token);if(!(node instanceof MultiplayerOptionsWindowNode)||!this.#contexts.has(token)||(node.flags&0x10004))return;this.#root.tree().push(token);this.attach(token,node.x,node.y,0,0); }
    // 현재 serial만 비교하고 선택 효과가 정상 복귀한 뒤에만 Connect/Cancel의 Kill을 실행한다.
    handle(token,event,first,second) {
        this.#live();const node=this.#node(token),context={...this.#contexts.get(token)},root=this.#root,code=event&0x03ffffff;
        if(code===0x0200002c){for(let index=0;index<4;index++){if((first>>>0)!==root.node(node.arrows[index]).serial)continue;if(index===3)return 1;context.action(index);return this.#devices.baseHandle(token,event,first,second);} // 네 선택 버튼의 serial을 순서대로 비교한다.
            if((first>>>0)===root.node(node.connect).serial){context.action(MultiplayerOptionsAction.Connect);root.lifetime().kill(token);return 1;}if((first>>>0)===root.node(node.cancel).serial){context.action(MultiplayerOptionsAction.Cancel);root.lifetime().kill(token);return 1;}if((first>>>0)===root.node(node.subscriber).serial)return 1;
        }else if(code===0x020000c8||code===0x0200006d){root.tree().push(token);this.attach(token,node.x,node.y,0,0);}
        return this.#devices.baseHandle(token,event,first,second);
    }
    // 관측/입력도 같은 실제 숨은 TextEntry 처리기를 빌린다.
    entries() { this.#live();return this.#entries; }
    // 공통 화면 반납에서 부분 생성/미부착 자식까지 닫고 공유 글자/장식 owner 자체는 반납하지 않는다.
    close() { this.#live();for(const token of this.#owned){const node=this.#root.node(token);if(node&&!(node.flags&0x10004))this.#root.lifetime().kill(token);}this.#root.lifetime().cleanup();this.#entries?.close();this.#stones.close();this.#root.lifetime().cleanup();this.#owned.clear();this.#contexts.clear(); }
    // 최종 Client UI 반납에서만 장치 참조를 놓는다.
    dispose() { if(this.#disposed)return;this.close();this.#disposed=true;this.#entries=this.#stones=this.#entryDevices=this.#shared=this.#parts=this.#devices=this.#screen=this.#fonts=this.#root=null; }
}
