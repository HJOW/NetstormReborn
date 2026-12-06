# CP1456 — 메타맵 길게 누르기와 기본 이름 결선

2026-12-06~07, HJOW-Athlon. 제품1456/11.01. CP-LPRC-4d와 CP-LPRC-4를 완료했다. 원문 변경·재디컴파일은 없으며 마지막 디컴파일 호스트는 HJOW-Athlon이다.

실제 로컬 TCP 메타맵에서 바다 항해·챌린지 링·참가자 섬의 물리 우클릭과 왼쪽1.7초 누름을 비교했다. 제목·메뉴 명령/라벨·대상 SID·명령 인자가 모두 같았고 Client는 정상 종료0이다. 앞서 완료한 [월드12종](cpp-long-press-world-1453-20261206.md)·[UI/회귀6사례](cpp-long-press-ui-1454-20261206.md)·[편집3사례](cpp-long-press-editor-1455-20261206.md)와 합쳐 실제 입력24사례다. 실물 터치·펜의 체감과 OS 설정 조합은 사용자 확인이며 조각 회전 대체(D11)는 계속 보류한다.

## 실제 우클릭에서 발견한 오류

보안 경고를 사용자가 처리한 뒤 `lprc-1456-meta-7`에서 챌린지 링 우클릭이 `현재 기본 객체 이름 장치 미설치`로 종료됐다. 일반 우클릭도 같은 오류였으므로 길게 누르기만의 결함은 아니다. 원시 로그는 `extracted/lprc-1456-meta-7/client-user/logs/20261206235221.log`와 해당 실행의 stderr/TSV에 보존했다.

`ClientMetaObjectInput`은 원문0049af80에 대응하는 `RawCampaignSession::ObjectBaseName`을 호출하지만, 그 함수가 쓰던 `objectNames`는 전투 `ConnectAiMovement`에서만 생성됐다. 메타 Session은 전투 AI를 설치하지 않으므로 이름 조회 전에 예외가 났다.

`ObjectBaseName`이 같은 현재 Session의 Pool/TYPE와 기존 Client 언어·번역·설정 치환 장치를 `RawSquidName::BaseName`에 직접 빌려주도록 고쳤다. 이 wrapper는 World/Player를 생성하지 않는다. 기존 이름 본체의 언어 읽기 순서·80BYTE 한도·오류 전파를 재사용하며 Factory 레벨/전투 Load를 요구하지 않는다. 전투의 `ObjectName`과 AI 이동 이름 장치는 그대로다. 디컴파일 기반으로 이미 복원한 이름 본체를 연결한 수정이며 새 원본 동작을 추측해 추가한 것이 아니다.

## 집중 검사와 빌드

새 `CampaignSession_BaseNameBeforeBattleUsesCurrentClientServices`는 수정 전 같은 미설치 예외로 실패했다. 수정 뒤 이름 조회는 통과했으나 검사 코드가 SID의 void 할당 비트를 지워 마지막 반납이 실패했다. 그 최초 결과도 보존하고 검사 입력이 할당 상태를 보존하게 고쳤다. 최종 새 검사1/1과 기존 `CampaignSession_AiMovementUsesRealPathNamesAndStop`1/1이 통과했다. 전투 Load 전 기본 이름·현재 언어/설정 변경·Factory 레벨 미조회·80BYTE 초과 거부와 기존 전투 이름 경로를 확인한다.

Release `NetstormCpp`·`NetstormRoot`·`netstorm_world_generation_tests` 4병렬 빌드 종료0. 원시: `extracted/cpp-long-press-1456-{before-build,before-test,after-build,after-test,test-cleanup-build,final-test,existing-name-test}.log`. 전체 솔루션 전수 재실행으로 세지 않는다.

## 실제 TCP와 입력 결과

`tools/testing/cpp-long-press-meta-check.py`가 격리 자료·매번 새 사용자 폴더에서 자체 R과 Client를 띄웠다. 기존 CLI 전용 Native19 검색 경로를 사용해 Native33 메타에 진입하고 표시된 안내의 OK를 눌렀다. Client `192.168.0.94:53162` ↔ R `192.168.0.94:18784`의 실제 ESTABLISHED 양끝을 확인했다. 같은 PC의 TCP 검사이며 두 PC 발견/실물 LAN 검사로 세지 않는다.

