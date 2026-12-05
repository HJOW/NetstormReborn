/* global NETSTORM_LAN_TRUSTED_SOURCES */
// 현재 관리 목록을 다시 검증한 뒤 CPP와 같은 원문/신뢰 자료의 LAN 사본을 고정한다.
import {freezeModLanSnapshot} from './mod-lan-snapshot.js';
// 빌드가 넣은 신뢰 API/수학 원문만 읽는다. guest 패키지는 이 자료를 선택하거나 실행하지 않는다.
function trustedSources() {
    if(typeof NETSTORM_LAN_TRUSTED_SOURCES==='undefined')throw new Error('LAN 신뢰 실행 자료가 없는 빌드');
    return NETSTORM_LAN_TRUSTED_SOURCES;
}
// 고정 오라클은 관리 저장소를 읽지 않는다. 일반 제품의 읽기 실패를 빈 구성으로 바꾸지 않는다.
export async function freezeNetstormModLanSnapshot(app,readTrusted=trustedSources) {
    if(app.options.fixedFrameMs>0)return null;
    const manager=app._mods;
    if(!manager)throw new Error('LAN MOD의 현재 관리 저장소 미준비');
    await manager.whenIdle();await manager.store.whenIdle();await manager.reload();
    if(manager.error||!manager.store.loaded)throw new Error(manager.error||'LAN MOD 저장소 읽기 실패');
    const packages=manager.store.list().filter((item)=>item.enabled).map(({manifest})=>{
        const value=manager.store.getPackage(manifest.id); // 실제 검증기가 정규화한 사본을 고정하며 entry를 호출하지 않는다.
        return{succeeded:true,package:value,normalized:JSON.stringify(value)};
    });
    return freezeModLanSnapshot(packages,packages.length?readTrusted():{});
}
