# 사용자 제작 캠페인 파일 IPC (E2156)

E2154의 `userCampaigns`를 기존 편집 목록의 동기 IPC에 고정 연산으로 연결했다. preload는 언어만 받는 `editorCatalog.userCampaigns(language)`를 제공한다. 메인은 최상위 신뢰 창·정확한 인수 수·두 필드와 지원 언어를 장치 생성 전에 확인하며 경로와 임의 연산은 받지 않는다. 기존 목록 요청의 검증과 파일 경계는 그대로다.

실제 게임 메뉴 데이터의 `userSpec`은 영어 `\D\guide*.english`, 한국어 `\D\guide*.korean`으로 확인해 E2154의 고정 패턴과 대조했다. 실제 Electron의 격리 창에서 preload를 통해 영어 67파일의 바이트 사본을 받았고 잘못된 경로형 언어는 거부됐다. renderer의 `process`·`require`는 노출되지 않았으며 페이지/콘솔 오류와 외부 HTTP 요청은 없었다(`extracted/e2156-campaign-ipc/report.json`). 사용자 자료는 격리 폴더에 두었다.

Node26·22 관련 검사 각 11/11, Electron lint·경계 검사·renderer/host 빌드가 통과했다. IPC는 아직 게임 메뉴에서 호출하지 않는다. `offical6` 행·`%` 링크 삽입과 목록/재진입 실창, 언어 파일 부재 시 영어 대체 정책의 결선은 남는다. 따라서 NB08은 미완료다.
