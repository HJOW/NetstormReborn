// Native State3가 요청한 결과 곡과 잠금을 같은 Client 감독/실제 음향 장치로 이어 받는다.
import { SceneMusicDriver } from '../../../webpj/www/audio/scene-music-driver.js';
import { reportGameError } from '../../../webpj/www/platform/error-reporting.js';

// 전투 밖에서 처음 선택된 결과 곡도 같은 앱의 적재기/음향/시계를 사용한다. 장치가 없는 실행은 기존 앱 음향 비활성 정책을 유지한다.
function createMenuMusic(app) {
    const audio = app._audio;
    if (!audio || audio.closed || !app.options.audio || !app._gameClock || !app._assetLoader) return null;
    const loader = app._missionAudioLoader();
    return new SceneMusicDriver({ state: app._clientSceneMusicState, audio,
        prepare: (name) => loader.loadMusic(name), release: (name) => loader.releaseMusic(name), wallSeconds: () => app._gameClock.wallSeconds(),
        random: { next: () => { throw new Error('Native 메뉴 음악은 전투 난수를 소비할 수 없습니다'); } },
        onError: (error, name) => { if (app._audio === audio) reportGameError('scene-music', error, { state: app.state, asset: name }); },
    });
}

// 한 Native 부모 호출 동안 같은 감독을 보관한다. 생성만으로 곡·난수·기한을 변경하지 않는다.
export function makeNetstormFortMusic(app, requestOverride) {
    let retained = app._sceneMusic ?? null; // cleanup이 호스트의 비소유 참조를 비워도 현재 곡 선택/잠금은 같은 객체에 남긴다.
    return {
        // 결과 선택은 outcome을 지우기 전에 실행하고 일반 메뉴 요청도 같은 결과 잠금을 존중한다.
        request: (name) => {
            if (requestOverride) { requestOverride(name); return; }
            retained ??= createMenuMusic(app);
            if (retained) retained.requestForState(name);
            else if (name === 'ser22.mus') app._playMenuMusic();
        },
        // 실제 전체 cleanup 뒤에만 감독을 메뉴 모드로 재개해 결과 잠금 만료를 기존 앱 프레임이 처리하게 한다.
        restore: () => {
            if (!retained || requestOverride) return;
            // 전체 정리 중 다른 State 경로(장면 시작/종료)가 새 감독을 만들었으면 그 감독을 끝내고, 결과 곡 선택/잠금을 가진 보관 감독으로 되돌린다.
            // 전에는 예외로 끝나 LAN 퇴각 뒤 State6의 결과 창(BattleOver)이 뜨지 않았다(음향 장치가 있는 실제 앱에서만 재현). (2026-12-24 E2998, EL-9-90)
            if (app._sceneMusic && app._sceneMusic !== retained) { const replaced = app._sceneMusic; app._sceneMusic = null; replaced.end(); }
            retained.beginMenu(); app._sceneMusic = retained;
        },
    };
}

// 메타 화면에서 곡(대기실의 anticipation.mus)을 요청한다. 메인 메뉴에서 바로 메타로 들어오면 메뉴 곡은 감독 없이 재생되므로, 감독이 없으면 메뉴 감독을 먼저 세운 뒤 요청한다.
// 소리를 끈 실행처럼 감독을 만들 수 없으면 아무 일도 없다. 전에는 감독이 없을 때 요청을 버려 대기 곡이 나오지 않았다. (2026-12-30 WB04-E3079, CM-AUD-1)
export function requestNetstormMetaMusic(app, name) {
    if (!app._sceneMusic) { const retained = createMenuMusic(app); if (!retained) return; retained.beginMenu(); app._sceneMusic = retained; }
    app._sceneMusic.request(name);
}
