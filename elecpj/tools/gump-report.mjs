// 실제 C++ netstorm_report의 Gump와 NSInfo 수명을 관측하고 다른 원문은 보존한다.

// 원문 DWORD는 부호 없는 십진수로만 허용하고 잘못된 행을 빈 값으로 바꾸지 않는다.
function dword(value){if(typeof value!=='string'||!/^\d+$/u.test(value))throw new Error('Gump 보고의 DWORD 형식 오류');const number=Number(value);if(!Number.isSafeInteger(number)||number>0xffffffff)throw new RangeError('Gump 보고의 DWORD 범위 오류');return number;}

// 같은 응답의 Renderer frame·Gump 카운터와 Uber/NSInfo 부모 관계를 읽는다.
export function parseCppGumpReport(text){
 if(typeof text!=='string')throw new TypeError('Gump 보고 원문이 필요합니다');const wanted=new Set(['raw_renderer_frame','RawButtons','raw_uber_children','raw_nsinfo','raw_nsinfo_owned']),rows=new Map();
 for(const line of text.split(/\r?\n/u)){ // 필요한 실제 행을 한 번씩만 받으며 다른 원문은 해석하지 않는다.
  const values=line.split('\t'),name=values[0];if(!wanted.has(name))continue;if(rows.has(name))throw new Error('Gump 보고 중복 행: '+name);rows.set(name,values);
 }
 // 필요한 보고 행이 모두 있는지 확인한다.
 for(const name of wanted)if(!rows.has(name))throw new Error('Gump 보고 행 누락: '+name);
 const renderer=rows.get('raw_renderer_frame'),buttons=rows.get('RawButtons'),uber=rows.get('raw_uber_children'),info=rows.get('raw_nsinfo'),owned=rows.get('raw_nsinfo_owned');
 if(renderer.length<2||buttons.length!==7||uber.length!==9||info.length!==8||owned.length!==2)throw new Error('Gump 보고 행 열 수 오류');
 const result={frame:dword(renderer[1]),count:dword(buttons[2]),serial:dword(buttons[3]),root:dword(uber[1]),knowledge:dword(uber[7]),chat:dword(uber[8]),nsRoot:dword(info[1]),nsOwned:dword(owned[1])};
 if(!result.root||!result.knowledge||!result.chat||result.knowledge!==result.nsRoot)throw new Error('Gump 보고의 실제 Uber/NSInfo 부모 불일치');return result;
}

// 현재 실제 JS Gump 상태만 조회한다. 동일 프레임·단계의 선택은 호출자가 증명한다.
export function observeJsGumpCounters(app){
 const state=app?._clientGump?.createState();if(!state||![state.count,state.serial].every(value=>Number.isInteger(value)&&value>=0&&value<=0xffffffff))throw new Error('실제 Client Gump 상태 미연결');
 return {count:state.count>>>0,serial:state.serial>>>0};
}

// 숫자 차이를 모두 반환하며 관측 시점이 같다고 가정하거나 값을 보정하지 않는다.
export function compareGumpCounters(expected,actual){
 // count와 serial의 형식을 확인하고 서로 다른 값만 모아 돌려준다.
 const differences=[];for(const field of ['count','serial']){if(![expected?.[field],actual?.[field]].every(value=>Number.isInteger(value)&&value>=0&&value<=0xffffffff))throw new TypeError('Gump 비교의 실제 수치 필요');if(expected[field]!==actual[field])differences.push({field,expected:expected[field],actual:actual[field]});}return differences;
}
