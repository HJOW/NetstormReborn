// 메타 Sprite 출력을 현재 Client의 실제 SHP·글꼴·8비트 표면에 연결한다.
import {drawNativeMetaSprite} from './native-meta-sprite-draw.js';
import {NativeIslandRig} from './native-island-rig.js';
import {ShapeDatabase} from '../../../webpj/www/assets/shapes.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
import {GumpDrawState,GumpPixelTarget,setGumpDrawClip} from '../../../webpj/www/render/gump-draw.js';
import {GumpText} from '../../../webpj/www/render/gump-text.js';
import {GumpTextDraw,GumpGlyphColorState,decodeGumpTextContext,makeGumpGlyphPixelHooks} from '../../../webpj/www/render/gump-text-draw.js';
import {readRiftShapeFrame} from '../../../webpj/www/core/raw-rift-shape-access.js';
// 원문 BYTE 문자열을 현재 글꼴 입력과 마지막 NUL로 옮긴다.
function fontBytes(fonts,text){const encoded=fonts.encode(displayTextCodec.decode(Uint8Array.from(text,char=>char.charCodeAt(0)))),terminated=new encoded.constructor(encoded.length+1);terminated.set(encoded);return terminated;}
// 같은 표면·메타 CS·월드에서 원문 객체의 현재 추가 Draw를 실행한다.
export function drawClientMetaSprite(app,client,sid,point,pixels,pitch,height,clip){
 const held=app._surfaceStorage,world=app._campaignWorld,fonts=app._resources?.fonts,game=client.gameplayGlobals(),challenge=client.challengeGlobals(),screen=app._clientPaletteScreen;
 if(!held||!world||!fonts||!screen||!app._gameAssets)throw new Error('메타 Sprite의 실제 World·표면·글꼴 부재');
 // 각 장치는 실행 시점의 같은 Client·World를 다시 검사한다.
 const storage=()=>{client.gameplayGlobals();if(app._surfaceStorage!==held||app._campaignWorld!==world)throw new Error('메타 Sprite의 현재 World 교체');return held;};
 const raw=id=>{const pool=storage().pool;id>>>=0;if(id>65535||id>=pool.capacity)throw new RangeError('메타 Sprite의 실제 SID 범위');return pool.physical(id);};
 const state=new GumpDrawState();setGumpDrawClip(state,clip);const target=new GumpPixelTarget(pixels,pitch,height,state),text=new GumpText(fonts),glyphs=new GumpTextDraw(fonts,makeGumpGlyphPixelHooks(target,new GumpGlyphColorState()));
 // 같은 실제 SHP의 특수 프레임은 원문처럼 픽셀을 내지 않는다.
 const drawShape=(database,block,index,at,x,y)=>{const frame=database.frame(block,index);if(!frame.special)target.scaledImage(database.decode(block,index),frame,at,x,y);};
 const hooks={rigImage:qa=>{const process=game.requireSession().core().processes.fromForm(qa);if(!(process instanceof NativeIslandRig))throw new Error('메타 Sprite의 실제 IslandRig 부재');return process.fields().subarray(0x78,0x8c);},type:()=>raw(sid)[10],shape:(type,frame,at,x,y)=>{const surface=storage();if(type<70||type>=surface.shapes.length)throw new RangeError('메타 Sprite의 실제 TYPE 범위');if(!surface.shapes[type].loaded)return;drawShape(app._gameAssets.shapes,type-70,frame,at,x,y);},image:(header,at,x,y)=>{const token=new DataView(header.buffer,header.byteOffset,header.byteLength).getUint32(4,true);if(!token)return;const database=new ShapeDatabase(challenge.arrayBytes(token));drawShape(database,0,0,at,x,y);},
  firstFrame:(type,letter)=>storage().frames[type].run(String.fromCharCode(letter)).first,muzzle:(type,index)=>{const surface=storage(),selected=surface.types[type],shape=surface.shapes[type];if(!selected||!shape)throw new RangeError('메타 Sprite 포구 TYPE 범위');return readRiftShapeFrame({token:type,get flags1(){return selected.flags1;},get frameCount(){return shape.frameCount;},get loaded(){return shape.loaded;},get header(){return selected.maxHitPoints;}},index,0,{typeNumber:value=>value.token,frameError:(...args)=>storage().recordDisplayFrameError(...args),assertion:(...args)=>storage().assertDisplay(...args),shape:(_type,frame)=>{const current=storage().shapes[type];if(!current.loaded||frame<0||frame>=current.frames.length)throw new RangeError('메타 Sprite 포구 프레임 범위');return[current.frames[frame].muzzleX,current.frames[frame].muzzleY];}});},translate:value=>Array.from(displayTextCodec.encode(app._menuLabel(value)),byte=>String.fromCharCode(byte)).join(''),measure:(value,context)=>{const result=text.measure(fontBytes(fonts,value),decodeGumpTextContext(context));return[result.width,result.height];},text:(value,at,context)=>glyphs.draw(fontBytes(fonts,value),at,decodeGumpTextContext(context)),assertion:(...args)=>storage().assertDisplay(...args)};
 drawNativeMetaSprite(raw(sid),point,{challenge,/* 현재 일반 글자색을 읽는다. */get normalColor(){return screen.colors().basic[7];},/* 현재 아군색을 읽는다. */get ownColor(){return screen.colors().basic[5];},/* 현재 글자 바탕색을 읽는다. */get textColor(){return screen.colors().basic[0];}},hooks);
}
