# 멀티플레이 fort의 편집기 직접 열기 차단 (NB14, E2164)

E2163에서 목록에 없는 일반 멀티 fort를 직접 `ReadFort` 명령으로 열 수 있었다. 편집 요청은 이제 기존 파일을 편집 목록과 같은 `SoloMapCatalog`·Template/State 분류기로 먼저 확인한다. 새 파일과 편집 종류 2는 허용하고 종류 1은 `mayEditMissions`가 켜졌을 때만 허용하며, 종류 0 등 나머지는 편집 World 예약 전에 거부한다. 거부 시 현재 pending 이름·선택 모드·다음 State는 유지하고 기존 Warning 경로로 알린다. 파일 읽기·손상 오류는 신규 파일로 숨기지 않는다. 일반 멀티플레이의 Fort 선택 경로는 이 검사 대상이 아니다.

E1991 실제 LAN 생성 fort의 격리 사본은 수정 뒤에도 일반 Fort 목록에는 있고 편집 목록에는 없다. 실제 Electron에서 직접 `ReadFort`를 보내고 5초를 기다려도 World는 생기지 않았으며 현재 fort 이름도 바뀌지 않았다(`extracted/e2164-mp-editor-fixed`). 별도 실제 창에서 목록의 출하 TEST01과 새 `LiveEditorFresh`가 각각 정상 편집 World·자연 프레임에 도달했다(`extracted/e2164-normal-editor-retry`). 사용자 지시대로 유닛이나 다리는 배치하지 않았다.

첫 정상 지도 시험은 첫 Edit의 이관 진행창이 아직 목록이 되기 전에 도구가 행을 읽어 실패했다(`extracted/e2164-normal-editor`). 진행창 종료를 기다리도록 `smoke-editor-state.mjs`를 고쳐 위와 같이 다시 성공했다. Node26·22 관련 검사 각 11/11은 실제 멀티 fort, 신규·종류2·옵션별 종류1, 손상·읽기 실패, pending 보존과 기존 편집 흐름을 확인했다. Node26 실제 상태 전환 관련 26/26, Electron lint·대응표·경계·renderer/host 빌드도 통과했다. 목록의 종류 판정은 E2163의 실제 Electron LAN 생성 fort와 기존 C++ 목록 구현에 근거하며 임의 원본 데이터 전부의 분류 의미를 추측하지 않는다.
