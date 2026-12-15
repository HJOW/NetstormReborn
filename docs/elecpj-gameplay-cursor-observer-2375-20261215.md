# Gameplay 커서 차단 상태 관측 교정 — WB E2375

E2374의 실제 세 참가자 자료를 JS에서 처음 재생할 때 host begin에서 Gameplay 하위 관측이 `DWORD` 오류로 중단됐다(`extracted/e2375-runtime-e2374.log`). 원인은 실제 `RawCampaignSession`이 cursor 차단 필드에 boolean `missionPost`를 대입할 수 있지만 관측기가 정수만 받았기 때문이다. C++ 같은 필드는 DWORD이므로 boolean에 한해서 false/true를 0/1로 변환하고 기존 숫자는 원래 DWORD 비트를 그대로 보존한다. null이나 문자열은 여전히 거부한다. 게임 동작은 변경하지 않았다.

독립 C++ 관측, boolean 양쪽·최대 DWORD·누락 거부와 실제 자료 판독 등 Node26·22 집중/관련 각 8/8, Electron lint·대응표·경계가 통과했다. 진단 재실행은 같은 오류를 재현했다(`extracted/e2375-runtime-e2374-diagnostic.log`).

교정 후 재생은 같은 관측을 통과했지만 host begin의 Gameplay 하위 원문에서 커서 기록기 존재(C++ 1, JS 0)와 선택 x(C++ 466, JS 508)가 달라 실패했다(`extracted/e2375-runtime-e2374-retry.log`). 원인과 후속 상태는 아직 판정하지 않았고, E2374의 전체 Session 이후 표면 공간·목록 및 State/Registry 비교도 이 실패로 도달하지 못했다. 재생 시험의 미완성 결선은 `extracted/e2375-replay-investigation/cpp-runtime-crt-start.test.mjs`에 보관했다.
