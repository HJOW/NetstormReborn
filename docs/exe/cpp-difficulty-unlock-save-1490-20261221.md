# 캠페인 난이도 해금 저장 연결 1490

공식 자료의 `TheWarBegins`·`MasterOfWhirligigs`·`SaveTheIsland`·`FinalConfrontation`을 제품 `MissionScript`로 읽어 네 미션 모두 `Failed`와 `BadTeamDead` 섹션이 있음을 확인했다. 실제 `RawMissionOutcome`이 결과 섹션을 요청하고 창이 생성된 뒤에만 해금 판정을 호출한다. 실패는 앞 세 미션의 쉬움·보통에서 아주 쉬움을, 성공은 마지막 미션의 보통·어려움에서 아주 어려움을 해금한다. 중단·다른 섹션·창 미생성은 해금하지 않는다.

미션 생성 시 옵션 난이도를 별도로 고정해 결과 시점의 설정 변경으로 플레이 당시 난이도가 바뀌지 않게 했다. 데모·편집 Test Battle·스커미시·LAN·명시 작업본은 공식 캠페인에서 제외한다. 새 해금만 `difficultyVeryEasyUnlocked=1` 또는 `difficultyVeryHardUnlocked=1`로 기존 Config에 누적하며 기존 Client 프레임의 `options.cfg` 저장을 사용한다. 설정 객체의 실제 직렬화·새 Config 재읽기로 기존 `difficulty=2`와 두 해금 키를 함께 확인했다. 설정 초기화와 메뉴 선택 목록은 후속이다.

Release `NetstormCpp`·`NetstormRoot`·집중 검사 대상 빌드 종료 0. 미션·설정·난이도 검사 24/24, 최종 엔딩 관련 검사 6/6이 통과했다. 엔딩 검사 최초 필터 `FinalCampaignEnding`은 등록 이름과 일치하지 않아 0개 선택으로 실패했으며 `FinalEnding_`로 교정해 실행했다. 공식 미션 자료 검사는 읽기 전용이며 이번 단위에서 실제 게임 창이나 자연 승패는 실행하지 않았다. 실제 저장/재시작·UI·Reset All과 사용자가 확인하는 최종 미션 자연 완주는 아직 확인하지 않았다.

디컴파일 호스트 HJOW-Athlon, 원문 변경 없음. Release EXE SHA-256 `8b2579230fffd918161c42412c3cbde94d4d3ca53b7453926df4355fd2190ca0`, R.exe `6be3297ede50d4c757464085e6a7bf9240f19a532dac448fd473b9fc4993dd83`.
