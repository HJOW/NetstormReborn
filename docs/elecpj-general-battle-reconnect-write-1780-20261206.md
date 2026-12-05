# E1780 일반 로그인 완료의 재접속 writer

제품 State7/완료를 잇는 과정에서 확인한 `EL-9e2a` 선행 의존성을 처리했다. 실제 General Front 완료 타이머에 Session의 재접속 writer를 연결했다. 현재 단위는 원문 순차 쓰기 요청·복구 전역/SP 진단의 이식이다. 고정 사용자 파일을 실제로 여는 호스트 `SavedStateFiles`/`SavedStateFileWrite`와 제품 World/HUD는 후속이다.

## 실제 본문과 경계

CPP `RawCampaignSession::Impl::WriteReconnect`와 `RawSavedStateWrite.cpp`를 직접 실행해 대조했다. RawSavedStateWrite의 최신 CPP 근거 커밋은 `4558729bdc7e40a66b0e239c75977fd178a4280e`다. 관측 TU가 현재 Session 구현을 포함하고 임시 Session 헤더의 접근 지정자만 공개한다. 본문/inline/제품 CPP는 수정하지 않았다.

- post 또는 미known이면 파일/이름/진단 장치를 요구하기 전에 반환한다. 관찰 시작/끝은 CPP wrapper처럼 자연 반환도 포함한다.
- 진단은 같은 실제 SP 저장소의 offset/추적 주소·현재 float 금액/남은 횟수·첫 분산 배열/순열과 같은 Client 표본/진단 DWORD를 사용한다. 별도 성공 표식을 만들지 않는다.
- 열린 File에 원문 순서로 magic·현재 Fort 이름256BYTE·owner/wall/SP 정수·Player1~8의 일곱 필드·현재 세 tail DWORD·loginEnd 존재를 개별 기록한다. 정상 요청은976BYTE다. Player base는 매 반복 재조회하고 현재 row는 일곱 쓰기 동안 유지한다.
- restoreOwner/subscriber와 이전 handle은 원래 조회/복사 순서로 현재 장기 물리에 쓴다. wall의 double과 SP의 float를 원문 signed64 정수부/하위DWORD로 변환하며 NaN·무한대·범위 밖은 indefinite 하위0이다.
- open 실패 전에 close하지 않는다. 열린 뒤 실패하면 같은 File만 반납하며 부분 파일/전역을 되돌리지 않는다. close가 실패해도 다시 닫지 않는다. 원문처럼 write 반환값으로 새 성공 분기를 만들지 않는다.
- 실제 General Front의 타이머 saveReconnect 콜백은 값형 File 장치를 보유한다. 원문 writer와 같은 Session을 사용하고 Front/Session 반납 뒤 콜백은 선택 전에 거부한다. 기본 웹 Front의 자연 관문/미지원 오류는 유지한다.
- 저장 Poll은 battle에서만 현재 wall을 읽고 만료 시 저장 뒤 다시 읽어10초를 예약한다. missed 주기를 반복 재생하지 않으며 저장 실패 뒤 새 예약을 쓰지 않는다.
- 관찰 실패는 실제 본문의 반환/예외를 바꾸지 않는다. observationEnd의 bool은 Native 정상 반환이며 디스크 저장 성공 표시가 아니다. JS에는 CRT/Win32 TLS 오류 상태가 없어 해당 OS 보존은 호스트 File 장치의 범위다.

이번 CPP 실행은 HJOW-Athlon에서 실제 Client/전체 Session/SP를 구성하고 외부 동기 File 요청을 메모리에서 관측했다. 게임 Run·프레임·GUI·OS 소켓/파일 쓰기·음향·원본/CD 변경은 실행하지 않았다. 실제 사용자 파일 생성/복구 성공을 검증한 단위로 합산하지 않는다.

## 관측과 교정

fixture `general-battle-reconnect-write-cpp-20261206.jsonl.gz`는32사례/32호출, 원문568,559BYTE·압축11,641BYTE다.

- 원문 SHA256: `e80ed8ee346a6fa3e954433fa8e3d0617a4a01d4c361dddd8f5817d2f93736c5`
- 압축 SHA256: `e605a4d55b825e368417cec7484e5e0cce31fa1458363afe53fe498eaae0ade6`

