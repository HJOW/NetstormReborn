// 실제 World가 완성된 뒤 최종 State 공개 전의 동기 UI 구성만 제한적으로 빌린다. loaded나 게임 프레임은 열지 않는다.
const INSTALLING_UI = new WeakSet();
// 준비된 같은 World의 파일 전 HUD는 생산 동기화만 빌리며 커서/선택 구성과 구별한다.
const INSTALLING_PRODUCTION = new WeakSet();

// 실제 준비 대여의 현재 Session/생산 본문만 동기 범위에 연다. 파일/loaded/게임 입력은 공개하지 않는다.
export function withCampaignProductionInstallation(owner, body) {
    if (!owner || owner.loaded || !owner.services?.adoptPreparedWorld || !owner.productionSync || typeof body !== 'function' || INSTALLING_PRODUCTION.has(owner) || owner.gameplayGlobals.requireSession().world() !== owner.world) throw new Error('생산 설치의 같은 실제 준비 World/동기 범위 계약');
    INSTALLING_PRODUCTION.add(owner);
    try {
        const result = body();
        if (result && typeof result.then === 'function') throw new Error('생산 설치 범위는 동기 호출만 허용한다');
        return result;
    } finally { INSTALLING_PRODUCTION.delete(owner); }
}

// 파일 전 생산 설치 범위의 현재 owner만 조회한다. 다른 UI/다음 job에 권한을 전달하지 않는다.
export function campaignProductionInstallationAllowed(owner) { return INSTALLING_PRODUCTION.has(owner); }

// 같은 실제 현재 Session/Pool·커서/배치 준비를 확인하고 callback/후처리 동안만 UI 구성 API를 허용한다.
export function withCampaignUiInstallation(owner, body) {
    if (!owner || owner.loaded || !owner.installModules?.ready || !owner.runtime?.ready || owner.runtime.pool !== owner.core?.pool || !owner.cursor || !owner.gameplayPipeline || !owner.buildingMover || typeof body !== 'function' || INSTALLING_UI.has(owner) || owner.gameplayGlobals.requireSession().world() !== owner.world) throw new Error('UI 설치의 같은 실제 정상 World/커서·동기 범위 계약');
    INSTALLING_UI.add(owner);
    try {
        const result = body();
        if (result && typeof result.then === 'function') throw new Error('UI 설치 범위는 동기 호출만 허용한다');
        return result;
    } finally { INSTALLING_UI.delete(owner); }
}

// 현재 동기 범위의 같은 owner만 허용한다. 반납/예외/다음 job에는 권한이 남지 않는다.
export function campaignUiInstallationAllowed(owner) { return INSTALLING_UI.has(owner); }
