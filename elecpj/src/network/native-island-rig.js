// 메타 섬 객체의 실제 ProcessForm·spring·이미지 수명을 유지한다.
import {SquidProcess} from '../../../webpj/www/core/squid-process.js';
import {cameraFtolLow} from '../../../webpj/www/render/camera-view.js';
import {NativeSpring3d} from './native-spring-3d.js';
import {projectMetaCoordinates} from './native-meta-projection.js';

// 선택한 실제 장치만 호출 지점에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('IslandRig 실제 장치 미연결:'+name);return h[name];}
// 비정렬 원문 필드를 지정 폭으로 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('IslandRig 실제 읽기 범위');let value=0;for(let i=0;i<width;i+=1)value|=bytes[at+i]<<(i*8);return value>>>0;}
// 지정 폭만 쓰고 옆 필드는 보존한다.
function put(bytes,at,value,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('IslandRig 실제 쓰기 범위');for(let i=0;i<width;i+=1)bytes[at+i]=value>>>(i*8);}
// 같은 float32 원문 비트를 수로 해석한다.
function float(bytes,at){return new DataView(bytes.buffer,bytes.byteOffset+at,4).getFloat32(0,true);}
// float32 저장 비트를 DWORD로 읽는다.
function bits(value){const data=new DataView(new ArrayBuffer(4));data.setFloat32(0,value,true);return data.getUint32(0,true);}

