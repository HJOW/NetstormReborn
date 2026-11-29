# 모드 관리 실제 GUI 검사 도구

`netstorm_mod_management_live.exe`는 개발용 고정 검사 도구다. 제품 `Netstorm.exe`와 같은 실제 Client/Store/QuickJS/메뉴·입력 처리를 사용한다. CLI에서 임의 JavaScript를 평가하는 기능은 없다. 검사에 필요한 고정 패키지와 실제 Windows 파일 선택기 입력을 도구 안에 정의한다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_mod_management_live --parallel 4
cpppj/build/bin/Release/netstorm_mod_management_live.exe <game-dir> <user-root> <result.json> <language-number> <mode>
```

`game-dir`은 게임 자료를 읽을 경로이고, `user-root`는 **버릴 수 있는 검사 전용 저장 루트**다. `reset`은 이 루트의 실제 설정·진행·모드를 초기화한다. `result.json`과 같은 폴더에 BMP/TSV/고정 패키지를 쓴다. 실제 게임 창을 열므로 AGENTS의 실행 확인/호스트 예외를 적용한다.

| mode | 준비 / 검사 |
| --- | --- |
| `import` | 빈 사용자 루트에서 시작한다. 실제 Options/Windows 파일 선택기5회로 기본 꺼짐·켜기·선택 취소·교체 취소/확정·삭제 취소/확정·재설치 후 켜기를 확인한다. 최종 `ui.good`2.0.0 활성 상태를 남긴다. |
| `mission` | import의 같은 루트다. Tutorial2 진입 후 게임 중 Options에서 끄고, 현재 VM이1.5게임초 이상 유지되며 다음 미션 재진입에서0이 되는지 확인한다. |
| `fault` | mission의 같은 루트다. 정상 모드를 다시 켜고 고정 오류 모드를 설치·활성화한다. Tutorial2에서 두 VM 시작→오류 모드만 종료/저장→정상 VM 유지와 실제 오류 상세 화면을 확인한다. |
| `reload` | fault의 같은 루트다. 재실행 시 정상 VM만 시작하고 꺼진 오류 모드를 다시 평가/저장하지 않음을 원문·수정 시각으로 확인한다. |
| `reset` | 같은 루트의 메인 Options에서 확인→취소의 불변, 재확인→실제 초기화/종료를 확인한다. 빈 모드 목록/폴더·빈 options.cfg·커스텀 맵/로그 보존을 검사한다. |
| `list` | 빈 루트에 비활성 모드8개를 준비하고 해당 언어의 실제 Options/목록에서8행 모두 클릭 대상으로 존재하는지 확인한다. |
| `forced` | 잘못된 mods.json을 쓰고 OS 독점 읽기 잠금으로 연 뒤 `forceModsOff`로 시작한다. 모드 메뉴/VM 부재·저장 원문/수정 시각 불변·시작 로더 오류 부재를 확인한다. |
| `fixed` | forced와 같은 잠금 자료를 고정 시각 모드에서 검사한다. |

언어 번호는 영어0, 한국어7, 일본어5, 독일어3, 프랑스어2, 스페인어4다. `list` 이외의 고정 순서는 영어0을 사용한다. 파일 선택기 입력은 현재 프로세스의 UI 스레드에 속한 `#32770` 창만 관찰한다. 별도 앱에는 입력하지 않는다. 팝업 메뉴의 실제 확장 Idle이 끝나도록 기다린 뒤 원래 FIFO에 클릭 누름/뗌을 넣는다.

실제 결과와 읽기 전용 설치 조건은 [CP1410 기록](../exe/cpp-modding-management-1410-20261130.md)을 따른다.
