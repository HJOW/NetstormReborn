// 일반 Login의 원격 manager 생성과 같은 헤더의 이미지 병합/Changed를 실제 사용자 작업 장치에 연결한다.
import {createNewEditorFortManager,decodeEditorManagerName} from '../../../webpj/www/editor/new-fort-manager-devices.js';
// 선택된 원문 진단만 현재 AI 장치로 전달한다. 빈 진단/성공 콜백을 보충하지 않는다.
function assertion(owner,expression){const device=owner.services.ai?.assertion;if(typeof device!=='function')throw new Error('원격 Fort의 실제 현재 진단 장치 미연결');return device(expression);}
// 실제 경로 조회 뒤 NewManager를 생성한다. 자기 Fort 파일/Player 읽기와 수신 병합은 이 단계에서 실행하지 않는다.
export function openGeneralBattleRemoteFort(owner,slot){
    const files=owner.services.remoteFortFiles,path=owner.services.remoteFortPath; // 같은 사용자 namespace와 현재 이름/owner 경로 장치다.
    if(!files)throw new Error('원격 Fort의 사용자 작업 namespace 미연결');if(typeof path!=='function')throw new Error('원격 Fort의 실제 현재 경로 장치 미연결');
    const name=path(slot,owner.playerState.battleOwner);
    createNewEditorFortManager(owner.templateStorage,files,slot,name,1,{templateAssertion:()=>assertion(owner,'!tm'),initializeAssertion:()=>assertion(owner,'원격 Fort manager 초기화 진단')});
}
// 실제 수신 저장소의 고정 헤더와 전체 Changed를 빌린다. 삭제 요청은 현재 manager의 UTF-8 이름을 보호 namespace에서만 해석한다.
export function readGeneralBattleRemoteFort(owner,slot,image){
    const hooks={assertion:(kind)=>assertion(owner,kind==='MissingManager'?'tm':kind==='NotInBattle'?'inBattleMode':'valid'),typeCount:()=>owner.core.types.length|0,tooManyTypes:()=>assertion(owner,'numTypes < 256'),rejectFile:(raw)=>{const files=owner.services.remoteFortFiles;if(!files)throw new Error('원격 Fort 서명 거부의 사용자 파일 장치 미연결');files.remove(files.resolvePath(decodeEditorManagerName(raw)));},changed:()=>owner.templateState.changed(slot)}; // 콜백마다 현재 장치를 조회하며 preventSave 관문은 실제 Changed가 처리한다.
    owner.templateStorage.readImage(slot,image,()=>owner.state.assetState.inBattle,hooks);
}
