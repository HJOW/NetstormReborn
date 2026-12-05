// 일반 참가자 전투 섬을 이미 이식된 같은 Session의 Territory/배치·지형·객체/Graph 부모에 연결한다.
import {RawCampaignSessionSkirmish} from '../../../webpj/www/core/raw-campaign-session-skirmish.js';
// 스커미시 전용 전체 계획/모드 변경은 선택하지 않고 공용 참가자 섬 몸체만 같은 실제 owner에서 실행한다.
export function buildGeneralBattleIsland(owner,slot){return new RawCampaignSessionSkirmish(owner).buildBattleIsland(slot);}
