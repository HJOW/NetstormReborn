# E1641 — R 패킷 송신 관찰기

EL-9a2의 `PacketObservers.cpp`(`27e5a762cd22f787e7860f5a05d05918da3dbebc`)를 순수 모듈 `elecpj/src/root/packet-observers.js`로 옮겼다. 수신은 물리를 읽지 않으며 송신의32개 동적 타입만 실제 BYTE/WORD/DWORD를 읽는다. 빈 관찰기와 폐기7f/80은 필드·진단·길이 쓰기가 없다. NULL/빈 함수의 구별과 최종 등록은 PacketRegistration 후속이다.

sentinel 진단은 원문 표현식·파일·줄과 호출 순서를 보존한다. 진단 복귀 뒤 계산은 현재 필드를 다시 읽으며 signed BYTE와 DWORD 모듈러 합, 최종 하위 WORD 헤더 쓰기를 유지한다. 41h의 WORD 필드와ffffffff 비교가 항상 거짓이어도 해당 물리 읽기를 생략하지 않는다. 공개 타입/방향 인자는 원문 BYTE/DWORD 폭으로 처리한다.

`tools/root-packet-observers-probe.cpp`를 현재 cpppj의 실제 `PacketObservers.cpp`에 직접 링크하고 MSVC14.52.37025/x64/C++20/UTF-8로 실행했다. 138타입×(송신4입력+빈 수신1입력)690개와32동적 타입×0..64물리2080개, 합계2,770관측을 새 fixture에 보관했다. 기존 fixture를 덮지 않았다. 입력은0/ff/상위BYTE/진단 뒤 버퍼 변경이며 결과는 오류 종류·전체 버퍼·진단 trace다. 이것은 현재 C++ 함수 실행 근거이며 원본 바이너리 관측으로 세지 않는다. C++와 fixture/probe SHA-256·호스트·컴파일러는 `tests/fixtures/root-packet-observers-cpp-20261203.json`에 있다.

집중3/3(1.328초)에서2,770행 전체 BYTE/진단/오류가 일치했고, 선택 진단 장치 미연결·진단 예외/부분 효과·주변 저장소를 포함한 packet view·수신과 빈 관찰기의 읽기 생략·인자 폭을 추가 확인했다. lint와 Electron 전체475/475(701.454초) 통과. 실패·취소·미실행0이다. 같은 작업본의 NetworkPump8건을 포함한 수치이며 뒤의 PacketRecord/내부 노드9건은 포함하지 않는다. 실제 Transport/서버/앱은 아직 연결하지 않았다. 웹 소스/번들은 변경하지 않았다.

probe 재생성은 MSVC 개발 명령 프롬프트에서 저장소 루트를 작업 경로로 두고 다음처럼 수행한다. 생성 TSV는 먼저 Git 제외 `out`에 쓰고 기록된 fixture와 대조한다.

```bat
cl /nologo /std:c++20 /EHsc /utf-8 /Icpppj/src elecpj/tools/root-packet-observers-probe.cpp cpppj/src/root/PacketObservers.cpp /Foelecpj/out/ /Feelecpj/out/e1641-packet-observers-probe.exe
elecpj\out\e1641-packet-observers-probe.exe > elecpj\out\e1641-packet-observers-cpp.tsv
node --test elecpj/tests/root-packet-observers.test.mjs
```

첫 환경 준비는 `vcvars64.bat`이 진행하지 않아 해당 probe용 cmd만 중단했다. 컴파일러/SDK include·lib 경로를 그 자식 명령의 환경에 명시한 재시도는 종료0으로 컴파일·관측했다. 게임/소켓/GUI를 실행하지 않았으며 설치 시스템 환경은 바꾸지 않았다. 증거는 Git 제외 `elecpj/out/e1641-focused.log`, `e1641-lint.log`, `e1641-electron-full.log`다.

대응표는 관찰기 몸체를 port로 판정하고 전체210행(todo135·partial3·port45·skip12·adapt14·제외1)을 유지한다. fixture의 CRLF/빈 trace 열은 `.gitattributes`로 바이트 보존하며 probe 소스는 LF로 고정했다. E1640의 정기 Node22는 진행 중인 별도 검사이고 이 독립 단위의 완료로 세지 않는다.
