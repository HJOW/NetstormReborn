// 실제 일반 Login Ready 뒤 같은 World의 입력·커서·팔레트·생산 HUD를 원문 순서로 공개한다.
import { bindNetstormWorldInput, bindNetstormWorldCursor, bindNetstormWorldProduction } from '../../../webpj/www/editor/netstorm-editor-ui.js';

// CPP FinishLanBattleWorld의 현재 World/Guide/Session 관문이다. 앞선 Complete 효과는 후속 실패 때 되돌리지 않는다.
export function finishNetstormLanBattleWorld(app, world) {
    if (app._campaignWorld !== world || app._clientGuide?.current() || !world.connecting || !world.session().localConnectionReady() || world.session().connectionCallbackActive()) throw new Error('제품 일반 완료의 같은 실제 World/Ready/수명 계약');
    if (!world.completeLocalConnection()) throw new Error('제품 일반 World의 실제 완료 거부');
    bindNetstormWorldInput(app, world, null); bindNetstormWorldCursor(app, world); world.resize(app._layout.logicalWidth, app._layout.logicalHeight);
    const colors = app._clientColorSort; world.setPalette(app._clientPaletteScreen.palette(), colors.logical, colors.maps);
    app._mainMenu?.setDialog(null); app._mainMenu?.closePopup(); bindNetstormWorldProduction(app, world, { synchronize: false }); app._clientRenderer.invalidateAll(); app._displayDirty = true; return true;
}
