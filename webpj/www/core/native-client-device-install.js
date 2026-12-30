// Native Client 최초 설치: 장기 장치를 첫 Factory/Host/World 앞에 CPP 순서대로 묶는다.
// cpppj `client/ClientMain.cpp` Patch1078 분기(476~566행)의 `Bind*` 호출과 같은 순서다. `netstorm.js`가 이미 묶는
// bindChecking/bindDisplayDiagnostics/bindGraphClock과 `processes.bindDevices`는 여기서 다시 묶지 않는다.
// 각 장치는 값 복사가 아니라 호출 시점의 현재 전역/owner를 읽는 closure로 넘긴다. 두 번째 설치는 저장소 대여 전에 거부한다.
// 이 모듈은 DOM 을 쓰지 않는다. (2026-12-09 WB04-E1838: EL-9e1c3b3b2b3a 제품 최초 설치)

// CPP 분기(476~566행)와 같은 설치 순서다. 원문 주석·순서를 바꾸면 이 표와 관측을 함께 고친다. (2026-12-09 WB04-E1838)
export const NATIVE_CLIENT_INSTALL_ORDER = Object.freeze([
    'bindGraphTrace',
    'bindPostPopDevices',
    'bindTransmissionDevices',
    'bindPlayerRegularState',
    'bindResourceDevices',
    'bindProcessDevices',
    'bindFlareDevices',
    'bindManaDevices',
    'bindRewardDevices',
    'bindDeletionDevices',
    'bindDamageableDevices',
    'bindDaisFinish',
    'bindSavedGame',
    'bindContentDevices',
    'bindContentCommand',
    'bindCarrierReplenishment',
    'bindBuriedResource',
    'bindFenceAlliances',
    'bindPlayerRecords',
    'bindResidenceDevices',
    'bindVortexDevices',
    'bindRegionLifecycle',
    'bindAttackSound',
    'bindAllocationDiagnostics',
]);

// 이미 설치한 저장소다. Native 장기 장치는 반납 API가 없어 한 번만 묶는다. (2026-12-09 WB04-E1838)
const installed = new WeakSet();

// 같은 Native 장기 장치를 첫 Factory/Host/World 앞에 CPP 순서대로 묶는다.
// devices = { graphTrace, postPop, transmission, playerState, resource, process, flare, mana, reward, deletion, damageable,
//   daisFinish, savedGame, content, contentCommand, carrierReplenishment, buriedResource:{ random, choose },
//   alliances(row, column), records, alliancesTable?, residence:{ terrain, theme }, vortex:{ ascend, foreignIslands, islandNumber },
//   region:{ vortexOwner, vortexPre, regionChanged }, attackSound:{ names, play }, allocationDiagnostics:{ dump, tell } }.
// 사용: installNativeClientDevices(storage, devices). 두 번째 설치는 거부한다. (2026-12-09 WB04-E1838)
export function installNativeClientDevices(storage, devices) {
    if (!storage || typeof storage !== 'object' || !devices || typeof devices !== 'object') throw new TypeError('Native Client 최초 설치의 실제 저장소/장치 계약 누락');
    if (installed.has(storage)) throw new Error('Native Client 장치의 중복 설치');
    const steps = [
        ['bindGraphTrace', [devices.graphTrace]],
        ['bindPostPopDevices', [devices.postPop]],
        ['bindTransmissionDevices', [devices.transmission]],
        ['bindPlayerRegularState', [devices.playerState]],
        ['bindResourceDevices', [devices.resource]],
        ['bindProcessDevices', [devices.process]],
        ['bindFlareDevices', [devices.flare]],
        ['bindManaDevices', [devices.mana]],
        ['bindRewardDevices', [devices.reward]],
        ['bindDeletionDevices', [devices.deletion]],
        ['bindDamageableDevices', [devices.damageable]],
        ['bindDaisFinish', [devices.daisFinish]],
        ['bindSavedGame', [devices.savedGame]],
        ['bindContentDevices', [devices.content]],
        ['bindContentCommand', [devices.contentCommand]],
        ['bindCarrierReplenishment', [devices.carrierReplenishment]],
        ['bindBuriedResource', [devices.buriedResource?.random, devices.buriedResource?.choose]],
        ['bindFenceAlliances', [devices.alliances]],
        ['bindPlayerRecords', [devices.records, devices.alliancesTable ?? null]],
        ['bindResidenceDevices', [devices.residence?.terrain, devices.residence?.theme]],
        ['bindVortexDevices', [devices.vortex]],
        ['bindRegionLifecycle', [devices.region?.vortexOwner, devices.region?.vortexPre, devices.region?.regionChanged]],
        ['bindAttackSound', [devices.attackSound?.names, devices.attackSound?.play]],
        ['bindAllocationDiagnostics', [devices.allocationDiagnostics?.dump, devices.allocationDiagnostics?.tell]],
    ];
    const names = steps.map(([name]) => name);
    if (names.join(',') !== [...NATIVE_CLIENT_INSTALL_ORDER].join(',')) throw new Error('Native Client 설치 순서 계약 불일치');
    // 정해진 설치 순서대로 저장소의 설치 함수를 각 인자와 함께 호출한다.
    for (const [name, args] of steps) storage[name](...args);
    installed.add(storage);
}
