# elecpj 객체·프로세스 덤프와 호스트 행 판정 (E2804, 2026-12-18)

## 구현

cpppj `Client::DumpDiagnostics`(Ctrl+Shift+F7)가 Electron에 없었다. `diagnostic-dump.js`가 같은 SID 순회·필터·`~` 후처리로 `squids.txt`를,
기존 웹 프로세스 요약으로 `procSumm.txt`를 만들어 사용자 `Captures`에 내려받는다(원본은 게임/Diagnostics 폴더에 직접 쓴다).
건설 기록의 Ctrl+F7 입력 앞에서 실행하며 사건은 소비하지 않는다. 개발자용 진단이다.

## 판정만 한 행

할당 실패 2행(adapt), DataManager 덤프·등록 메시지(skip), 섬 추가 창 헤더(port). 근거는 `elecpj/PORT_MAP.tsv`의 note에 있다.

## 남긴 행

`CreateHelpList`(조각 목록 HTML, `QuickHelpList.cpp`·`HelpListDisk.cpp`)는 todo다. 원본은 도움말 파서가 처리하는 바이트를 파일에 흘려 쓰므로
공유 도움말 파서에 출력 stream이 필요하고, 이 명령을 여는 단추를 찾지 못해 이번에는 옮기지 않았다.

검사: 실제 일반 Fort World의 덤프 1건, lint·build·`port-map` 통과. 실제 창의 키 입력은 확인하지 않았다.

2026-12-21 E2826 사용자 D-EL-9: CreateHelpList를 Electron에도 이식하기로 확정했다. 제외 결정을 기다리지 않으며 [EL-9-71](../LEFT_JOBS.webpj.md#el-9-devhelp)에서 구현/검증한다. 이 기록만으로 todo를 닫지 않는다.
