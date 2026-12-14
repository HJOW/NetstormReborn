# WB E2303 — 운반체 도착의 현재 권한

**완료.** CP1468 `db18ae19b`를 공유 웹·Electron에 반영하고 실제 원격 수입 자료(c2a)를 보존했다. 같은 입력 JS 재생 c2b는 미완료다.

## 원인·범위

[C++ 원인과 검사](exe/cpp-carrier-arrival-authority-1468-20261215.md)를 따라 공유 `raw-carrier-arrival.js`의 각 기존 권한 분기가 `sharedBoss`를 호출하도록 했다. 실제 Session은 같은 장기 Client 권한 getter를 연결한다. 공유 입력이 없으면 독립 원문 검사의 기존 bool을 사용한다. 서버 생성 규칙·SID 할당 조건·패킷·게임 비용은 변경하지 않는다.

다른 이동 상태(halt·priest·cleanup)의 기본 권한과 Gameplay 전역 전체는 이번 완료 범위가 아니다. 기존 d2b 비교에서 판정해야 한다.

## 검사

- 신규3검사는 수정 전0/3이다. 실제 Session의 현재 권한, 원본203입력의 반대 권한 사본/전체 raw, 선행 Player 조회 뒤 권한 반납/너겟 미생성을 검사한다.
- 수정 후 공유 관련 Node26·22 각 **27/27** 통과(`extracted/e2303-web-authority26.log`, `extracted/e2303-web-authority22.log`).
- 양쪽 lint/build 성공. 웹 번들6,143,451바이트. Electron 일반 제품의 변경 뒤 Node26 관련21/21·Node22 실제 송신 집중1/1, 웹 번들 일치/분리3/3도 통과했다.
- 경계 표지의 상태 모듈 소스 해시 한 곳을 갱신했고, 경계56파일·직접 throw28곳/15파일은 변동 없다.

C++ 도착 집중5/5·관련10/10·송신6/6과 실제 Session 권한0/1/0/1·제품/R 빌드가 성공했다. `RawCarrierArrival`·`RawCampaignSession` 두 대응 행의 base를 CP1468로 올리고 웹②·EL②로 판정했다.

공유 권한 수정 뒤 E2286의 실제9,161작업·여섯 관측 전체 Session/관측 전역 재생도 Node26 **1/1** 통과했다(123,945.4845ms, `extracted/e2303-e2286-replay26.log`). 이 결과를 새 수입 발생 자료로 합산하지 않는다.

## c2a 실제 수입 수집·보존

- `extracted/e2303-income-current-authority/`의 새 실제 C++ 세 창은 자기 신전·골렘·다리·이동만으로 소유자2 SP **1100→1300(+200)**·종료0/0/0·FATAL/할당 assertion0·시작 설정 불변3/3이다.
- host의 최초 할당은 frame7288·phase2·시각 위치1190610796에서 **1회**, 입력 `0103000041030000`이다. peer/remote는 각각0회로 정상 마감했다.
- 실제 host→peer 수입 통지는 양쪽 모두 `015a050041`이며 미작성 다섯째 바이트`41`이 입력8바이트와 같다.
- `pack-cpp-lan-socket-fixture.py --capture E2303 --crt-clock --state-allocation --sp-allocation --income-allocation --client-globals --game-aux --game-aux-arrays --game-aux-wire --game-aux-owners --session-event`로 같은 실행 **56파일·3,326,656바이트**를 `elecpj/tests/fixtures/cpp-lan-socket-input-e2303/`에 보존했다.
- 전체 해시·같은 프레임/시각·호출 수와 실제 송수신의 독립 판독을 포함한 Node26·22 관련 **각7/7**이 통과했다. 성공한 수입/할당을 재생 코드에서 직접 만들지 않았다.

따라서 **c2a 완료, c2b 미완료**다. 후속 Electron 전체 회귀 E2304는3,531/3,531로 마쳤으며 사용자 요청에 따라 그 시점에 중지했다([인계](elecpj-regression-stop-2304-20261215.md)). 재개 요청 뒤 E2305에서 E2303 입력 소비자의 right/pointer/esc·메뉴/생산/월드 입력 경계를 확장하고 실제 수입 할당 공급원을 연결해 같은 입력을 재생한다. 기존 E2286 재생 성공을 E2303 재생 성공으로 바꾸지 않는다.
