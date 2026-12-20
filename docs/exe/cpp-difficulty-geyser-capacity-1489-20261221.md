# 난이도별 간헐천 기본량 1489

미션의 67h 전투 옵션 수신에서 기본 간헐천 TYPE 비용 3000을 현재 난이도에 맞춰 설정한다. 아주 쉬움은 4000, 쉬움과 보통은 3000, 어려움과 아주 어려움은 2000이다. `RawAssetPostPop::Geyser`가 월드 생성 때 이 TYPE 비용을 실제 간헐천 잔량 WORD에 복사하므로 기존 것과 이후 생성되는 것에 같은 기본량이 적용된다. 기본값이 아닌 명시 옵션은 보존한다. 일반 LAN·편집·데모·Test Battle은 기존 옵션을 유지한다. 스커미시는 공통 간헐천에 메인 Options의 난이도를 쓰며 개별 AI의 난이도는 각 AI에 적용한다.

실제 Client의 장기 패킷 수신과 독립 Session 로그인 경로를 각각 연결했다. Release `NetstormCpp`·`NetstormRoot`·`netstorm_ai_difficulty_tests`·`netstorm_world_generation_tests` 빌드 종료 0, 순수 난이도 검사 10/10과 실제 미션 로그인 검사 1/1이 통과했다. 로그인 검사는 다섯 단계·데모 제외에서 생성된 실제 간헐천 잔량을 확인했다.

HJOW-Athlon에서 격리된 `NETSTORM_USER_DATA`와 고정 25ms 프레임으로 실제 제품 창을 실행했다. 캠페인 1-1 다섯 단계는 각각 간헐천 14개가 3000·3000·2000·4000·2000이었고 모두 종료 0이다. 스커미시의 어려움과 아주 쉬움은 각각 27개가 2000과 4000이었고 모두 종료 0이다. 1-1은 프레임 80~600, 스커미시는 800~1200에서 미션 진행·정지 해제를 확인했다. 게임 시간 경과와 관측만 수행했으며 공격·포획·희생·승리는 검사하지 않았다. 두 실행 묶음 모두 AGENTS.md·originals·originalCD·기존 fixture 해시가 불변이다. 관측 자료는 `extracted/cpp-difficulty-geyser-1489/`·`extracted/cpp-difficulty-skirmish-1489/`에 있다. LAN 실제 접속, 해금 UI와 장시간 채굴은 이 단위에서 검사하지 않았다.

EXE SHA-256은 `5ebe2eb58264f2fc2b0201a6ea3cc0480f4aac3679553d3191ed9f051e31e309`, R.exe는 `ee203af76704d4402a556903bbe58c5811840508d7000f579b7123afde677a47`이다. 마지막 디컴파일 호스트는 HJOW-Athlon이며 원문 변경은 없다.
