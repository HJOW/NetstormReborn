// CPP BeginLocalConnection의 일반 분기는 파일/미션 Load 없이 같은 빈 World의 게임 모듈을 준비한다.
// 같은 실제 owner의 타이머/수신 등록보다 먼저 호출하며 마지막 단계까지 정상 복귀한 뒤에만 loaded를 공개한다.
export function prepareGeneralBattleSession(owner){
    owner.connectBuilding();owner.connectMotion();
    owner.connectDevastation();owner.connectCarrierDrop();owner.connectPriestPrayer();owner.connectBuilder();
    owner.connectGameplayPlacement();owner.connectCursor();owner.loaded=true;
}
