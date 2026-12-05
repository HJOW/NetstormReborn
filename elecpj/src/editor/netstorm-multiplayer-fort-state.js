// 실제 State6의 결과/출처와 Native 준비를 같은 일반 Fort 설치 후반에 연결한다.
import {installNativeBattleReturnState,completeNativeBattleReturn} from '../../../webpj/www/core/native-battle-return-state.js';
import {RawFileName} from '../../../webpj/www/core/raw-file-name.js';
import {prepareNativeFortState} from './native-fort-state.js';
import {deleteClientSavedState} from './client-saved-state-delete.js';
import {makeNetstormFortMusic} from './netstorm-fort-music.js';

// 공통 State 확정/loaded 공개는 바깥 분배기에 남기며 실제 설치만 이어 받는다.
export function installNetstormMultiplayerFortState(app,context,devices,savedState,installFort,controls={}) {
    const local=context.local,music=app._clientSceneMusicState;if(!music)throw new Error('일반 복귀의 실제 Client 음악/결과 수명 누락');const outcome={get value(){return music.resultState;},set value(value){music.resultState=value>>>0;}},audio=makeNetstormFortMusic(app,controls.requestMusic),globals={state:local.state(),sourceType:local.sourceType(),outcome,battle:()=>context.storage.ownerMode.battle,background:context.html.text.background};
    return installNativeBattleReturnState(globals,{deleteSavedState:()=>controls.deleteSavedState?controls.deleteSavedState():deleteClientSavedState(context.editor.fileNames??=new RawFileName(),savedState),requestMusic:audio.request,sourceBackground:(type)=>{const record=context.storage.types[type];if(!record)throw new RangeError('일반 복귀 출처 TYPE 물리 범위');return app._gameData.files.read('d/'+record.name+'.gif')!==null?record.name:null;},leaveBattle:devices.leaveBattle,prefix:()=>{prepareNativeFortState(false,context,devices);audio.restore();},installFort:(saved)=>installFort(()=>completeNativeBattleReturn(saved,outcome,{multiplayerOptions:controls.multiplayerOptions,tell:(section)=>app._openTell(section)}))});
}
