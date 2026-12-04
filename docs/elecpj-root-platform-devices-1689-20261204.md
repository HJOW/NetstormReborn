# E1689 — 서버의 실제 OS 장치

`root-platform-devices.js`는 실제 uptime/UTC·우선순위/양보·PID·프로세스 elapsed ms·독립 Buffer.allocUnsafeSlow 구간·동기 raw stdio/Windows CRT 개행·영어 로컬 asctime19BYTE·사용자 Diagnostics/assert.html·실제 JS stack·현재 adapter를 제공한다. 생성은 파일/시계/소켓/창을 열지 않는다. 파일 reader는 부재만 NULL이며 사용자 Saves/options.cfg만 우선한다.

MSVC clock의 elapsed 계약은 Node performance.now의 실제 경과 밀리초로 대응한다. 프로세스 초기화 시점/어댑터 API 순서·JS stack/native 주소 stack 숫자가 같다고 주장하지 않는다. 임계값 단위/현재값·DWORD 감김을 보존한다. priority 설정 거부는 Win32 반환 무시와 같고 이전 실제 우선순위를 반납한다.

이름은 현재 OS adapter/localhost·자기 이름만 사용하며 외부 DNS를 실행하지 않는다. 다른 LAN 호스트는 숫자 IPv4를 쓴다. 조회 실패에 임의 loopback을 채우지 않는다. 동기 경고/실제 종료/LAN 사전 알림은 상위 앱/worker callback을 요구하고 누락 시 선택 위치에서 오류다.

`root-legacy-registry.js`는 Config {&경로}의 첫 slash/hash·root 접두/역순 구분자·1024/80BYTE와 하위키 기본값을 보존한다. 고정 PowerShell/.NET 읽기 전용 API에 사용자 문자열을 stdin JSON으로만 전달한다. 창 숨김/UTF-8/30초 제한이며 다른 OS/HKEY_DYN_DATA는 부재다. helper 자체 실패는 빈 성공으로 바꾸지 않는다. UTF-8 문자열 규칙을 사용하며 ACP별 변환과 같다고 주장하지 않는다.

첫 Windows 검사에서 helper CLIXML 표지가 검사 출력에 섞여 Text 출력과 명시 pipe로 교정했다. 실제 파일/OS Clock.Initialize·우선순위/출력/HTML/stack·adapter/독립 allocator5와 Registry4, 합계9/9(3.5517414초)·lint 통과다. 교정 후 E1689~1692 고정본 Electron723/723(495.8871863초)·lint, 실패·취소·미실행0 통과로 OS 단위를 마감했다. 같은 전체 실행을 각 단위 횟수로 합산하지 않는다.

Git 제외 근거: `elecpj/out/e1689-{focused,lint}.log`. Core/소켓 backend는 E1690, 앱 진입/경고 UI는 후속이다. 게임/GUI·웹 소스/번들은 변경하지 않았다.

첫 전체713에서 실제 Windows 조회1건이 PowerShell 준비 부하로10초 제한을 넘겼다(값 자체는 정상). 진행 출력을 끄고 제한을30초로 넓힌 뒤 집중9/9(3.4119149초), preload/Registry 연관7/7(1.144372초)과 전체723 통과로 교정했다. 실패한 첫 전체712/713(483.4582015초)은 통과로 세지 않는다. ASCII C locale root 비교도 Unicode 대문자 확장 없이 보존했다.

전체 근거는 Git 제외 elecpj/out/e1689-1692-electron-full-final.log다. 이후 E1691/1692의 worker 자체 종료/재실행 교정은 별도 전체 재검사 중이며 이 OS 마감 범위와 구분한다.
