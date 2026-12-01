// 메뉴 시험 전환은 원문 DirectDrawVerify 섹션/명령을 재사용하고 오래된 장치 설명만 현재 전체화면 안내로 대체한다.
// 각 언어의 제목·본문·확정·취소다. 15초 복구는 메인 프로세스에서도 보장한다.
const CONFIRM = Object.freeze({
    english: ['Confirm Mode Change', 'Keep this screen mode? The previous mode will return in 15 seconds.', 'OK', 'Cancel'],
    korean: ['화면 모드 변경 확인', '이 화면 모드를 유지하시겠습니까?\n15초 뒤 이전 화면 모드로 돌아갑니다.', '확인', '취소'],
    japanese: ['画面モードの確認', 'この画面モードを保存しますか？\n15秒後に元のモードに戻ります。', '確認', 'キャンセル'],
    german: ['Bildschirmmodus bestätigen', 'Diesen Modus behalten? Nach 15 Sekunden wird der vorherige Modus wiederhergestellt.', 'OK', 'Abbrechen'],
    french: ['Confirmer le mode d’affichage', 'Conserver ce mode ? Le mode précédent sera rétabli dans 15 secondes.', 'OK', 'Annuler'],
    spanish: ['Confirmar modo de pantalla', '¿Conservar este modo? El modo anterior volverá en 15 segundos.', 'Aceptar', 'Cancelar'],
});

// 경로/Node 객체 없이 제한된 화면 모드 요청과 복사 상태만 제공한다.
export function createScreenModeExtensions(host) {
    if (!host?.screenMode) return {}; // 옛 검사/개발 호스트는 구현된 기능만 선언한다.
    let state = { ...host.screenMode.read() }; // 프레임마다 동기 IPC를 호출하지 않는 renderer 수명의 상태 복사본이다.
    host.screenMode.onChanged?.((next) => { state = { ...next }; });
    return {
        'display.screenMode': () => ({ ...state }),
        'display.changeScreenMode': async (request) => { state = { ...await host.screenMode.request(request) }; return { ...state }; },
        'presentation.screenMode': (body, target, language) => {
            if (!/^directdrawverify\(\d+\)$/iu.test(target)) return body;
            const [title, text, accept, cancel] = CONFIRM[language] ?? CONFIRM.english;
            return `<h2>{H2}${title}</h2>\n<p>{Text}\n${text}\n$Timeout=15,ScreenModeAbsChange,{param.1}\n$Button=${accept},AcceptScreenModeChange,1\n$Button=${cancel},ScreenModeAbsChange,{param.1}\n`;
        },
    };
}
