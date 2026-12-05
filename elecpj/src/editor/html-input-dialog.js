// CPP SaveFortNameDialog::ShowInput의 원문 기하·41BYTE 입력·80BYTE 후속 섹션을 같은 공통 부모에 연결한다.
import {SaveFortNameDialog} from '../../../webpj/www/ui/save-fort-name-dialog.js';
// 도달한 실제 작성 장치만 요구한다.
function need(h,name,...args){if(typeof h[name]!=='function')throw new Error('HTML 입력 실제 장치 미연결:'+name);return h[name](...args);}
// 원문 float 저장과 double 승격 뒤 정수 절삭을 구별하는 HTML 입력 부모다.
export class HtmlInputDialog extends SaveFortNameDialog {
    #state;#hooks; // 같은 화면/등록표와 값으로 복사한 실제 장치다.
    constructor(state,hooks){super(state,hooks);this.#state=state;this.#hooks={...hooks};} // 생성 자체는 노드를 만들지 않는다.
    // 입력 모드1은 문자 안내이며 다른 모드는 숫자 안내만 바꾼다. 숫자 필터는 추가하지 않는다.
    showInput(mode,title,continuation){
        const h=this.#hooks,state=this.#state,section=continuation.split('\0',1)[0];
        if(section.length>=80||[...section].some((letter)=>letter.charCodeAt(0)>255))throw new RangeError('HTML 입력 후속 섹션80BYTE 범위');
        const token=need(h,'allocate',0x128);need(h,'decoration',token,200,100);const root=this.node(token);root.vtable=0x517d00;root.command=68;root.fortMode=mode>>>0;root.canCancel=1;root.inputSection=new Uint8Array(80);root.inputSection.set(Uint8Array.from(section,(letter)=>letter.charCodeAt(0)));
        root.entry=need(h,'allocate',0x110);need(h,'textEntry',root.entry,Math.trunc(root.baseWidth*Math.fround(0.8)),18,mode===1?'Enter Text':'Enter Number');const entry=need(h,'entry',root.entry);if(!entry)throw new Error('HTML 입력 실제 편집 자식 없음');entry.maxLength=0x29;entry.multiline=0;
        need(h,'attach',root.entry,Math.fround(Math.fround(root.baseWidth-this.base(root.entry).baseWidth)*0.5),45,token,0);
        const border=need(h,'allocate',0xb8);need(h,'background',border,Math.fround(this.base(root.entry).baseWidth+8),Math.fround(this.base(root.entry).baseHeight+4));need(h,'attach',border,Math.fround(this.base(root.entry).x-4),Math.fround(this.base(root.entry).y-2),token,0);
        root.title=need(h,'allocate',0xa4);need(h,'inputTitle',root.title,this.base(root.entry).x,need(h,'translate',title));this.base(root.title).alignFlags|=4;need(h,'attach',root.title,this.base(root.entry).x,10,token,0);need(h,'fitTitle',root.title);need(h,'push',root.title);this.base(root.title).alignFlags=4;need(h,'attach',root.title,this.base(root.title).x,this.base(root.title).y,token,2);
        this.buttons(token,Math.fround(Math.fround(this.base(root.entry).y+this.base(root.entry).baseHeight)+15));root.baseHeight=Math.fround(root.baseHeight+4);root.height=Math.fround(root.baseHeight*root.scale);root.baseWidth=Math.max(root.baseWidth,Math.fround(this.base(root.title).baseWidth+32));root.width=Math.fround(root.baseWidth*root.scale);
        need(h,'attach',token,Math.fround(Math.fround(state.screenWidth-root.baseWidth)*0.5),Math.fround(Math.fround(state.screenHeight-root.baseHeight)*0.5),state.entries[0],0);need(h,'depth',token,((root.depth|0)-76)|0);need(h,'modal',token);return token;
    }
}
