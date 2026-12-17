// State19가 준비한 같은 Client·Fort/Core를 새 로그인 없이 메타 World에 대여한다.
// 하나의 Session에만 설치하고 첫 파생 객체 전에 메타 모드 및 Core를 검사한다.
export function makeMetaWorldInstall(){
 // 한 번의 실제 owner와 Template 준비 경계다.
 const state={configured:false,bound:false};let current=null;
 // 같은 설치를 다른 Session owner에서 재사용하지 못하게 한다.
 const check=owner=>{if(!state.configured||current?.deref()!==owner)throw new Error('메타 World의 같은 실제 owner 수명 필요');};
 return {state,
  // 현재 State19의 모드와 소유자를 검증하고 파생 장치의 모드만 맞춘다.
  configureOwner:owner=>{
   if(state.configured)throw new Error('메타 World 모드의 한 번 준비 계약');state.configured=true;current=new WeakRef(owner);
   const s=owner.services,mode=owner.core.ownerMode,local=owner.localStateGlobals,player=owner.playerState;
   if(!s.adoptPreparedWorld||!s.adoptInitializedPlayers||s.localLogin||owner.loaded||owner.runtime||local.state().current[0]!==19||!mode.challenge||mode.fort||mode.battle||owner.globals.editor||owner.core.processState.server||owner.gameplayGlobals.authority().boss||player.battleOwner!==1||player.templateOwner!==1||!s.templateStorage||!s.challengeGlobals||s.missionFortRequest||s.generalBattleStart||s.editorTransport)throw new Error('메타 World의 실제 State19/준비 대여 계약');
   owner.state.assetState.localOwner=player.battleOwner&255;owner.world.configureInstallModes(mode.fort,mode.battle,mode.challenge,false);
   owner.state.assetState.fortMode=false;owner.state.assetState.inBattle=false;owner.state.regularState.fortMode=false;
   Object.assign(owner.objectState,{mission:false,fort:false,special:false});Object.assign(owner.finishState,{special:false,fort:false});
  },
  // 이미 읽은 Fort의 manager만 유지하고 다시 읽거나 비우지 않는다.
  prepareTemplate:owner=>{check(owner);if(state.bound)throw new Error('메타 World Template 반복 준비');state.bound=true;if(owner.services.missionFortImage)throw new Error('메타 World의 선행 Fort 이미지 중복');},
  // 준비된 메타는 별도 cache 10BYTE의 같은 물리를 테이블에 전달한다.
  preparedCore:owner=>{check(owner);return owner.coreDataGlobals.cached();},
  // 일반 Fort의 후속 child를 여기서 만들지 않는다.
  existingFort:null,
 };
}
