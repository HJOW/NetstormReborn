// 메타 전투 설명 창 인자의 현재 CS 주소와 문자열 고리 수명을 구분한다.
// 양수 문자열 토큰과 현재 CS 논리 주소를 구별하는 상위 비트다.
const META_DESCRIPTION_TAG=0x80000000;
// 현재 CS DWORD와 지정 오프셋을 한 번 계산해 주소 표식을 만든다.
export function encodeClientMetaDescriptionAddress(challenge,offset){const address=(challenge.current>>>0)+(offset>>>0);if(address>=META_DESCRIPTION_TAG)throw new RangeError('설명 인자의 CS 논리 주소 표식 범위 소진');return (address|META_DESCRIPTION_TAG)>>>0;}
// NULL과 고리 문자열은 CS를 읽지 않고, 주소 인자는 소비 시점 현재 CS 물리만 빌린다.
export function resolveClientMetaDescriptionText(challenge,strings,parameter){parameter>>>=0;if(!parameter)return null;if(!(parameter&META_DESCRIPTION_TAG))return strings.resolve(parameter);const bytes=challenge.bytes(),address=parameter&0x7fffffff,offset=(address-(challenge.current>>>0))>>>0;if(offset>=bytes.length)throw new RangeError('설명 창의 현재 CS 논리 문자열 물리 범위');let end=offset;/* 현재 할당의 첫 NUL까지만 읽는다. */while(end<bytes.length&&bytes[end])end++;if(end===bytes.length)throw new RangeError('설명 창의 현재 CS 문자열 NUL 누락');return Array.from(bytes.subarray(offset,end),byte=>String.fromCharCode(byte)).join('');}
