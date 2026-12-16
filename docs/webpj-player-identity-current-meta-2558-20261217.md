# E2558 Player 식별자의 현재 메타 기록 조회

`RawPlayerIdentity`는 선택적 `metaRecords` getter가 있으면 실제 메타 조회에 도달한 시점의 CS 참가자 기록을 빌리고 크기를 검사한다. getter가 없으면 기존 고정 배열을 그대로 사용한다. 로컬 식별자가 먼저 일치할 때는 CS를 읽지 않으며, CS 교체 뒤에는 새 기록을 조회한다. cpppj `RawPlayerIdentity::MetaRecords`와 같은 선택 시점이다.

Node 26.13.0·22.23.3 웹 관련 각 10/10(원본 Player 식별자·메뉴 관측 포함)·Electron 각 11/11, 양쪽 lint·빌드·대응표/경계·웹 분리/번들 일치 통과. 웹 번들 6,156,775바이트다. 실제 Electron 메타 Player 메뉴 장치와 CS 수명 결선은 EL-9-46에 남는다. 기준 소스는 E2557 `c1508cf00`이다.

정기 차수는 Electron 3/3·웹 Node26 4/4·Node22 1/8이다. 웹 Node26과 Electron 전체 회귀를 순차 실행한다.
