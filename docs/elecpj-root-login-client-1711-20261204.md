# E1711 — Root 접속 주소·로그인 응답 선행 부품 (완료)

EL-9b7b를 b1 주소/응답, b2 현재 서버 목록/파일 저장, b3 Runtime/실제 앱 로그인으로 나눴다. 메타 장면·참가자·항해·존 하강 본문은 기존 EL-9d에 남는다. 이 단위는 b1이며 아직 실제 앱의 메타 접속 완료가 아니다.

`RootServerEndpoint.cpp` 기준 `6bff48b8bdd33350fd809c7a6a1b62eff4b4a8e4`의 좁은 BYTE 문자열/첫NUL, 80BYTE 입력 제한, 첫 성공 콜론/숫자 패턴, 실패 시 현재 기본 포트 조회, 마지막 명시 포트 덮기를 Electron 전용 `root-server-endpoint.js`로 옮겼다. `readRootServerRecord`는 출력0→첫 세미콜론→최대 크기−1/NUL 복사와 선택 subscriber의 최대79BYTE `ConfigParseLong`을 실행한다. 유효 인덱스 관문은 목록 caller에 남는다. 서버 필드/주소 문자열은 원문 BYTE 문자열 또는 Uint8Array를 받으며 UI 문장의 Unicode 정규화를 적용하지 않는다.

`RawRootLoginReply.cpp` 기준 `d97301dc5ffef7abd58a701a06efa1dc9151fd77`의 0Fh observer/수신을 `raw-root-login-reply.js`로 옮겼다. 버전 거부는 next12/+50만 쓰고, 승인 시 존 정리→선택 서버 값→network WORD 문자열 목록/저장→존/친구→현재 phase 분기를 유지한다. 10.71 compact는 버전·양수 존/비음수 친구·정확한 선언 길이가 모두 맞을 때만 선택한다. 47BYTE 존에서도 친구 위치를 3BYTE 기반으로 읽는 원문 동작과 signed char 확장·부분 쓰기·오류 이전 효과를 보존한다. 송신 observer는 세 진단 복귀 뒤 현재 필드를 다시 읽고 하위WORD 길이만 쓴다.

## 검증

`root-login-inputs.mjs`의 독립 입력38개를 CPP console public 함수와 JS 함수에 그대로 전달했다. 주소11·서버 필드7·응답15·observer5행이다. 동일 입력의 실제 출력/콜백 순서·실패 유무·현재 상태 네 칸·존 BYTE 전체를 비교한다. 79/80BYTE·명시값/설정 조회·DWORD 감김·좁은 상위BYTE·목적지 절삭, 10.78/10.71·위조 compact·버전 거부·잘린 헤더/목록/존/목적지·서버/저장 효과 실패·255BYTE 서버명·음수 개수·관찰기 진단 후 현재 필드 변경을 포함한다.

실제 관측 SHA-256은 `c4d79f908be4b92ca211561ac955e45cc9ddc06819980e36f404de1a461745e4`, 입력 바이트 SHA-256은 `196d523b6e0483ed0ed928a6a3d86993ff2cea97d4cb10e7d4a56a02e2ad0677`이다. 실제 CPP/링크 라이브러리/관측 도구/독립 입력 소스 해시는 fixture 옆 JSON에 있다. `native-client-root-login-oracle`은 MSVC19.52 x64 Release로 빌드했고, `root-login-oracle.mjs EXE 새TSV`는 기존 관측을 덮지 않는다. GUI/원본 게임/외부 네트워크는 실행하지 않았다. 기존 CCh 관측용 `native-root-login-oracle`은 원래 내용으로 보존하며 새 Client 도구는 별도 `native-client-root-login-oracle`에 둔다. 분리된 새 빌드로 다시 수집한38행·메타데이터도 fixture와 완전히 일치했다.

집중5/5·TCP/UDP/Editor/MissionNetwork/복합 조정자 포함 관련54/54(1.512초)·lint 통과. 최종 관련 로그는 Git 제외 `elecpj/out/e1711-related-final.log`다. E1709~E1711 Electron 정기 전체 회귀833/833(578.184초), 실패·취소·미실행0으로 통과했다. 전체 로그는 `elecpj/out/e1711-electron-full.log`다. 대응표210행(port88/adapt21/partial5/todo83/skip12/−1)·웹 경계57파일/직접 throw29곳·15파일도 일치했다. 다음 Electron 전체는 E1714다. WWW source/번들·원본/CD·다른 채팅 DN 변경은 수정하지 않았다.

## 다음 연결

b2는 현재 서버 목록의 읽기/추가/교체/체크섬과 사용자 `Saves/!rootservers.dat`를 보호 host 장치로 연결한다. b3는 이 두 부품을 MetaConnectionRuntime의 실제 TCP10/11·16h 요청·Pump·SharedNetwork/Client 수명과 실제 내장 Root 응답에 연결한다. Root 응답 테스트의 장치 callback은 실제 앱 UI·메타 장면 생성으로 세지 않는다. 다음 정기 웹 전체는 E1712 Node26→Node22다.
