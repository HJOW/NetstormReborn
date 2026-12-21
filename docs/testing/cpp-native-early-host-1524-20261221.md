# 1524 — 일부 Fort 적재 중 실제 호스트 종료 관측

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. 원문 변경·재디컴파일 없이 기존 로그인/준비 몸체를 사용했다. CP-MPBUG-4의 이전 로비 대기 장벽을 넘어 **실제 서버가 Fort1개만 적재하고 Begin0인 구간에서 호스트를 종료**했다. 참가자의 기본 Fort는 보존됐지만 승/패/랭크가0이라 **NB30은 계속 미판정**이다.

## 관측과 도구

`UberGump::Report`에 `raw_fort_login` 한 행을 추가했다. 순서는 실제 ClientPlayerRecords의 **FortCount·LastLoginPlayer·Base**, 실제 Player의 **battleOwner·playerKnown·templateOwner**, 실제 LocalState의 **Begin**이다. 장기 소유자의 기존 값을 읽으며 World/커서 생성이나 게임 진행·승인·시계·파일 쓰기를 실행하지 않는다. 초기/미완성 World에서도 적재 개수를 관측할 수 있다. 기존 보고 행은 유지한다. CPP 전용 진단이며 다른 판본 게임 계산의 이식 대상은 아니다.

새 `tools/cpp_native_early_host_probe.py`는1518의 실제 로컬 R 검색·메타 방·자기 Ready·Start 경로를 사용한다. `native_menu_start.run_menu`의 선택적 `on_started`는 방금 생성한 Popen만 관측자에게 넘긴다. 기본 호출은 그대로이며 callback 예외에도 기존 finally가 자체 프로세스를 정리한다.

게임과 R의 NETSTORM_USER_DATA는 각 새 `extracted/` 경로다. 두 참가자의 프레임961 캡처와 Ready=1을 확인하고 상대의 **소유 PID만 NtSuspendProcess**로 멈춘다. 호스트 Start 후 실제 서버 역할1/1·FortCount1·Begin0·전투 페이지·자기 로그인14를 함께 관측한 뒤 호스트만 강제 종료한다. 상대를 재개하고 원래 오류 안내/상태 전환·유한 실행 종료를 기다린다. 외부 상태/패킷/Ready/적재 개수를 주입하지 않는다. 예외에서도 상대를 재개하고 소유 PID만 정리한다.

## 두 실행

첫 `first` 실행은 두 참가자의 메타 준비까지 성공했다. 그러나 시험 조건이 로그인14를 제외해 실제 일부 적재 구간을 놓쳤다. 호스트는 유한 프레임 종료0, 상대는 정리 종료1이었다. 이 준비 실패를 NB30 재현으로 세지 않는다.

실제 `RawMissionLogin`은 자기 로그인 완료와 전체 참가자 Begin을 별도로 처리한다. 관측에서도 호스트 로그인14·FortCount1·Begin0·server/boss1/1이 함께 나타났다. 따라서 두 번째 `window` 실행은 임의 phase 범위 대신 이 구체적 조합을 요구했다.

```powershell
python -X utf8 tools/cpp_native_early_host_probe.py --output extracted/cpp-native-early-host-1524/window --port 26180
```

- 두 Ready=1을 확인한 뒤 상대 PID만 멈췄다. 이 실행의 실제 호스트 소유자는2다.
- 호스트 프레임1480: `raw_fort_login = 1,2,805470208,2,1,2,0`, `raw_input` phase14, `raw_network_role=1,1`, page=battle. 두 참가자 중 아직 Fort1개만 적재됐다.
- 호스트를 의도적으로 종료1한 뒤 상대를 재개했다. 참가자는 최종2680프레임에서 main 페이지, 정상 종료0이다. 이 호스트 종료1은 제품 충돌이 아니다.
- 기존 섹션 판독기로 이동 전/후 사본을 비교했다. 호스트는 State만 바뀌었고 참가자 Fort는 모든 섹션이 같다. 어느 쪽도 비어 버린 섹션이 없다. 두 Core 앞10바이트도 그대로다.

## 통계의 한계와 다음 단계

호스트 Core 앞10바이트는 `00000000000000040000`, 상대는 `00000000000000000200`이다. 기술 비트는 비영이지만 **승리WORD·패배WORD·랭크BYTE에 해당하는 앞5바이트는 모두0**이다. 이 값의 불변을 의미 있는 비영 통계 보존으로 대신하지 않는다. `passed:true`는 이번 관측/기본 파일 보존 단계의 결과이고 NB30 최종 판정이 아니다. 후속 도구에는 `statisticsNonzero`와 별도 `nb30Verified`를 기록하도록 추가했다. 결과 JSON의 최종 NB30 판정도 false로 유지한다.

읽기 전용으로 originals의 Fort433개를 조사했으나276바이트 CoreData와 비영 앞5바이트를 함께 가진 기존 자료는 없었다. 다음은 원래 제품의 기존 Fort 저장 API로 만든 **비영 승/패/랭크의 유효한 격리 프로필**을 준비하고 동일 적재 상실 조건을 반복하는 것이다. 유효성 검사를 끄거나 잘못된 바이트를 성공값으로 대체하지 않는다. 참가자의 재시작/재읽기까지 확인한 뒤 CP-MPBUG-4를 판정한다. EL-10-06의 CPP 선행은 아직 남는다.

## 검증과 보관

Release NetstormCpp·NetstormRoot·메뉴 집중 대상 빌드 종료0, 기존 메뉴256/256·실패체크0·종료0, Python 컴파일 검사 통과다. 전체 CTest는 반복하지 않았다. 사제 포획/희생·특정 적 공격·승리는 수행하지 않았다.

보호2,817파일과 실제 사용자 저장 폴더(파일0·빈 Server/logs)는1514 장부와 같다. [결과 JSON](cpp-native-early-host-1524-20261221-results.json)에 두 실행의 섹션별 크기/해시·종료·판정을 남겼다. 원시35항목은 로컬 `extracted/evidence/cpppj/cpp-native-early-host-1524-20261221-evidence.zip`에 보존했으며 Git에서 제외했다. 압축 크기/SHA-256은 JSON의 evidence에 있다. 기존1523 이관 ZIP은 바꾸거나 삭제하지 않았다.

제품은 읽기 보고를 추가한1524다. Netstorm.exe SHA-256 `88b8efc6eb5a8d39aa6874289e49f9a2194445cd181b3026053db937a6f44bf5`, R.exe `454131d32eca375ed4adaae8749f399b1ef0dc8ab08fd09eb7da9fc2d6d797e0`이다.