| 대상 | 논리 좌표 | 제목 / 명령 | 대상 SID / 명령 인자 |
| --- | --- | --- | --- |
| 바다 | 600,40 | Battle Island / Sail to here(33554540) | 0 / 4587531 |
| 챌린지 링 | 350,110 | Challenge Ring / About(33554455) | 11 / 109 |
| 참가자 섬 | 474,470 | Player LongPressBot / View your Player Info(33554587) | 14 / 6357002 |

두 입력의 결과가 표의 모든 값에서 일치했다. 메뉴를 열고 닫는 범위만 확인했으며 항해·좌석 참가·전투 시작은 실행하지 않았다. 정식 원시는 `extracted/lprc-1456-meta-10/`의 `summary.json`·`target-comparison.json`·입력별 TSV/BMP·실행 시 도구 사본·프로세스 로그다. 메뉴 제목/항목은 실행 도중, SID/인자는 같은 원시 TSV의 후속 대조에서 확인했다. 재실행 도구는 두 대조를 함께 수행한다.

CLI의 `test-physical-pointer`는 사전 메뉴 클릭에 사용한 합성 포인터 공급자만 해제해 Win32 실제 폴링으로 돌아간다. 인자 없는 CLI 검사에서만 허용하며 MCP 동작 목록에는 추가하지 않았다. 측정 입력은 자체 전경 창의 실제 마우스 누름/뗌이다. 검사 스레드 DPI를 맞추고 실제 입력점의 창 소유자도 확인해 다른 창이 가리면 입력 전에 멈춘다. 보안 경고는 자동으로 처리하지 않았다.

초기 시도의 전경화/CLI 조기 종료·보안 경고 차단은 `meta-1`~`meta-6`에, 제품 결함은 `meta-7`에 남겼다. `meta-2`의 단일 성공은 바다 메뉴였으며 링 성공으로 세지 않는다. 수정 후 `meta-8`은 등장 애니메이션 도중 같은 점의 적중 대상이 바뀌었고, `meta-9`는 링 좌표가 맞지 않았다. 원시를 보존하고 실제 캡처로 위치를 확인해 애니메이션 대기·좌표를 교정한 최종 `meta-10`에서3/3·Client 자연 종료0을 확인했다. R은 자체 PID만 강제 정리했으며 정상 종료로 세지 않는다.

```powershell
python -X utf8 tools/testing/cpp-long-press-meta-check.py --output extracted/new-lprc-meta --data-root assets/game-data
```

실제 창 실행에는 AGENTS.md 확인/호스트 예외 규칙을 적용한다. 이미 준비한 격리 자료와 같은 R 경로를 쓰려면 `--data-root extracted/lprc-1456-meta-6/game --reuse-data`를 추가한다. 각 출력 경로는 새 경로여야 한다.

## 산출물·보호·후속

현재 Release SHA-256:

- Netstorm.exe: `5e31648819719b3707a8c9e1f319782d0559309386b4635ecc938711d6f80a0a`
- R.exe: `ec4f48fd1c170621731bdf5b13eaba370d67168473413c5f077c72e02a021ef2`
- 실제 TCP 검사에 사용한 격리 R.exe: `480879ebbb0906f85d751a343d27d28623fe81f294e54117ce749cd550865117`(제품1452의 동일 서버 소스 빌드). 보안 경고 처리 뒤 같은 승인 경로를 재사용했다. 이번 변경은 Client 기본 이름과 CLI 검사에 한정된다.

보호2,816파일(원본1,392·CD425·기존 fixture997·AGENTS/README2)의 해시가 모두 불변이다. 근거는 `extracted/lprc-1456-protected-final.json`이다. 새 ZIP은 만들지 않았으며 최신 ZIP1431은 제품1428이라 이번 입력 기능/수정이 포함되지 않는다.

웹 공유 `raw-campaign-session-ai-actions.js::objectBaseName`에는 같은 전투 전용 장치 의존성이 남아 `WB/EL-CP1456-1`로 등록했다. Electron 메타 객체 입력은 아직 todo다. DN도 해당 메뉴 본체가 아직 미이식이므로 같은 결함 재현으로 세지 않고 `DN-CP1456-1`에 연결/검사 완료 기준을 등록했다. 각 프로젝트의 재개 순서를 유지한다. 길게 누르기 설정·임계값·취소·대상/제외·검사 계약은 [공통 문서](../long-press-right-click-20261206.md)로 확정했다.
