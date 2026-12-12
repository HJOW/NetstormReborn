// Electron의 확대 선택을 공통 Options 행과 제한된 Tell에 연결한다.
import { reportGameError } from '../../../webpj/www/platform/error-reporting.js';

// 지원 여부가 불확실한 자체 대안임을 FSR 원문 구현과 구분하는 메뉴 이름이다.
const LABELS = Object.freeze({ english: 'Adaptive Upscaling', korean: '적응형 업스케일링', japanese: '適応型アップスケーリング', german: 'Adaptive Hochskalierung', french: 'Mise à l’échelle adaptative', spanish: 'Escalado adaptable' });
// 저장 실패는 사용자가 선택을 다시 시도할 수 있게 현재 게임 언어로 안내한다.
const FAILURES = Object.freeze({ english: 'Could not save the upscaling option. Check the error log and try again.', korean: '업스케일 설정을 저장하지 못했습니다. 오류 로그를 확인한 후 다시 시도하세요.', japanese: 'アップスケーリング設定を保存できませんでした。ログを確認して再試行してください。', german: 'Die Hochskalierung konnte nicht gespeichert werden. Bitte das Fehlerprotokoll prüfen und erneut versuchen.', french: 'Impossible d’enregistrer la mise à l’échelle. Consultez le journal et réessayez.', spanish: 'No se pudo guardar el escalado. Revisa el registro e inténtalo de nuevo.' });

// 앱 언어가 아직 없거나 알 수 없으면 영어를 사용한다.
function languageOf(app) { return app._gameData?.language ?? app.options?.language ?? 'english'; }

// 지원 탐색은 메뉴를 여는 시점에만 수행하고 저장된 선택은 장치 실패 뒤에도 끌 수 있다.
export function createUpscaleMenuExtensions({ report = reportGameError, isForced = () => false } = {}) {
    return {
        'presentation.options': app => {
            const output = app._presenter?.output; if (!output || output.state === 'disposed') return [];
            const available = output.probe(), requested = output.requested, language = languageOf(app), forced = isForced(app);
            return [{ label: LABELS[language] ?? LABELS.english, checked: requested, enabled: !forced && (available || requested), target: `Patch1101.ElectronUpscale(${requested ? 0 : 1})` }];
        },
        // 정확한 0/1 명령만 소비하고, 저장이 실패해도 이전 선택을 유지한다.
        'presentation.optionTell': (app, target) => {
            const match = /^Patch1101\.ElectronUpscale\(([01])\)$/iu.exec(target.trim()); if (!match) return false;
            const output = app._presenter?.output; if (!output || output.state === 'disposed') return true;
            if (match[1] === '0' && isForced(app)) return true; // 큰 해상도는 직접 Tell로도 확대를 끌 수 없다.
            try { output.setSelected(match[1] === '1'); }
            catch (error) {
                try { report('upscale-option', error, { state: app.state }); } catch { /* 진단 오류는 원래 선택을 바꾸지 않는다. */ }
                try { app._view()?.alert?.(FAILURES[languageOf(app)] ?? FAILURES.english); } catch { /* 안내 실패도 앱 입력을 중단하지 않는다. */ }
            }
            return true;
        },
    };
}
