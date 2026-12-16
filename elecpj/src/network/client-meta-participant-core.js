// 현재 메타 참가자 중 같은 전투의 Core를 장기 Player 장부에 갱신한다.
export function refreshClientMetaParticipantCore(client){
 const game=client.gameplayGlobals();if(game.world.missionPost||!game.player.playerKnown)return;
 const challenge=client.challengeGlobals(),own=challenge.participant(game.player.battleOwner),battle=new DataView(own.buffer,own.byteOffset,own.byteLength).getUint32(0xa4,true);if(!battle)return;
 // 원문의 40개 기록 순서와 활성·같은 전투 판정을 유지한다.
 for(let index=0;index<40;index+=1){
  const peer=challenge.participant(index),data=new DataView(peer.buffer,peer.byteOffset,peer.byteLength);
  if(!(peer[0x64]&1)||data.getUint32(0xa4,true)!==battle)continue;
  const core=peer.slice(0x54,0x5e),slot=(data.getUint32(0xa8,true)+1)>>>0,subscriber=data.getUint32(4,true);
  client.coreDataGlobals().storeMetadata(slot,subscriber,core);
 }
}
