// 같은 Client 수명의 최초 메뉴 표시 DWORD와 장면 음악 상태를 앱 UI/구동기/Native 부모가 함께 빌리게 한다.
import { SceneMusicState } from '../audio/scene-music.js';
import { bindSceneMusicWorld } from '../audio/scene-music-world.js';

// 새 Client Runtime을 조립할 때 한 번 호출한다. 이전 Runtime의 별칭은 새 상자로 교체하며 UI의 Boolean 계약을 유지한다.
export function bindClientMenuAudioState(app, local) {
    if (!app || typeof local?.firstMenuPending !== 'function') throw new TypeError('Client 메뉴/음악의 실제 앱·로컬 상태 누락');
    const pending = Boolean(app._firstMenuPending), first = local.firstMenuPending(); first.value = pending ? 1 : 0;
    Object.defineProperty(app, '_firstMenuPending', { configurable: true, enumerable: true,
        get: () => first.value !== 0, set: (value) => { first.value = value ? 1 : 0; } });
    app._clientSceneMusicState = bindSceneMusicWorld(new SceneMusicState(), app); // 희생 의식·대기실은 곡을 고를 때 현재 월드에서 읽는다. (2026-12-30 WB04-E3079)
}
