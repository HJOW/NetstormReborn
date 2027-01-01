// Login::LocalFort의 자기 일반 Fort 선택/배지·현재 Player·CoreData/기술·덱 순서를 옮긴다.
import {makeSessionFortWorldChildren} from '../../../webpj/www/editor/session-fort-world-children.js';
import {loadSessionFortCoreData} from '../../../webpj/www/editor/fort-core-data-load.js';
import {readSessionFortDeck} from '../../../webpj/www/editor/session-fort-deck.js';

// reload는 같은 Login의 실제 파일 선택/manager 읽기다. 전투 섬·수신 이미지·전체 World 완료는 외곽 수신기가 선택한다.
export function loadGeneralBattleLocalFort(owner,slot,reload){
    if(typeof reload!=='function')throw new Error('자기 일반 Fort의 실제 현재 파일 선택 장치 미연결');reload(slot);
    if(!owner.runtime||!owner.player)throw new Error('자기 일반 Fort의 실제 World/Player 부모 미연결');
    const children=makeSessionFortWorldChildren(owner,owner.runtime.objects); // 같은 Runtime의 실제 Objects/Pool과 Client 장부만 빌린다.
    children.selectMeta(owner.templateStorage.template(slot),slot,false);children.meta.loadBadgesSelected(()=>children.metaStream(owner.templateStorage.template(slot),false));
    owner.player.create(owner.playerState.battleOwner|0);loadSessionFortCoreData(owner,slot,true); // 배지 읽기 뒤 현재 Player 번호를 다시 읽고 실제 최소 Core 병합을 선택한다.
    children.selectMeta(owner.templateStorage.template(slot),slot,true);children.meta.loadTechnologySelected(()=>children.metaStream(owner.templateStorage.template(slot),true));
    readSessionFortDeck(owner,slot);
}
