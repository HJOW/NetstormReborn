// Electron 경고에 현재 메타 참가자 기록의 같은 이름 물리를 제공한다.
import {ClientChallengeGlobals} from './client-challenge-globals.js';

// 이름 표시와 조회 효과 모두 같은 현재 CS의 원문 범위·활성 관문을 따른다.
export function metaWarningParticipantName(owner,app){
 const challenge=app?._clientChallenge,surface=app?._surfaceStorage;
 if(!(challenge instanceof ClientChallengeGlobals)||!surface||typeof surface.assertDisplay!=='function')throw new Error('메타 경고의 현재 Client/CS 물리 누락');
 return challenge.participantNameBytes(owner,(expression,line)=>surface.assertDisplay(expression,'\\Ns\\O\\Ch.cpp',line));
}
