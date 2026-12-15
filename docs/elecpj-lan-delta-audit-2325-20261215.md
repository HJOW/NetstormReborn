# E2325 — EL-9-37 LAN 10행 재판정

E1511의 웹①/LAN 10행을 Electron 제품의 현재 호출 경로와 대조했다. 저장 lease·입장 합의·실행 장부·복구 요청의 일반 LAN 경로는 반영돼 있다. 실제 메타 caller와 재접속 전체 장면은 기존 EL-9-11~30에 남긴다. RawCampaignSession 변경 중 비미션 Players 목록의 랭크·레벨·서버/관전자 표기 누락은 새 EL-9-42로 등록했다. 판정 완료를 기능 전체 완료로 세지 않는다.

범위는 [E1511 판정](webpj-cpp-delta-20261201.md)의 10개 단위 각각의 oldBase→base다. cpp만 보지 않고 h를 함께 비교했다. MissionFortRequest는 h만 바뀌었다. 기준 자료 `elecpj/out/e1511-review.json`의 group=lan 목록과 실제 Git diff를 교차 확인했다. 당시 범위 뒤 모든 C++ 변경의 최종 판정이나 새 전체 장면 검증을 뜻하지 않는다.

| 원천 | 확인한 경로 | 판정/남음 |
| --- | --- | --- |
| CampaignClientServices.cpp 205fa2c07→452b8a9d | netstorm-general-battle-start.js createNetstormGeneralBattleWorld의 lanRecovery.newSession→hooks와 recoverySession | 일반 LAN 반영(E1869). 메타 동일 caller는 EL-9-17/18/29/30 |
| CampaignTransportServices.cpp a76499e3→eabbe0df | 공유 bindCompositeCampaignTransport.status→ElectronCompositeMissionTransport.status→LocalTcpTransport.admissionStatus | 독립 BindTcp 바인더를 복제하지 않고 제품의 실제 Composite 경로로 같은 admission 준비 상태를 선택하는 어댑터 |
| ClientCampaignTransport.cpp 8defb347→95809023 | makeClientCampaignTransport의 execution/game, inheritedTcp/existing, modAdmission, bindMetaSource와 publishComposite | 일반 LAN 반영. 실제 Meta Source caller는 EL-9-18 |
| ClientConnectionGlobals.cpp ec0b6e97→95809023 | ClientLanConnectionGlobals의 최초 PacketExecutionLedger, 지연/Source owner | 장기 Client 어댑터 반영. 공유 웹 전역은 별도 그대로 유지 |
| CompositeMissionTransport.cpp 5756ffd5→eabbe0df | ElectronCompositeMissionTransport.setModAdmission/status | 같은 실제 TCP 생성 전 정책, TCP admissionStatus; 기존 하위 정책 보존 |
| MissionFortRequest.cpp(변경은 h만) a76499e3→452b8a9d | general-battle-recovery-context.js와 raw-reconnect-request.js createReconnectBattleWorldRequest/queueReconnectBattleWorld | recovery/recoverySource/routes/mods/modBattleId/modBattle 인계 반영. 메타 Source/State 인계는 기존 EL-9-29/30 |
| RawCampaignSession.cpp aed29e3d1→c7cc50ab | writeGeneralBattleReconnect의 observeSavedStateWrite, Session.retireRecovery/dispose | 저장 관찰/반납 반영. 단 CPP BindGameMenus가 추가한 비미션 Players의 rank/level/rankPicture/format은 누락 발견. 기존 메타 작업에 섞지 말고 EL-9-42로 추가해 구현 필요 |
| UberReconnect.inc 225553df→452b8a9d | raw-reconnect-request.js, netstorm-lan-reconnect.js, battle-reconnect-input.js | cold 인수 거절/current 복구, prepared/routes 및 MOD/port 인계 반영. 전체 복원/메타 UDP/행 최종 판정은 기존 EL-9-11~16 |
| RawConnectionRegistry.cpp 5756ffd5→681b1071 | 공유 discardConnectPacket(id, expected)와 LocalTcpTransport admission 취소/종료 호출 | 같은 세대의 초기 패킷만 해제. 거부·해제·다른 세대 보존 반영 |
| RawPacketDispatch.cpp ec0b6e97→95809023 | SocketPacketDispatch.#recordEntry/deliverReceiver/invokeDirect + raw-packet-delay.js | 직접/즉시/지연 실행 장부·type 인계 반영. Canonical.invoke의 중복 계수 없음 |


## 대응표 기록

웹 대응표는 10개 원천 행의 note에 개별 판정을 붙였다. Electron의 기존 228행 분류는 유지한다. 공유 코드의 8개 단위가 독립 제외 행으로 없는 것을 이유로 행을 임의 증설하지 않고, 실제 공장/전송 행에 원천 이름을 명시해 묶는다.

- ClientCampaignTransport: CampaignClientServices·CampaignTransportServices·ClientCampaignTransport·CompositeMissionTransport·MissionFortRequest·RawCampaignSession의 6개 판정.
- LocalTcpTransport: ClientConnectionGlobals·RawConnectionRegistry·RawPacketDispatch의 3개 판정.
- UberReconnect.inc: 같은 이름의 1개 판정. partial은 EL-9-11~16 때문에 유지한다.

## 후속

EL-9-42는 `RawGameMenus::Players`의 현재 rank/level/rankPicture/format과 SERVER/OBSERVER 표시를 Electron 장치에 연결한다. 공유 웹의 기존 미션 목록은 유지하며, 막대 Players와 F9의 부모 선택을 함께 확인해야 한다. 구현 후 EV-5에서 실제 일반 LAN 메뉴를 확인한다. 도움말·정보창·메타 Player 메뉴 구현으로 이 목록 누락을 대신 완료하지 않는다.

이번 단위는 정적 조사와 문서·대응표만 바꾸며 제품 코드·번들·기존 fixture를 수정하지 않는다. 직전 E2324 고정 소스 Electron 전체 3,541/3,541 통과를 새 기능 검증으로 합산하지 않는다. 대응표·경계·웹 분리·번들 신선도 집중 검사는 18/18 통과했다. Electron 대응표 228행의 분류/상태 계수와 원천 일치도 통과했다. 양쪽 lint도 통과했다.
