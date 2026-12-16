// cpppj 독립 관측의 144입력과 현재 전투 옵션 장치의 전체87BYTE 및 효과 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {createHash} from 'node:crypto';
import {cycleBattleOption,setBattleOptionChoice,addBattleExcludedType,removeBattleExcludedType,battleTypeExcluded} from '../src/editor/native-battle-option-mutation.js';

// 각 관측 행을 별도 물리와 음향 장치로 재현한다.
test('전투 옵션은 독립 cpppj 144개 관측과 같다',()=>{
 const bytes=readFileSync(new URL('./fixtures/battle-option-cpp-20261216/observed.tsv',import.meta.url));
 assert.equal(createHash('sha256').update(bytes).digest('hex'),'f7d1ffc0253cac8d1eaf75448ff22f9ad73f0e06a7407a3ef1f34a29082c801f');
 const lines=bytes.toString('utf8').trimEnd().split(/\r?\n/u);assert.equal(lines.length,144);
 for(const line of lines){ // 각 원문 입력의 초기 상태와 선택한 효과를 다시 만든다.
  const [mode,indexText,valueText,expected,soundsText,hex]=line.split('\t'),index=Number(indexText),value=Number(valueText),options=new Uint8Array(87);let sounds=0,result='ok';
  if(mode==='cycle'||mode==='cycleThrow')options[index]=value;
  if(['addDup','addHigh','remove','removeMutate','removeThrow','contains'].includes(mode)){options[0x16]=3;options.set([4,5,6],0x17);}
  if(mode==='full'){options[0x16]=40;for(let i=0;i<40;i+=1)options[0x17+i]=i;} // 원문 상한까지 각각 다른 금지 TYPE을 넣는다.
  const sound=()=>{sounds+=1;if(['cycleThrow','addThrow','removeThrow'].includes(mode))throw new Error('sound failure');if(mode==='removeMutate')options[0x16]=9;};
  try{if(mode==='cycle'||mode==='cycleThrow')cycleBattleOption(options,index,sound);else if(mode==='set')setBattleOptionChoice(options,index,value);else if(mode==='contains')result+='='+battleTypeExcluded(options,value);else if(['remove','removeMutate','removeThrow'].includes(mode))result+='='+removeBattleExcludedType(options,value,sound);else result+='='+addBattleExcludedType(options,value,sound);}catch(error){result='error:'+error.message;}
  assert.equal(result,expected,line);assert.equal(sounds,Number(soundsText),line);assert.equal(Buffer.from(options).toString('hex'),hex,line);
 }
});
