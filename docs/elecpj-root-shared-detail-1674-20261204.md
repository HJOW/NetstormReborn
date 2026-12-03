# E1674 — 관리 파일 공통 추출과 숫자 삽입

EL-9a5b2의 `SharedFilesDetail.h`(`052b2278fca8258813e26f43f0d9088a60116d7e`)를 `elecpj/src/root/shared-files-detail.js`로 옮겼다. E1672 실제 stream의 현재 sentry/공백·peek/get/eof/fail과 같은 출력 참조를 사용한다. C문자열은 raw 첫NUL 전을 빌리며 string 인자만 UTF-8로 변환한다.

정수는 실제 십진 BYTE를 모두 소비하고 int64→int32 범위를 검사한다. overflow를 내부에서만 표시해 큰 입력에서도 BigInt를 계속 키우지 않으며 stream 실패와 caller의 기존 출력값을 보존한다. char 추출은 NUL을 소비하지 않고 capacity-1을 넘기기 직전 실제 지역 범위 오류로 끝낸다. 필수 값은 실패를0/빈 문자열로 성공시키지 않는다. 숫자 삽입은 현재 중복/순서를 유지하고 선택 host ENOMEM을 원문 bad_alloc 미삽입 계약으로 처리한다. 기본 표는 실제 Array.push를 사용하며 다른 오류는 전파한다.

```powershell
cmake -S elecpj/tools/native-root-shared-detail-oracle -B elecpj/out/e1674-native-shared-detail -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1674-native-shared-detail --config Release
node elecpj/tools/root-shared-detail-oracle.mjs
node --test elecpj/tests/root-shared-detail.test.mjs
```

실제 CPP inline139행은 정수22×4연속 호출·char12×3·필수값10·숫자 삽입5다. 출력 참조·정수/NUL/UTF-8·값/오류·eof/fail·실제 streambuf 소비 위치가 전부 일치했다. 삽입 probe는 해당 push_back 한 번의 실제 operator new만 bad_alloc으로 실패시켜 미삽입/중복 시 할당 미선택을 관측했다. Node는 같은 논리 BYTE를 실제 임시 파일의 raw stream으로 공급하고 get 소비량을 비교한다. CPP 결과 정규화는 없다.

집중4/4(0.972초)를 통과했다. 중간 stream fail의 기존 출력 보존, NUL 미소비 필수값, ENOMEM/다른 오류/미선택 append, CString 대여와 UTF-8도 검사했다. 도구 빌드는 무경고/오류0이다. 최종 E1673~1676 고정본 lint·Electron **649/649**(653.851초), 실패·취소·미실행0을 통과했다. 같은 전체 실행을 단위별 횟수로 합산하지 않는다.

fixture/출처는 `elecpj/tests/fixtures/root-shared-detail-cpp-20261204.{tsv,json}`이며 원천 header·도구·EXE·라이브러리·출력 SHA-256을 기록했다. Git 제외 근거는 `elecpj/out/e1674-cpp-{configure,build}.log`·`e1674-focused.log`다. 같은 최종 SharedFiles owner와 Guild/Command 본문 연결은 후속이다. 원본·게임/GUI·네트워크는 열지 않았고 웹 소스/번들은 변경하지 않았다.

공통 전체/lint 근거는 `elecpj/out/e1673-1676-{lint,electron-full}.log`다.