// Kernel 소유 객체이며 프레임마다 현재 화면·원본 장치를 다시 조회한다.
export class NativeIslandRig extends SquidProcess {
 // 원문 0x90 물리와 같은 장기 CS 및 현재 getter다.
 #fields=new Uint8Array(0x90);#globals;#hooks;#challenge;#spring;#destroyed=false;
 // 실제 객체를 검사하고 좌표·높이·kill 상태를 원문 순서로 초기화한다.
 constructor(object,height,kill,globals,hooks){
  super();if(typeof globals!=='function')throw new TypeError('IslandRig 현재 전역 getter 필요');this.#globals=globals;this.#hooks=hooks;this.#challenge=globals().meta.display.challenge;put(this.#fields,0,0x501ab0);
  this.#spring=new NativeSpring3d(this.#fields.subarray(0x10,0x6c),{now:()=>globals().spring.now(),fast:()=>globals().spring.fast(),cameraHeight:()=>globals().spring.cameraHeight()});this.#spring.initialize();
  const raw=this.#checkObject(object,0x1d4),x=read(raw,0xe),y=read(raw,0x12);put(this.#fields,0x74,kill&1);put(this.#fields,0x1c,x);put(this.#fields,0x10,x);put(this.#fields,0x20,y);put(this.#fields,0x14,y);put(this.#fields,0x24,bits(height));put(this.#fields,0x18,bits(height));if(read(this.#fields,0x74,1)&1)this.#gumps(object,-1);
 }
 // 범위·현재 타입 진단이 복귀하면 같은 실제 객체를 계속 사용한다.
 #checkObject(object,line){const g=this.#globals().meta.display,o=this.#hooks.object;if(object<1||object>=g.capacity)need(o,'assertion')('s.isValid()','.\\Animator3d.cpp',line);const raw=need(o,'raw')(object);if(read(raw,10,1)!==g.challenge.battleType&&read(raw,10,1)!==g.challenge.participantType)need(o,'assertion')('s.getType() == battleIslandType || s.getType() == playerIslandType','.\\Animator3d.cpp',line+1);return raw;}
 // Form 체인의 다음 번호를 선저장하고 해당 Gump만 삭제·표시한다.
 #gumps(object,mode){const g=this.#globals().meta,o=this.#hooks.object,owner=need(o,'raw')(object);if(g.checking&&!g.metamap&&(read(owner,11,1)&2)&&!g.boss)need(o,'assertion')('inMetamapMode || !cont.isDead() || boss || yesIKnowThatIShouldntLookInsideMyselfDuringADestroy','\\Ns\\O\\Squidfinder.cpp',0x158);let current=read(owner,6,2);const visited=new Set();
  while(current){if(visited.has(current))throw new Error('IslandRig Form finder 순환');visited.add(current);const raw=need(o,'raw')(current),next=read(raw,4,2),type=read(raw,10,1);if(type<70&&type!==g.excludedType&&!(type>9&&type<(g.processTypeEnd|0))){const id=read(raw,0x12),node=need(o,'findGump')(id);if(node){if(mode<0)need(this.#hooks,'killGump')(id);else if(mode)node.flags|=1;else node.flags&=~1;}}current=next;} // 삭제 중에도 먼저 저장한 다음 Form을 사용한다.
 }
 // 실제 공통 Host가 쓴 부모·Form과 현재 CS 이미지의 깊은 복사를 결합한다.
 onAttached(){put(this.#fields,4,this.form);put(this.#fields,8,this.parent);const object=read(this.#fields,8),o=this.#hooks.object,raw=need(o,'raw')(object),type=read(raw,10,1);let source;
  if(type===this.#challenge.battleType)source=this.#challenge.battle(read(raw,0xc,2)).subarray(0x24,0x38);else if(type===this.#challenge.participantType)source=this.#challenge.participant(read(raw,0xc,2)).subarray(0xbc,0xd0);else{if(read(this.#fields,0x74,1)&1)need(o,'destroy')(object,0);else this.host.kill(this,0);return;}
  this.#challenge.copyImage(this.#fields.subarray(0x78,0x8c),source,(expression,line)=>need(o,'assertion')(expression,'.\\Image.cpp',line));need(o,'unpop')(object,0);put(raw,8,0,2);
  if(!(read(this.#fields,0x74,1)&1))put(raw,0x1a,1);else{put(raw,0x1a,0x8001);need(o,'setKind')(object,read(this.#fields,4));}put(raw,0x28,read(raw,0x28,1)|8,1);const y=float(raw,0x12),x=float(raw,0xe);need(o,'move')(object,x,y,0);
 }
 // 기존 kill은 되돌리지 않으며 전환 시 Gump와 객체를 먼저 갱신한다.
 setKill(value){if(read(this.#fields,0x74,1)&1)return;value>>>=0;if(value){const object=read(this.#fields,8),raw=this.#checkObject(object,0x200);this.#gumps(object,-1);put(raw,0x1a,read(raw,0x1a)|0x8000);need(this.#hooks.object,'setKind')(object,read(this.#fields,4));}const flags=read(this.#fields,0x74);put(this.#fields,0x74,flags^((flags^value)&1));}
 // 내장 spring과 지연은 같은 원문 필드에 기록한다.
 target(x,y,z,flags){this.#spring.target(x,y,z,flags);}
 // 완료 시 하위 BYTE만 실제 객체에 전달한다.
 setDelay(value){put(this.#fields,0x70,value);}
 // 빈 원문 가상 통지는 추가 효과가 없다.
 notify(_event,_info,_value){}
 // 완료는 갱신 전에 판단하고 일반 프레임은 실제 현재 투영을 사용한다.
 runFrame(){const object=read(this.#fields,8),o=this.#hooks.object,raw=need(o,'raw')(object);
  if((read(this.#fields,0x28)&0x60000000)===0x60000000){if(read(this.#fields,0x74,1)&1){need(o,'destroy')(object,0);return;}need(o,'unpop')(object,0);put(raw,0x23,read(this.#fields,0x70,1),1);put(raw,8,0,2);put(raw,0x1a,0);put(raw,0x28,read(raw,0x28,1)&0xf7,1);need(o,'move')(object,float(this.#fields,0x1c),float(this.#fields,0x20),0);this.host.kill(this,0);return;}
  this.#spring.advance();const z=float(this.#fields,0x24),g=this.#globals().meta.display,point=projectMetaCoordinates(g.challenge.projection().camera,g.view,float(this.#fields,0x1c),float(this.#fields,0x20),z),scaleClipped=((point.scale<0.9||point.scale>1.1)&&point.scale!==0)?1:0,flags=read(this.#fields,0x74),oldClipped=(flags&2)?0xffffffff:0,oldScale=(flags&4)?0xffffffff:0;
  if(oldClipped!==point.clipped||oldScale!==scaleClipped)this.#gumps(object,(!point.clipped&&!scaleClipped)?1:0);
  put(this.#fields,0x74,(((scaleClipped&1)<<1)|(point.clipped&1))<<1|(read(this.#fields,0x74)&0xfffffff9));need(o,'unpop')(object,0);const fixed=cameraFtolLow(point.scale*65536)>>>0;put(raw,8,fixed,2);const current=read(this.#fields,0x74);put(raw,0x1a,((((current&1)<<2)|(current&2))<<13)|((fixed>>>16)&0x3fff));if(z>0)put(raw,0x23,30,1);need(o,'move')(object,point.position[0],point.position[1],0);
 }
 // 같은 CS가 소유한 복제 이미지를 Kernel 반납 때 해제한다.
 destroy(){if(this.#destroyed)throw new Error('IslandRig 중복 반납');this.#destroyed=true;this.#challenge.clearArray(this.#fields.subarray(0x78,0x88));}
 // 진단은 바이트 사본만 반환한다.
 fields(){return this.#fields.slice();}
 // 부착 통지 중 스스로 반납된 객체의 중복 반납을 막는다.
 get destroyed(){return this.#destroyed;}
}

// 현재 Form TYPE과 부모가 일치하는 첫 Rig를 재사용하고 없으면 공통 Host에 부착한다.
export function findOrCreateNativeIslandRig(host,kernel,object,height,kill,globals,hooks){
 // Kernel의 슬롯 0부터 현재 상한까지 원문 순서로 검사한다.
 for(let pid=0;pid<=kernel.capacity;pid+=1){const process=kernel.get(pid);if(!(process instanceof SquidProcess))continue;const form=need(hooks.object,'raw')(process.form);if(read(form,10,1)!==globals().meta.display.challenge.islandAnimatorType)continue;const selected=kernel.get(pid);if(!selected)need(hooks.object,'assertion')('p != NULL','.\\Animator3d.cpp',0x327);if(!(selected instanceof NativeIslandRig))throw new Error('현재 IslandAnimator TYPE의 실제 Rig 클래스 미연결');if(selected.parent===object)return selected;}
 const rig=new NativeIslandRig(object,height,kill,globals,hooks);
 try{return host.attach(rig,globals().meta.display.challenge.islandAnimatorType,object,0x10);}finally{if(!rig.destroyed&&!kernel.find(rig)&&kernel.get(0)!==rig)rig.destroy();}
}

// 전투섬은 높이 0을 향해 진행하고 지연을 보존한다.
export function enterNativeBattleRig(rig,delay){rig.target(0,0,0,8);rig.setDelay(delay);rig.setKill(0);}
// 자기 참가자는 현재 카메라 높이 유지 비트를 함께 전달한다.
export function enterNativeParticipantRig(rig,self,delay){rig.target(0,0,0,self?0x18:8);rig.setDelay(delay);rig.setKill(0);}
// 퇴장은 방향별 높이와 원문 지연 DWORD를 사용한다.
export function leaveNativeIslandRig(rig,downward){rig.target(0,0,downward?-12:12,8);rig.setDelay(downward?0xffffffe1:30);rig.setKill(1);}
// 참가자의 현재 좌표를 수평 목표로 바꾼다.
export function moveNativeParticipantRig(rig,participant){const y=float(participant,0xa0),x=float(participant,0x9c);rig.target(x,y,0,4);rig.setDelay(0);rig.setKill(0);}
