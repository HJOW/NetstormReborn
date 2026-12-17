// State19의 현재 CS·파일·UI 인계 순서를 복원한다.
import {LocalMissionParentResult} from '../../../webpj/www/core/raw-local-mission-state.js';
import {resetAmbientSoundDeadline} from '../../../webpj/www/core/raw-ambient-sound.js';

// 선택된 장치만 도달한 위치에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('Native State19 선택 장치 미연결:'+name);return h[name];}
// 원문 준비와 후속 요청을 수행하고 공통 State 확정은 호출자에게 남긴다.
export function installNativeMetaState(g,h){
 if(g.state.current[0]!==19)throw new Error('Native State19 실제 current 계약');if(!(g.background instanceof Uint8Array)||!g.background.length)throw new RangeError('Native State19 배경 첫BYTE 물리 부족');g.background[0]=0;
 const palette=need(h,'fortPalette')();need(h,'applyPalette')(palette);need(h,'cleanup')(0);g.cdPresent=need(h,'checkCd')();g.metamap=true;g.server=false;g.boss=false;need(h,'initializeRenderer')();g.pending=0;
 g.challenge.prepare(()=>need(h,'assertion')(0x52a));if(g.state.current[0x40/4])need(h,'request')(25);else need(h,'request')(g.state.current[0x44/4]===0xffffffff?34:21);
 g.state.immediate[0x40/4]=0;need(h,'selectCore')(1,1);const path=need(h,'currentFortPath')();need(h,'loadFort')(g.player.templateOwner,path);need(h,'loadCore')(g.player.templateOwner,0);need(h,'hud')(g.hudCommand,4,0,1);g.player.playerKnown=0;
 resetAmbientSoundDeadline(g.activity,h.wallSeconds);need(h,'loadNewsTime')();need(h,'battleChannel')(0);need(h,'inputVisible')(1);return LocalMissionParentResult.Commit;
}
