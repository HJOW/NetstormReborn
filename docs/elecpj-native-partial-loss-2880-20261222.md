# Fort1/2 호스트 상실과 통계 보존(E2880)

**EL-CP1526-1·EL-10-06/NB30을 같은 Windows PC의 직접 LAN 조건에서 완료했다.** E2872 저장 관문·E2870 Inspect/Apply 구분·E2879 정상 시작/활동에 이어, 실제 Fort1/2 적재 중 호스트 상실의 기존/부재 체크포인트·비영 통계·재읽기 보존을 확인했다. 다른 두 PC의 메타 시작과 전체 재접속 복원은 별도 미완료다.

## 실제 관측

E2879의 동일한 새 실행폴더(2,253파일,제품 E2873 이후 변경 없음)를 사용했다. Nativehost·Nativebot 입력은 원본 프로필에서 매번 새 사용자 폴더로 복사하고 해시를 보존했다. 부재 조건에서는 **자기 복사본만** 기존 SavedStateFile/복구 삭제 거래로 지웠다. 기존 조건은 `!state.dat`·`.lan`의 원래 해시를 그대로 사용했다.

상대의 실제 `RawCampaignSession.prepareLocalConnectionForState` 함수 객체에 CDP 함수 중단점을 설정했다. 현재 State7 진입에서만 멈추며 게임 함수를 교체하지 않는다. 호스트가 실제 phase14·Fort1·Begin0·로그인 기한 비영·server/boss true에 도달한 뒤 파일을 대조하고 소유 호스트 ChildProcess만 중단했다. 상대는 중단점을 제거/재개하고 실제5초를 진행했다. 재개 뒤 프레임 증가와 연결 대기 phase8을 기록하고 원래 종료로 반납했다. 체크포인트 허용·Ready·시각·Core를 대입하지 않았다.

| 최종 조건 | 호스트 상실 구간 | OS 종료 | 통계/파일 결과 |
| --- | --- | --- | --- |
| 기존 파일 `present-r2` | frame242·phase14·Fort1·Begin0 | 호스트 SIGTERM1회·나머지3회 정상0 | 기존 Native/metadata 해시 전부 불변·디스크/재실행 Core11/7/1 및13/5/2 보존 |
| 부재 `absent-r2` | frame275·phase14·Fort1·Begin0 | 호스트 SIGTERM1회·나머지3회 정상0 | 불완전 Native/metadata 생성 없음·같은 비영 통계 보존 |
| 정상 대조 `normal-r1` | 양끝 타이머 완료·상호64h | 4회 모두 정상0 | 현재/체크포인트/디스크/재실행 Core12/7/1 및14/5/2 일치 |

최종3조건 모두 종료0·통과, 실제12실행 중 **정상10·의도한 호스트 중단2**다. 의도한 중단은 실제 ChildProcess 종료 사건 `{code:null,signal:SIGTERM}`으로 기록하며 정상 종료로 세지 않는다. 각 실행의 page/console 오류·경고·외부 HTTP0, 입력 프로필 해시 불변이다. 정상 대조는 기존 E2879 기능의 회귀이기도 하다. 각 재실행은 실제 Inspect만 호출하고 현재 Core를 보존했다. 포획/희생·공격·승리·편집기 배치는 하지 않았다.

상대의 정지 시점 Core0과 상실 뒤 연결 대기 Core0은 **미적재 중간 상태**다. 이를 준비 완료나 통계 상실로 오인하지 않는다. 디스크 Fort·체크포인트 게시 여부와 실제 재읽기를 각각 대조했다. 전체 재접속 성공이나 자동 연결 실패 UI의 최종 종료까지 검증한 결과는 아니다.

## 도구·근거

`smoke-native-checkpoint.mjs`에 `normal`·`early-present`·`early-absent` 선택을 추가했다. Node 검사 helper의 `terminateOwn`은 창 배치 때 보유한 PID·시작 시각·실행 경로와 현재 정체성을 비교하고 자기 ChildProcess만 중단한다. 렌더러나 배포판에 새 권한/IPC를 추가하지 않았다. 실패 시에도 자기 상대의 Debugger 정지를 해제하고 원래 종료를 수행한다.

```powershell
node elecpj/tools/smoke-native-checkpoint.mjs <배포폴더> <새결과폴더> <host·bot프로필부모> early-present
node elecpj/tools/smoke-native-checkpoint.mjs <배포폴더> <새결과폴더> <host·bot프로필부모> early-absent
```

Windows 실제 창 실행 규칙과 전체 회귀/빌드와 순차 실행 규칙을 적용한다. 원본/기존 출력 밖의 새 폴더가 필요하다. 프로필 구조·정상 선택의 사용법은 [E2879](elecpj-native-checkpoint-2879-20261221.md)와 같다.

원시 결과는 `extracted/native-partial-loss-2880-{present-r2,absent-r2,normal-r1}/report.json`, 실행기는 `extracted/native-partial-loss-2880-runner.py`, [집계](elecpj-native-partial-loss-2880-20261222.json)에 보존했다. 예비 present-r1은 함수 wrapper/debugger 문장으로 실제 보존을 관측했지만 no-debugger lint가 실패했다. 최종은 함수 교체/규칙 예외 없이 CDP 함수 중단점을 사용했고 기존/부재·정상 세 조건을 다시 실행했다. 예비 absent-r1과 초기 lint 로그도 보존하며 최종 세 조건 수에 합산하지 않는다.

제품 소스/번들은 불변이고 전체 Electron lint·host-plan/feature-boundaries3/3이 통과했다. Electron 과거 LAN CRT15실패는 별개로 미해결이며 차수를 초기화하지 않는다. 차수는 Electron7/3·Node26 3/4·Node22 6/8이다. 다음은 나머지 CPP 검사 계약 대조와 기존 메타/LAN 작업, 과거 오라클 계약 판정이다.
