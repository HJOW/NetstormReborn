# E1789 Native 로그인 고정 수신기와 현재 Session API

2026-12-06, `EL-9e1c3b1` 완료. `NativeLoginPacketReceivers.cpp`의14개 장기 F·15행 대여와 실제 현재 Session 본문/Runtime pin을 이식했다. 제품 전송 공장의 기본표 활성화·Front 대여는67h의 장기 Client 본문(c3b2)을 준비한 뒤 c3b3에서 연결한다. 현재 두 Client의 전체 Ready 완료로 합산하지 않는다.

## 구현과 원천

CPP 원천 마지막 변경은 `eeae45c69171943ad99db6c2930574ee7747ba76`이며 실제 오라클은 기존 CP1448 이후 `cpppj/build/lib/Release/netstorm.lib`에 연결했다. 원본 게임/CD·CPP 제품 본문·기존 fixture는 수정하지 않았다.

- `installNativeLoginPacketReceivers`는 장기 Client/실제 Registry·표면/게임 전역만 보유한다. 설치 때 현재 Session을 읽지 않는다.52h는 같은 Player owner에 직접 쓰고64h는 같은 현재 활동22DWORD 두 표와 실제 Client 시계/현재 안내 제거 장치를 사용한다.
- 나머지12개 F는 배송 시점의 `requireSession`과 `pinCurrentRuntime`으로 실제 전체 owner를 정상/예외 반환까지 보유한다. 이전 Login/Session/등록 lease를 캡처하지 않으며 packet 종류나 현재 표로 다른 본문을 다시 고르지 않는다.
- `bindNativeLoginPacketReceiver`는15행의 원문 진입값·버전/정책·길이·observer의 NULL/비NULL 종류를 검증하고 같은 F만 재대여한다.67h는 기존 전역 F를 보존하며 이 모듈에서 새로 설치하지 않는다.
- 27h observer는 방향0에서 즉시 반환하고 두 진단 뒤 같은 현재 BYTE/WORD를 다시 읽어 선언 WORD만 바꾼다. 2ah/2bh/81h·72h는 기존 이식 본문을 사용한다.
- 공유 Session/Front에 실제 고정 진입값 API를 추가했다. 두 동맹 수신은 typed/Native가 하나의 공통 본문을 사용한다. Login 없는 Fort도 동맹 상태/방송 뒤에 UI를 선택하며, CPP의 `localLogin.reset` 상태에서는 MessageBoard 부재 오류를 그대로 남긴다.

## CPP 관측과 집중 검사

공개 CPP 설치/대여/직접 호출을 콘솔 오라클로 관측했다. 창·Game Run/프레임·소켓·음향을 실행하지 않는다. 등록 계약에 필요한 세 외부 전송 경계는 선택되면 실패하는 장치로 명시했으며, 이번 등록/NoWorld 관측에서 호출되지 않았다. 사용자 루트는 자신의 `elecpj/out/e1789-files`에만 둔다.

새 고정 자료는 `native-login-receivers-cpp-20261206.tsv` **13,415BYTE·45행**, SHA256 `e61dd1caeb07c45ec68ea3b35977667cae1ec7982da1c0f204922a95d3b7f7ef`다. 실행물·연결 라이브러리·디코더·CPP 본문/관측 코드·독립 JS 입력 SHA를 부속 JSON에 보존했다.

- 기존67h F 보존1행,15행 등록/같은 F 대여,12개 NoWorld 진입의 실제 현재 Runtime 오류,27h observer7사례(방향·진단/현재값 변경·예외/범위·WORD 감김), 실제 Player52h3사례의 전체1620BYTE와 대여 거부7사례가 일치한다.
- 새 Native 집중6/6,5.1968365초.64h의 실제 두 활동 표 쓰기 뒤 UI 부재·미션 억제도 확인했다. 최초 검사의 NoWorld 기본 missionPost가 참이어서 UI를 생략한 것은 정상 동작이며, 독립 두 모드 입력을 명시해 검사했다.
- 실제 제품 World 집중1/1,5.9426709초. 실제 TCP/일반 Login Ready 뒤 Native84h를 다른 packet 종류로 직접 호출해 저장된 F/현재 Session과 시각 필드 결과를 확인했다. 실제 본문 진입 중 Runtime pin, 짧은 payload 예외 뒤 pin 해제, Cancel3/State6 Fort 복귀 뒤 같은 F의 새 현재 Session/NoLogin 오류와 Native78h 동맹 부분 쓰기·UI 오류/반납을 확인했다. 상태 성공 값을 대신 만들지 않았다.
- 관련 Electron35/35,36.0855495초와 웹 Session/클라이언트 패킷/참여·활동71/71,19.2401276초, 양쪽 lint가 통과했다. Node22 v22.23.5 집중7/7,15.5651549초도 통과했다. 웹 빌드80.031초(5,930,179BYTE), Electron 렌더러58.224초/host13.673초(6,852,774BYTE)가 성공했다. 웹 번들 신선도1/1,78.6430573초도 통과했다. 정기 Electron 전체1,495/1,495도476.6703352초에 통과했다. 실패·취소·건너뜀·todo0이다. 다음 정기는 Electron·웹 Node26/22 모두 E1792다. 공유 경계57파일/직접 throw29곳·15파일은 유지하며 검토한 두 모듈 해시/이동한 줄 번호만 갱신했다.

## 경계와 다음 작업

웹은 기존 Session 등록을 유지한다. Native14F API는 아직 제품 전송의 기본 표에 자동 활성화하지 않았다. 실제 현재 World에 설치하는 집중 검사만 수행했다. 장기 Client67h를 먼저 준비하고, 같은 F/metadata의 Front 대여와 전체 TCP 지연 배송을 c3b3에서 연결해 두 Ready/c3c를 마감한다. 고정 F/지연 FIFO 검사를 약화하지 않는다.

웹의 Session closure와 다른 이 Native 소켓 경계는 대응표의 `web-split` 행으로 추가했다. 대응표는213행(port105·adapt25·partial8·todo62·skip12·-1), root57은 port45·adapt12다. Native Join/ViewMeta·메타 Source·MOD·실제 두 창/배포 Start·저장 관찰/복구는 후속이다. 실제 GUI·공격/포획·희생·승리는 이번 검증에 포함하지 않았다.

E1790 바이트 감사에서 이 관측 CPP의 컴파일 당시 CRLF/소스 SHA를 Git 객체에도 보존하도록 파일 속성을 교정했다. 기존 fixture/JSON은 바꾸지 않았으며 실제 재수집45행 전체 일치를 확인했다. [보존 근거](elecpj-native-login-source-bytes-1790-20261206.md)
