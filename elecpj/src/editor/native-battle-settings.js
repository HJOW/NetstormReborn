// 실제 BattleInfo 노드의 원문 오프셋을 현재 설정 쌍에 쓴다.
function setting(node, offset, value) { const relative = offset - 0xb4, row = node.settings[Math.floor(relative / 8)]; if (!row || (relative % 8 !== 0 && relative % 8 !== 4)) throw new RangeError('BattleInfo 설정 물리 범위'); row[(relative % 8) / 4] = value; }
// 지정된 오프셋·값 쌍을 원문 순서로 적용한다.
function apply(node, pairs) { for (const [offset, value] of pairs) setting(node, offset, value); } // 각 설정은 다른 쌍을 초기화하지 않는다.
// 게임 종류의 기본값과 활성 플래그를 원문의 분기·공통 순서로 작성한다.
export function prepareMetaBattleSettings(node, gameType) {
 if (!node?.settings) throw new TypeError('BattleInfo 실제 노드 필요');
 switch (gameType) {
 case 1: apply(node, [[0xd4,2],[0xe4,1],[0x138,0],[0x144,1]]); break;
 case 2: apply(node, [[0xd4,3],[0xe0,1],[0xe4,2],[0x100,1],[0x128,1],[0x138,1],[0x140,1],[0x144,2],[0x148,1]]); break;
 case 3: apply(node, [[0xd4,3],[0xe0,0],[0xe4,2],[0x100,0],[0x128,0],[0x138,0],[0x140,0],[0x144,0],[0x148,0],[0x154,2],[0x158,1],[0x15c,1],[0x160,2]]); break;
 case 4: apply(node, [[0xd4,3],[0xe0,1],[0xe4,2],[0x100,1],[0x128,1],[0x138,1],[0x140,1],[0x144,2],[0x148,1],[0x150,1],[0x154,0],[0x158,1],[0x15c,0],[0x160,1]]); break;
 default: apply(node, [[0xd4,3],[0xe4,2],[0x138,1],[0x144,2]]); break;
 }
 if (gameType !== 2 && gameType !== 3 && gameType !== 4) apply(node, [[0xe0,0],[0x100,0],[0x128,0],[0x140,0],[0x148,0]]);
 if (gameType !== 3 && gameType !== 4) apply(node, [[0x154,0],[0x158,0],[0x15c,0],[0x160,0]]);
 if (gameType !== 4) setting(node, 0x150, 0);
 apply(node, [[0xbc,2],[0xc4,2],[0x12c,2],[0x134,2],[0x14c,2],[0xc0,1],[0xc8,1],[0xcc,0],[0xd0,0],[0xd8,1],[0xdc,0],[0xe8,1],[0xec,1],[0xf0,1],[0xf4,1],[0xf8,1],[0xfc,0],[0x104,0],[0x108,0],[0x10c,1],[0x110,1],[0x114,0],[0x118,1],[0x11c,1],[0x120,1],[0x124,1],[0x130,1],[0x13c,1]]);
}