모든 관측 State720BYTE·Player1620BYTE·동맹/handle/Template 헤더·Core 현재/기록/캐시·모드/난수/SP·Pool/대여와 복구 DWORD/이전 이름64BYTE·Fort256BYTE·표본/진단/남은 횟수/SP 추적·두 double 원문·세 tail·구독자·쓰기/이름 조회 횟수·전체 파일/개별 write 요청·예외 순서를 마스킹 없이 비교한다.

사례는 post/미known, 점/복수 서버 진단, Fort/handle NUL 누락, 음수·큰 정수/NaN/무한대, SP 추적 불일치와7000 경계, 첫/중간/마지막 쓰기·open/close·진단/이름/wall 실패·close의 원래 예외 교체, 두 번 이름 조회, 쓰기 뒤 owner/구독자/handle·현재 row flags/checking·tail/loginEnd 변경, 관찰 시작/끝 실패와 관찰 뒤 자연 반환이다. 실제 SP/현재 getters와 부분 파일을 비교하며 기대 결과를 JS에서 합성하지 않는다. CPP stderr도 비어 있어 실제 자식 반납이 정상이다.

첫 관측 도구는 span에 배열의 fill API를 사용해 컴파일에서 중단됐고 실제 span 반복으로 수정했다. 초안 입력이 직렬화 밖 AI/Deck 토큰까지 덮어 반납 진단을 만들던 문제도 확인했다. 실제 구성된 자식 토큰은 유지하고 직렬화 필드만 명시 입력으로 바꿔 다시 수집했다. 실패/초안 자료는 자기 `elecpj/out`에 보존했다. 기존 fixture는 수정하지 않았다.

## 검증

- CPP32사례 전체·SHA/실제 Front·저장 Poll·동기 장치 관문 집중36/36: 3.8125458초. 기존 완료/준비/웹 Front 첫 관련65/65도 통과했다.
- 최종 Electron 관련84/84: 17.6027773초. 웹 관련80/80: 26.7028683초. 기존 File reader/편집·State8·준비·경계를 포함했다.
- 양쪽 lint 통과. 웹 빌드64.517초·5,928,343BYTE, Electron 빌드39.037초·6,784,073BYTE와 host 빌드10.926초 통과. 웹 전체의 번들 일치 검사도 통과했다.
- 정기 Electron 전체1,458/1,458: 399.337582초. 이어 순차 실행한 Node v26.13.0 웹 전체7,177/7,177: 466.3514756초. 실패·취소·미실행·todo는 모두0이다. 다음 정기는 Electron E1783·웹 Node26/22 E1784이며 현행 인계0.1절을 따른다.
- 관측 probe/collector/CMake·신규 재생 지원·기존 Begin 지원5파일을 Git index에서 `core.autocrlf=true`로 별도 체크아웃해 기록된 SHA와 모두 대조했다. 가역 gzip/원문 SHA와 전체 CPP stderr 부재도 확인했다.
- Electron 대응표211행은 port104/adapt25/partial5/todo64/skip12/-1, 공유 경계57파일·직접 throw29곳/15파일을 유지한다. 웹 대응표 API1,160행 오류0이다. 제품 CPP 변경은 없어 앞 단위의 제외4/대응표 밖48 판정은 유지한다.
- 신규 화면/프레임을 게시하는 단위가 아니므로 실제 창·고정 시각 검사는 실행하지 않았다. 최신 실제 고정 시각 기준은 E1774의4/4·세 화면비0픽셀이다.

## 다음 작업

EL-9e2b의 고정 사용자 파일 writer·엄격한 IPC/preload와 실제976BYTE/부분 디스크 파일·읽기/삭제 수명을 연결한다. 이후 같은 writer를 제품 World/전송 공장·HUD/입력과 정기/서버 장애 저장에 연결해 c2d2b2/e2를 닫는다. LAN 실제 왕복·MOD·메타/복구와 두 앱 검증은 각 부모에서 수행한다. 사용자 공격/포획·희생·승리 제한은 유지한다.
