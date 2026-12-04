// World와 독립인 실제 Client Gump/글자/장식으로 LAN 옵션 창 공장을 조립한다.
import {ClientMultiplayerOptionsWindow} from './client-multiplayer-options.js';
import {ClientGumpBackground} from '../../../webpj/www/ui/client-gump-background.js';
import {ClientGumpDecoration,createClientDecorationState} from '../../../webpj/www/ui/client-gump-decoration.js';
import {ClientTextGump} from '../../../webpj/www/ui/client-text-gump.js';
import {makeClientTextMarkup} from '../../../webpj/www/ui/client-text-markup.js';
import {GumpHelp,GumpHelpState} from '../../../webpj/www/ui/gump-help.js';

// 독립 공통 루트 검사와 자연 Client가 같은 실제 공장을 사용하도록 자산/현재 색표만 명시한다.
export function createClientMultiplayerWindow(root,game,fonts,screen,colorMap,devices,sharedText=null) {
    const help=new GumpHelp(root.createState(),new GumpHelpState(),{node:(token)=>root.node(token)}),base=(...args)=>help.handle(...args),backgroundType=game.find('fortGump').block+70;
    const background=new ClientGumpBackground(root,game,()=>35,()=>screen.shadeMaps(),()=>screen.colors(),base),text=sharedText??new ClientTextGump(root,fonts,base,makeClientTextMarkup(game,()=>screen.colors(),colorMap,devices.sound));
    const decoration=new ClientGumpDecoration(root,game,background,createClientDecorationState(backgroundType),base,devices.invalidate);
    return new ClientMultiplayerOptionsWindow(root,game,fonts,screen,{background,text,decoration,backgroundType},{...devices,baseHandle:base});
}

// 같은 Client HUD의 글자 체인/현재 팔레트/시계/입력만 빌리며 Session/loaded·새 화면을 요구하지 않는다.
export function makeNetstormMultiplayerWindow(app) {
    const root=app._clientGump,game=app._gameAssets,fonts=app._resources?.fonts,screen=app._clientPaletteScreen,shared=app._clientChatWindows?.uiOwner;
    if(!root||!game||!fonts||!screen||shared?.root!==root||shared.game!==game||shared.fonts!==fonts)throw new Error('Multiplayer Options의 같은 자연 Client HUD 미설치');
    return createClientMultiplayerWindow(root,game,fonts,screen,()=>shared.colors.maps[2],{now:()=>app._gameClock.wallSeconds(),poll:(code)=>app._clientInputPoll.poll(code),sound:(name)=>shared.devices.sound(name),invalidate:(rect)=>app._clientRenderer.invalidate(rect,0)},shared.text);
}
