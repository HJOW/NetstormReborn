// 메타 항해·영역 요청을 같은 Client의 현재 설정·연결과 Tell에 분배한다.
import {dispatchClientMetaSailInput} from './client-meta-sail.js';
import {isNativeMetaSailCommand} from './native-meta-sail.js';
import {dispatchNativeMetaZoneRequest} from './native-meta-zone-input.js';
import {reportGameError} from '../../../webpj/www/platform/error-reporting.js';
import {resolveClientMetaDescriptionText} from './client-meta-description-address.js';
import {confirmNativeMetaBattleDescription} from './native-meta-description-send.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
// 전투 링 메뉴의 설명 변경(f3)은 현재 CS 본문을 초기값으로 입력창을 열고 확인한 바이트만 71h로 보낸다(cpppj OpenMetaBattleDescription, 2026-12-18 E2777).
export function openClientMetaDescription(app,network,nameUi,parameter){
    const client=network.client(),held=resolveClientMetaDescriptionText(client.challengeGlobals(),nameUi.strings(),parameter);
    const initial=held===null?app._menuLabel('Your Description Here'):displayTextCodec.decode(Uint8Array.from(held,letter=>letter.charCodeAt(0)));
    return nameUi.openDescription({title:app._menuLabel('New battle description:'),initial},value=>{
        const bytes=new Uint8Array(256);/* 원문 256BYTE 확정 복사본이다. */for(let at=0;at<Math.min(value.length,255);at++)bytes[at]=value.charCodeAt(at)&255;
        network.sendMetaBattleDescription(confirmNativeMetaBattleDescription(bytes));
    });
}
// 명시된 명령만 소비하고 현재 Client의 원문 경고·설정·전투 슬롯을 지연 조회한다.
export function dispatchClientMetaCommand(app,client,event,network){const code=(event.code&0x03ffffff)>>>0;
    // 하강(a4)·존 새로고침(c6)은 뗌을 먼저 소비하고 현재 메타 연결 owner에 맡긴다(2026-12-18 E2775).
    if(code===0x020000a4||code===0x020000c6){if((event.code>>>0)&0x80000000)return true;if(code===0x020000c6){if(app._surfaceStorage?.ownerMode.challenge)network.refreshMetaZones();else client.writeDiagnosticLog(9,'The commandMetaRefresh only works in metamap mode.\n');return true;}Promise.resolve(network.descendMetaZone(event.y|0)).catch(error=>reportGameError('meta-descend',error,{zone:event.y|0}));return true;}
    if(isNativeMetaSailCommand(code)){const ui={passedDiags:()=>client.nsInfoGlobals().passedDiags>>>0,noShowWarn:()=>app._gameData.readInt('noShowWarnFailedDiags',0).value,serverSelection:()=>client.nsInfoGlobals().serverSelection|0,freeSlots:battle=>client.challengeGlobals().freeBattleSlots(battle),tell:value=>app._openTell(value),suppress:()=>app._gameData.setInt('noShowWarnFailedDiags',1)};return dispatchClientMetaSailInput(client,event,ui);}return dispatchNativeMetaZoneRequest(event,value=>app._openTell(value));}
