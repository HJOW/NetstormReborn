# E1802 Clear/Reclaim의 실제 전체 owner 보유

2026-12-06. EL-9e1c3b3b2b1b3c1 완료. RawProcessHostStorage의 현재 Runtime 보유 누락을 수정했다. Native Storage의 최초 기본 장치 결선/제품 활성화와 두 Ready는 남는다.

## 문제와 수정

기존 JS의 Use.clearForState와 reclaimForAllocation은 activeCalls만 증가시켰고 실제 runtime.pin을 호출하지 않았다. CPP RawProcessHostStorage의 공통 ClearCall은 전체 owner를 먼저 확보한 뒤 호출 수를 올리며, 효과가 끝난 뒤 호출 수를 내리고 owner를 반납한다. 실제 CPP shared_ptr 관측에서 효과 중 보유 수는2였고 변경 전 JS는1이었다. 첫 Clear/plain의 독립 대조가 이 차이로 실패했다.

두 공개 경로에 같은 withStorageCall을 사용한다. 실제 pin 확보→activeCalls 증가→Kernel.Clear 또는 현재 SID 소진 가상 삭제→정상/첫 예외의 호출 수 감소→발급 Runtime 핸들 반납 순서다. pin 확보가 실패하면 효과와 호출 수 변경을 시작하지 않는다. Reclaim의 실제 emit은 owner 확보 뒤 값으로 선택한다. 기존 레거시 회수·typed 분기는 유지한다.

## CPP 근거

- `elecpj/tools/process-storage-pin-probe.cpp`, `process-storage-pin-oracle.mjs`, `process-storage-pin-oracle/CMakeLists.txt`.
- `elecpj/tests/fixtures/process-storage-pin-cpp-20261206.tsv`와 JSON, 독립 JS 입력 `process-storage-pin.test.mjs`.
- 15행/1,707바이트, SHA-256 `321160dde9581fa89805df19091344a60226e343ac19005da9442d86ab38f8f4`.
- 공개 CPP Host 저장소/Use, 실제 Pool·삭제기·Kernel과 shared_ptr의 use_count를 관측했다. Clear는 실제 Kernel 가상 소멸자를 사용하고 Reclaim은 실제 DestroyDependent/SID/부모0/flags0 입력을 확인한다.
- 정상·빈 pin·pin 없음·pin 생성 첫 예외·이전 Clear 증빙의 반납 재진입 거부·효과 중 pin 교체 후 다음 호출 실패, Reclaim emit 첫 예외·미연결 emit·NoWorld를 비교한다. 소멸자의 noexcept를 깨는 가짜 CPP 삭제 예외는 만들지 않았다.
- 효과 중 실제 보유 수·activeCalls, 종료 후 보유 수1/activeCalls0·Kernel 잔류·실제 재대여를 함께 비교했다. pin 실패의 Clear는 실제 미삭제 프로세스1개를 남기는 부분 효과도 보존한다.
- 변경 전 실패와 수정 사본의 사전 대조는 Git 제외 `elecpj/out/e1802-before-pin.*`, `e1802-preview.*`에 있다. 이후 실제 제품 소스/최종 컴파일 입력으로 새 관측을 수집했고 원문 BYTE는 같았다. 기존 fixture는 바꾸지 않았다.

## 검증

- CPP15행 집중1/1, 0.2071949초. Node22 v22.23.5 집중1/1, 0.8369585초.
- Electron 관련24/24, 37.9467977초. 제품의 실제 World/Runtime/Fort 복귀·TCP27h 접두와 기존 기본 장치/파생 writer를 포함한다.
- 웹 관련83/83, 11.8984554초. Runtime pin 관련6/6, 1.5137603초.
- 양쪽 lint·두 빌드 통과. 웹 번들5,940,022바이트·Electron 번들6,872,222바이트.
- 최종 대응표/경계13/13, 15.9533303초. 공유 경계57파일·직접 throw29곳/15파일 유지. 번들 신선도1/1, 57.8804205초. 정기 전체는 다음 E1804(Electron·웹 Node26), E1808(웹 Node22)이다.

## 다음 작업

E1800~1802로 RawProcessHostStorage의 기본 장치 보관/인계·NoWorld/현재 선택·호출 owner 보유를 이식했다. 해당 Electron 대응 행은 port다. 전체216행은 port107·adapt25·partial11·todo60·skip12·-1, root57(port45·adapt12)이다.

다음은 RawSurfaceStorage.Processes의 실제 기본 장치/private writer 최초 결선이다. 그 선행으로 현재 Form 분배기의 Native selectedRaw와 장기 선택 장치·기본 가상 삭제/Regular 분배를 현재 CPP와 대조한다. Client 장기3장치·Native Session 경로·제품 최초 설치/guard·전체 두 Client TCP 재시도는 계속 남는다.

원본/CD·다른 채팅 변경 보존·push 금지와 공격/포획·희생·승리 검사 제한을 유지했다. 실제 GUI는 실행하지 않았다.
