// 일반 Login의 layout2 특수 중앙섬을 고정 지역 Template의 읽기·배치·지형/객체·반납에 연결한다.
import {readFortWorldTerritory,FORT_WORLD_LOAD_ASSERTION} from '../../../webpj/www/core/raw-fort-world-load.js';
import {RawIslandBuilder} from '../../../webpj/www/core/raw-island-builder.js';

// 원문이 사용하는 고정 좁은 이름이며 사용자 현재 Fort 선택/파일 이름을 변경하지 않는다.
const SURROUNDED_NAME='\\D\\SURROUNDED.FORT';
// 각 진단 직전에 같은 현재 AI 장치를 다시 조회한다. 보고 뒤 복귀하면 원문 순서로 계속한다.
function assertion(owner,expression){const device=owner.services.ai?.assertion;if(typeof device!=='function')throw new Error('특수 중앙섬의 실제 진단 미연결');return device(expression);}

// 지역 Template0의 전체20영역을 같은 실제 World에 놓고 지형/Objects를 생성한다. Graph/centralCreated는 이 원문 분기에 없다.
export function buildGeneralBattleSurroundedCentral(owner,sourceStorage){
    const records=new Uint8Array(120),core=owner.core; // 값형 원문 Territory120BYTE와 동일한 현재 Pool/프레임이다.
    readFortWorldTerritory(0,records,{templatePresent:(slot)=>{const headers=sourceStorage.headers();return new DataView(headers.buffer,headers.byteOffset,headers.byteLength).getUint32(slot*20,true)!==0;},territory:(slot)=>sourceStorage.selectTerritory(slot),assertion:(reason)=>assertion(owner,reason===FORT_WORLD_LOAD_ASSERTION.missingTerritoryTemplate?'tm':'position <= end')});
    const state={bounds:{left:1,top:1,right:15,bottom:15},owner:1,decoderDiagnostics:owner.metadata.geometry.decoderDiagnostics}; // SetMap의 최초 경계/owner를 실제 PlaceAll이 갱신한다.
    const builder=new RawIslandBuilder(owner.chunks,owner.chunks,owner.islands,core.frames.map((table)=>table.codes),()=>owner.piece,state,()=>assertion(owner,'특수 중앙섬 IslandBuilder 진단'));
    builder.placeAll(records,0,20);
    if(!owner.normal||!owner.runtime)throw new Error('특수 중앙섬의 실제 지형/객체 부모 미설치');owner.normal.generateOriginal(state.owner,state.bounds,owner.noRegion);owner.readFortObjectStreams(owner.runtime.objects,0,0,20,sourceStorage);
}

// 같은 Login의 실제 파일 정책을 빌려 지역 sibling만 읽고 반납한다. 실패한 월드/공유 버전의 앞선 효과는 되돌리지 않는다.
export function loadGeneralBattleSurroundedCentral(owner,fileHooks){
    const temporary=owner.templateStorage.createSibling(),hooks=fileHooks({fileName:SURROUNDED_NAME,read:()=>owner.assets.files.read('d/surrounded.fort')}); // 고정 자산은 실제 Load가 읽는 위치까지 지연한다.
    hooks.currentSlot=()=>9;hooks.refreshTitle=undefined;
    try{temporary.loadFile(0,{},SURROUNDED_NAME,hooks);buildGeneralBattleSurroundedCentral(owner,temporary);temporary.clear(0);}
    catch(error){temporary.clear(0);throw error;} // 정상 Clear의 예외도 CPP와 같이 catch의 같은 Clear를 거친다.
}
