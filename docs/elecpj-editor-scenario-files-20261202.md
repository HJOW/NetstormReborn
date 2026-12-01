# 시나리오 파일·기본 English와 보호 workspace — WB04-E1573

cpppj `client/EditorScenarioFiles.cpp/.h`(68a9545e25b148e5d4910fe532c9ec4009be8702)의 경로/기본 생성/언어 선택/충돌/저장 정책을 이식했다. 순수 클래스의 I/O 장치는 같은 기존 workspace·이관/삭제 장부·보호 경로와 preload/IPC에 연결한다. 별도 renderer 파일시스템이나 원본 writer는 만들지 않았다.

경로 계산은 실제 Config 객체의 등록 순서·Prefix·본문·환경/레지스트리 조회 정책을 독립 Registry에 복사한다. 이름 없는 Configuration을 유지하고 새 local.1로 map을 literal 설치한 뒤 현재 missionSpec와 English 경로를 계산한다. 현재 Config/언어/기존 local·등록 수는 바꾸지 않고 외부 mission 적재 함수를 복제하지 않는다. staged 필드도 마지막 mission 사본에서 실제 상속/치환을 계산한다.

EnsureEnglish는 실제 부재만 기본 Tutorial/SP5000/all/Go 문서로 작성한다. 빈/손상/기존 요청 언어 파일을 신규로 덮지 않으며 이관 완료 뒤 삭제된 English는 자동 부활시키지 않는다. Open은 현재 언어→English를 선택하고 손상/읽기 실패는 그대로 거부한다. 명시 삭제 재작성은 Save에서만 허용한다. ReadForMission은 해당 요청 언어 대본의 부재에만 English를 대체하고 다른 파일 요청에 대체를 넓히지 않는다.

Save는 최초 전체 바이트와 현재 파일을 비교한 뒤 atomic 전체 교체를 수행한다. 동시 수정/삭제·쓰기 실패에는 baseline/보류 문서를 보존한다. 성공 뒤 새 본문/바이트를 소유하고 C++ 값 복사처럼 입력/결과의 mutable alias를 분리한다. Save as는 English/현재 언어 원문만 보존 복사하며 모든 대상 충돌을 첫 쓰기 전에 검사한다. 첫 파일 성공/두 번째 실패는 부분 효과로 남고 재시도는 이미 같은 바이트인 첫 파일을 다시 쓰지 않는다.

새7건은 CPP 메모리 계약과 실제 Config/보호 파일 경계를 검사한다. 기존6건의 실제 파일 IPC 장면은 공통 support로 옮겨 같은 main/preload/renderer 장치를 재사용했다. 부재/삭제·언어 override/빈/손상·atomic/동시 수정·Save as 전검사/부분 재시도·실제 Config 사본을 확인했다. 실제 사용자 namespace에서는 기본 English 작성, source loose 이관과 완료 삭제, 명시 재작성, 한국어/English 분리, 짧은 전체 교체, 외부 변경 충돌·범위 이탈을 확인했고 보호 source의 fort/english 사본은 보존됐다.

Node26 관련13/13(16.621초, `elecpj/out/e1573-focused.log`)·Node22 같은13/13(24.521초, `e1573-node22-focused.log`)·lint 통과다. 제품 Scenario UI/모델·실제 미션 reader/Test Battle 진입 연결은 후속이다. 실제 게임 창·대본 명령은 실행하지 않았으며 원본/CD·공유 웹 소스/번들은 변경하지 않았다. E1572 정기 웹 Node26 전체 검사 동안 공유 소스는 그대로 유지했다.

Electron 전체246/246(107.290초, 실패/취소/미실행0, `elecpj/out/e1573-electron-tests.log`)·대응표210행(port27/todo161)·경계57파일/직접throw29곳·`git diff --check`도 통과했다. 공유 두 번들은E1572와 같다.

신규 공통 support의 stage 검사에서 발견한 끝 빈 줄1개 경고는 직후 공백 정리로 해소했다. 코드 동작은 바뀌지 않았으며 정리 뒤 stage 포함 `git diff --check`를 다시 통과시켰다.
