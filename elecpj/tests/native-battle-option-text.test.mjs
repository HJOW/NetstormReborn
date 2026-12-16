// 현재 옵션 BYTE와 선택별 번역 조건을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {maximumBattleOptionChoice,battleOptionChoiceText,battleOptionValueText,battleOptionNameText} from '../src/editor/native-battle-option-text.js';

test('22개 표의 선택 상한과 현재 BYTE 및 번역 분기를 보존한다',()=>{
 const maxima=[4,2,2,1,3,1,3,3,1,3,1,1,1,1,2,5,3,3,2,4,5,3];
 for(let i=0;i<maxima.length;i+=1)assert.equal(maximumBattleOptionChoice(i),maxima[i]); // 원문 각 행의 마지막 선택을 비교한다.
 const options=new Uint8Array(22);options[2]=1;assert.equal(battleOptionValueText(options,2,text=>'번역:'+text),'번역:Medium');assert.equal(battleOptionChoiceText(1,2), '6');assert.equal(battleOptionNameText(1,text=>'번역:'+text),'번역:Bridge Slots');
 assert.throws(()=>battleOptionValueText(new Uint8Array(1),2),/BYTE 물리/u);assert.throws(()=>battleOptionChoiceText(2,3),/선택 표/u);assert.throws(()=>battleOptionChoiceText(2,0),/번역기/u);assert.throws(()=>maximumBattleOptionChoice(22),/표 범위/u);
});
