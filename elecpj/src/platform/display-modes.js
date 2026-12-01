// native 표시 목록·논리 크기·즉시 해상도 변경을 제공한다. Node/창 객체는 메인 프로세스에 둔다.
import { SCREEN_RESOLUTIONS, supportedResolution, logicalResolution } from './screen-resolutions.js';

// 저장 오류 안내는 게임이 선택한 언어를 따르며 임의 오류 문자열/경로를 화면에 넣지 않는다.
const FAILURE = Object.freeze({ english: 'Could not save the resolution. Check the error log and try again.', korean: '해상도를 저장하지 못했습니다. 오류 로그를 확인한 후 다시 시도하세요.', japanese: '解像度を保存できませんでした。エラーログを確認して再試行してください。', german: 'Die Auflösung konnte nicht gespeichert werden. Bitte das Fehlerprotokoll prüfen und erneut versuchen.', french: 'Impossible d’enregistrer la résolution. Consultez le journal des erreurs et réessayez.', spanish: 'No se pudo guardar la resolución. Revisa el registro de errores e inténtalo de nuevo.' });

// 메인이 창 변경/파일 저장을 확정한 응답만 현재 크기에 반영한다. 실패하면 기존 논리 크기를 유지한다.
export function createDisplayExtensions(host) {
    const current = { ...host.display.read() }; // contextBridge의 동결된 복사본을 앱 내부의 가변 상태로 복사한다.
    if (!supportedResolution(current?.width, current?.height)) throw new Error('호스트의 현재 해상도가 올바르지 않습니다.');
    return {
        'display.logicalSize': () => logicalResolution(current),
        'display.resolutions': () => SCREEN_RESOLUTIONS.map(({ width, height }) => ({ width, height, label: `${width} by ${height}`, checked: width === current.width && height === current.height })),
        'display.supportsSize': (width, height) => supportedResolution(width, height),
        'display.applySize': (width, height) => { const next = host.display.apply(width, height); Object.assign(current, next); },
        'presentation.displayFailure': (language) => FAILURE[language] ?? FAILURE.english,
    };
}
