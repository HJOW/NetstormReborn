# 공유 설치 snapshot 동기 범위 — WB04-E1557

전체 Session의 loaded를 임시로 켜지 않고 편집 checkpoint의 내부 Fort snapshot을 실행할 범위를 추가했다. CPP `RawCampaignSession.cpp`의 `SnapshotFortBody`·`SnapshotTemplateBody` 설치 중 예외와 `InstallExistingEditorCheckpoint` 호출 순서(`c7cc50ab025acaf574988e8ebceebfaff79435ed`)가 기준이다.

`RawCampaignWorldRuntime.ready`는 같은 Runtime의 World/Graph와 깊이0 정상 복귀 뒤에만 true다. 시작/실패만으로 켜지지 않는다. 공유 `withCampaignInstallationSnapshot(owner, body)`는 같은 Pool/준비된 Runtime·설치 부모·미완료 Session과 동기 범위를 확인하고 내부 snapshot 몸체에만 허가한다. 중첩/비동기 반환을 거부하며 정상·예외 모두 즉시 범위를 닫는다. 공개 `snapshotFort`/`snapshotBattle`의 loaded 관문은 그대로다.

Electron의 `snapshotSessionInstallingFort`는 World 단계의 실제 ready 뒤 이 범위를 빌려 같은 owner 본문을 호출한다. 편집 정책과 호출자는 Electron에 두고 공유 웹 코드에는 범용 동기 대여만 추가했다. 전체 checkpoint·Mission 읽기 장치/최종 설치·GUI는 후속이다.

## 검증

- 공유 결선 계약에서 같은 실제 Template/Money 등 writer를 실행하고 범위 밖·다른 Pool·미준비·전체 완료·중첩/Promise 반환·callback 예외를 검사했다. 이 최소 계약 장면을 게임 설치 성공으로 세지 않는다.
- 실제 Runtime 시험에서 정상/실패 ready를 확인했다. 실제 Electron 편집 World/Deck 뒤 snapshot이 실제 child 쓰기/Money4BYTE까지 진행했고 미연결 Mission 장치에서 중단됐다. 부분 쓰기를 보존하며 loaded=false·범위 밖/공개 저장 거부를 확인했다.
- Node26 집중16/16(5.649초, `elecpj/out/e1557-focused.log`), Electron 전체168/168(59.949초, 실패/취소/미실행0, `e1557-electron-tests.log`)·lint 통과. 양쪽 빌드 성공(`extracted/webpj-e1557-build.log`, `elecpj/out/e1557-build.log`). 웹 번들5,901,174BYTE, Electron 렌더러5,921,350BYTE다.
- 기존 ‘설치 중 Editor는 웹 범위 밖’ 주석을 현재 동기 대여 설명으로 바꾸어 경계 표지 파일은59→58이다. 직접 오류29곳/15파일과 이식 대응표 분류는 바뀌지 않았다. 기계 목록을 갱신했다.

E1552 Node22 전체와 E1556 Node26 전체는 이 최종 소스로 순차 실행 중이며 완료 결과는 현행 인계에 추가한다. 기존 오라클·fixture·보호 원본/CD는 변경하지 않았고 게임/GUI를 실행하지 않았다.
