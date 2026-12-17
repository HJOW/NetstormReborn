// 메타 존 글리프의 현재 TYPE·SHP 프레임에서 원문 정수 크기를 구한다.
import {readRiftShapeFrame} from '../../../webpj/www/core/raw-rift-shape-access.js';
// 프레임 진단 후에도 같은 TYPE 번호의 현재 SHP 물리를 다시 조회한다.
export function metaSceneGlyphExtent(storage,type){
 type>>>=0;if(type>=storage.types.length||type>=storage.shapes.length)throw new RangeError('메타 존 TYPE/SHP의 실제 범위');const selected=storage.types[type],shape=storage.shapes[type];
 const pixels=readRiftShapeFrame({token:type,get flags1(){return selected.flags1;},get frameCount(){return shape.frameCount;},get loaded(){return shape.loaded;},get header(){return selected.maxHitPoints;}},0,0,{typeNumber:value=>value.token,frameError:(...args)=>storage.recordDisplayFrameError(...args),assertion:(expression,_file,line)=>storage.assertDisplay(expression,'c:\\ns\\o\\rifttype.h',line),shape:(_type,index)=>{const current=storage.shapes[type];if(!current.loaded||index<0||index>=current.frames.length)throw new RangeError('메타 진단 복귀 뒤 현재 SHP 물리 부족');const value=current.frames[index];return[value.width,value.height];}});
 return Math.max(Math.trunc(pixels[0]/16)|0,Math.trunc(pixels[1]/11)|0);
}
