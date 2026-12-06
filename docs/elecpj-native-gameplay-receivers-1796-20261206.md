# E1796 Native Gameplay26F와 현재 Session 진입

2026-12-06. EL-9e1c3b3b2의 수신기 하위 단위를 구현했다. 전체 TCP 로그인/두 Ready는 완료하지 않았다.

## 변경

- Electron 장기 Client 공장이 Native Gameplay26F/metadata를 설치한다. NULL/비NULL 빈 관찰기와 Path·개발자 명령·삭제·Tell·압축의 다섯 mutable 관찰기를 구분한다. 기존32h는 보존한다.
- 각 고정 F는 불변 코드값과 장기 game만 보유한다. 배송 시점에 현재 Session/전체 Runtime을 빌려 같은 본문으로 직접 전달하고 정상·예외 복귀에서 pin을 반납한다. packet.kind나 현재 등록표로 다른 본문을 조회하지 않는다.
- RawCampaignSession의 기존 삭제/감시/압축 callback을 같은 private 본문으로 분리하고26개 코드값의 공개 진입을 추가했다. 제품 Front/Carrier 등록은 실제 Native 대여 장치가 있으면 같은 F를 대여한다. 장치가 없는 웹/독립 typed 등록 순서는 유지했다.
- 웹 NativeGameplay 대응 행은 단기 Session 몫이므로 Electron 분할 원천에 별도 행을 추가했다. 총214행이며 Native 장기 송신 장치의 최초 설치/guard가 남아 새 행은 partial이다(port106·adapt25·partial10·todo60·skip12·-1). root57의 port45·adapt12는 같다.

## CPP 근거

창·게임 프레임·소켓·음향 장치를 열지 않는 공개 CPP 콘솔을 실제 netstorm.lib에 연결했다. 같은 Client/장기 game/storage를 사용하고 관측에서 선택하지 않는 외부 장치는 예외로 거부한다. originals는 읽기 전용이다.

- probe: `elecpj/tools/native-gameplay-receivers-probe.cpp`
- collector/CMake: 같은 이름의 `-oracle.mjs`, `-oracle/CMakeLists.txt`
- 고정 자료: `elecpj/tests/fixtures/native-gameplay-receivers-cpp-20261206.tsv` 및 JSON
- 216행: 기존32h 정체성1·실제 등록/같은 F 대여26·NoWorld26·전체26관찰기×6입력156·대여 거부7.
- 전체 관측은18,705바이트, SHA-256 `ba1fac10c1ac1d236d2c058d114435def56fd3fb5034bb4b942457190e516029`이다. 각 관측의 전체 BYTE·진단 원문·첫 예외를 보존했다.
- 독립 입력은 정상/방향0/진단/진단 중 물리 수정/진단 예외/빈 버퍼를 사용한다. 기존32h와26개 고정 주소·길이·버전·두 observer 종류가 일치한다.
- JSON에 CPP 본문·실제 제품 라이브러리/관측 실행 파일·디코더 DLL·probe/collector/CMake/독립 JS 입력의 SHA를 기록했다. 실제 작업 파일 SHA를 대조했으며, 관측 도구와 독립 입력은 `.gitattributes`로 LF BYTE를 고정했다.

## 검증

- Electron 관련29/29, 51.3748873초. CPP216행 대조와 실제 제품 World/26F·각 호출 중 현재 Runtime pin·예외 복귀·이전 World F가 새 Fort Session으로 전달되는 검사를 포함한다.
- 웹 관련66/66, 5.7925745초. 기존 Front·압축/삭제·개발자 명령·Tell 본문을 검사했다.
- Node22 v22.23.5 집중5/5, 12.791876초.
- 최종 제품 정상 카메라 집중1/1, 16.6893876초. packet.kind=fd인12BYTE를34h 고정 F에 전달해 실제 목표640/300·재구성 번호+1·snapshot 보존을 확인했고, 같은 검사에서 전체26F와 새 Fort Session 배송을 재검사했다.
- 대응표/공유 경계13/13, 39.5129115초. 공유 경계57파일·직접 throw29곳/15파일.
- 웹 lint 첫 실행은 추출 뒤 불필요 `storage` 변수1건을 찾았다. 변수를 제거했으며 최종 양쪽 lint/빌드는 통과했다. 웹 번들은5,933,895바이트, Electron은6,866,095바이트다. 정기 웹 Node26 v26.13.0 전체는7,181/7,181, 693.1818083초로 통과했다. 실패·취소·미실행·todo0이다. 다음 정기는 웹 Node26/22 E1800, Electron E1798이다.

## 남은 경계

실제 두 Client의 메뉴 Host/Join/Start·원래 TCP 지연 큐/타이머로 전체 Ready를 시도했다. Native26F 추가 후 상대7Ah의 고정 F 누락을 통과했지만 수신된 packet은 `017a0400`의4바이트였다. 지연 큐는 원본처럼 수신 방향0 관찰 뒤 복사 전에 방향1 관찰을 호출하므로 압축 관찰기가 머리 부족으로 거부한다. 이 검사를 약화하지 않는다.

현재 JS storage.transmission은 World의 읽기 전용 send/broadcast 장치만 사용한다. CPP RawSurfaceStorage/ClientMain은 최초 Native 장기 장치가 전체2048BYTE를 mutable observer에 보내 선언 길이를 확정한 뒤 실제 backend에 전달한다. 다음 단위는 이 장기 송신 장치/최초 설치 guard와 ProcessForm 분배의 실제 연결이다. NativeGameplay installer의 CPP UsesNativeTransmissionDevices 선행 guard도 해당 단위에서 연결한다. 이 때문에 새 Electron 대응 행과 부모 b3b2는 partial/미완료로 남긴다.

전체 두 Ready 초안과 진단 로그는 Git 제외 `elecpj/out/e1796-two-ready-draft.test.mjs`, `e1796-compressed-observer-trace.log`에 있다. 실패한 전체 Ready 초안을 기본 회귀의 성공 검사로 합산하지 않았다. 다음 송신 결선 뒤 원래 전체 시나리오를 복구해 두 Ready·Player/시드/World/HUD·이전 World·반납을 검증한다.

원본/CD·다른 채팅 변경을 수정하지 않았고 push하지 않았다. 실제 GUI는 실행하지 않았다. 공격·사제 포획/희생·승리 검사 제한을 유지한다.

관측 probe/collector/CMake/독립 JS 입력의 Git index SHA도 JSON과 모두 일치했다. 커밋 후 HEAD BYTE를 다시 확인한다.
