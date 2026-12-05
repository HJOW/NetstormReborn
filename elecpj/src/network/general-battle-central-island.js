// 일반 LAN metadata의 중앙섬 요청을 같은 Session의 원점 배치·지형·거주 구역·군도·Graph 부모에 연결한다.
import {RawCampaignSessionSkirmish} from '../../../webpj/www/core/raw-campaign-session-skirmish.js';

// Zone의 실제6BYTE를 그대로 전달한다. 스커미시 계획이나 임시 모드 전환은 실행하지 않는다.
export function buildGeneralBattleCentralIsland(owner,record){return new RawCampaignSessionSkirmish(owner).buildCentralIsland(record);}
