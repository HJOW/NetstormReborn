# E1699 — 실제 소켓 지연 FIFO (완료)

RawPacketDelay.cpp/.h(base 9580902335535eccdfbb32b25b04b32f8f108d2a)의 PacketDelayGlobals/RawPacketDelayQueue와 소켓 Poll 설치/배송 경계를 이식했다. 현재 Client의 실제 wall/random만 사용하며 별도 난수 스트림/시계는 만들지 않는다. 큐는 설치 당시 분포를 보존하고 이후 lag 선택/기본 복원/World hook 인계가 기존 큐를 초기화하지 않는다. NULL F는 선행 효과 없이 반환하며 signed bucket 난수는 고정 지연에서도 먼저 소비한다. 가변 지연에서만 두 번째 unsigned 난수를 소비한다.

최초100칸/빈칸2미만 Grow·감긴 접두 이동·선두 FIFO·엄격 deadline<now·선택 F/최초 장부 세대/선택 타입/주소/동일 connection을 보존한다. observer1은 실제 mutable packet을 변경하고 그 뒤 선언 WORD 길이만 복사한다. sender/주소/F/장부는 observer 전에 캡처한다. 큐에 등록 대여/pin/이전 Session closure를 보관하지 않고 검토된 CanonicalPacketReceiver만 허용한다. 예외는 주소/depth를 복구하고 같은 선두를 남기며 재시도는 실제 진입 수만 증가한다. callback의 Grow 뒤에도 현재 capacity로 순회한다. 반납은 미배송 F/packet만 해제하고 callback을 실행하지 않는다.

SocketPacketDispatch의 지연 입구와 LocalTcpTransport의 prepare/pump/Native1·2/Fail/반납에 연결했다. 수신 전에 큐를 먼저 배송하며 닫힘은 같은 depth0 뒤 반납한다. 실제 EOF의 지연된2번 F가 닫기 전까지 Fail은 terminate/close/free를 앞당기지 않는다. 내부 미션/Editor/웹 공통 소스는 바꾸지 않았다.

CPP console 실제 큐8관측(4분포10입력씩·선두 strict FIFO/F/주소/세대·예외 재시도·callback 안150개 게시/감긴 Grow·선언2BYTE)을 전체 대조했다. 240개 수신 순서와 queued/dispatched·시각/난수 소비도 비교한다. fixture SHA 67d7cbd9748635c47c6943e6eb05dd55c49c9434be1897a75c5b7f89d577dcd8, CPP 본문 SHA cf6c89ea51f2aeec0bc7dc2ec597d026b8c2f1c67fabfb8ea3ec38f45288e6ac, 라이브러리 SHA 2e5ec94b57cb342a78ffc0607476e700491705f8ad24b454e3f9d82d8eb42e73. MSVC19.52/VisualStudio18 2026 x64다. tools/native-packet-delay-oracle CMake와 packet-delay-oracle.mjs EXE 새TSV로 새 관측을 만들 수 있다. 게임 창/원본 게임은 실행하지 않는다.

집중16/16(0.9939476초)·관련39/39(2.3756379초)·lint를 통과했다. 실제 두 OS 소켓/MessageChannel에서 지연 packet의 저장 F/queue 인계와 EOF Native2 반납을 확인했다. 첫 분포 보존 검사는 lag3가 항상700ms bucket을 고른다는 잘못된 기대였다. C++ 관측은 weight1에서 signed draw%1=0이어서 cumulative0과 같을 때 bucket0을 유지한다. 기대를 임의 수정하지 않고 lag1의 실제107ms와 기본7ms를 구별하는 입력으로 보존 계약을 확인했다. 원문의 lag2/3 계산은 그대로 유지한다. native 도구의 서로 다른 auto 선언 타입은 빌드 단계에서 분리했다.

E1697~E1699 세 단위 묶음 Electron 전체767/767(565.3465291초), 실패/취소/미실행0을 통과했다. 검사 대상 소스/fixture를 고정하고 실제 창 시험과 병행하지 않았다. 별도 미래 단위의 미사용 구성 코덱 파일만 준비했으며 이 전체767에는 포함하지 않는다. 대응표/경계 검사도 통과했다. 다음 Electron 전체는 E1702다. 웹 정기는 E1700 Node26이다. MOD 입장/hostname·개별 bind·backlog/실제 게임 Client 결합은 남으며 LocalTcpTransport 전체는 partial이다. RawPacketDelay 단위는 port로 올렸고 전체210행은 port85·adapt21·partial4·todo87·skip12·-1이다.

Git 제외 근거는 elecpj/out/e1699-{focused-first,focused-final,related,lint,native-build,native-build-final,oracle}.log와 e1697-1699-electron-full.log다. 원본/CD·공통 웹 소스/번들·다른 세션 DN 변경은 수정하지 않았다.
