# E1805 장기 선택 장치와 지연 BaseDestroy

2026-12-06. EL-9e1c3b3b2b1b3c2b1·c2c1 완료. 공개 선택 장치 결합/현재 조회와 장기 공통 삭제기 getter를 이식했다. 실제 선택 해제 소비·현재 World의 장기 부모 결선·Native 제품 활성화는 남는다.

## 변경

RawSurfaceStorage.bindProcessDevices는 실제 Native 송신 장치가 연결되어 있고 대여·Process 저장소·BaseDestroy·이전 선택 장치가 없을 때만 selected/clearSelection을 값으로 보관한다. 등록은 선택/해제·전송·World 생성을 실행하지 않는다. currentProcessSelection은 소비 위치에서 보관한 현재 함수를 읽어 전체 uint32 DWORD를 반환하고 누락/첫 예외를 그대로 전달한다.

baseDestroy getter는 같은 실제 Pool/Unpop/TYPE로 RawSquidDestroy를 한 번만 만든다. 첫 생성 시점에 선택된 PATCH 진단만 결합하고, 그 뒤 진단 활성화가 기존 객체를 새 객체로 교체하거나 소급 결합하지 않는다. 이 공개 getter의 도입과 현재 World가 실제 장기 부모를 사용하는 후속 결선을 구분한다.

## CPP 근거

- 공개 RawSurfaceStorage의 BindProcessDevices/CurrentProcessSelection/BaseDestroy/AcquirePrepared를 실제 Pool·표시기·Unpop·공통 삭제기로 실행했다. GUI·게임 Frame·소켓은 실행하지 않았다.
- `elecpj/tools/process-devices-probe.cpp`, `process-devices-oracle.mjs`, `process-devices-oracle/CMakeLists.txt`.
- `elecpj/tests/fixtures/process-devices-cpp-20261206.tsv`와 JSON, 독립 입력 `process-devices.test.mjs`.
- 17행/3,899바이트, SHA-256 `e819769e7e14e845fb9cce655c22a6e30dce44dbc305d9c37238bdb2806c9006`.
- 정상/Native 부재/두 장치 누락·중복·Process/Base/대여 선행·함수 값 복사·현재 값 변경·조회 첫 예외/재시도·prepared 반납·조회 중 재결합 거부를 대조했다. 등록 중 선택/해제 호출0·전송 호출0도 확인했다.
- 실제 같은 BaseDestroy/Pool과 생성 전후 진단 활성화의 시점을 비교한다. 최초 getter가 Display의 현재 view를 요구하므로 독립 카메라32/64·Q16 배율65536·1024×768 viewport 입력을 공개 표시 장치에 제공했다. 표시 억제/무효화·전송 장치는 조기 선택되면 기록 뒤 실패한다.
- 초기 CPP 초안은 표시 view 장치가 없어 같은 실제 누락 오류로 멈췄다. 필요한 독립 입력을 제공한 뒤17행을 새로 수집했다. 변경 전 실패/수정 사본의 사전 대조는 Git 제외 out에 있고, 실제 제품 소스/최종 컴파일 입력으로 수집한17행 BYTE도 같다. 기존 fixture는 바꾸지 않았다.

## 검증

- CPP17행 집중1/1, 0.3307824초. Node22 v22.23.5 집중1/1, 1.8664095초.
- 제품 관련26/26, 38.7659623초. 실제 World/Runtime/Fort 복귀·TCP27h 접두와 장기 Host/전송·공통 삭제/분배를 포함한다.
- 웹 관련91/91, 13.3861459초. 기존 Storage/World·Process·PATCH 삭제 진단 정상 복귀를 포함한다.
- 양쪽 lint·두 빌드 통과. 웹 번들5,942,221바이트·Electron 번들6,874,421바이트.
- 대응표/경계13/13, 16.136207초. 공유 경계57파일·직접 throw29곳/15파일 유지. 번들 신선도1/1, 59.3583337초. 정기 전체는 다음 Electron E1807·웹 Node26/22 E1808이다.

## 남은 범위

대응표218행(port109·adapt25·partial11·todo60·skip12·-1), root57(port45·adapt12)은 유지한다. RawSurfaceStorage는 partial이다.

다음은 DefaultProcessAssetHooks/ProcessFormDispatch와 실제 장기 Form·자산 부모다. 저장한 clearSelection의 실제 소비도 이 public 분배 경로에서 대조한다. 기본 Regular 분배·현재 World의 장기 부모/상태 소비, private 기본 writer/Storage.Processes 최초 결선·Client 장기3장치·Native Session·제품 최초 설치/guard·두 Client TCP 전체 재시도는 남는다.

원본/CD·다른 채팅 변경 보존·push 금지와 공격/포획·희생·승리 검사 제한을 유지했다. 실제 GUI는 실행하지 않았다.
