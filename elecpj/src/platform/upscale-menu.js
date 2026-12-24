// Electron의 확대 선택을 공통 Options 행과 제한된 Tell에 연결한다.
import { reportGameError } from '../../../webpj/www/platform/error-reporting.js';

// 실제 AMD FSR 1.0 확대 방식의 여섯 언어 메뉴 이름이다.
const LABELS = Object.freeze({ english: 'FSR 1.0 Upscaling', korean: 'FSR 1.0 업스케일링', japanese: 'FSR 1.0 アップスケーリング', german: 'FSR 1.0 Hochskalierung', french: 'Mise à l’échelle FSR 1.0', spanish: 'Escalado FSR 1.0' });
// 원문 RawGameMenus의 Anti-Aliasing 항목이며 여섯 언어의 원본 번역 사본 표기를 따른다(8차, E2759).
const ANTI_ALIAS_LABELS = Object.freeze({ english: 'Anti-Aliasing', korean: '안티앨리어싱', japanese: 'アンチエイリアシング', german: 'Anti-Aliasing', french: 'Anticrénelage', spanish: 'Antialiasing' });
// 18차 향상된 에셋 항목이며 dotnetpj 와 공용 번역 표(assets/lang)의 같은 문구다(E3015).
const ENHANCED_LABELS = Object.freeze({ english: 'Use Enhanced Assets', korean: '향상된 에셋 사용', japanese: '高画質アセットを使用', german: 'Verbesserte Grafiken verwenden', french: 'Utiliser les graphismes améliorés', spanish: 'Usar gráficos mejorados' });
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
            const rows = [{ label: LABELS[language] ?? LABELS.english, checked: requested, enabled: !forced && (available || requested), target: `Patch1101.ElectronUpscale(${requested ? 0 : 1})` }];
            // 안티앨리어싱 저장 장치를 가진 표시기만 토글을 제공하며 기본값은 꺼짐이다.
            if (typeof output.setAntiAliasing === 'function') {
                const smooth = output.antiAliasingRequested;
                rows.push({ label: ANTI_ALIAS_LABELS[language] ?? ANTI_ALIAS_LABELS.english, checked: smooth, enabled: available || smooth, target: `Patch1101.ElectronAntiAlias(${smooth ? 0 : 1})` });
            }
            // 묶음이 없거나 손상됐으면 흐리게 두되 이미 켠 선택은 끌 수 있다.
            if (output.enhanced) {
                const chosen = output.enhanced.requested;
                rows.push({ label: ENHANCED_LABELS[language] ?? ENHANCED_LABELS.english, checked: chosen, enabled: chosen || output.enhanced.available, target: `Patch1101.ElectronEnhanced(${chosen ? 0 : 1})` });
            }
            return rows;
        },
        // 정확한 0/1 명령만 소비하고, 저장이 실패해도 이전 선택을 유지한다.
        'presentation.optionTell': (app, target) => {
            const match = /^Patch1101\.Electron(Upscale|AntiAlias|Enhanced)\(([01])\)$/iu.exec(target.trim()); if (!match) return false;
            const output = app._presenter?.output; if (!output || output.state === 'disposed') return true;
            const kind = match[1].toLowerCase(), antiAlias = kind === 'antialias', enhanced = kind === 'enhanced', value = match[2] === '1';
            if (enhanced && !output.enhanced) return true; // 제공하지 않는 표시기에는 직접 Tell도 효과가 없다.
            if (antiAlias && typeof output.setAntiAliasing !== 'function') return true; // 제공하지 않는 표시기에는 직접 Tell도 효과가 없다.
            if (kind === 'upscale' && !value && isForced(app)) return true; // 큰 해상도는 직접 Tell로도 확대를 끌 수 없다.
            try { if (enhanced) void output.enhanced.setEnabled(value); else if (antiAlias) output.setAntiAliasing(value); else output.setSelected(value); }
            catch (error) {
                try { report('upscale-option', error, { state: app.state }); } catch { /* 진단 오류는 원래 선택을 바꾸지 않는다. */ }
                try { app._view()?.alert?.(FAILURES[languageOf(app)] ?? FAILURES.english); } catch { /* 안내 실패도 앱 입력을 중단하지 않는다. */ }
            }
            return true;
        },
    };
}
