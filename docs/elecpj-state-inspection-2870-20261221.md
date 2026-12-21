# 복구 안내의 Inspect/실제 Apply 연결(E2870)

CPP1527의 목적 분리를 실제 Electron broker와 두 startup 호출자에 연결했다. EL-CP1527-1의 조회/반영 구분은 완료했다. 실제 Yes가 재접속 부모의 Apply를 선택하는 데까지 확인했으며, 두 참가자가 정상 재접속을 완료한 결과는 아니다. 정상 양끝 시작/활동/복원은 EL-CP1526-1·1528-1과 EL-9의 잔여로 유지한다. HJOW-Athlon, 2026-12-21. [reader 기반 E2867](elecpj-state-inspection-2867-20261221.md) · [CPP 계약](testing/cpp-fort-inspection-1527-20261221.md).

`ClientLanRecovery.inspectSaved()`는 기존 파일/기록/캡슐/정책 검증을 그대로 거쳐 독립 조회 장치를 선택한다. `RemoteLanRecovery.inspectSaved()`는 같은 제한 메인 통로로 검증 사본을 받은 뒤 실제 renderer reader의 inspect/inspectImage를 사용한다. IPC에 임의 경로/Node 객체/새 우회 연산을 추가하지 않았다. 누락된 조회 장치를 Apply로 대체하지 않고 기존 거절/실패 안내로 처리한다. `readSaved()`와 실제 StateReconnect 부모의 Apply 경로는 유지했다.

일반 Fort checkpoint와 Native 메인 메뉴의 startup reader를 모두 Inspect로 바꿨다. 기존 standalone 원문 reader·PE fixture·시간/질문 조건·No의 DelStateFile 동작은 바꾸지 않았다. CPP `UberEditor.inc`의 마지막 변경은 InspectSaved 선택이며 해당 커밋 `5dc231204`를 소비했다. SavedStateFileRead/전용 helper와 함께 실제 적용을 대조해 두 행의 base를 갱신하고 UberEditor partial·UberReconnect 잔여는 보존했다. 기준선 밖 ClientLanRecovery는 기존 reader/재접속 행의 모듈과 이 문서로 추적한다.

새15검사는 직접/원격 broker × Legacy/Ordinary/LanEmpty × 최근90초/오래된3600초의12조합과 손상 기록·원격/직접 조회 장치 누락3경계다. 실제 사용자 FILE/메인 서비스의 값 통로·원문 reader를 사용해 질문 유무와 무관한 현재 통계/포인터 보존, 이어 실제 Apply만 전체 출력 변경, 기존 Native/기록 파일 불변을 확인했다. 기존 startup 시험에는 새 조회 외부 장치를 명시 공급했고 기존 반환/호출 순서 단언은 보존했다. 관련104/104, Node22 51/51, host/map5/5·lint/build·대응표/경계가 통과했다.

실제 검사는 CPP1526에서 통계0이 보였던 `nonzero/host/user`를 네 새 격리 경로에 복사했다. 입력 프로필 전체 파일의 전후 해시를 대조해 원본 불변을 확인했다. 원래 Nativehost.fort의 CoreData 앞10BYTE는 `0b000700010000040000`이다. 기존 !state.dat는 미적재 owner1 Core0/참가자1이라 반환0인 입력이다. 일반 메뉴의 실제 Multiplayer 단추로 Fort를 읽고 원래 Inspect 호출을 그대로 감싸 관측했다.

| 실제 새 프로세스 | 관측 |
| --- | --- |
| 원래 부분 적재 파일 | Inspect 반환0 전후 Core11·7·1 보존, 질문 없음, Native/기록 파일 불변 |
| 영어 질문/No | 질문 시 Inspect 전후 Core10BYTE 동일. 실제 No 클릭은 복구 파일 두 개만 삭제하고 현재 Core 보존 |
| 한국어 질문/아니오 | 실제 한국어 질문/단추, 같은 Core 보존·명시 복구 파일 삭제 |
| 영어 질문/Yes | 실제 Yes의 StateReconnect 부모가 readSaved를1회 호출. 그 전까지 Core 보존, Apply에서 명시 저장 입력의 owner1 Core0을 반영. Native/기록 파일은 불변 |

질문 세 경우는 자기 복사본의 참가자1/2 비트와 저장시각만 입력하고 정상 Ordinary 기록을 작성했다. 고정25ms 시험 시계의 wall0에서 signed 저장시각−90을 사용해 원래1.5분 질문 조건을 만들었다. 성공 상태나 Core 결과를 주입하지 않았다. 실제 네 실행은 오류/경고/외부HTTP0·정상 종료0 네 번이다. 소리는 자기 mute 옵션만 사용했고 OS 음량은 바꾸지 않았다. 화면은 로컬 `extracted/state-inspect-2870-runtime-r1/`에 두며 Git에 이미지는 넣지 않는다.

첫 조사에서는 Connect 스크립트를 World 없는 일반 메뉴에서 보내 실제 클릭 경로를 선택하지 못했다. 다음은 기본 MyOnlineGame을 읽어 입력 Fort가 아니었다. 실제 Multiplayer 클릭과 명시 lastMultiplayerFort 입력으로 바로잡았고 실제 Nativehost Core와 Inspect 호출을 확인했다. 초기 프로브1~7과 이미지/보고서는 보존했다. 통과 자료는 위 네 경우의 최종 보고서만 사용한다.

새 Windows 실행 폴더는 `extracted/state-inspect-2870-package/build-4IFwuk/Netstorm-win32-x64`다. 현재 빌드에서 package.mjs로 만들었으며 이번에는 ZIP을 만들지 않았다. 기준 HEAD `51a30ff9c`에 E2870 미커밋 제품 변경을 더한 산출물이다. EXE·현재 renderer/host5개·main/preload 사본의 해시/일치를 [JSON](elecpj-state-inspection-2870-20261221.json)에 기록했다. 웹 제품/추적 번들은 변경하지 않았고 공유 경계56파일·직접throw28곳/15파일은 같다.

```powershell
node elecpj/tools/smoke-state-inspection.mjs <배포폴더> <새결과폴더> <CPP부분적재host/user프로필> Nativehost
```

도구는 입력 밖의 새 결과 경로만 허용하고 입력을 복사한다. 네 경우 모두 실제 앱 종료를 확인하며 결과에 정상 재접속 완료를 기록하지 않는다. 실행에는 기존 프로필과 그 안의 지정 Fort가 필요하다. 최종 전체 LAN/새 ZIP·다른 장치 검사를 대신하지 않는다. 포획/희생·특정 적 공격·승리·편집기 배치는 수행하지 않았다. 비회귀1단위로 Electron1/3·Node26 1/4·Node22 8/8이며 다음은 Node22 정기 전체다.
