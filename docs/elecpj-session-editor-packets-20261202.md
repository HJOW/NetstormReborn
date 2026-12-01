# 편집 Session 최종 확정의 실제 수신 등록 — WB04-E1574

cpppj `RawCampaignSession.cpp`(c7cc50ab025acaf574988e8ebceebfaff79435ed)의 `CommitExistingEditorInstall`과50개 `kEditorGameplayMessages`·Chat/활동/전투 이탈 등록을 대조했다. E1561 UI helper가 실제36DWORD State ret와 다음4를 확인한 뒤, 같은 Session의 건설·Carrier/이동·연구 본체와 공통3개 수신기를 등록하고 마지막에만 loaded를 쓴다. 임시 loaded=true 우회는 없다. 준비 World/일반 State6 대여와 실제 DOM 입력은 별도 후속이다.

공용 계층에는 실제 선택 채널·같은 분배기·정상 World/Runtime/Pool·커서/배치/Builder를 확인하는 동기 설치 등록 범위만 추가했다. 네 공개 등록 API는 범위 안에서 같은 실제 분배기에만 설치 전 등록을 허용한다. 다른 표·중첩·Promise·범위 밖 호출은 기존 loaded 관문을 유지한다. 범위 없음/분배기 undefined도 허용하지 않는다. 이 공용 코드에는 Electron 전용 클래스나 Node API를 넣지 않았다.

등록 전에50게임 타입의 다른 짧은/임대 owner와41h·64h·52h 장기 F 주소 충돌을 모두 확인한다. 정상 등록은 기존 실제 typed Session 본체를 사용한다. 부분 등록 실패에는 typed 표의 수신/관찰/metadata snapshot을 복구해 외부 표에 살아 있는 Session closure를 남기지 않고 World/UI/State는 그대로 둔다. 이는 JS 등록 대여에 맞춘 보호이며 Native setter의 장기 글로벌 metadata/실행 주소 재현 전체를 완료했다고 세지 않는다. 정상 재시도를 허용하고 Session 반납 시 E1572의 같은 등록 대여가 장기 baseline과 Client 노드를 보존한다.

새5건은 실제 새 맵 checkpoint·UI 모듈·Native State ret를 실행해50게임/3공통 수신기의 존재/대여를 확인했다. 실제11BYTE SP 통지를 client9→pending 큐로 보내고 송신 직후 계산하지 않으며 Poll 뒤 실제 SP 본체/표시 갱신을 확인했다. 첫 기대값은 일반 SP 가산으로 잘못 두었으나 원문 SquidReward의 편집 고정194162 규칙에 맞춰 수정했다. 실제 refreshSp1회도 확인해 단순 무효 통지로 통과시키지 않았다. 충돌의 첫 쓰기 전 거부·실제 등록 후반 중단/복원/재시도·같은 표의 동기 범위·장기 F/노드 반납도 확인했다.

Node26 관련69/69(7.176초, `elecpj/out/e1574-focused-final.log`)·마지막 공용 관문4/4(1.132초, `extracted/webpj-e1574-guard-focused.log`)·Node22 관련69/69(14.049초, `elecpj/out/e1574-node22-focused.log`)·양쪽 lint와 Electron 전체251/251(92.144초, 실패/취소/미실행0, `e1574-electron-tests.log`)을 통과했다. 실제 게임 창은 실행하지 않았다. 전체 코드의 실제 GUI/입력·Client 기본값·다른 subscriber LAN 중계는 여전히 후속이다.

양쪽 빌드도 통과했고 웹5,906,557BYTE·Electron5,926,733BYTE다. Electron 대응표210행(port27/todo161)·경계57파일/실제throw29곳은 일치한다. E1572 공유 소스의 정기 Node26 전체7,112/7,112(577.992초)도 완료돼 인계에 갱신했다. 이 단위의 새 공유 소스 전체 회귀는 다음 정기E1576 Node26→Node22에서 수행한다.
