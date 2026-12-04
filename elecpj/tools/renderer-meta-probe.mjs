// 실제 Chromium 검사에서 World 없는 독립 Client 물리와 제품 Meta Runtime을 구성한다. 자연 메뉴 Client 결합 완료로 세지 않는다.
import {MetaConnectionRuntime} from '../src/network/meta-connection-runtime.js';
import {ClientLanNsInfoGlobals} from '../src/network/client-lan-ns-info-globals.js';
import {PacketDelayGlobals} from '../src/network/raw-packet-delay.js';
import {PacketExecutionLedger} from '../src/network/packet-execution-ledger.js';
import {ClientPlayerRecords} from '../../webpj/www/core/client-player-records.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {ClientCoreDataGlobals} from '../../webpj/www/core/client-core-data-globals.js';
import {ClientLocalStateGlobals} from '../../webpj/www/core/client-local-state-globals.js';
import {ClientConnectionGlobals} from '../../webpj/www/core/client-connection-globals.js';
import {ClientConnectionActivityGlobals} from '../../webpj/www/core/client-connection-activity-globals.js';
import {ClientChatWindowGlobals} from '../../webpj/www/core/client-chat-window-globals.js';
import {clearMetaZoneRecords,clearMetaZoneMarker} from '../../webpj/www/core/raw-meta-zone-cleanup.js';
// 실제 보호 MessagePort/고정 사용자 파일 API만 전달받는다. 성공/Ready/phase는 입력하거나 변경하지 않는다.
export function createMetaConnectionProbe(channel,host,packetRecord=null) {
    const local=new ClientLocalStateGlobals(),registry=new ClientConnectionGlobals(local),players=new ClientPlayerRecords(),core=new ClientCoreDataGlobals(),game=new ClientGameplayGlobals(),activity=new ClientConnectionActivityGlobals(),chat=new ClientChatWindowGlobals(),ns=new ClientLanNsInfoGlobals(),delay=new PacketDelayGlobals(),execution=new PacketExecutionLedger(),records=[],logs=[],options=new Uint8Array(87);players.bindCoreData(core);players.initialize(()=>{});const use=players.acquire();core.current=core.cached();delay.wall=()=>performance.now()/1000;delay.random=()=>Math.floor(Math.random()*32768);const before=players.records().slice(),serverBefore=game.server().value,storage={ownerMode:{battle:false,challenge:0},types:[],gameAux:()=>game.gameAux(),assertDisplay:(expression,file,line)=>{throw new Error('실제 메타 검사 진단:'+expression+':'+file+':'+line);}};
    const client={edition:'patch1078',playerRecords:()=>players,gameplayGlobals:()=>game,connectionGlobals:()=>registry,localStateGlobals:()=>local,connectionActivityGlobals:()=>activity,chatWindowGlobals:()=>chat,nsInfoGlobals:()=>ns,coreDataGlobals:()=>core,packetDelays:()=>delay,executionLedger:()=>execution,packetRecordOwner:()=>({write:(outgoing,node,packet,length)=>{records.push({outgoing,sender:node.sender|0,packet:[...packet.subarray(0,length)]});packetRecord?.write(outgoing,node,packet,length);}}),wallSeconds:()=>performance.now()/1000,currentSubscriber:()=>0x01020304,surfaceStorage:()=>storage,menu:()=>({showNativePacketTell:(text)=>{throw new Error('실제 메타 버전 안내:'+text);}}),translate:(text)=>text,writeDiagnosticLog:(level,text)=>logs.push({level,text}),configuration:()=>({getInt:()=>0,substituteLocal:()=> 'd'}),gameDirectory:()=>'',files:()=>({fileNameOwner:()=>({format:()=>''})}),clearMetaZoneRecords:()=>clearMetaZoneRecords(local.metaZones(),{clearMarker:(index)=>clearMetaZoneMarker(local.metaZones().records,index,{destroy:()=>{throw new Error('입력에 없는 실제 메타 마커');}})})};
    // 선택하지 않은 UI 본문이 잘못 호출되면 검사 실패로 드러낸다. 응답/전환 성공을 대체하지 않는다.
    const unsupported=()=>{throw new Error('검사 범위 밖 실제 메타 UI 본문');},runtime=new MetaConnectionRuntime(client,channel,host,{options,progress:unsupported,request:unsupported,processState:unsupported,tell:unsupported,refreshInfo:unsupported,recreateHud:unsupported,battleState:unsupported,chatReceive:unsupported});let firstTen=null;
    return{runtime,local,registry,records,logs,
        // 실제 endpoint 입력 뒤 현재10/11의 OS 접속 완료를 기다리는 일은 caller의 Poll에 남긴다.
        connect:async(port,challenge=false)=>{if(!challenge)ns.loadServerNames(new TextEncoder().encode('127.0.0.1:'+port+';Local;0\n'));const connected=await runtime.connect('127.0.0.1',port,challenge?1:0);if(!challenge)firstTen=runtime.sharedNetwork().tcp.connection(10);return connected;},
        // 현재 실제 수신/파일 완료만 조회하고 네트워크 성공 값을 쓰지 않는다.
        snapshot:()=>{const state=execution.read(),ten=runtime.sharedNetwork().tcp.connection(10);return{refresh:local.metaRefresh().value,rootReplies:records.filter((entry)=>!entry.outgoing&&entry.packet[1]===15).length,ten:runtime.sharedNetwork().tcp.isOpen(10),eleven:runtime.sharedNetwork().tcp.isOpen(11),tenUnreplaced:ten===null||ten===firstTen,connectionsCreated:state.count,connectionsClosed:state.nodes.filter((entry)=>entry.closed).length,playersSame:players.records().every((byte,index)=>byte===before[index]),serverSame:game.server().value===serverBefore,known:game.player.playerKnown,logs:logs.slice()};},
        // 명시 최종 반납은 실제 OS 완료 뒤 같은 Player 고정 뷰도 반납한다.
        dispose:async()=>{await runtime.dispose();packetRecord?.close();use.release();return registry.bindings.size;},
    };
}
