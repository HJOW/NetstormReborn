// CPP와 같은 외곽 문맥/화면 크기/입력만 공급하고 기대 배치/생성값은 계산하지 않는다.
import {ClientGumpRoot} from '../../webpj/www/ui/client-gump-root.js';
import {createClientMultiplayerWindow} from '../src/network/netstorm-multiplayer-window.js';
import {MultiplayerOptionsWindowNode} from '../src/network/client-multiplayer-options.js';
// trace 문자열만 CPP와 같은 BYTE로 구분한다.
function hex(text) { return text?Buffer.from(text).toString('hex'):'-'; }
// 한 사례에 같은 실제 공통 루트와 실제 자산/글꼴을 공급한다.
export function multiplayerOptionsCase(app,name) {
    const width=name==='ratio640'?640:name.startsWith('ratio1280')?1280:1024,height=name==='ratio640'?480:name==='ratio1280x720'?720:name==='ratio1280x800'?800:name==='ratio1280x960'?960:name==='ratio1280x1024'?1024:768;
    const root=new ClientGumpRoot(width,height,()=>false,()=>{}),window=createClientMultiplayerWindow(root,app._gameAssets,app._resources.fonts,app._clientPaletteScreen,()=>app._clientChatWindows.uiOwner.colors.maps[2],{now:()=>0,poll:()=>({code:0x80000000,x:0,y:0}),sound:()=>{},invalidate:()=>{}});
    let trace='',fort='LocalFort',player=name==='unnamed'?'Unnamed':name==='unnamed-case'?'uNnAmEd':'Local Host',server='127.0.0.1',fortReads=0,token=0,handled=0,failed=false;
    if(name==='unnamed-nul')player='Unnamed\0Tail'; // C문자열 비교와 표시 입력의 전체 길이를 구별한다.
    // 번역과 각 현재 값의 실제 조회 순서만 기록한다.
    const context={editor:{now:()=>0},translate:(text)=>{trace+='T'+hex(text)+';';if(name==='missing-format'&&text.includes('%s'))return 'NO MARKER';if(name==='translated'&&text==='Connect!')return 'Connect to Server';if(name==='translated'&&text==='Cancel')return 'Go Back';return text;},
        fortName:()=>{fortReads++;const value=name==='getter-change'&&fortReads>1?'ChangedFort':fort;trace+='F'+hex(value)+';';return value;},playerName:()=>{trace+='P'+hex(player)+';';return player;},serverName:()=>{trace+='N'+hex(server)+';';return server;},rememberFort:(value)=>{trace+='R'+hex(value)+';';},special:()=>{trace+='X;';return name==='special';},
        action:(action)=>{trace+='A'+action+';';if(name==='action-failure')throw new Error('선택 callback 실패');if(name==='action-refresh')window.refresh(token);}};
    if(name==='missing-fort')context.fortName=undefined;if(name==='missing-player')context.playerName=undefined;if(name==='missing-server')context.serverName=undefined;if(name==='missing-remember')context.rememberFort=undefined;if(name==='missing-translate')context.translate=undefined;if(name==='missing-action')context.action=undefined;
    if(name==='missing-clock')context.editor.now=undefined;if(name==='no-special')context.special=undefined;
    try {
        token=window.show(context);if(name==='double')token=window.show(context);
        if(name==='refresh'||name==='refresh3'){fort='NextFort';player='Opponent Bot';server='localhost';for(let repeat=0;repeat<(name==='refresh3'?3:1);repeat++)window.refresh(token);} // 같은 현재값/노드로만 갱신한다.
        if(name==='event-c8'||name==='event-6d')handled=window.handle(token,name==='event-c8'?0x020000c8:0x0200006d,0,0);
        if(name.startsWith('choose-')||['subscriber','connect','cancel','wrong-serial','high-bits','action-failure','action-refresh'].includes(name)){
            const node=root.node(token),selected=name==='choose-name'?node.arrows[1]:name==='choose-server'?node.arrows[2]:name==='choose-protocol'?node.arrows[3]:name==='subscriber'?node.subscriber:name==='connect'||name==='action-failure'?node.connect:name==='cancel'?node.cancel:node.arrows[0];handled=window.handle(token,name==='high-bits'?0x8200002c:0x0200002c,name==='wrong-serial'?0xffffffff:root.node(selected).serial,17);
        }
    }catch{failed=true;}
    if(!token)token=root.createState().entries.find((candidate)=>root.node(candidate) instanceof MultiplayerOptionsWindowNode)??0;
    return{root,window,token,handled,failed,trace,dispose:()=>{window.dispose();root.dispose();}};
}

// 같은 실제 자식 토큰을 의미 있는 역할로만 대응시켜 호스트 주소 숫자를 비교하지 않는다.
export function multiplayerRoles(s) { const node=s.token?s.root.node(s.token):null,names=['window','decoration','title','entry','label0','label1','label2','label3','arrow0','arrow1','arrow2','arrow3','connect','cancel','subscriber'],tokens=node?[s.token,node.decoration,node.title,node.entry,...node.labels,...node.arrows,node.connect,node.cancel,node.subscriber]:new Array(15).fill(0);return{names,tokens,lookup:new Map(tokens.map((token,index)=>[token,names[index]]).filter(([token])=>token))}; }
