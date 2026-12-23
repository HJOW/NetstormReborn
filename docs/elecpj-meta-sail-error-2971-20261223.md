# E2971 메타 항해 거절 안내 실제 두 창 확인 (EL-9-27, 2026-12-23)

## 결론

EL-9-27(메타 항해/오류)을 **완료**했다. 항해 목적지·`ChalSailPos` 단추는 E2775에서 확인했고, 남았던 서버 거절 안내(25h, `NativeMetaSailError`)를 실제 두 elecpj 창에서 재현했다.

## 재현

`elecpj/tools/smoke-meta-kick.mjs`(E2784 추방 시험)에 재참가 단계를 더했다. 방장이 Peer를 추방(Kickoff → Yes)하면 서버는 그 전투의 금지 목록(+0x10c)에 Peer subscriber를 넣는다(`challenge-ready.js`). 이어서 Peer가 같은 링의 같은 좌석을 다시 누르면 서버의 항해 검사(`challenge-move.js`)가 금지 목록과 일치해 **25h 상태 1**을 보내고, Peer 화면에 자기 섬 위치로 **"You have been kicked off!"** 객체 안내가 뜬다(`native-meta-sail-error.js`). 두 창의 참가자 목록은 계속 `Host(7/2), Peer(0/0)`이다.

- 결과: `extracted/meta-kick-2971c/report.json` — 오류 0, 두 앱 종료 0, 안내 호출 1회 `[SID 16, (315, 76), "You have been kicked off!"]`, 화면 `Peer-rejoin-700.png`(안내 표시)·`Peer-rejoin-1500.png`. 처음 회차(`meta-kick-2971`)는 5초 뒤에만 찍어 안내가 사라진 뒤였다. `meta-kick-2971b`는 도구 줄 편집 실수(관측 호출이 주석에 묻힘)로 실패했다.
- E2784에서 재현하지 못한 이유: 그 시험은 추방까지만 하고 재참가를 시도하지 않았다.

## 다른 상태

상태 2(잘못된 전투)·3(잘못된 좌석)·4(이미 시작)·5(TooManyPirates)·6(BattleVersionMismatch)·7(BattleFailedDiags)과 기록 없음·NULL·효과 중 변경 사례는 CPP 오라클 고정 자료(`elecpj/tests/fixtures/meta-sail-error-cpp-20261217.tsv`)와 `native-meta-sail-error.test.mjs`가 대조한다. 정상 클라이언트 입력으로 2·3은 만들 수 없고(서버가 받은 번호 범위 검사), 6은 등급 범위가 있는 전투, 4는 시작 직후 경합이 필요하다.

## 검사

elecpj lint(도구) 통과. 공유·제품 소스 변경 없음.
