// 일반 Fort의 초기 섬 채우기가 사용한 실제 배치 파이프라인을 같은 후반 UI에 인계한다.
const prepared=new WeakMap(); // 같은 실제 owner와 생성한 파이프라인 정체성만 약하게 보관하며 loaded 비트를 만들지 않는다.
// 준비된 일반 Fort의 생성자 정상 복귀 뒤 실제 MayPlace가 선택한 시점에 한 번만 구성한다.
export function prepareSessionFortGameplayPlacement(owner) {
    if(!owner.services.adoptMainMenuFort||!owner.constructionModules?.ready||owner.loaded||owner.cursor||owner.gameplayPipeline)throw new Error('일반 Fort 초기 배치의 실제 생성/비공개 수명 계약');owner.connectGameplayPlacement();if(!owner.gameplayPipeline)throw new Error('일반 Fort의 실제 배치 생성 누락');prepared.set(owner,owner.gameplayPipeline);
}
// 같은 초기 배치가 실제 생성한 파이프라인만 UI가 재사용한다. 외부 입력/교체 객체는 허용하지 않는다.
export function hasPreparedSessionFortGameplayPlacement(owner) { return Boolean(owner.gameplayPipeline)&&prepared.get(owner)===owner.gameplayPipeline; }
