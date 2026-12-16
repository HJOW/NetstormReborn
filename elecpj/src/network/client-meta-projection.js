// 현재 Client의 Renderer·화면·Gump와 장기 CS 투영 상태를 함께 빌린다.
import {calibrateMetaProjection,projectMetaObject} from './native-meta-projection.js';

// 호출할 때마다 같은 Client의 실제 화면과 Renderer·viewport를 읽는다.
function current(app){
 const screen=app?._clientPaletteScreen,root=app?._clientGump,game=app?._clientGameplay,challenge=app?._clientChallenge,storage=app?._surfaceStorage;
 if(!screen||!root||!game||!challenge||!storage)throw new Error('메타 투영의 현재 Client 장치 없음');
 return {screen,challenge,storage,view:{renderer:game.camera().rendererView(),viewport:root.mapView(),width:screen.width,height:screen.height}};
}

// 현재 CS 장기 투영에 최초 기준 배율을 기록하고 원본 진단을 같은 표면에 전달한다.
export function calibrateClientMetaProjection(app){const value=current(app);calibrateMetaProjection(value.challenge.projection(),value.view,(expression,line)=>value.storage.assertDisplay(expression,'.\\Metadisplay.cpp',line));}

// 같은 실제 Pool 슬롯에 배율을 쓰고 현재 화면 플래그로 투영 결과를 반환한다.
export function projectClientMetaObject(app,sid,x,y,z,normalize){
 const value=current(app);sid>>>=0;if(sid>65535||sid>=value.storage.pool.capacity)throw new RangeError('메타 투영의 현재 SID 범위');
 return projectMetaObject(value.storage.pool.physical(sid),value.challenge.projection(),value.view,value.screen.flags,x,y,z,normalize);
}
