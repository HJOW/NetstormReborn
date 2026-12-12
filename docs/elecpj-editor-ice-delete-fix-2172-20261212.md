# 아이스 타워의 편집 섬 정리 수정 (NB33, E2172)

E2169에서 편집기의 기존 완성 아이스 타워를 Destroy하면 flags 0으로 타워만 없어지고 `NoIsland` 표면이 남았다. Electron 전용 입력 경계는 편집 모드에서 현재 완성 아이스의 실제 Blocker 가상 표·완성 상태와 아래 `NoIsland`를 확인할 때만 기존 World 삭제에 `0x08000000` 섬 정리 플래그를 전달한다. Guide/Gump 입력 우선순위와 키 뗌을 유지하고, 일반 게임·다른 TYPE/가상 표/상태/표면은 기존 공통 객체 명령으로 전달한다. 공유 웹 코드는 변경하지 않았다.

격리된 실제 Electron에서 기존 `mewsie3`와 `TEST02`의 타워를 우클릭해 Destroy했다. 각 경우 실제 타워 삭제 호출에 플래그가 전달되고 `NoIsland` 아홉 조각과 섬 중심·종유석의 기존 정리 경로가 실행됐으며 타워 아래 표면은 없어졌다. Save as로 별도 사용자 맵을 저장하고 메뉴로 돌아가 다시 연 뒤에도 같은 위치에 타워와 `NoIsland`가 없었다. `TEST02`의 선택하지 않은 다른 타워 `(105,179)`는 삭제 후와 재열기 후 모두 남았다(`extracted/e2172-ice-save-reopen2`, `e2172-test02-build-final`). 각 원본 fort SHA-256은 실행 전후 같았다.

기존 `KQ2`의 일반 지형 TYPE97 위 타워도 실제 Destroy했으며 flags 0의 기존 명령을 사용하고 지형 TYPE97은 남았다(`extracted/e2172-kq2-ordinary`). 세 실제 창 모두 유닛·다리를 새로 배치하지 않았다. 첫 저장 검사는 앱 언어가 한국어인데 도구가 영어 메뉴명을 고정해 실패했고(`e2172-ice-save-reopen`), 격리 설정에 영어를 명시한 뒤 재실행해 통과했다.

Node26·22의 입력 조건 검사 각 3/3과 기존 편집 객체 삭제 검사 각 1/1, 웹의 기존 아이스·공통 명령 검사 4/4가 통과했다. Electron lint·대응표·웹 경계·renderer/host 빌드도 통과했다. 실제 저장·재열기 검사는 위 두 맵과 각 한 타워에 대한 결과다. 재현은 `NETSTORM_EXPECT_ICE_CLEANUP=1`과 `NETSTORM_ICE_SAVE_REOPEN=1`을 지정한 뒤 `node elecpj/tools/smoke-editor-existing-ice.mjs <새 결과 폴더> TEST02 --delete`다.
