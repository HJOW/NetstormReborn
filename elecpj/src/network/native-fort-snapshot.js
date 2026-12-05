// 전체 Native Fort/Battle 부모를 같은 실제 장기 물리와 호출별 stream/State에 연결한다.
import {snapshotFortTemplate,snapshotBattleTemplate} from '../../../webpj/www/core/raw-fort-snapshot-parent.js';
import {NativeFortSnapshotStreams,makeNativeFortTemplateState} from './native-fort-snapshot-streams.js';
import {NativeFortSaveVirtual} from './native-fort-save-virtual.js';
import {NativeFortContents} from './native-fort-contents.js';
import {NativeFortProductionDeck} from './native-fort-production-deck.js';
import {NativeFortObjects} from './native-fort-objects.js';
import {NativeFortTail} from './native-fort-tail.js';
import {NativeFortNotify} from './native-fort-notify.js';
import {snapshotNativeFortTypeNames} from './native-fort-type-names.js';
import {snapshotNativeFortDeck} from './native-fort-deck.js';
import {NativeFortCoreRefresh} from './native-fort-core-refresh.js';
import {writeNativeFortCoreData} from './native-fort-core-data.js';

// 현재 모드/소유자 진단도 원문 부모가 선택한 정확한 위치에서만 전달한다.
function report(storage,line) {
    const expression=line===0x531?'inFortMode':line===0x50f?'inBattleMode':[0x532,0x510].includes(line)?'isMine()':'tm';storage.assertDisplay(expression,'\\Ns\\O\\Template.cpp',line);
}
// 한 동기 공개 호출의 장치 수명이며 Client의 World/loaded와 독립이다.
export class NativeFortSnapshotCall {
    #client;#templates;#storage;#game;#players;#streams;#state;#virtual;#contents;#deck;#objects;#tail;#notify;#unixSeconds; // 같은 장기 자료와 이 호출의 독립 반환 stream/읽기 장치다.
    // 연결만 수행하며 Template 선택·World/성공 상태·단일 난수를 앞당겨 변경하지 않는다.
    constructor(client,templates,storage,options,restrictions,mission,file,unixSeconds) {
        if(!templates?.serializationGlobals)throw new Error('Native 전체 저장의 실제 Template/직렬화 owner 없음');if(!(options instanceof Uint8Array)||options.length!==87||!(restrictions instanceof Uint32Array)||restrictions.length!==256)throw new TypeError('Native 전체 저장의 같은87BYTE 옵션/256DWORD 금지표 필요');this.#client=client;this.#templates=templates;this.#storage=storage;this.#game=client.gameplayGlobals();this.#players=client.playerRecords();this.#unixSeconds=unixSeconds;
        this.#streams=new NativeFortSnapshotStreams(templates);this.#state=makeNativeFortTemplateState(client,templates);this.#virtual=new NativeFortSaveVirtual(storage,this.#game.gameAux());this.#contents=new NativeFortContents(storage,this.#game,this.#players,templates,{streams:this.#streams,virtual:this.#virtual});this.#deck=new NativeFortProductionDeck(client,storage,this.#game,this.#players,restrictions,()=>this.#game.finder.containedType);this.#objects=new NativeFortObjects(client,templates,storage,this.#game,{streams:this.#streams,virtual:this.#virtual,contents:this.#contents});this.#tail=new NativeFortTail(client,templates,mission,{streams:this.#streams});this.#notify=new NativeFortNotify(client,templates,options,file,{state:this.#state});
    }
    // 고정 this 슬롯의 기존 순수 부모가 child 순서와 각 위치의 현재값 재조회를 수행한다.
    run(slot,battle=false) {
        slot>>>=0;const client=this.#client,templates=this.#templates,storage=this.#storage,game=this.#game,streams=this.#streams,globals={templateOwner:()=>game.player.templateOwner,fort:()=>Number(Boolean(storage.ownerMode.fort)),battle:()=>Number(Boolean(storage.ownerMode.battle))},hooks={manager:(selected)=>streams.manager(selected),assertion:(line)=>report(storage,line),create:(manager,name)=>streams.create(slot,manager,name),typeNames:(selected)=>snapshotNativeFortTypeNames(client,templates,selected,{streams,state:this.#state}),technologyParent:()=>this.#contents.currentTechnology(),technology:(parent,stream)=>this.#contents.contents(parent,stream),objects:(selected)=>this.#objects.objects(selected),territory:(selected)=>this.#objects.territory(selected),deck:(selected)=>snapshotNativeFortDeck(client,templates,selected,this.#deck,{streams}),money:(stream)=>this.#tail.money(stream),mission:(stream)=>this.#tail.mission(stream),badges:(selected)=>this.#tail.badges(selected),coreData:(selected)=>writeNativeFortCoreData(client,templates,selected,{refresh:()=>new NativeFortCoreRefresh(storage,game,this.#players,client.coreDataGlobals(),templates,{contents:this.#contents,virtual:this.#virtual}).refresh()},this.#unixSeconds,{streams}),notify:(selected)=>this.#notify.changed(selected)};
        if(battle)snapshotBattleTemplate(slot|0,globals,hooks);else snapshotFortTemplate(slot|0,globals,hooks);
    }
}

// 원래 두 wrapper처럼 각 독립 if의 실제 호출마다 새 동기 장치 수명을 만들고 첫 반환 뒤 현재 owner를 다시 읽는다.
export function snapshotNativeCurrent(client,templates,storage,options,restrictions,mission,file,unixSeconds,onlyIfPresent=false) {
    const game=client.gameplayGlobals(),run=(slot,battle)=>new NativeFortSnapshotCall(client,templates,storage,options,restrictions,mission,file,unixSeconds).run(slot,battle);
    if(onlyIfPresent){let owner=game.player.templateOwner>>>0;if(!templates)throw new Error('Native 현재맵 저장의 실제 Template owner 미설치');if(owner>=9)throw new RangeError('Native 현재맵 저장의 현재 Template9 물리 범위');if(!new NativeFortSnapshotStreams(templates).manager(owner))return;if(storage.ownerMode.battle){run(owner,true);owner=game.player.templateOwner>>>0;}if(storage.ownerMode.fort)run(owner,false);}
    else{if(storage.ownerMode.battle)run(game.player.templateOwner>>>0,true);if(storage.ownerMode.fort)run(game.player.templateOwner>>>0,false);}
}
