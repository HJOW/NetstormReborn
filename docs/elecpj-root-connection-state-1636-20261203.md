# E1636 — 서버 연결 번호와 반납

EL-9a2a의 ConnectionState 나머지 연결 수명 API를 옮겼다. 근거는 cpppj `ConnectionState.cpp/.h`의 `dcf0013e7a637bc1a0d05f33c0fd8d226d7eb08e`다. E1633의 최초 표/모드와 합쳐 같은 현재256/32/51표와 원문 개수/진단을 사용한다. 실제 socket/Transport는 다음 단계다.

일반 번호 검색은0칸을 제외한 현재1..255 첫 빈 번호만 조회한다. 하위 pending[-id] 직접 조회와 상위 ReadTransceiver의 특이한 signed NEG 관문을 구별하며, 유효 -1..-31의 상위 반환0도 원문 그대로다. 물리 범위 밖을 undefined/정상0으로 바꾸지 않는다.

대기 최초 초기화는 표만 지우고 pendingCount를 다시1로 쓰지 않는다. 등록은 현재 첫 빈 칸에 token→sender 음수→현재 개수 증가→상한 진단이다. sender 실패 시 앞서 쓴 슬롯은 남는다. 승격/닫기는 원문 진단이 복귀하면 같은 현재 칸0/개수 변경을 계속하며 callback의 변경/실패를 되돌리지 않는다. CloseAll은0칸도 포함하고 개수를 바꾸지 않는다.

연결 종료는 비복귀 exit 요청→대기→일반→Challenge 복합 번호/lowBYTE를 현재 표로 분배한다. 실제 exit 장치가 정상 복귀하면 후속 반납을 성공 처리하지 않고 거부한다. Windows 프로세스 핸들/Node 소켓 객체를 DWORD로 절삭하지 않으며, 표의 token을 실제 소켓 owner에 연결하는 일은 후속이다.

집중6/6(0.440초)·새 파일 lint가 통과했다. 일반0/가득 찬 표·negative/int-min/물리 경계·정확한 진단 파일/줄·최초/상한·sender 실패/현재 개수·승격/닫기 callback·전체0칸/뒤 슬롯 재조회·일반/대기/복합ID·비복귀 exit를 명시 장치 계약으로 확인했다. 새 PE 관측/CPP 실행/루프백 소켓 증거로 세지 않는다.

E1633~E1636을 고정한 묶음의 통합 Root32/32(0.910초)·Electron 전체441/441(530.294초), 최종 lint와 대응표/경계57파일·직접 throw29곳이 통과했다. 이 마감으로 네 단위의 해당 소스가 모두 커밋된다. 정기 웹 Node26도7,143/7,143(1033.459초), 실패·취소·미실행0으로 통과했다. Node22 최신은E1632의7,143/7,143(822.621초)이며 다음 정기는E1640 Node26→Node22다.

다음E1637의 주소 API/Windows inet_addr85관측·집중6은 위441 대상 확정 뒤 별도로 준비한 것으로441 수에 섞지 않는다. 실제 주소 OS 어댑터/소켓/서버 owner는 후속이다. 증거는 `elecpj/out/e1636-connection-focused.log`, `e1633-1636-root-focused-final.log`, `e1633-1636-electron-full.log`, `e1633-1636-lint-final.log`, `e1636-web-node26-full.log`다.
