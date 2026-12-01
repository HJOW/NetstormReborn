// elecpj 렌더러 코드가 preload 의 호스트 API(window.netstormHost)를 얻는 단일 통로다.
// 사용: const host = electronHost(); if (host) await host.info(); — Electron 밖(일반 브라우저·Node 검사)에서는 null 을 돌려준다.
// webpj 공유 소스에 넘길 플랫폼 어댑터(EL-2)도 이 모듈을 거쳐 호스트 기능을 쓴다.
// (2026-12-01 WB04-E1506: elecpj 구조 신설 때 추가)

// 호스트 API 를 찾는다. view 는 시험에서 가짜 전역 객체를 넘길 때만 쓴다. kind 가 'electron' 인 객체만 인정한다. (2026-12-01 WB04-E1506)
export function electronHost(view = globalThis) {
    const host = view?.netstormHost;
    return host && host.kind === 'electron' ? host : null;
}
