// 실제 전투 옵션 물리와 원문 선택 표의 크기를 사용한다.
const maxima = [4,2,2,1,3,1,3,3,1,3,1,1,1,1,2,5,3,3,2,4,5,3];
// 선택된 BYTE만 읽어 물리 범위를 확인한다.
function read(options, at) { if (!(options instanceof Uint8Array) || at >= options.length) throw new RangeError('전투 옵션 BYTE 읽기 범위'); return options[at]; }
// 선택된 BYTE만 저장한다.
function write(options, at, value) { if (!(options instanceof Uint8Array) || at >= options.length) throw new RangeError('전투 옵션 BYTE 쓰기 범위'); options[at] = value; }
// 원문 선택 문자열 표의 마지막 인덱스를 반환한다.
function maximum(index) { const result = maxima[index >>> 0]; if (result === undefined) throw new RangeError('전투 옵션 선택 표 범위'); return result; }
// 해당 분기에 도달했을 때만 현재 소리 장치를 요구한다.
function sound(play) { if (typeof play !== 'function') throw new Error('전투 옵션 실제 소리 장치 미연결'); play(); }
// 현재 게임 종류 BYTE를 읽는다.
export function battleOptionGameType(options) { return read(options, 0); }
// BYTE 증가와 선택 상한 판정 후 소리 재생을 거쳐 저장한다.
export function cycleBattleOption(options, index, play) { const at = index >>> 0; let next = (read(options, at) + 1) & 255; if (next > maximum(index)) next = 0; sound(play); write(options, at, next); }
// 선택이 유효한 경우에만 현재 BYTE를 바꾼다.
export function setBattleOptionChoice(options, index, value) { if (value < 0) return; if (value <= maximum(index)) write(options, index >>> 0, value); }
// 최초 일치와 현재 개수를 확인해 제외 목록을 추가한다.
export function addBattleExcludedType(options, type, play) {
 const initial = read(options, 0x16); let index = 0;
 if (initial) do { if (read(options, index + 0x17) === type) return 1; index += 1; } while (index < read(options, 0x16)); // 반복 조건마다 현재 개수를 다시 읽는다.
 if (initial >= 40) return 0; write(options, index + 0x17, type); write(options, 0x16, read(options, 0x16) + 1); sound(play); return 1;
}
// 최초 일치 항목을 이동하고 소리 재생 뒤 현재 개수를 줄인다.
export function removeBattleExcludedType(options, type, play) {
 const initial = read(options, 0x16); let index = 0;
 if (initial) do { // 원문은 각 반복의 종료 조건에서 현재 개수를 다시 읽는다.
  if (read(options, index + 0x17) === type) { const count = initial - index - 1, destination = index + 0x17, source = index + 0x18;
   if (destination > options.length || count > options.length - destination || source > options.length || count > options.length - source) throw new RangeError('전투 옵션 제외 목록 이동 범위');
   options.copyWithin(destination, source, source + count); sound(play); write(options, 0x16, read(options, 0x16) - 1); return 1;
  } index += 1;
 } while (index < read(options, 0x16));
 return 0;
}
// 제외 목록 조회는 최초 개수를 기준으로 각 BYTE를 검사한다.
export function battleTypeExcluded(options, type) { const count = read(options, 0x16); for (let index = 0; index < count; index += 1) { // 원래 순서의 첫 일치에서 반환한다.
 if (read(options, index + 0x17) === type) return 1;
 } return 0; }
