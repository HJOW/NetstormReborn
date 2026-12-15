// 실제 Electron 보호 장치를 현재 Client 기록기 수명에 결합한다.
import {BuildRecorder} from '../editor/build-recorder.js';
import {writeClientDiagnosticLog} from '../../../webpj/www/core/client-diagnostics.js';

// 각 앱의 현재 Client만 보유하고 다른 앱이나 이전 Client를 대체하지 않는다.
export function createBuildRecordRuntime(host) {
    const owners=new WeakMap();
    // 최초 UI 준비에서 실제 커서와 장기 진단 상태를 기록기에 넘긴다.
    const ready=(app)=>{
        const gameplay=app._clientGameplay,state=app._clientTrace;
        const current=owners.get(app);
        if(current){if(current.gameplay!==gameplay||current.state!==state)throw new Error('건설 기록의 현재 Client 교체');return current.recorder;}
        if(!gameplay||!state||!app._gameClock)throw new Error('건설 기록의 현재 Client 미준비');
        const api=host?.buildReplay;
        // 선택된 파일 동작에서만 보호 메서드의 존재를 확인한다.
        const call=(name,...args)=>{if(typeof api?.[name]!=='function')throw new Error('건설 기록 보호 장치 미연결: '+name);return api[name](...args);};
        const device={open:()=>call('startRecord'),append:(lease,bytes)=>call('appendRecord',lease.token,bytes),close:(lease)=>call('stopRecord',lease.token)};
        const recorder=new BuildRecorder(gameplay.cursor,{state,gameTime:()=>app._gameClock.time().game,device,log:text=>writeClientDiagnosticLog(state,29,text)});
        owners.set(app,{gameplay,state,recorder});return recorder;
    };
    // 준비된 동일한 Client만 소비하며 입력 때문에 생성하지 않는다.
    const current=(app)=>{const owner=owners.get(app);if(!owner||owner.gameplay!==app._clientGameplay||owner.state!==app._clientTrace)throw new Error('건설 기록의 현재 Client 수명 누락');return owner.recorder;};
    return {
        ready,
        // 원본이 요구한 player.special과 실제 정지 시계를 호출 시 읽는다.
        key:(app,event)=>current(app).key(event.code,{paused:app._gameClock.paused(),special:Boolean(app._clientGameplay.player.special)}),
        // 실제 커서가 고른 현재 기록기와 배치 인자를 그대로 전달한다.
        record:(app,...args)=>current(app).record(...args),
        // 레이블 좌표는 같은 Surface의 현재 실패 좌표다.
        label:(app,name)=>{const point=app._surfaceStorage.boardTargetState.invalid;current(app).label(name,point.x,point.y);},
        // 중복 반납은 무해하며 재시작 시 같은 앱에 새 Client 설치를 허용한다.
        dispose:(app)=>{const owner=owners.get(app);if(!owner)return;current(app).dispose();owners.delete(app);},
    };
}
