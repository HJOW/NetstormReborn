# E2798 Electron 최종 엔딩 확인 (EL-END-01)

2026-12-18, 작업 PC HJOW-Athlon(AGENTS 예외 호스트). [E2797 공유 흐름](webpj-final-campaign-ending-2797-20261218.md)을 Electron 개발 실행과 새 Windows x64 ZIP에서 확인했다. Electron 전용 제품 코드는 추가하지 않았다(공유 코드에 Electron 코드 없음).

도구: `node elecpj/tools/smoke-final-ending.mjs <새 폴더> [--language korean]`(배포본은 `NETSTORM_TEST_PACKAGE`). 사용자 자료는 결과 폴더의 `UserData`로 격리한다.

## 결과

| 실행 | 언어 | 4:3·16:9·16:10·FSR 1920×1080·2560×1440·전체화면 | 종료 | 저장·재실행 |
| --- | --- | --- | --- | --- |
| 개발 | 영어 `extracted/e2798/dev-english-3`, 한국어 `dev-korean` | 모두 불일치0 | 영어 Esc, 한국어 왼쪽 클릭 | `Saves/options.cfg` 완료값·재실행 목록 체크 |
| Windows x64 ZIP | `extracted/e2799/ending-english`·`ending-korean` | 모두 불일치0 | 동일 | 동일 |

- FSR 구성은 논리 1280×720에서 1920×1080/2560×1440 캔버스로 확대(표시 장치 선택 확인), 전체화면은 Alt+Enter로 켜고 끈다. 전환 중 엔딩은 유지된다.
- 성공 안내 생성 시점에 `Donefinalconfrontation`이 파일에 기록되고 종료 뒤 메인 메뉴·창 제목이 복원된다. 페이지 오류·콘솔 오류·외부 요청0.
- 개발 실행에서는 엔딩 중 `quit()`의 정상 종료 코드0을 확인했다(배포 세션은 세션 도구의 종료 경계만 사용).

## EL-END-02 — 미완료(사용자 확인)

위 검사의 승패는 판정 입력을 바꿔 만든 것이다. 실제 최종 승리(자연 완주) 뒤의 같은 흐름은 [UV-6](../LEFT_JOBS.webpj.md#verification-bundles)의 사용자 확인으로 남는다. AI 자동 승리는 최종 미션에 대해 금지된 시험 범위(1-1~1-5·스커미시 외)라 대신하지 않았다.

### 사용자 확인 절차

1. `elecpj\package-windows-x64.bat <저장할 zip 경로>`로 배포본을 만들고 압축을 푼다(이 작업에서 만든 `extracted/e2799/netstorm-win-x64.zip`도 같은 소스다).
2. `Netstorm.exe` 실행 → 캠페인 → Complete Victory(완전한 승리) → 5 Final Confrontation(최후의 대결)을 직접 승리한다.
3. 성공 안내의 확인 → 게임 화면 전체의 승리 그림(팡파르) → 아무 키(Esc/Enter/Space)나 클릭 → 메인 메뉴.
4. 다시 실행해 목록에 5번 완료 표시가 남는지 확인하고 결과(화면·지적)를 알려 준다.

이 PC에는 최종 미션 앞의 미션만 완료로 둔 한국어 격리 폴더 `extracted/e2799/user-final-check`(Git 제외)를 만들어 두었다. 최종 미션 완료 값은 없으므로 위 2번의 한 판만 하면 된다. 실행:

```powershell
$env:NETSTORM_USER_DATA="H:\Workspace\git\NetstormReborn\extracted\e2799\user-final-check"; & "H:\Workspace\git\NetstormReborn\extracted\e2799\pkg\Netstorm.exe"
```
