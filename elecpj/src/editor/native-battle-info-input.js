// 현재 전투 옵션 물리와 기본 설정 장치를 같은 입력 부모에 연결한다.
import {battleOptionGameType,cycleBattleOption,setBattleOptionChoice,addBattleExcludedType,removeBattleExcludedType} from './native-battle-option-mutation.js';
import {prepareMetaBattleSettings} from './native-battle-settings.js';

// 선택된 분기의 실제 장치만 요구한다.
function call(h, name, ...args) { if (typeof h?.[name] !== 'function') throw new Error('BattleInfo 입력의 실제 장치 미연결'); return h[name](...args); }
// 현재 노드 설정값 1~21을 각각 읽어 같은 옵션에 쓴다.
export function applyMetaBattleDefaults(node, options) { for (let index = 1; index < 22; index += 1) { // 각 쓰기 직전에 현재 설정값을 읽는다.
 const row = node.settings[index]; if (!row) throw new RangeError('BattleInfo 설정 범위'); setBattleOptionChoice(options, index, row[0] | 0);
} }
// Push 효과 뒤 현재 좌표를 읽어 같은 노드를 다시 부착한다.
function reattach(token, node, h) { call(h,'push',token); call(h,'attach',token,node.x,node.y,0,0); }
// 실제 전투 플래그 관문과 입력 분기, 변경 뒤 송신·재부착 순서를 유지한다.
export function handleNativeBattleInfo(token, node, event, first, second, h) {
 if (!node) throw new TypeError('BattleInfo 실제 노드 필요');
 for (const value of [token,event,first,second]) if (!Number.isInteger(value) || value < 0 || value > 0xffffffff) throw new RangeError('BattleInfo 입력 DWORD 범위'); // 네 인자는 원문 DWORD 범위다.
 if (!call(h,'metamap') || !node.battle) return 0;
 const battle = call(h,'battle',node.battle); if (!(battle instanceof Uint8Array) || !battle.length) throw new RangeError('BattleInfo 실제 전투 flag BYTE 부족'); if (!(battle[0] & 1)) return 0;
 if (battle.length < 0x59) throw new RangeError('BattleInfo 실제 전투 옵션 범위'); const options = battle.subarray(0x59), code = event & 0x03ffffff; let result = 0, changed = 0;
 if (code === call(h,'command',0x54278c)) {
  if (first === call(h,'serial',node.title)) {
   if ((second | 0) < 23) {
    if (!node.changed) return 0;
    if (node.mode === 2) { const index = (second - 1) | 0; cycleBattleOption(options,index,h.guySound); if (!index) { prepareMetaBattleSettings(node,battleOptionGameType(options)); applyMetaBattleDefaults(node,options); } changed = 1; }
    else if (second === 1) { cycleBattleOption(options,0,h.guySound); prepareMetaBattleSettings(node,battleOptionGameType(options)); applyMetaBattleDefaults(node,options); changed = 1; }
    else { const index = (second - 1) >>> 0, row = node.settings[index]; if (!row) throw new RangeError('BattleInfo 설정 범위'); setBattleOptionChoice(options,index | 0,row[0] | 0); changed = 1; }
   } else if ((second | 0) < 27 || (second | 0) > 48) {
    if (second === 24) call(h,'sortMenu',node);
    else if (second === 23) { if (!node.changed) return 0; call(h,'optionsMenu',node,options); }
    else if (second === 1000) { if (!node.changed) return 0; call(h,'excludeMenu',node,options); }
    else if ((second | 0) > 121) { if (!node.changed) return 0; call(h,'removeMenu',(second - 122) >>> 0); }
   } else { if (!node.changed) return 0; call(h,'optionMenu',node,options,(second - 27) | 0); }
  } result = 1;
 }
 if (code === call(h,'command',0x542b80)) { node.mode = second; reattach(token,node,h); }
 if (code === call(h,'command',0x542b7c)) { if (!node.changed) return result; const index = (second | 0) >> 16, value = ((index << 16) ^ second) | 0; setBattleOptionChoice(options,index,value); changed += 1; }
 if (code === call(h,'command',0x5429e0)) { if (!node.changed) return result; if (second) { addBattleExcludedType(options,second,h.guySound); changed += 1; result = 1; } }
 if (code === call(h,'command',0x5429e4)) { if (!node.changed) return result; if (second) { removeBattleExcludedType(options,second,h.guySound); changed += 1; result = 1; } }
 if (changed && node.changed) { call(h,'data',node.battle,options,0x57); reattach(token,node,h); }
 return result;
}
