// 원본 전투 옵션 22개와 각 선택값·번역 여부를 현재 문자열 장치에 제공한다.
// 각 행은 이름·선택값·선택값 번역 여부이며 원문 순서를 유지한다.
const definitions=[
 ['Game Type',['Netstorm Standard','Netstorm Classic','Netstorm Flexible','Netstorm Geyserless','Player Customizable'],false],
 ['Bridge Slots',['2','4','6'],false],['Unit Rate',['Slow','Medium','Fast'],true],['Knowledge',['Individual','Shared'],true],
 ['Generator Range',['Short','Normal','Long','Very Long'],true],['Map Mode',['Archipelago','Single Island'],false],
 ['Map Size',['Small','Medium','Large','Extra Large'],false],['Map Density',['Low','Medium','High','Extreme'],false],['Spells',['No','Yes'],false],
 ['Island Dynamics',['Off','Low','Medium','High'],false],['Living World',['Off','On'],false],['Alliances',['No','Yes'],false],
 ['Alliances Breakable ',['No','Yes'],true],['Allow Sending Money',['No','Yes'],false],['Starting Cash',['5000','6500','7000'],false],
 ['Kill Reward',['0%','25%','50%','75%','100%','150%'],true],['Money per Geyser',['1000','2000','3000','5000'],false],
 ['Geyser Amount',['Low','Medium','High','Extreme'],false],['Geysers Placement',['None','Random','Even'],false],
 ['Geysers Respawns',['None','30 Sec','1 Min','2 Min','5 Min'],false],['Resource Injections',['None','30 Sec','1 Min','2 Min','5 Min','10 Min'],false],
 ['Injection Value',['500 SP','1000 SP','2500 SP','5000 SP'],false],
];
// 선택된 실제 표 항목의 범위를 확인한다.
function definition(index){if(!Number.isInteger(index)||index<0||index>=definitions.length)throw new RangeError('전투 옵션 선택 표 범위');return definitions[index];}
// 선택한 번역 분기에서만 현재 번역기를 요구한다.
function translated(translate,text){if(typeof translate!=='function')throw new Error('전투 옵션 현재 번역기 미연결');return translate(text);}
// 현재 행의 마지막 유효 선택 인덱스를 반환한다.
export function maximumBattleOptionChoice(index){return definition(index>>>0)[1].length-1;}
// 지정한 선택 문자열과 그 행의 번역 조건을 그대로 따른다.
export function battleOptionChoiceText(index,selected,translate){const [,values,needsTranslation]=definition(index>>>0);if(!Number.isInteger(selected)||selected<0||selected>=values.length)throw new RangeError('전투 옵션 실제 선택 표 범위');return needsTranslation?translated(translate,values[selected]):values[selected];}
// 현재 옵션 BYTE를 먼저 읽은 뒤 선택 문자열을 조회한다.
export function battleOptionValueText(options,index,translate){index>>>=0;if(!(options instanceof Uint8Array)||index>=options.length)throw new RangeError('전투 옵션 현재 BYTE 물리 범위');return battleOptionChoiceText(index,options[index],translate);}
// 옵션 이름은 선택값 번역 여부와 독립적으로 현재 언어를 사용한다.
export function battleOptionNameText(index,translate){return translated(translate,definition(index>>>0)[0]);}
