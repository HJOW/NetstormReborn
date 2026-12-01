# cpppj 변경 33단위 판정 — WB04-E1511

검토 시점은 3c8e7c7c6927e04cdce3467eda17d47c2e827442다. 대표 .cpp만 읽지 않고 같은 단위의 .h·.inc를 모두 묶어 행별 이전 base부터 마지막 소스 변경까지 대조했다. 특히 MissionFortRequest 변경은 헤더에만 있으므로 헤더를 포함했다. 제품 코드·고정 오라클·전역 기준선225553df와 대상1,007단위는 바꾸지 않았다.

## 웹 판정과 Electron 후속

- 표시2행: CP1390 향상 전용 분기다. 웹 기본 출력은 E1503 결정을 유지한다. Electron 표시/업스케일링은 EL-5·EL-6에서 다룬다.
- 모드5행: WB가 E1471~1484에서 공통 계약의 기준 구현을 제공했다. 입력 전·프레임 후·종료/교체 사건과 관리 UI를 확인했다. Win32 UI와 보고 문자열의 UTF-8 전환은 웹 JS 문자열 규칙을 바꾸지 않는다. LAN 모드 스냅샷은 EL-9f, 파일/종료는 EL-3에 남는다.
- LAN10행: TCP 입장·복구·메타·비미션 참가자·실행 장부다. 웹 단독/합성 스커미시는 missionPost 경로를 쓰며 내부 미션 전송은 바뀌지 않았다. 연결 취소의 DiscardConnectPacket은 Native1 이전 입장 경로, 지연 큐 변경은 TCP 경로다. 웹①과 별개로 Electron② EL-9f는 미구현이다.
- 다리 관측3행: 지정 SID 기록만 늘고 감소·Crack·Pop·압축/송신·게임 RNG 규칙은 같다.
- 제외13행: 웹 제외 판정을 명시 기록했다. GpuPresenter는 EL-6, ScreenResolutions는 EL-5, UberEditor는 EL-8/9f, 나머지 LAN은 EL-9f에 남긴다.

## 행별 기준

| 단위 | 이전 base(빈 값은 전역 기준선) | 대조한 마지막 base | Electron 후속 |
| --- | --- | --- | --- |
| CampaignClientServices.cpp | 205fa2c07 | 452b8a9d | ② EL-9f 반영 대상(미구현 유지) |
| CampaignTransportServices.cpp | a76499e3 | eabbe0df | ② EL-9f 반영 대상(미구현 유지) |
| ClientCampaignTransport.cpp | 8defb347 | 95809023 | ② EL-9f 반영 대상(미구현 유지) |
| ClientConnectionGlobals.cpp | ec0b6e97 | 95809023 | ② EL-9f 반영 대상(미구현 유지) |
| ClientMain.cpp | bcc0afed | 452b8a9d | 공통 모드는 공유, 파일 형식/종료는 EL-3, LAN은 ② EL-9f |
| ClientTitleBitmaps.cpp | 225553df | 8e24aa52 | ③ EL-5/EL-6 표시 경계에서 참고 |
| CompositeMissionTransport.cpp | 5756ffd5 | eabbe0df | ② EL-9f 반영 대상(미구현 유지) |
| GpuPresenter.cpp | — | 8e24aa52 | ③ EL-6 |
| LanBattleLobby.cpp | — | 95809023 | ② EL-9f 반영 대상 |
| LocalTcpTransport.cpp | 5756ffd5 | 95809023 | ② EL-9f 반영 대상 |
| MetaConnectionRuntime.cpp | — | 95809023 | ② EL-9f 반영 대상 |
| MissionFortRequest.cpp | a76499e3 | 452b8a9d | ② EL-9f 반영 대상(미구현 유지) |
| ProductPresentation.cpp | bcc0afed | 9f11e3f5 | 공통 모드는 공유, 파일 형식/종료는 EL-3, LAN은 ② EL-9f |
| RawCampaignSession.cpp | aed29e3d1 | c7cc50ab | ② EL-9f 반영 대상(미구현 유지) |
| RawGameMenus.cpp | 8e24aa52 | 9f11e3f5 | 공통 모드는 공유, 파일 형식/종료는 EL-3, LAN은 ② EL-9f |
| RawMenuControls.cpp | b4b434534 | c7cc50ab | 공통 모드는 공유, 파일 형식/종료는 EL-3, LAN은 ② EL-9f |
| SavedStateFileRead.cpp | — | 452b8a9d | ② EL-9f 반영 대상 |
| SavedStateFiles.cpp | — | 452b8a9d | ② EL-9f 반영 대상 |
| SavedStateFileWrite.cpp | — | c530861c | ② EL-9f 반영 대상 |
| Screen.cpp | 1f00a25a | 8e24aa52 | ③ EL-5/EL-6 표시 경계에서 참고 |
| ScreenResolutions.h | — | 3f12a2bd | ③ EL-5 |
| UberEditor.inc | — | 452b8a9d | ③ EL-8/EL-9f |
| UberGump.cpp | bcc0afed | 7d38e666 | 공통 모드는 공유, 파일 형식/종료는 EL-3, LAN은 ② EL-9f |
| UberLan.inc | 205fa2c07 | 7d38e666 | ② EL-9f 반영 대상 |
| UberReconnect.inc | 225553df | 452b8a9d | ② EL-9f 반영 대상(미구현 유지) |
| RawBattleReconnect.cpp | — | 97c6d36c | ② EL-9f 반영 대상 |
| RawBridgeDecay.cpp | 1f00a25a | 48f114bf | ① 게임 규칙 변경 없음, 선택 관측은 필요 시 |
| RawConnectionRegistry.cpp | 5756ffd5 | 681b1071 | ② EL-9f 반영 대상(미구현 유지) |
| RawPacketDelay.cpp | — | 95809023 | ② EL-9f 반영 대상 |
| RawPacketDispatch.cpp | ec0b6e97 | 95809023 | ② EL-9f 반영 대상(미구현 유지) |
| RawSavedStateWrite.cpp | — | 97c6d36c | ② EL-9f 반영 대상 |
| RawSquidReceive.cpp | 8ee7666b | 48f114bf | ① 게임 규칙 변경 없음, 선택 관측은 필요 시 |
| RawSquidTransmission.cpp | be567d46 | 48f114bf | ① 게임 규칙 변경 없음, 선택 관측은 필요 시 |

## 검증과 증거

port-map 재집계1,160행·오류0, 변경 판정 필요0행·제외 자동 기록 잔여0행이다. 포맷 재구성 시 메모 접두 뒤 공백도 도구와 같게 정규화했다. 대응표/fixture manifest 검사10/10이다. 메타데이터만 바뀌므로 게임 번들/fixture를 재생성하지 않았다.

검토 원문은 Git 제외 elecpj/out/e1511-cpp-unit-review.txt(141,882바이트, SHA-256 065e40b58d160f14fb4faa315c1af2738b2161ad326cec9db7adac34e101fed4), 행별 전체 파일 목록은 같은 폴더 e1511-review.json이다. 대응표 밖46파일은 기존 분류를 유지하며, LAN 신규14파일은 EL-9f의 구현 입력이다. 이 판정 완료를 LAN 구현 완료로 세지 않는다.

회귀 주기는 Node26 1/4(다음 E1514), Node22 7/8(다음 E1512)이다.
