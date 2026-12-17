// CPP 존 메뉴와 하강 확인의 현재 물리·호출 순서를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {inputNativeMetaZoneObject,dispatchNativeMetaZoneRequest} from '../src/network/native-meta-zone-input.js';
import {metaObjectInputCommandValue} from '../src/network/native-meta-object-input.js';
// 지정 폭만 낮은 바이트부터 쓴다.
function put(bytes,at,value,width=4){/* 지정된 바이트만 순서대로 기록한다. */for(let i=0;i<width;i++)bytes[at+i]=value>>>(8*i);}
// 각 메뉴·서식·도움말과 눌림 분기를 독립 비교한다.
test('메타 존 메뉴와 하강 확인은 CPP의 호출·현재 기록 순서를 따른다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-zone-input-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u),names=['normal','scale','range','help-recover','mutate','format','too-long','help-null'];
 /* 사례마다 새 존과 실제 입력 장치를 준비한다. */for(const [mode,name] of names.entries()){
 const zones=new Uint8Array(7344),object=new Uint8Array(50);put(zones,288,123);object[10]=161;put(object,0xc,mode===2?51:2,2);if(mode===1)put(object,8,2,2);let trace='',error='-',help=0,result=false;
 const h={begin:()=>{trace+='B;';},translate:source=>{trace+=`X${source.replaceAll('\n','|')};`;if(source==='Challenge Area (id %d)\n'){if(mode===5)return 'Area %04d!\n';if(mode===6)return '%300d';}return source;},title:value=>{trace+=`T${value.replaceAll('\n','|')};`;if(mode===4)put(zones,288,99);},command:address=>{trace+=`C${address};`;return metaObjectInputCommandValue(address)??0;},item:(text,command,parameter)=>{trace+=`I${text}:${command}:${parameter};`;},helpWord:()=>{trace+='H;';help++;return(mode===3&&help===1)||mode===7?null:'Help';},assertion:(expression,_file,line)=>{trace+=`A${line}:${expression};`;},reference:(id,point)=>{trace+=`R${id}:${point.x}:${point.y};`;}};
 try{result=inputNativeMetaZoneObject(7,object,{code:0x10000,x:7,y:8},zones,h);}catch(e){error=e instanceof RangeError?(mode===6?'length':'range'):e.message;}assert.equal([name,error,Number(result),trace||'-',zones[288]].join('\t'),rows[mode]);
 }
 /* 눌림·해제·다른 명령은 실제 확인 요청 여부를 구별한다. */for(const [index,[name,code,y]] of [['request',0x020000e8,-3],['release',0x820000e8,-3],['other',0x020000e9,2]].entries()){
 let trace='';const result=dispatchNativeMetaZoneRequest({code,y},text=>{trace+=`Q${text};`;});assert.equal([name,'-',Number(result),trace||'-','-'].join('\t'),rows[index+8]);
 }
});
// 배율 거절·해제는 선택하지 않은 실제 메뉴나 안내를 읽지 않는다.
test('메타 존 입력의 미선택 분기는 하위 장치를 호출하지 않는다',()=>{
 const object=new Uint8Array(50);object[8]=2;const forbidden=new Proxy({}, {get:()=>assert.fail('선택하지 않은 메뉴 장치')});assert.equal(inputNativeMetaZoneObject(1,object,{x:0,y:0},null,forbidden),false);assert.equal(dispatchNativeMetaZoneRequest({code:0x820000e8,y:1},()=>assert.fail('해제는 확인하지 않음')),true);
});
