# E1803 Native Form 분배와 현재 선택 DWORD

2026-12-06. EL-9e1c3b3b2b1b3c2a1 완료. SquidFormDispatch의 Native 분배/선택을 구현했다. 공통 삭제기의 selectedRaw 소비는 다음 E1804이며 Storage 제품 최초 결선과 두 Ready는 남는다.

## 변경

생성자와 SetAssets는 emit과 typed selected 또는 Native selectedRaw를 요구하며 함수 표를 값으로 보관한다. 반환된 훅의 함수 존재 여부는 반환 당시 표를 따르고, 실행할 때는 교체된 현재 자산 함수를 읽는다. 이전 selectedRaw 훅은 현재 raw 함수를 우선하고, 현재 표가 typed로 교체되면 실제 SID 값을 DWORD로 읽는다. 빈 typed 함수의 호출도 CPP std::bad_function_call 원문을 보존한다.

실제 PATCH 진단이 연결된 분배기는 현재 VT를 기준으로 자산 가상+10·네 내장 Form·미지 VT를 구분한다. 자산 효과의 현재 Pre/Post/Release는 교체된 자산 함수를 사용하고, 최초 assetDestroy는 SetAssets 뒤에도 보존한다. 최초 루트가 비어 있으면 나중 교체로 성공 처리하지 않고 실제 누락 오류를 전달한다. 기존 typed의 TYPE 분배는 유지한다.

## CPP 근거

- 공개 SquidFormDispatch 생성/SetAssets/Hooks/Destroy와 실제 Pool·공통 삭제기를 사용했다. 실제 PATCH 장치 연결 여부로 분기를 선택하며 Native 성공 flag를 만들지 않는다. GUI·게임 Frame·소켓은 실행하지 않았다.
- `elecpj/tools/native-form-dispatch-probe.cpp`, `native-form-dispatch-oracle.mjs`, `native-form-dispatch-oracle/CMakeLists.txt`.
- `elecpj/tests/fixtures/native-form-dispatch-cpp-20261206.tsv`와 JSON, 독립 입력 `native-form-dispatch.test.mjs`.
- 266행/30,686바이트, SHA-256 `b278a9bb59dd97a07d338b895f16da6b1bc83a1b8c110ca6987137006ea179dd`.
- 등록14행: typed/PATCH의 최초·현재 장치 누락, raw 단독 허용, 다른 실제 Pool을 관측한다. 외부 함수 호출0도 비교한다.
- 선택36행: 최초/교체 WORD·DWORD·둘 다, typed/PATCH·외부 그릇 변경의 조합이다. 이전/신규 훅의 존재·정확한 값·함수 선택 순서·현재 폴백·값 복사를 비교한다.
- 분배216행: typed/PATCH×자산/네 Form/미지 VT×TYPE2/187×루트/빈 최초 루트·Pre/Post/Release/종속 삭제/전송/선택 해제/Unpop을 비교한다. Form 루트는 실제 DEAD 조기 복귀를 사용하고, 나머지는 실제 미등록 오류나 기록 후 실패하는 외부 함수로 선택을 구분한다. 가짜 삭제 성공을 만들지 않았다.
- 변경 전242행은 값 보관·raw 선택·현재 VT 누락을 재현했다. 초안 수집기의 배열 구분자 오타는 실제 구문 검사로 교정했다. 최종266행은 실제 최종 probe/collector/CMake/독립 입력 SHA로 새 수집했다. 이전242행 초안은 Git 제외 out에 보존했고 기존 fixture는 바꾸지 않았다.

## 검증

- CPP266행 집중3/3, 0.4089086초. Node22 v22.23.5 집중3/3, 2.4263555초.
- 웹 관련90/90, 7.1142259초. 혼합 Form 삭제·typed 부모·PATCH 공통 삭제/가상 분배와 실제 World를 포함한다.
- 제품 관련27/27, 42.3318865초. 실제 World/Runtime/Fort 복귀·TCP27h 접두와 이전 장기 기본 장치/파생 writer를 포함한다.
- 양쪽 최종 lint·두 빌드 통과. 웹 번들5,941,297바이트·Electron 번들6,873,497바이트.
- 대응표/경계13/13, 24.8989826초. 공유 경계57파일·직접 throw29곳/15파일 유지.
- 번들 신선도1/1, 58.011111초.

## 범위와 다음 작업

SquidFormDispatch.cpp를 Electron 분할 원천에 추가했다. 대응표217행(port108·adapt25·partial11·todo60·skip12·-1), root57(port45·adapt12)이다. 이 분배기의 Native 부분은 port다.

다음 E1804는 RawSquidDestroy의 typed/PATCH selectedRaw 우선순위·전체 DWORD 비교다. 이어 장기 선택 장치, 기본 가상 삭제/Regular 부모와 private 기본 writer·Storage.Processes 최초 결선을 진행한다. Client 장기3장치·Native Session·제품 최초 설치/guard·실제 두 Client TCP 전체 재시도는 남는다. E1804는 정기 Electron과 웹 Node26 전체를 순차 실행할 차수다.

원본/CD·다른 채팅 변경 보존·push 금지와 공격/포획·희생·승리 검사 제한을 유지했다. 실제 GUI는 실행하지 않았다.
