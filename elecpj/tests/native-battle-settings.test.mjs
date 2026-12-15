// 전투 종류별 기본 설정과 미지정 값의 보존을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {HudBattleInfoNode} from '../../webpj/www/ui/hud-ns-info-create.js';
import {prepareMetaBattleSettings} from '../src/editor/native-battle-settings.js';

// 실제 설정 쌍의 원문 오프셋을 조회한다.
function at(node, offset) { const relative = offset - 0xb4; return node.settings[Math.floor(relative / 8)][(relative % 8) / 4]; }

test('종류별 분기와 공통 설정, 미지정 슬롯을 유지한다', () => {
 const expected = [[0,3,0,0,2],[1,2,0,0,1],[2,3,1,0,2],[3,3,0,2,0],[4,3,1,0,2],[99,3,0,0,2]];
 for (const [kind, d4, e0, v154, v144] of expected) { // 각 종류는 서로 독립된 같은 형태의 실제 노드로 검사한다.
  const node = new HudBattleInfoNode(); node.settings[0][0] = 77; prepareMetaBattleSettings(node, kind);
  assert.equal(at(node,0xb4),77); assert.equal(at(node,0xd4),d4); assert.equal(at(node,0xe0),e0); assert.equal(at(node,0x154),v154); assert.equal(at(node,0x144),v144); assert.equal(at(node,0xbc),2); assert.equal(at(node,0xc0),1);
 }
});


// 독립 빌드한 실제 C++ 함수의 모든 설정 쌍과 같은 입력을 비교한다.
test('cpppj 전투 종류별 22쌍 관측과 일치한다',async()=>{
 const {readFile} = await import('node:fs/promises');
 const lines = (await readFile(new URL('./fixtures/cpp-battle-settings-e2462.tsv',import.meta.url),'utf8')).trim().split(/\r?\n/u); assert.equal(lines.length,6);
 for (const line of lines) { // 서로 독립된 같은 초기 물리로 원본 관측을 재생한다.
  const [kind,...expected] = line.split('\t'); const node = new HudBattleInfoNode();
  for (const row of node.settings) { row[0]=77; row[1]=77; } // 원본 관측기의 초기값과 같다.
  prepareMetaBattleSettings(node,Number(kind)); assert.deepEqual(node.settings.map(row=>row.join(',')),expected);
 }
});
