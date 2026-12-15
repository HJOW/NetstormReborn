// 현재 Client 커서와 실제 기록 장치를 같은 수명으로 묶는다.
import {formatBuildRecord} from './build-record-format.js';

// 도달한 기록 장치만 요구하고 미선택 효과는 실행하지 않는다.
function need(value,name) { if(typeof value!=='function')throw new TypeError(`건설 기록 ${name} 장치 누락`);return value; }

// 하나의 Client가 UI 준비 뒤 설치하고 최종 반납하는 건설 기록기다.
export class BuildRecorder {
    // 커서·시계·파일 장치는 실제 장기 소유자와 같은 객체를 빌린다.
    #cursor; #state; #clock; #device; #log; #disposed=false;

    // 실제 커서와 도달 위치별 장치를 고정하되 파일은 아직 열지 않는다.
    constructor(cursor,{state,gameTime,device,log}) {
        if(!cursor||cursor.recorder||cursor.recording||!device||!state||state.buildRecord!=null||typeof state.lastBuildRecordTime!=='number')throw new Error('건설 기록기 최초 커서·진단 수명 오류');
        this.#cursor=cursor;this.#state=state;this.#clock=need(gameTime,'게임 시각');this.#device=device;this.#log=need(log,'진단');state.buildRecord=null;cursor.recorder=1;
    }

    // 대화창 관문을 지난 Ctrl+F6만 처리하고 정지·권한 없는 상황에서는 파일에 접근하지 않는다.
    key(code,{paused,special}) {
        if(this.#disposed)throw new Error('종료된 건설 기록기');
        if(((code>>>0)&0x03ffffff)!==0x750000||((code>>>0)&0x80000000)||!(code&0x10000000)||paused||!special)return false;
        if(this.#cursor.recording) {
            this.#log('closing record file\n');if(this.#state.buildRecord)need(this.#device.close,'닫기').call(this.#device,this.#state.buildRecord);this.#state.buildRecord=null;this.#cursor.recording=0;return true;
        }
        if(!this.#cursor.recorder)throw new Error('건설 기록의 실제 초기화 이전 입력');
        this.#state.lastBuildRecordTime=Math.fround(this.#clock());const lease=need(this.#device.open,'열기').call(this.#device);
        if(!lease)throw new Error('건설 기록 실제 파일 누락');const previous=this.#state.buildRecord;this.#state.buildRecord=lease;
        if(previous)need(this.#device.close,'닫기').call(this.#device,previous); // 새 파일을 공개한 뒤 기존 shared FILE을 반납한다.
        this.#log('recording to '+String(lease.displayName)+'\n');this.#cursor.recording=1;return true;
    }

    // 실제 배치의 현재 시각과 기록 뒤 다시 읽은 시각을 원본 순서로 저장한다.
    record(token,name,x,y,argument,rotation) {
        if(this.#disposed||!token||token!==this.#cursor.recorder)throw new Error('건설 기록의 현재 recorder 식별자 불일치');
        if(!this.#state.buildRecord)throw new Error('활성 건설 기록의 실제 파일 없음');
        const now=Math.fround(this.#clock()),delta=Math.fround(now-this.#state.lastBuildRecordTime);
        need(this.#device.append,'쓰기').call(this.#device,this.#state.buildRecord,formatBuildRecord(name,x,y,argument,rotation,delta));
        this.#state.lastBuildRecordTime=Math.fround(this.#clock());
    }

    // 개발자 레이블은 같은 스트림에 실패 좌표를 기록하며 마지막 배치 시각을 바꾸지 않는다.
    label(name,x,y) {
        if(this.#disposed||!this.#state.buildRecord)throw new Error('활성 건설 기록의 실제 파일 없음');
        need(this.#device.append,'쓰기').call(this.#device,this.#state.buildRecord,formatBuildRecord('RL'+name,x,y,0xffffffff,0xffffffff,0));
    }

    // 현재 Client 종료에서 열린 실제 기록만 닫고 이전 식별자를 무효화한다.
    dispose() {
        if(this.#disposed)return;
        if(this.#state.buildRecord)need(this.#device.close,'닫기').call(this.#device,this.#state.buildRecord);
        this.#state.buildRecord=null;this.#cursor.recording=0;this.#cursor.recorder=0;this.#disposed=true;
    }
}
