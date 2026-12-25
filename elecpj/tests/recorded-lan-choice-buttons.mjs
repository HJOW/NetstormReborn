// 옛 cpppj 실행 기록을 재생하는 시험에서만 LAN 선택 창을 기록 당시의 돌 단추 모양으로 되돌린다.
// 기록(2026-12-14, CP1561 이전)의 LAN 선택은 돌 단추라 누를 때 벽시계를 두 번 읽는다. 제품은 cpppj 현행처럼 세로 메뉴다(2026-12-25 E3023).
// 사용법: 재생 시험 파일의 맨 위에서 import 한다. 제품 코드와 다른 시험은 바뀌지 않는다.
import {ClientLoginWindow} from '../src/network/client-login-window.js';

// 제품의 원래 표시 함수이며 `$Menu=` 행만 `$Button=`으로 바꿔 그대로 부른다.
const show=ClientLoginWindow.prototype.showHtml;
ClientLoginWindow.prototype.showHtml=function showRecordedButtons(value,...size) { return show.call(this,value.replaceAll('$Menu=','$Button='),...size); };
