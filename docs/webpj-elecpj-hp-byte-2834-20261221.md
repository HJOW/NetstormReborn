# 공유 BYTE HP 수신 수정(E2834)

WB/EL-CP1529-1을 완료했다. `raw-squid-compressed-receive.js`의 HP BYTE 복사가 성공한 직후 상위 BYTE를0으로 쓴다. 최대 HP5000을 기본 WORD로 넣은 뒤 낮은 BYTE만 덮어쓰던 결함이며, 원본에도 있는 표시 오류를 고치는11.01의 의도적 차이다. WORD 수신·최대값 생략·signed 확장·마스크/진단/앞선 부분 효과는 유지했다.

기존 행 base `96904de5`와 CPP1529 `e1a3c421c`의 해당 C++ 파일 차이가 이 한 줄뿐임을 확인했다. 실제 대응을 마친 이 행만 base를 갱신했다. 공통 Session의 `#receiveCompressedPacket`은 같은 decoder 결과를 `receiveSessionSquid`로 전달하며, Electron의 Native7ah 고정 수신기 또한 같은 Session 경로를 사용한다. 별도 Electron HP 구현이나 패킷 형식 변경은 없다.

새 검사 `remote-hit-points-roundtrip.test.mjs`는 실제 `RawSquidTransmission.write` → 압축 길이 observer → decoder → `receiveRawSquid`의 HP DWORD 저장 → `readSpriteHitPointBar`를 잇는다. 송신 패킷의 전체 기대 hex는 독립 상수로 고정했다. 새 송수신 풀과 owner 캐시를 사례마다 사용하며 HP DWORD 바깥 BYTE와 소유자도 보존한다.

| 최대 HP | 송신 HP | 수정 전 decoder | 수정 후 수신/막대 current | 형식 |
| ---: | ---: | ---: | ---: | --- |
| 5000 | 0 | 4864 | 0 | BYTE |
| 5000 | 255 | 5119 | 255 | BYTE |
| 5000 | 256 | 256 | 256 | WORD |
| 5000 | 5000 | 5000 | 5000 | 생략 |
| 5000 | -7 | -7 | -7 | signed WORD |

수정 전 새 검사5개 중2개 실패·3개 통과로 동일 결함을 재현했고 수정 후5/5다. 전체 관련 웹26/26(기존 부분 읽기 실패/owner 효과·송신·공통 수신·막대252행 포함), Node22 새 경계/압축8/8, Electron 기존 Native 송신·고정 수신/대여 등11/11이 통과했다. 양쪽 lint·production build, 웹 번들/대응표/분리12/12와 Electron 대응표/공유 경계도 통과했다. 웹 번들은6,170,575바이트이며 같은 커밋에 넣는다.

원시 로그는 `extracted/webpj-hp-2834-before.log`·`webpj-hp-2834-focus.log`·`webpj-hp-2834-node22.log`·`webpj-hp-2834-gates.log`·`elecpj-hp-2834-focus.log`다. 실제 게임 창·새 ZIP/원격 자연 교전·피해/회복·물리 HP 막대 관측을 추가하지 않았다. 그 범위는 EL-10-07과 CPP 전체 후속 배포 항목에 남긴다.

이번 비회귀1단위 뒤 차수는 Electron1/3·Node26 1/4·Node22 3/8이다. 다음은 WB/EL-CP1514-1 건설 표시의 Form 생성 전 실패 정리와 최근 CPP 잔여 대조다.
