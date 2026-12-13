# E2240 — 같은 입력의 여섯 전체 Session 장면

E2238 실제 C++ 실행의 입력·벽시각/프레임·CRT·소켓 반환·초기 State 할당 입력을 각각 같은 역할의 실제 JS 앱에 공급했다. 기존 대조를 Remote788 완료/다음 Capture789까지 늘렸다. 전역4,568작업과 시작 접두615를 포함한14,319경계에서 시각 double 비트·게임/CRT 난수·Native 상태·입력 소비 위치를 검사한다. 마지막 완료 프레임은 Host2391·Peer1596·Remote788이다. 옛 E2233의 Peer929/8,433경계는 별도 입력으로 유지한다.

실제 MCP가 덤프를 읽은 입력 직전2에서 `app.sessionDump()`를 두 번 읽는다. 두 결과가 같고 읽기 전후 시각·난수·기록 소비 위치가 유지돼야 한다. 비교기는 무시 항목 없이 전체 행을 비교한다. 최종 상태나 시각·난수·ACK·슬롯을 덮어쓰지 않는다.

| 역할 | begin 프레임 | settled 프레임 | 수정 뒤 전체 행 차이 | 무시 |
| --- | --- | --- | --- | --- |
| Host | 1734 | 2240 | 각각0 | 0 |
| Peer | 989 | 1519 | 각각0 | 0 |
| Remote | 193 | 788 | 각각0 | 0 |

전체 Pool 해시, 할당/예약 슬롯의50BYTE, Process 목록/내용, 아홉 Player의180BYTE, hidden/alliance·분산 SP·Graph·TotalMade를 포함하는 기존 Session 판번호1 덤프 기준이다. 세 역할의 프레임 번호는 서로 다른 관측 시각이며 Client 사이 원문 전체가 같다는 뜻이 아니다. 덤프에 없는 모든 장기 전역·픽셀·다른 저장 Deck/공장 조합의 완료도 뜻하지 않는다.

## 생산 격자 부모 갱신

첫 대조에서 Host/Remote는0차이였고 Peer begin은6행, settled는313행이 달랐다. Peer의 두 TYPE3 GumpForm이 빠지고 이후 Client 슬롯 번호가2씩 밀렸다. 같은 앱의 UI·Session·network Player 기록은 같은 버퍼였다. Ready인 Peer983에서 기술 SID가0이고 다음984에서13이 된다. C++ `RawProductionControls::Idle`의43ef10 경로는 현재 부모가 바뀐 격자만 Push→Bind→재부착하지만 JS 생산 프레임은 내용물 갱신과 maintenance만 실행했다.

`ClientProductionPanel.synchronizeTechnologyParent`를 같은 생산 프레임의 내용물 갱신 뒤·maintenance 앞에 연결했다. 다리/텔레포트 순서와 실제 격자 부모 비교를 사용한다. 같은 부모의 Form은 보존하고, 부모0·모드 없음·challenge·편집 모드는 제외한다. 기존 Ready/Guide 설치 시점은 유지한다. 수정 뒤 두 Form과 후속 슬롯까지 여섯 덤프가 모두0차이다.

읽기 전용 탐색의 수정 전 비교는 `extracted/e2240-six-scenes-probe.log`, 수정 뒤 여섯 비교는 `extracted/e2240-six-scenes-fixed-probe.log`와 각 출력 폴더에 있다. 수정 뒤 탐색1/1은143,972.026ms다. 첫 긴 탐색의 종료 실패는 CRT 입력이 끝까지 소비됐는데 접두 검사에서 미소비가 있어야 한다고 요구한 검사 범위 오류였다. 새 긴 범위는 실제 offset별 소비 수와 `assertComplete()`로 검사하고 옛 접두는 미소비 보존 검사를 유지한다.

## 검증

늦은 기술 도착/반복 프레임 보존/부모 변경·편집/메타/모드 관문을 포함한 격자 검사6/6(579.9054ms)이 통과했다. 정식 Node26 이전/새 실행2/2(191,859.0126ms)이 통과했다. Node22도 두 실행2/2(202,960.9202ms)이 통과했다. 웹 생산 관련 Node26/22 각16/16(1,710.7068ms / 2,244.1706ms), Electron 일반 전투/공장/공유 경계 관련 각25/25(26,734.8004ms / 33,622.4626ms)이 통과했다. 양쪽 lint·웹1160행/기준선 뒤 변경·Electron228행과 경계56파일/직접 throw28곳도 통과했다. 경계 목록은 바뀐 `netstorm.js`의 정규화 해시만 갱신했다. 웹6,140,414BYTE와 Electron7,894,720BYTE 제품/host 빌드가 성공했다.

실제 개발 두 창 `extracted/e2240-lan-production-parent/report.json`은 소리/음악을 켜고 Host/Join·Start/Ready·5초 자연 대기·T 표시를 검사했다. Host 두 격자 Form15/16·Peer19/20이 각각 현재 기술 SID9에 연결됐다. T 시간은 Host3→8초/원점14219 유지, Peer1→6초/원점12534 유지였다. 각976BYTE 저장·종료0, 오류/consoleErrors/외부 접속0, 검사 포트56017~56019 반납을 확인했다. 이 검사는 AGENTS.md의 HJOW-Athlon 예외를 적용했고 `NETSTORM_USER_DATA`는 출력 아래 새 사용자 자료다. 실제 전투 공격·포획·희생·승리·편집 배치는 수행하지 않았다.

번들 신선도·웹 대응표·fixture 추적 관문도 Node26/22 각13/13(36,707.1113ms / 44,476.5260ms)이 통과했다.

정기 주기는 Electron2/3·웹 Node26 3/4·Node22 5/8이다. 다음1단위 뒤 Electron/웹 Node26,3단위 뒤 웹 Node22 전체를 수행한다. 다음 E2241은 Client 간 서버+4/+6/+36/+42·예측 영역/시계 차이 원인 판정(b9)과 덤프 밖 장기 전역·다른 시작 상태다.
