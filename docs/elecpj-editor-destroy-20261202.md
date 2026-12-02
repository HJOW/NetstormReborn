# 편집 Hard 다리 삭제와 저장본 재열기 — WB04-E1601

편집 다리의 Destroy는 새 실행 코드를 추가하지 않아도 기존 공통 부모가 처리했다. cpppj `ScenarioObjectInput.cpp`(e5e2f43303b9bac75834082de338230ff3def0e3)의 DestroyPiece0x03000015→사건 y의 SID WORD→실제 가상6c와 `o/RawObjectCommand.cpp`(2cdcf81ee90d4b7b9ff3eaad959d43afafc696f9)의 가상10/flags0 삭제가 현재 World까지 연결돼 있다. Editor의 현재 모드도 기존 Bridge 가상 삭제기에 연결돼 Hard의 일반 모드 보호를 잘못 적용하지 않는다.

새 집중1/1(13.085초, `elecpj/out/e1601-destroy-first.log`)은 실제 TEST01의 자기 다리를 같은 입력으로 Hard로 바꾸고, 실제 객체 메뉴에서 원본 Destroy 명령/보관 SID/활성 상태를 확인했다. 뗌은 삭제하지 않고 누름은 실제 dead 비트를 세우며 활성 다리가 정확히1개 줄었다. 같은 World/loaded·State4·원래 Fort 파일을 보존했다. Node22 집중1/1(27.666초, `elecpj/out/e1601-node22-destroy.log`)도 통과했다.

실제 Electron 창 최종 `elecpj/out/e1601-live-final/report.json`에서 마우스로 다리SID16336 우클릭→Hard→일반 선택→우클릭 Destroy를 골랐다. 40자연프레임 뒤 활성 다리는897→896, 대상은state3(free/dead), 선택0·활성 메뉴 참조0·State4/next0이며 같은 World/loaded와 TEST01 파일을 유지했다. 삭제 전후 PNG에서 원래 다리의 제거도 육안 확인했다.

이어서 실제 Edit ▸ Save as로 DeletedBridgeCopy를 저장하고 Game ▸ Main Menu/No→실제 Edit 목록의 저장본을 다시 열었다. 새 World의40프레임 진행 뒤에도 활성 다리896개를 확인했다(최종 프레임593). 저장은 시험 전용 UserData/작업본에만 수행했다. 원래 TEST01은 바꾸지 않았다. 페이지/console 오류0·요청368개/외부HTTP0·Node API undefined이며 HJOW-Athlon의 AGENTS 창 실행 예외를 적용했다. 원본 실행 파일은 실행하지 않았다.

Electron 전체337/337(178.475초, `elecpj/out/e1601-electron-tests.log`)·최종 lint를 통과했다. 모든 확정 검사 fail/cancel/skip0이다. 이번 단위는 기존 연결 검증과 시험 도구만 추가했으므로 운영 소스/웹 번들은 바꾸지 않았고 E1600 빌드(Electron 번들6,103,106바이트)를 그대로 사용했다. 다음 정기 웹 전체는E1604 Node26·E1608 Node26→Node22다. cpppj 교차 열기·다른 TYPE의 편집 명령·섬/배치는 계속 후속이다.
