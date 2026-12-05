// 원문 File의 mode2/create1·이름 고리와 고정 사용자 저장 장치의 동기 대여를 연결한다.
// 반환 hooks는 같은 Front가 값형으로 보유하며 생성만으로 파일/경로/고리를 조회하지 않는다.
export function makeSavedStateFileWriteHooks(fileNames, device, currentFort) {
    let token = null; // 현재 실제 writer 대여이며 OS descriptor는 메인 밖으로 전달되지 않는다.
    return {
        // 확인용/쓰기용 이름 조회는 각각 원문 writer가 선택한 시점에 실행한다.
        currentFort,
        // CPP SavedStateFilePath와 FileSpec Device의 두 고리 칸을 실제 열기 위치에서 소비한다.
        open: (mode, create) => {
            if (token !== null) throw new Error('저장 상태 writer의 이전 File 대여 미반납');
            if (mode !== 2 || create !== 1) throw new Error('저장 상태 writer의 실제 열기 모드 계약');
            fileNames.format([{ kind: -2, text: '' }, { kind: -2, text: 'd' }, { kind: -3, text: '!state.dat' }]);
            const name = device.path().split('\0')[0], spec = /[\\:]/u.test(name) ? name : '.\\' + name;
            fileNames.device(spec.replace(/\//gu, '\\')); token = device.openWrite();
        },
        // 순차 Native 쓰기만 전달하고 부분 반환값으로 본문 예외/재시도를 추가하지 않는다.
        write: (bytes, offset) => { if (token === null || offset !== -1) throw new Error('저장 상태 writer의 현재 순차 File 계약'); return device.write(token, bytes); },
        // 같은 현재 FILE의 ferror 대응값은 명시 관찰자가 요청할 때만 조회한다.
        error: () => { if (token === null) throw new Error('저장 상태 writer의 현재 File 오류 조회 계약'); return device.error(token); },
        // 메인 close 실패에서도 같은 토큰을 다시 닫지 않는다. 정상/예외 부모가 호출 위치를 소유한다.
        close: () => { if (token === null) throw new Error('저장 상태 writer의 현재 File 반납 계약'); const current = token; token = null; return device.close(current); },
    };
}
