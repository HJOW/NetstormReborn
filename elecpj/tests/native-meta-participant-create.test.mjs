// 참가자 생성 본문의 실제 CPP 전체 물리와 효과 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {constructNativeMetaParticipant} from '../src/network/native-meta-participant-create.js';

// 실제 생성 장치 대신 호출 순서와 쓰기만 보존하는 독립 장면이다.
test('참가자 생성은 CPP 로컬·원격·길드 입력의 물리와 순서가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-participant-create-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 // 자기 참가자, 원격 참가자와 입장 생략·길드 분기를 각각 실행한다.
 for(const [index,[name,local,guild,skip]] of [['remote',false,false,false],['local',true,false,false],['guild-skip',false,true,true]].entries()){
  // 원격, 자기, 길드·생략 참가자 생성을 실행해 전체 바이트와 효과 순서를 대조한다.
  const r=new Uint8Array(460),p=new Uint8Array(64),raw=new Uint8Array(50),marker={value:0},subscriber={value:123},put=(bytes,at,value,width=4)=>{for(let i=0;i<width;i+=1)bytes[at+i]=value>>>(8*i);};p[4]=2;put(p,5,local?123:456);put(p,9,10,2);put(p,11,4,2);p[13]=3;p[0x23]=skip?0x41:1;p.set([65,32,66,0],0x35);raw[11]=4;let trace='',error='-';
  const display={assertion:(expression,_file,line)=>{trace+=`A:${expression}:${line};`;},setKind:()=>{trace+='K;';},raw:()=>{trace+='D;';return raw;},paintOwner:()=>{trace+='P;';},move:()=>{trace+='M;';},replaceText:()=>{trace+='X;';},gump:()=>{trace+='J;';return{serial:42};},attach:()=>{trace+='A;';}};
  const h={display,guildChanged:()=>{trace+='G;';return guild;},guild:(_id,dest)=>{trace+='g;';dest.set([88,0]);},refreshCore:()=>{trace+='C;';},status:(kind,id,enabled)=>{trace+=`S:${kind}:${id}:${Number(enabled)};`;},image:(image)=>{trace+='I;';put(image,4,1);},participantType:()=>{trace+='T;';return 108;},create:(type,flags)=>{trace+=`O:${type}:${flags};`;return 7;},name:{translate:pattern=>{trace+='L;';return pattern;},weight:()=>{trace+='W;';return 7;}},createName:()=>{trace+='N;';return 8;},selectable:()=>{trace+='Q;';},scrollable:()=>{trace+='Z;';},reference:()=>{trace+='F;';},root:()=>{trace+='root;';return 9;},enter:(_object,self)=>{trace+=`E:${Number(self)};`;},intro:()=>{trace+='intro;';},noIntro:()=>{trace+='no;';return 0;},tell:()=>{trace+='tell;';},monitor:()=>{trace+='monitor;';}};
  try{constructNativeMetaParticipant(r,p,marker,subscriber,h);}catch(cause){error=cause.message;}
  assert.equal(`${name}\t${error}\t${marker.value}\t${trace}\t${Buffer.from(r).toString('hex')}\t${Buffer.from(raw).toString('hex')}`,rows[index]);
 }
});
