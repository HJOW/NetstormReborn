// 실제 Session의 State Notify를 같은 Template 이미지/현재 저장 정책/보호 파일 writer에 연결한다.
import { saveTemplateFile } from './template-file-save.js';

// readOnlyForts는 Client DWORD의 {value} 참조, file은 현재 설치가 빌린 permissions/write 장치다.
// 연결 자체는 파일/이미지를 만들지 않고 실제 Notify가 선택한 저장 시점에만 현재 상태를 읽는다.
export function bindSessionFortFileSave(owner, readOnlyForts, file) {
    if (!owner.templateState || owner.headers !== owner.templateStorage.headers()) throw new Error('Session 파일 저장의 같은 Template/State 계약');
    owner.templateState.bindFileSave((slot) => {
        const state = { get readOnlyForts() { return readOnlyForts.value >>> 0; }, get localOwner() { return owner.playerState.battleOwner; }, hiddenPlayers: owner.hiddenPlayers }; // 이미지 생성 뒤 읽는 현재 Client 정책이며 슬롯 owner와 구별한다.
        const image = { typeCount: () => owner.core.types.length >>> 0, assertion: (reason) => { throw new Error('Session Fort 이미지 원문 진단:' + reason); } }; // 같은 현재 TYPE와 실제 이미지 진단이다.
        saveTemplateFile(owner.templateStorage, slot, state, image, file);
    });
}
