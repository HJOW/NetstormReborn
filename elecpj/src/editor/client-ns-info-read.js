// NSInfo 생성과 입력이 사용하는 현재 Client 전역을 같은 실제 소유자에서 읽는다.
import {ClientLanNsInfoGlobals} from '../network/client-lan-ns-info-globals.js';

// 호출 때마다 장기 전역·화면·TYPE과 공유 버튼/글자 상태를 다시 조회한다.
export function readClientNsInfo(app, buttonState, titleState, address) {
    const ns = app._clientNsInfo, storage = app._surfaceStorage, gameplay = app._clientGameplay;
    const production = app._clientProductionGlobals, screen = app._clientPaletteScreen;
    if (!(ns instanceof ClientLanNsInfoGlobals) || !storage || !gameplay || !production || !screen || !buttonState || !titleState) throw new Error('NSInfo의 현재 Client 전역 누락');
    switch (address >>> 0) {
    case 0x540421: return ns.nsKind >>> 0;
    case 0x540440: return ns.playerKind >>> 0;
    case 0x540457: return ns.battleKind >>> 0;
    case 0x5467b8: return ns.zone >>> 0;
    case 0x540bac: return ns.zoneFormat >>> 0;
    case 0x593150: return ns.current >>> 0;
    case 0x542714: return ns.leaveMenuCommand >>> 0;
    // 원본 실행 파일의 초기값은 54278c=02000025(왼쪽 태그), 542790=02000026(오른쪽 태그)이다. cpppj 대응표는 둘이 뒤바뀌어 있다(2026-12-18 E2779).
    case 0x54278c: return titleState.leftTagEvent >>> 0;
    case 0x542790: return titleState.rightTagEvent >>> 0;
    case 0x5427a8: return buttonState.clickEvent >>> 0;
    case 0x5429dc: return ns.kickoffCommand >>> 0;
    case 0x542b80: return ns.sortOptionsCommand >>> 0;
    case 0x542b7c: return ns.setOptionCommand >>> 0;
    case 0x5429e0: return ns.excludeTypeCommand >>> 0;
    case 0x5429e4: return ns.restoreTypeCommand >>> 0;
    case 0x54db4c: return ns.serverSelection >>> 0;
    case 0x594fc8: return storage.ownerMode.challenge >>> 0;
    case 0x595344: return gameplay.player.playerKnown >>> 0;
    case 0x5ca920: return production.backgroundType >>> 0;
    case 0x5ca924: return production.backgroundFrame >>> 0;
    case 0x5ca928: return production.panelFrame >>> 0;
    case 0x5411c8: return (app._gameAssets.find('fortGump').block + 70) >>> 0;
    case 0x5bec3c: return screen.colors().basic[8] >>> 0;
    case 0x5bec2c: return screen.colors().basic[7] >>> 0;
    case 0x5b5e58: return screen.colors().basic[1] >>> 0;
    case 0x59afd8: return screen.colors().basic[5] >>> 0;
    case 0x5c78d0: return screen.colors().named[36].index >>> 0;
    case 0x5c85c8: return app._clientLocal.metadataMode().value >>> 0;
    default:
        if (address >= 0x5accfc && address <= 0x5acd18 && !(address & 3)) return screen.colors().named[42 + (address - 0x5accfc) / 4].index >>> 0;
        if (address >= 0x5c78b0 && address <= 0x5c78cc && !(address & 3)) return screen.colors().named[50 + (address - 0x5c78b0) / 4].index >>> 0;
        throw new RangeError('NSInfo의 현재 전역 미연결: ' + (address >>> 0).toString(16));
    }
}
