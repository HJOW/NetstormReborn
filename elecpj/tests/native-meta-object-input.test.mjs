// CPP 메타 객체 메뉴와 좌석의 실제 호출 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {inputNativeMetaObject,metaObjectInputCommandValue} from '../src/network/native-meta-object-input.js';
// 지정한 폭만 낮은 바이트부터 기록한다.
function put(bytes,at,value,width=4){/* 주변 슬롯을 보존하고 지정 바이트만 쓴다. */for(let i=0;i<width;i++)bytes[at+i]=value>>>(8*i);}
// 각 좌석·메뉴·권한과 잘못된 나눗셈을 독립 비교한다.
test('메타 객체 입력은 CPP 메뉴·좌석·진단 순서를 따른다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-object-input-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u),cases=[['player',1,7,8],['scale',2,7,8],['occupied',3,0,0],['leave',4,0,0],['closed',5,0,0],['menu-no-master',6,7,8],['menu-help-recover',7,7,8],['menu-help-null',8,7,8],['divide',9,7,8],['menu-master',10,7,8],['menu-mutate',11,7,8],['seat-mutate',12,0,0],['overflow-divide',13,-2147483648,0],['long-title',14,7,8]];
 /* 원문 3×3의 모든 좌석을 행·열 순서로 구성한다. */for(let row=0;row<3;row++)for(let col=0;col<3;col++)cases.push([`seat${row*3+col}`,0,col*10,row*10]);cases.push(['negative',0,-21,-22],['beyond',0,99,99]);
 /* 사례마다 새 CS·객체와 현재 메뉴 장치를 사용한다. */for(const [index,[name,mode,x,y]] of cases.entries()){
 const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const own=cs.participant(1),battle=cs.battle(2),other=cs.participant(3),battle3=cs.battle(3),globals={challenge:cs,localOwner:1};put(other,0xa4,2);other[0x64]=4;put(battle3,0x18,0);put(battle3,0x1c,256);put(own,0xa4,mode===4?3:2);own[0x64]=mode===6?0:4;put(battle,0x18,mode===5?79:0);put(battle,0x1c,256);if(mode===3)put(battle,0x38+4*4,777);const object=new Uint8Array(50);object[10]=mode===1?108:109;put(object,0xc,2,2);if(mode===2)put(object,8,2,2);const event={code:(mode>=6&&mode<=8)||mode===10||mode===11||mode===14?0x20000:0x10000,x,y};let trace='',error='-',result=false,helpCalls=0;
 const h={playerMenu:(id,p)=>{trace+=`P${id}:${p.x}:${p.y};`;},begin:()=>{trace+='B;';},typeName:()=>{trace+='N;';return mode===14?'L'.repeat(255):'Battle';},title:text=>{trace+=`T${text.replaceAll('\n','|')};`;if(mode===11){object[10]=108;globals.localOwner=3;}},helpWord:()=>{trace+='H;';helpCalls++;return (mode===7&&helpCalls===1)||mode===8?null:'Help';},command:address=>{trace+=`C${address};`;return metaObjectInputCommandValue(address)??0;},item:(text,command,argument)=>{trace+=`I${text}:${command}:${argument};`;},descriptionParameter:id=>{trace+=`D${id};`;return 1234;},translate:text=>{trace+=`X${text};`;return text;},reference:(id,p)=>{trace+=`R${id}:${p.x}:${p.y};`;},project:()=>{trace+='J;';if(mode===12)put(object,0xc,3,2);return{x:0,y:0};},frameZero:type=>{trace+=`F${type};`;return[mode===9?0:mode===13?-1:30,30,0,0];},query:text=>{trace+=`Q${text};`;},queue:(cmd,a,b)=>{trace+=`W${cmd}:${a}:${b};`;},assertion:(expression,_file,line)=>{trace+=`A${line}:${expression};`;}};
 try{result=inputNativeMetaObject(7,object,event,globals,h);}catch(e){error=e instanceof RangeError?(mode===14?'length':'divide'):e.message;}assert.equal([name,error,Number(result),trace||'-'].join('\t'),rows[index]);cs.dispose();
 }
});
// 거절 배율에서는 참가자와 어떤 메뉴 장치도 미리 읽지 않는다.
test('메타 객체 배율 거절은 선택하지 않은 장치에 접근하지 않는다',()=>{
 const object=new Uint8Array(50);object[8]=2;const forbidden=new Proxy({}, {get:()=>assert.fail('선택하지 않은 장치 조회')});assert.equal(inputNativeMetaObject(1,object,{code:0,x:0,y:0},forbidden,forbidden),false);assert.equal(metaObjectInputCommandValue(0),undefined);
});
