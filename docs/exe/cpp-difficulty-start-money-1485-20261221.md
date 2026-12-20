# 적 AI 시작 자금 1485

미션 시작의 `RawCampaignMissionStartBindings::CreateAi`가 원본 설정을 준비한 뒤 현재 로컬 플레이어와 AI 설정의 동맹 정보를 함께 검사한다. 적인 경우에만 선택 난이도를 조회해 어려움은 400, 아주 어려움은 1000을 `ai%sStartMoney`에 더한다. signed DWORD 상한은 포화한다. 데모·편집·아군은 보통으로 처리하고, 테스트 전용 `--test-enemy-start-sp` 명시값은 가산보다 우선한다. 이 값은 원본 `RawAiBrainConstructor`가 실제 AI 지갑 `+0x2d8`에 옮긴다. 일반 `MakeAi`나 LAN 재참가 경로에 가산하지 않는다.

테스트 전용 실행 인자의 다섯 난이도 이름과 로그도 지원한다. 기존 값 1·2·3은 유지하고 새 양끝 값은 4·5다. UI의 숨김과 해금은 아직 구현하지 않았다.

Release `NetstormCpp`, `NetstormRoot`, `netstorm_campaign_test_play_tests` 빌드가 성공했다. 창 없는 집중 검사 19/19에서 실제 `GuardMyBack` 미션 시작의 동맹·적 지갑, 두 가산액, 명시 자금 우선순위와 정수 상한을 확인했다. GUI·장시간 진행·스커미시 실화면은 실행하지 않았다. 간헐천 자원량·양끝 선택/해금·저장 및 초기화는 후속이다. 디컴파일 호스트 HJOW-Athlon이며 원문 변경은 없다.
