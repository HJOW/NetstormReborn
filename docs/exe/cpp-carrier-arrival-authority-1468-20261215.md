# CP1468 / WB E2303 — 운반체 도착의 현재 권한

**CP1468 완료.** 실제 세 Client에서 채취·반납·원격 SP+200과 정상 종료를 확인했다. c2a 입력은 WB E2303에서 같은 실행 fixture로 보존하며 같은 입력 JS 재생 c2b는 미완료다. 현재/마지막 디컴파일 PC HJOW-Athlon 일치, 디컴파일 원문 변경 없음.

## 선행 관측과 가설

CP1467/E2301의 실제 골렘 이동은 peer→host의 같은18바이트 요청을 통과하고 호스트가 자원 생성·채취 통지를 보냈다. peer/remote의 마지막 수신은 `0x2d` 내용물과 `0x5b` 채취 통지이며, 두 Client 모두 비서버 할당 진단 뒤 `contained 생성 SID 범위 오류`로 종료했다. 원문은 `extracted/e2301-income-current-sender/`에 보존한다.

`CarrierArrivalState::boss`는 기본true인데 실제 Session이 현재 `Authority()->boss`에 연결하거나 갱신하지 않는다. 따라서 비서버 Client도 도착 시 서버 전용 너겟 생성 분기로 들어갈 수 있다. 실제 생성 지점을 추측만으로 우회하지 않고 현재 권한 연결 검사·원본 분기 재생·새 실제 수집으로 검증한다.

## 수정 전 검사

기존 두 판본 Native406입력과 같은 실제 하위 모듈에서 낡은 bool을 반대로 두고 현재 권한을 공급하는 집중 검사는 **224 CHECK 실패**다(`extracted/e2303-authority-before.log`). 기존 원문 기대/슬롯을 바꾸지 않았다.

실제 `ConnectBuilding`/`ConnectMotion`이 설치한 Session에서도 장기 권한을 false→true→false→true로 바꾸면 도착 상태는 **true→true→true→true**다(`extracted/e2303-session-authority-before.jsonl`). 검사에서 예전 bool을 직접 바꾸거나 결과를 맞추지 않았다. 선행 서비스의 권한 반납 뒤 같은 도착 호출 안에서 재조회하는 검사도 추가했다.

이번 선행 수정은 CarrierArrival의 권한 조회에 한정한다. 다른 이동 상태(halt·priest·cleanup)와 나머지 Gameplay 전역의 판정은 기존 d2b 잔여이며 일괄 완료로 처리하지 않는다.

## 수정·현재 확인

`CarrierArrivalState` 끝에 선택 `sharedBoss` 주소와 `Boss()` 조회를 두고 도착 본문의 각 기존 권한 판정에서 조회한다. 실제 Session은 생성 시 같은 장기 `Authority()->boss`를 연결한다. 독립 입력과 CD의 기존 bool은 공유 주소가 없을 때 그대로 사용한다. 서버 생성 규칙이나 Client의 SID 할당을 완화하지 않았다.

- 실제 Session의 수정 후 조회 **false→true→false→true** 일치(`extracted/e2303-session-authority-after.jsonl`).
- 선행 Player 조회 효과 뒤 권한을 다시 읽는 수정 전 검사는 미선택 생성 효과 예외로 실패1이었다(`extracted/e2303-authority-requery-before.log`). 완료값을 대입하지 않았다.
- 공유 JS도 같은 현재 권한 조회/Session 연결을 적용했다. 신규3검사는 수정 전0/3, 수정 후 관련 **Node26·22 각27/27**이다. 원본203입력 전체 raw와 효과 뒤 권한 반납/너겟 미생성도 대조한다.
- 웹 상태 모듈의 코드가 바뀌어 경계 목록의 해당 소스 해시만 갱신했다. 경계56파일·직접 throw28곳/15파일은 같다.

## C++ 최종 빌드·집중

- 제품 `NetstormCpp`·`NetstormRoot`·관련 집중 대상 Release 빌드 성공(`extracted/e2303-product-build.log`). 제품 EXE SHA-256 `29ccf5a739a617136cae008de524c6c5f7b85ca732fdde3aeff4b8239d8ac7b7`.
- 도착 원본/현재 권한 집중 **5/5**(기존 양판본406입력과 현재 권한406입력 포함), CHECK 실패0(`extracted/e2303-authority-after.log`).
- 실제 이동1·반복 자원 줍기1·운반체 삭제/자원 보충8, 관련 **10/10** 통과(`extracted/e2303-*-focus.log`, `extracted/e2303-carrier-related.log`).
- 새 제품 라이브러리에 probe를 다시 링크한 뒤 실제 Session 권한 조회 **0/1/0/1**, CP1467의 송신 결선도 **6/6** 재확인했다(`extracted/e2303-session-authority-final.jsonl`, `extracted/e2303-sender-final.jsonl`).

광범위 Session의 CP1467 기선 동일 실패/충돌은 이번 집중 성공으로 닫지 않는다.

## 실제 세 Client 재검증

새 관측 EXE는 `extracted/e2303-lan-scene-oracle/Release/Netstorm.exe`, SHA-256 `aed647fb0b7fb243a22ab91551c4609b00c29e4c3c6bc1f4360c4ea83a67b785`다. 결과는 `extracted/e2303-income-current-authority/result.json`에 보존했다.

- 실제 자기 Wind 신전·골렘·다리·이동 UI만 사용했다. 공격·포획·희생은 수행하지 않았다.
- 소유자2의 간헐천 SID15055(114,46) 자원 반납으로 host가 관측한 SP가 **1100→1300(+200)** 이며, 세 Client 종료는 **0/0/0**이다.
- FATAL·할당 assertion0, 각 원본 시작 설정의 존재/해시 불변 확인3/3이다.
- host의 실제 수입 최초 할당은 **1회**, frame7288·phase2·시각 호출1190610796·원문8바이트 `0103000041030000`이다. peer/remote의 정상 마감 호출 수는 각각0이다.
- host→peer 실제 수입 통지는 모두 `015a050041`이다. 현재 헤더4바이트 뒤의 미작성 다섯째 바이트`41`이 최초 할당과 동일하다. 검사를 위해0으로 초기화하지 않았다.
- 같은 실행의 시각·IO·CRT·State/SP/수입 할당·전체 관측을 WB fixture `elecpj/tests/fixtures/cpp-lan-socket-input-e2303/`의56파일·3,326,656바이트로 보존했다. 성공 관측을 다른 실행과 합치지 않았다.

따라서 CP1467 뒤의 contained 생성 오류는 기본true인 CarrierArrival 권한 사본이 원인이며, 현재 권한 연결로 실제 수입 경로까지 복구됐다. 다른 이동 상태의 권한 누락과 JS 전체 같은 입력 비교는 별도 잔여다.

## 검사 도구

기존 송신 probe에 `--authority` 선택을 추가했다. `carrier-request-probe.exe <읽기 전용 게임 자료 루트> --authority`는 창 없이 실제 Client/Session 설치 뒤 장기 권한만 바꾸고 도착 조회를 JSON으로 출력한다. 인수를 생략한 원래 송신6사례는 유지한다. 실제 수집은 새 `extracted/e2303-lan-scene-oracle/`를 사용해 E2301 실행본과 자료를 보존한다.
