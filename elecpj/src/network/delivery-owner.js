// 비동기 패킷 배송에서도 소유자 검사는 동기 경계로 유지한다.
// 실제 소유자 검사 자체의 Promise를 성공으로 간주하지 않고 어떤 물리 접근보다 먼저 거부한다.
export function assertDeliveryOwner(check) {
    if(typeof check!=='function')throw new TypeError('패킷 배송의 동기 소유자 검사 필요');
    const value=check();
    if(value&&typeof value.then==='function') { void Promise.resolve(value).catch(()=>{});throw new TypeError('패킷 배송 소유자 검사는 동기여야 함'); }
}
