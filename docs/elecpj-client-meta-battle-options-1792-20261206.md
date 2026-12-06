# E1792 장기 Client의 공통67h 옵션 수신

2026-12-06, `EL-9e1c3b2b`. CPP `ClientMetaPacketReceivers.cpp`의 마지막 변경 `a526af5e42bf5ab7d68099f057139f4800125a2c` 중 공개 `ReceiveClientMetaBattleOptions`/67h 설치를 현재 Client 전역에 연결했다. 다른 일곱 메타 수신 본문은 이 단위의 완료에 포함하지 않는다. 정기 전체 회귀까지 확인해 이 하위 단위를 마감했다. 추가 재현한 HUD 부분 실패 반납은 c3b2c에 남겨 상위 c3b2는 열어 둔다.

## 구현과 실제 UI

기존 `receiveStateBattleOptions`로 길이 진단/재조회→DWORD/남은 BYTE의 현재87BYTE 복사→현재 CS가 있으면 E1791 하위→공급 반경/제곱→현재 TYPE 비용→환불→선택된 HUD 재생성 순서를 공유한다. Session·지난 Front를 캡처하거나 Runtime을 선행 요구하지 않는다. 옵션의 범위/비용/환불 조회는 기존 `RawMissionBattleOptions`의 몸체를 공통 함수로 분리했다. TYPE 표 길이를 먼저 검사해 앞선 효과를 가리지 않는다.

67h installer는 현재 observer의 NULL/같은 함수 정체성을 보존하고 version1/mismatch0/길이ffff와 Native 진입값004b4900의 실제 F를 설치한다. E1789 Native 설치/대여 뒤에도 같은67h F가 유지되는지 검사했다. packet type이 달라도 저장된 F의 본문은 바뀌지 않는다.

현재 메타 NSInfo는 실제 UI callback을 요구한다. 저장 전투의 HUD는 실제 `UberRootGump.recreate()`를 사용한다. 같은 Client Gump에서 옛 루트·자식을 kill/cleanup하고 새 루트를 만든다. 실제 제품 검사에서 드러난 호스트 별칭 문제도 고쳤다.

- Gump 현재 루트/기본 부착 대상은 생성 중에도 현재 등록0번을 읽는다. 최종 교체 전 삭제된 옛 별칭을 읽지 않는다.
- 미니맵 scalar 소멸은 실제 controller 반납과 같은 위치에서 호스트 토큰을 해제한다.
- 생산 공장은 옛 UI 장치를 반납하고 새 UI를 현재 별칭에 공개한다. 이미 World를 가진 경우 같은 실제 Session의 메뉴 장치를 다시 대여한다.

실제 단독 LAN Start/Ready 이후, 저장 전투 선택 조건을 독립 입력으로 둔67h F 호출이 새 HUD/생산 UI를 만들고 기존 World를 보존하는지 확인했다. 새로운 Ready/성공 플래그를 만들어 시험을 통과시키지 않았다. 새 HUD의 도킹/최종 반납도 검사했다.

## CPP 공개 관측

실제 NoWorld `Client`·독립 `RawSurfaceStorage`·CS에 공개 부모를 호출했다. `noAudio`의 공개 `InitializeNativeAudio()`로 실제 이름표/비활성 Player를 준비했다. 창·프레임·소켓·음향 장치/스레드·원본 파일 변경은 없다. 초기 초안은 자산 배열 입력 크기/기본 생성 계약과 음향 초기화 관문에서 실패했고, 관측 장면을 실제 공개 초기화 계약에 맞춘 뒤 최종 수집했다.

고정 자료 `client-meta-battle-options-cpp-20261206.tsv.gz`는 **32사례·320,864BYTE 원문 / 6,229BYTE 압축**이다. 압축 SHA256은 `98553576c78c5017cc0d32aebd1d6d08317836a54b3fd9755d84c8323e50225e`, 원문 SHA256은 `a191584759c8c2841c987936ea32a85c678701df7495f50896e455c945c6253a`다. 실제 CPP/라이브러리·수집 코드·독립 JS 입력 SHA를 JSON에 보존했다. 콘솔 진단은 JSON의 diagnostics에 따로 보존한다.

