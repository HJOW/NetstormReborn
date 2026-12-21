# 건설 Form 생성 전 실패의 Kernel 반납(E2835)

WB/EL-CP1514-1을 완료했다. 건설 표시의 Host 부착이 예외로 끝났을 때 Kernel 등록 전에는 지역 객체를 소멸시키고, 등록 후에는 외곽 정리가 실제 Host를 통해 반납한다. Form이 있으면 기존 Kill, Form 생성 전이면 새 `discardUnattached`를 사용한다. 이 메서드는 같은 Host·현재 Kernel 슬롯·Form0을 모두 확인하고, 가상 소멸이 끝날 때까지 기존 Runtime pin을 보유한다.

실제 Host가 읽는 `SquidProcessState.processFormType=188`로 Form 생성 전에 실패시켰다. 수정 전에는 기존 표시와 Regular 외에 실패 프로세스가 Kernel에 남아 크기가2 대신3이었다. 표시만 직접 소멸시키던 기존 catch의 결함을 재현한 것이다. 수정 후 원래 예외 객체의 동일성, Kernel 반납·표시 슬롯/부모 전체 바이트 보존, 기존 표시·다른 Regular 보존, 다음 정상 생성의 빈 표시 슬롯 재사용이 통과했다. TYPE snapshot 대신 실제 현재 입력을 사용했다.

반납 경계 검사에서는 같은 PID를 가진 다른 Host의 객체, 아직 부착하지 않은 객체, 이미 Kernel에서 반납한 객체, 실제 Form이 있는 객체의 우회 삭제를 모두 거부했다. 실제 발급 Runtime pin으로 소멸 중 World 보유와 정상/거절 뒤 반납도 확인했다. 기존 부착 전/후 실패·캡처 실패·부모 삭제·렌더링·장기 Host 결선 검사를 유지했다.

CPP1514 `c4ee709bc`와 각 기존 base 사이에서 ConstructionVisualSystem의 catch와 SquidProcess의 새 반납 메서드만 달라진 것을 확인하고 실제 대응한 두 행의 base/note를 갱신했다. 다른 CPP 변경 전체를 반영 완료로 표시하지 않는다.

검증은 웹 관련55/55, 최종 집중12/12·Node22 12/12, Electron 장기 pin/ProcessForm/Native 건설 관련35/35다. 양쪽 lint·production build, 웹 번들/대응표/분리12/12와 Electron 대응표/공유 경계도 통과했다. 웹 번들6,170,844바이트를 같은 커밋에 넣었다. 경계56파일·직접 throw28곳/15파일은 그대로다.

원시 로그는 `extracted/webpj-construction-2835-before.log`·`webpj-construction-2835-related.log`·`webpj-construction-2835-focus-final.log`·`webpj-construction-2835-node22.log`·`webpj-construction-2835-gates.log`·`elecpj-construction-2835-related.log`다. 실제 창/새 ZIP은 이번 예외 경계 검사에 추가하지 않았다. 정상 실제 생산은 E2827·E2829의 별도 증거이며 최근 CPP 배포 묶음은 계속 남는다.

이번 비회귀1단위 뒤 차수는 Electron2/3·Node26 2/4·Node22 4/8이다. 다음은 최근 CPP 변경 분류/잔여 결선과 기존 자율 순서다. 비회귀1단위 뒤 Electron 전체 차례다.
