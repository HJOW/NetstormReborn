// State19 준비 순서를 동기 관측과 실제 비동기 장치에 함께 사용한다.
import {LocalMissionParentResult} from '../../../webpj/www/core/raw-local-mission-state.js';
import {resetAmbientSoundDeadline} from '../../../webpj/www/core/raw-ambient-sound.js';
// 선택된 장치만 원문에 도달한 위치에서 조회한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('Native State19 선택 장치 미연결:'+name);return h[name];}
// 대기한 장치 이후에도 같은 실행 순서와 현재 owner 재조회를 유지한다.
function* steps(g,h){
 if(g.state.current[0]!==19)throw new Error('Native State19 실제 current 계약');if(!(g.background instanceof Uint8Array)||!g.background.length)throw new RangeError('Native State19 배경 첫BYTE 물리 부족');g.background[0]=0;
 const palette=yield ['fortPalette'];yield ['applyPalette',palette];yield ['cleanup',0];g.cdPresent=yield ['checkCd'];g.metamap=true;g.server=false;g.boss=false;yield ['initializeRenderer'];g.pending=0;
 // 할당 실패 진단은 동기 callback이다.
 g.challenge.prepare(()=>need(h,'assertion')(0x52a));if(g.state.current[0x40/4])yield ['request',25];else yield ['request',g.state.current[0x44/4]===0xffffffff?34:21];
 g.state.immediate[0x40/4]=0;yield ['selectCore',1,1];const path=yield ['currentFortPath'];yield ['loadFort',g.player.templateOwner,path];yield ['loadCore',g.player.templateOwner,0];yield ['hud',g.hudCommand,4,0,1];g.player.playerKnown=0;
 const activity=g.activity,wall=yield ['wallSeconds'];resetAmbientSoundDeadline(activity,()=>wall);yield ['loadNewsTime'];yield ['battleChannel',0];yield ['inputVisible',1];return LocalMissionParentResult.Commit;
}
// 동기 호출은 Promise를 성공 값으로 간주하지 않는다.
export function installNativeMetaState(g,h){const body=steps(g,h);let step=body.next();/* 동기 효과를 원문 순서로 소비한다. */while(!step.done){const [name,...args]=step.value,value=need(h,name)(...args);if(value&&typeof value.then==='function'){void Promise.resolve(value).catch(()=>{});throw new TypeError('동기 State19에 비동기 장치');}step=body.next(value);}return step.value;}
// 각 장치의 실제 완료와 동일한 State 소유권을 검사한 뒤만 후속 효과를 수행한다.
export async function installNativeMetaStateAsync(g,h,assertCurrent){const body=steps(g,h);let step=body.next();/* 각 실제 완료 뒤 다음 효과를 소비한다. */while(!step.done){const [name,...args]=step.value;let value=need(h,name)(...args);if(name==='wallSeconds'&&value&&typeof value.then==='function'){void Promise.resolve(value).catch(()=>{});throw new TypeError('State19 시계는 동기 값이어야 한다');}if(value&&typeof value.then==='function'){value=await value;if(typeof assertCurrent!=='function')throw new Error('비동기 State19 현재 소유권 검사 미연결');const checked=assertCurrent();if(checked&&typeof checked.then==='function'){void Promise.resolve(checked).catch(()=>{});throw new TypeError('State19 소유권 검사는 동기여야 한다');}}step=body.next(value);}return step.value;}