길이0/1/2/3/4/5/7/86/87·88 진단/축소/예외, 짧은 source의 부분 복사, 범위/비용/환불 선택 오류, TYPE188/빈 표, 신호 NaN/상하 clamp, 저장·전투·미션 관문과 메타 master/비활성/다른 전투/NSInfo 부재/owner40/전투10을 대조했다. 전체87BYTE·모든 TYPE 비용·공급 반경/제곱 비트·환불·전체21328BYTE CS·packet/오류/진단이 일치했다. NaN 검사는 해당 프로세스의 최적화 비트 변환을 막는 기존 nan-exact를 첫 import로 사용한다.

## 검증

- 관련 Electron93/93(30.8992717초), 웹 관련28/28(1.6046844초)와 HUD6/6(0.1576119초)이 통과했다.
- 양쪽 lint, 대응표/경계 검사가 통과했다. 경계57파일·직접 throw29곳/15파일은 유지하며 netstorm/ClientUberHud 해시와 기존 throw 한 곳의 줄 번호만 갱신했다.
- Node22 v22.23.5 집중34/34(40.014147초), 실제67h→저장 전투 HUD 제품 집중1/1(7.474869초), 최종 양쪽 lint와 빌드가 통과했다. 웹 번들은5,930,587BYTE, Electron은6,853,712BYTE다.
- 정기 Electron 전체1,570/1,570(439.41571초), 실패·취소·미실행·todo0이 통과했다. 다음 정기는 E1795다. 웹 Node26 첫 전체에서 대응표2건이 실패했다. E1789의 `raw-fixed-alliance-receive.js` 분리 모듈 대응 누락1건이 공통 원인이었다. 실제 CPP `RawCampaignSession.cpp::Impl::ReceiveFixedAlliancePacket`의 기존 port 행에 모듈을 추가했으며, 기준선/행 base·상태 수치는 바꾸지 않았다. 첫 전체는7,176/7,178(543.7517393초), 실패2·취소/미실행/todo0이었다. 수정 후 대응표 집중7/7(86.2519734초)이 통과했다. 수정된 대응표로 전체 재검사하며 실패한 전체를 정기 통과로 합산하지 않는다. 수정 후 정기 웹 Node26 v26.13.0 전체7,178/7,178(537.0963155초), 실패·취소·미실행·todo0이 통과했다. 다음 Node26 정기는 E1796이다. 정기 웹 Node22 v22.23.5 전체7,178/7,178(633.9250146초), 실패·취소·미실행·todo0도 통과했다. 다음 Node22 정기는 E1800이다.

## 다음 경계

추가 정적 검토/독립 재현에서 두 번째 미니맵 생성 장치가 예외를 내면 `root.dispose()`가 삭제된 옛 별칭을 다시 Kill하는 오류를 확인했다(`external child stop` 뒤 `Gump 삭제 토큰/저장소 없음`, 현재 등록 루트8). 정상 재생성 검사와 구별하며 이 UI 부분 실패의 현재 등록 루트/호스트 별칭 반납은 새 `EL-9e1c3b2c`에서 먼저 수정한다. 상위 c3b2는 이 자식이 닫힐 때까지 완료로 표시하지 않는다.

이 API의 제품 기본표 자동 설치와 Front의 같은 F 대여는 `EL-9e1c3b3`에 남는다. 이어 실제 TCP 지연 배송에서 두 Client의 전체 Ready/반납을 검증한다. 실제 두 창 Start/전투·메타 장면·재접속은 아직 완료가 아니다. 사용자 제한에 따른 공격/포획·희생·승리 검사는 이번 단위에 포함하지 않았다.

대응표213행은 port106·adapt25·partial9·todo60·skip12·-1, root57은 port45·adapt12다. `ClientMetaPacketReceivers.cpp`는67h만 완료했으므로 partial로 유지한다.

후속: 확인한 HUD 부분 실패 반납은 [E1793](elecpj-hud-recreate-failure-1793-20261206.md)에서 세 생성 위치의 회귀 검사와 함께 수정했다.
