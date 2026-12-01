// 데스크톱 종료와 확인/실패 문구를 호스트 확장으로 제공한다. 경로나 Node API는 렌더러에 전달하지 않는다.

// 원문 두 확인 섹션의 제목·본문·확정·취소 라벨이다. 영어는 원래 자산 본문을 그대로 쓴다.
const CONFIRMATIONS = Object.freeze({
    korean: { abandon: ['게임 종료', '전투가 진행 중입니다. NetStorm을 종료하고 바탕 화면으로 돌아가시겠습니까?', '종료', '계속 플레이'], editor: ['NetStorm 종료', '저장하지 않고 종료하시겠습니까?', '예', '아니요'] },
    japanese: { abandon: ['ゲームを終了', '対戦が進行中です。NetStormを終了してデスクトップに戻りますか？', '終了', 'プレイを続ける'], editor: ['NetStormを終了', '保存せずに終了しますか？', 'はい', 'いいえ'] },
    german: { abandon: ['Programm beenden', 'Es ist noch ein Kampf im Gange. Möchten Sie NetStorm wirklich beenden und zum Desktop zurückkehren?', 'Beenden', 'Weiterspielen'], editor: ['NetStorm beenden?', 'Möchten Sie das Spiel beenden, ohne zu speichern?', 'Ja', 'Nein'] },
    french: { abandon: ['Quitter le jeu', 'Une bataille est en cours. Voulez-vous quitter NetStorm et revenir au bureau ?', 'Quitter', 'Continuer à jouer'], editor: ['Quitter NetStorm', 'Quitter sans enregistrer ?', 'Oui', 'Non'] },
    spanish: { abandon: ['Salir del juego', 'Hay una batalla en curso. ¿Quieres salir de NetStorm y volver al escritorio?', 'Salir', 'Seguir jugando'], editor: ['Salir de NetStorm', '¿Salir sin guardar?', 'Sí', 'No'] },
});

// 저장/종료 실패 때 앱을 유지하며 보여 줄 짧은 사용자 안내다. 세부 원인은 EL-4 로그가 보존한다.
const FAILURES = Object.freeze({ english: 'Unable to close the game. Check the error log.', korean: '게임을 종료하지 못했습니다. 오류 로그를 확인해 주세요.', japanese: 'ゲームを終了できませんでした。エラーログを確認してください。', german: 'Das Spiel konnte nicht beendet werden. Bitte prüfen Sie das Fehlerprotokoll.', french: 'Impossible de fermer le jeu. Consultez le journal des erreurs.', spanish: 'No se pudo cerrar el juego. Consulta el registro de errores.' });

// 웹에서 숨겨졌던 종료 메뉴의 문구다. 한국어 누락과 스페인어 Quit의 금연 오역을 데스크톱 행에서 보완한다.
const MENU_LABELS = Object.freeze({ english: ['Quit', 'Quit Game'], korean: ['종료', '게임 종료'], japanese: ['終了', 'ゲームを終了'], german: ['Ende', 'Spiel beenden'], french: ['Quitter', 'Quitter le jeu'], spanish: ['Salir', 'Salir del juego'] });

// 확인 명령 QuitApp,99와 취소 DoNothing,0을 보존한다. 지원하지 않는 대상/언어의 자산은 바꾸지 않는다.
export function presentQuitConfirmation(body, target, language) {
    const messages = CONFIRMATIONS[language], kind = target === 'quitabandon' ? 'abandon' : target === 'quiteditmode' ? 'editor' : null;
    if (!messages || !kind) return body;
    const [title, text, accept, cancel] = messages[kind]; // 같은 원문 두 단추의 번역된 표시 문구다.
    return `<h2>{H2}${title}</h2>\n<p>{Text}\n${text}\n<p>\n$Button=${accept},QuitApp,99\n$Button=${cancel},DoNothing,0\n`;
}

// 성공한 파일/모드 정리 뒤 호출할 실제 종료 제공자다. 초기화 종료와 같은 제한된 preload 메서드를 쓴다.
export function createQuitExtensions(host) {
    if (typeof host?.quit !== 'function') throw new TypeError('종료 호스트 계약이 필요합니다.');
    return { 'application.quit': () => host.quit(), 'presentation.quitConfirmation': presentQuitConfirmation, 'presentation.quitFailure': (language) => FAILURES[language] || FAILURES.english,
        'presentation.menuLabel': (key, translated, language) => { const labels = MENU_LABELS[language] || MENU_LABELS.english; return key === 'Quit' ? labels[0] : key === 'Quit Game' ? labels[1] : translated; } };
}
