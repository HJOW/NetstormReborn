# 사용자 저장 루트와 읽기 전용 설치 — WB04-E1512 / EL-3a

Windows 루트 탐색을 cpppj `platform/UserDataRoot.cpp`와 같은 순서로 연결했다. 명시 `NETSTORM_USER_DATA` → Shell의 Saved Games 알려진 폴더 → `%USERPROFILE%\Saved Games\Netstorm` → `%LOCALAPPDATA%\Netstorm` 순서다. 상대 재정의도 실행 위치 기준 절대 경로로 정규화한다. 리눅스·맥은 `$HOME/.netstorm`이다.

Windows 기본 PowerShell의 고정 COM Shell 조회를 숨김 실행한다. 아직 생성되지 않은 이동 폴더를 Shell namespace가 반환하지 못하면 같은 Saved Games GUID의 User Shell Folders 등록값을 환경 확장해 읽는다. 레지스트리는 읽기 전용이다. 사용자 문자열을 명령 코드에 삽입하지 않고 프로필·대화 입력을 끄며 UTF-8 결과·10초 제한을 쓴다. 별도 FFI/실행 파일을 배포하지 않는다. 조회 함수는 디렉터리를 만들지 않는다. 메인은 결정된 루트 아래 ElectronProfile을 만들고 userData/sessionData/crashDumps를 지정한다. 실제 PC 조회는 `C:\Users\BUZZ\Saved Games\Netstorm`이었다.

위치 변경은 OS 조회 제공자를 주입해 `D:\이동한 저장\Saved Games`가 다른 환경 후보보다 우선함을 검사했다. 실제 사용자의 Windows 알려진 폴더/레지스트리는 옮기지 않았다. 조회 실패·빈 값·환경 fallback·명시 재정의·상대 경로·한글 경로·다른 OS 후보도 검사했다.

## 실제 실행

AGENTS 예외 호스트 HJOW-Athlon / 192.168.0.94, Windows10 19045 x64, Electron45.5.0에서 확인했다.

- 기본 셸: 클릭 → 타이틀 → 한국어 메뉴 → Tutorial1 첫 안내, 로컬 갈무리11·음향·격리 모드 sessionStart·클립보드 읽기·파일 재실행 복원 통과. 콘솔 오류0·관찰한 외부 요청0·APPDATA 신규 폴더0. `elecpj/out/e1512-user-root/report.json`
- 읽기 전용 설치: 실제 저장소를 일반 파일로 별도 복사하고 링크/하드 링크를 거부한 뒤 그 복사본에만 현재 사용자 NTFS 쓰기·삭제 거부를 상속했다. 쓰기 탐침이 실제 EACCES/EPERM으로 실패함을 먼저 확인했다.
- 그 상태에서 동일한 시작 흐름·Tutorial1 진입·설정 음량4·합성 DoneElectronStorageProbe 저장과 두 번째 프로세스 복원을 확인했다. 설정/진행/Chromium 프로필은 설치 폴더 바깥 검사 루트에 생겼다. 설치 파일536개 SHA-256은 모두 그대로다. 원래 DACL도 finally에서 복원했다. Windows가 재계산한 자동 상속 AI 표지는 ACE/보호 의미와 구분했다. `elecpj/out/readonly-9Ma7lP/report.json`

읽기 전용 검사는 저장 계약에 집중하고 모드 Worker 검사는 별도 기본 셸에서 수행한다. 초기 복사본의 중복 모드 검사에서 10초 시작 제한이 한 번 발생했으며 기본 셸 재검사는 통과했다. 제품 제한시간을 늘리지 않았다. 초기 ACL 비교의 AI 표지 차이도 검사기에서 바로잡았다. 실제 사용자 설정·원본 파일·실제 저장소 ACL은 변경하지 않았다. 합성 진행 키는 승리 증거로 세지 않는다.

## 검사

루트/기존 Electron 검사24/24, Electron lint·대응표 검사 통과. webpj 제품 소스와 두 렌더러 번들은 변경하지 않았다. 정기 Node22.23.3 전체 **7,070/7,070**, 실패/미실행0, 1120.78초(`elecpj/out/e1512-node22.log`). 주기 v26=2/4(다음E1514), v22=0/8(다음E1520). 마지막 알려진 폴더 등록값 보완 뒤 경로/구조11개도 재검사했다.

설정 파일의 native options.cfg 호환과 중간 JSON 이행은 EL-3b, Reset All 종료는 EL-3c에서 수행한다. 이 단위를 그 기능의 완료로 세지 않는다.
