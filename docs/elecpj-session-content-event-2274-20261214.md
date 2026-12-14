# E2274 — Native Session 내용물 UI 사건 결선 검사

C++ `RawCampaignSession.cpp`의 `contentUnpopEvent`는 Session이 소유하며 표면 저장소의 `containedUiEvent`와 별개다. Session의 종속 해제 종단은 현재 Session 사건을 읽어 실제 `queueCommand`에 전달한다. JavaScript의 같은 Session·표면 종단을 확인하기 위해 Native Session에 Gump 종속을 구성하고, 표면 사건과 Session 사건을 서로 다른 값으로 바꾼 뒤 Session 사건을 다시 바꾸어 UI 통지를 두 번 실행했다. 입력 큐에는 각각 그 시점의 Session 사건과 부모 SID가 전달됐다.

Native Session 결선 검사 8/8과 Electron lint가 통과했다. 검사 슬롯은 종료 전에 원래 바이트로 복구했다. 제품 코드 변경이나 게임 창 실행은 없다. E2267의 실제 C++ 관측에는 Session 사건이 포함되지 않았으므로, 이 검사는 실제 C++ 실행의 사건 값·재생 일치를 뜻하지 않는다. 해당 수집과 건설 기록 실행·수입 할당 실제 입력은 계속 남는다.
