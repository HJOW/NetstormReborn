# E1734 — 메타 연결20~27과 Challenge 로그인

`MetaConnectionRuntime.cpp`(대응표 기준 `958090233`)의 Run20~27과 SendChallengeLogin을 자연 Client에 연결했다. `RawChallengeLoginReply.cpp`의 고정1Dh 수신기도 이식했다. 이번 단위는 EL-9c3a4다. 일반 Fort 준비·메인 메뉴/Guide로의 상태 인계·제품 LAN 메뉴와 State19/28~33은 후속이다.

## 현재 상태와 실제 접속

같은144BYTE current/next/immediate를 사용한다. Root21은 NSInfo의79BYTE 출력, Challenge25는 현재 servers 행을 읽는다. 실제 TCP10/11 준비를 기다린 뒤에만 다음22/26을 쓴다. 원문 void Connect처럼 false 반환 자체로 성공/실패 상태를 합성하지 않는다. OS 예외·현재 명령 교체·최종 반납 뒤에는 후행 예약과 공통 확정을 진행하지 않는다.

22는 status→open 조회 뒤 닫힘/음수이면 Disconnect10·실패 안내·즉시20, pending이면 다음22, 준비되면 Root16h·즉시23이다.26은 같은11 조회 뒤 실패이면 다음38, pending이면 다음26, 준비되면 별도 Challenge1Ch·안내·즉시27이다.24는 즉시25이며27은 공통 확정만 한다.20의 다음3도 원문대로 남긴다.

## 요청과 응답

1Ch는 실제 공유 `initializeClientChatManager`를 다시 실행한 뒤300BYTE에 작성한다. 현재 subscriber(0이면FFFFFFFF)·현재 상태 필드·Core10BYTE·다시 읽은 Core 기술 합계·현재 GameData 언어의 기존 엔진 번호·실제 handle/NUL을 순서대로 사용한다. 같은11의 기존 mutable observer가 최종 길이를 확정한다. +29h DWORD는 미작성 현재 할당 입력이며 JS의 기존 `currentAllocationBytes` 적응에 따라0이다.

CD 드라이브 확인은 E1510의 `CdPresence`·`CdDirectory`·`ClientCdGlobals` 제외 판정을 따른다. 느슨한 배포 자산을 사용하는 비CD 정책으로 flags200h를 명시한다. 현재 passedDiags가0이면800h도 더한다. CD가 있다고 가정하거나 외부 유효성 검사를 다시 연결하지 않는다.

1Dh는 비NULL 빈 observer·버전1·고정 길이13·canonical `004b8ac0`으로 설치한다. sender/nullable 연결/phase/known 선행 관문을 추가하지 않는다. 로그→현재 subscriber→current 응답코드/28→버전 거부 시12/0→같은 Raw Run 순서를 보존한다. 실제 Raw Promise는 E1733 FIFO가 기다린다. 아직 없는28 부모는 오류로 남겨 로그인 뒤 메타 장면 성공을 합성하지 않는다.

## 독립 근거와 검사

창 없는 C++ 도구가 제품 `RawChallengeLoginReply.cpp`를 직접 컴파일했다. 성공·0응답코드·버전 거부·로그/버전/Run 실패·짧은 패킷7건의 전체 current144BYTE·subscriber·로그/callback 순서가 JS와 일치한다. fixture TSV와 출처 JSON에 입력·제품 소스·도구·EXE SHA-256을 기록했다.

```powershell
cmake -S elecpj/tools/native-challenge-reply-oracle -B elecpj/out/e1734-challenge-reply -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1734-challenge-reply --config Release
node elecpj/tools/challenge-reply-oracle.mjs elecpj/out/e1734-challenge-reply/Release/challenge-reply-oracle.exe 새TSV
```

실제 Netstorm/Fort 설치 fixture·보호 MessagePort·main 소켓·LocalRootService worker에서 다음을 확인했다.

- 현재 Chat manager 교체와 한국어7·Core·NUL 이름·상태 필드·flagsA00h의 실제57BYTE 요청, 서버의 성공 코드1 응답, 같은 subscriber/current28 쓰기. 앞서 확정한 phase27은 미연결28의 오류에서도 유지한다.
- 실제21→22→23/Root0Fh→24→25→26/Challenge1Ch→27→1Dh/28. 서버 목록 사용자 파일이 저장되고 일회 Root10은 서버가 닫으며 Challenge11은 유지된다.
- 실제21 OS 준비 중 최종 반납·25의 잘못된 현재 서버 행, pending/음수/닫힘과 즉시 예약, 상태 교체·OS 예외 뒤 부분 상태 보존.

초기 검사에서 존재하지 않는 존52를 입력해 서버가 원문대로 응답하지 않는 것을 확인했다. 성공 시나리오를 실제 존1로 교정했다. 준비용 편집 World의 known 초기값1과 Root 일회 소켓 닫힘도 실제 동작에 맞게 검사 전 상태/서버 수명으로 비교했다. 제품 동작을 검사 기대값에 맞춰 바꾸지 않았다.

최종 관련 Electron **90/90**(13.937137초), 웹 **65/65**(78.816381초), lint·Electron renderer/host 빌드·대응표211행·경계57파일/29곳이 통과했다. 웹 검사는 기존 Chat·Raw 동기/비동기 상태·앱 프레임·번들 신선도/분리를 포함한다. 빌드와 실제 host 번들 소비 검사는 순차로 수행했다. 정기 Electron 전체는 다음 E1735, 웹 Node26→Node22 전체는 E1736이다. 이번 단위에는 실제 게임 창을 열지 않았고 공유 웹 소스/번들은 변경하지 않았다.

Git 제외 로그는 `elecpj/out/e1734-{cpp-configure,cpp-build,focused,natural-login,connection-flow,related,lint,build}.log`와 `webpj/extracted/e1734-related.log`다. C++ 빌드는 경고/오류0이며 fixture는 `elecpj/tests/fixtures/challenge-reply-cpp-20261205.tsv`와 같은 이름의 `.json` 출처 파일이다.

## 남은 인계

현재 네트워크 상태 owner의19~38 선택 조건은 다음3→4·Guide7·버전 실패12의 실제 메뉴/World 인계와 함께 보완해야 한다. 이번 단위의20→다음3 또는12 확정 검사를 제품 메인 메뉴 복귀 완료로 세지 않는다. EL-9c3b의 일반 Fort/ClientChallengeGlobals, EL-9c3c 메뉴, EL-9d 메타28 이후, 개발/배포 두 창의 검색 재송신/만료, 메타 수송의 World 비동기 순회 인계가 남는다.
