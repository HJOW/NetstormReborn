# E1764 — 전투 시작 상태 패킷 수신

EL-9e1b의 `RawStateBattleStart`1a/1b와 observer를 이식했다. 같은 현재 State/전역과 선택한 외부 효과만 사용한다. 실제 Native 수신 등록·기록 FILE·TCP 정리와 State7 World 소비자는 EL-9e1c에서 연결한다.

## 원문과 경계

기준은 `cpppj/src/o/RawStateBattleStart.cpp/.h`, 마지막 커밋 `dc2d85be6e0b36d38dc0498a887815314e85aaeb`이다. checking·recordRequested는 전체 DWORD의 비영 여부를 읽으며 하위 BYTE로 절삭하지 않는다. 상태/주소·포트·Zone 쓰기는 원문 순서를 보존하고 실패 전 효과를 되돌리지 않는다.

observer는 방향0이면 NULL/짧은 입력도 읽지 않는다. 인원255 진단이 복귀하면 현재 BYTE14를 다시 읽어 `인원×71+15`를 WORD2에 쓴다. Zone 수신은 next의 주소 끝1BYTE만 지우고 상위3BYTE/재접속 필드는 남긴다. 현재 포트→실제 소유 복제 토큰→Zone 카운터 증가 뒤 현재 기록 요청/packet+10/subscriber로 파일명을 선택하고 연결10·11을 순서대로 정리한다. 복제 observer가 바꾼 값과 복제 뒤 바뀐 현재 패킷을 구별한다.

Peer 수신은 server/Zone 예약 관문을 모든 진단·패킷 접근보다 먼저 검사한다. 기록ID는 Zone의+10과 다른 packet+4다. 기록 효과가 복귀한 뒤 주소/NUL을 한 BYTE씩 현재 State+0x54에 쓰며 사전 길이 검사나20BYTE 절삭을 추가하지 않는다. 물리 범위 부족 시 이미 쓴 접두가 남는다. 현재 포트/상태7을 쓴 뒤 같은 Run을 직접 호출하며 next 예약으로 바꾸지 않는다. 기록 효과가 Run 함수를 교체하거나 Run 자체가 현재/다음 상태를 바꾸어도 후속 코드는 덮어쓰지 않는다.

## 독립 CPP 관측

원시 CPP 수신기/복제 본문을 수정 없이 직접 컴파일하고 현재 `netstorm.lib`의 실제 `PacketRegistrationTable`/`RawPacketDispatch`와 연결했다. 실제 owner·등록 대여·observer 핀과 `RawPacketCopies.Duplicate`/Acquire를 사용한다. 선행 소유 할당이 있는 경우도 포함하므로 token1 상수로 대체하지 않는다. 링크에 필요한 기존 Smacker DLL은 관측 실행 파일 옆으로 복사하지만 디코더·게임·GUI·소켓은 실행하지 않는다.

56개 공개 진입 사례는 전체 다섯 상태720BYTE·패킷600BYTE, 현재 DWORD/역할, 실제 callback/lease 관측, 발급된 모든 token의 소유 BYTE, 성공한 기록 선택과 모든 호출/예외를 기록한다. 방향·인원0/1/8/255·진단 변경/예외, checking 상위비트/29/33, NULL/빈 입력·미등록 종류·짧은 물리, 복제 전/후 변경·예외·반복·카운터 감김, Peer 관문·주소 끝/NUL·기록/Run 교체·부분 실패를 포함한다.

JS 재생은 CPP에 명시한 외부 효과만 실행하며 같은 실제 등록표/복제 장부를 사용한다. 기록/disconnect/Run은 선택/효과 경계로 관측했으며 실제 FILE/TCP/World 소비 완료로 세지 않는다. 미선택 분배기의 시계/IO는 호출되면 실패하도록 두었다. 전체 결과를 마스킹 없이 비교하고, 별도14개 입력은 비영 byteOffset·signed State 뷰와 양쪽16BYTE 보호 구역도 검사한다.

초안과 최종 JSONL은 BYTE 동일하다. SHA-256은 `4687a8b52e3921397cdfba06cb34ceea8267ff91690485d5f8e1953955e9b406`이다. 관측/재생 출처는 LF로 고정하고 직접 해시를 검사한다. CPP 소스/라이브러리/실행 파일·DLL 해시는 관측 빌드의 출처로 보존한다. 기존 fixture·원본/CD·CPP 제품 소스는 수정하지 않았다.

개발용 콘솔 관측기는 배포판에 포함하지 않는다. 기존 출력 파일을 덮지 않는 새 경로만 허용한다.

```powershell
cmake -S elecpj/tools/state-battle-start-oracle -B elecpj/out/e1764-oracle -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1764-oracle --config Release
node elecpj/tools/state-battle-start-oracle.mjs elecpj/out/e1764-oracle/Release/state-battle-start-oracle.exe 새JSONL
node --test elecpj/tests/state-battle-start.test.mjs
```

## 검증과 다음 작업

Node26 집중58/58(1.2315676초)·Node22 집중58/58(2.83711초), 일반 완료/Native Fort·패킷·등록/소유 복제·대응표/경계/웹 분리 관련63/63(12.8106121초)이 통과했다. lint의 무조건 do/while 표기1건을 현재 BYTE 조건으로 교정하고 집중 검사를 다시 통과했다. 제품 동작 순서나 fixture를 바꾸지 않았다. lint와 제품 빌드(렌더러54.609초/호스트12.926초)도 통과했다. 아직 제품 caller에 import하지 않아 Electron 번들은6,770,353BYTE로 유지된다. 공유 웹 소스/번들은 바꾸지 않았다.

정기 웹 Node26(v26.13.0) 전체7,171/7,171(620.5283165초), 실패/취소/미실행/todo0을 확인했다. 다음 웹 Node26/22 전체는 모두 E1768이다. 실제 GUI·공격/포획·희생·승리는 이 단위에서 수행하지 않았다. Git 제외 로그는 `elecpj/out/e1764-{configure,cpp-build,cpp-build-final,draft-compare,focused,node22,related,lint,build,web-node26-full}.log`다. 첫 CPP probe 빌드의 서로 다른 shared_ptr 타입을 한 auto 선언에 둔 컴파일 오류(C3538)는 두 선언으로 분리해 교정했다.

대응표211행은 port102/adapt25/partial5/todo66/skip12/-1, mp는 port21/adapt3/partial3/todo47이다. Electron 전체의 최신 근거는 E1762의1,049/1,049이며 다음 정기는 E1765다. 다음 구현은 EL-9e1c1의 실제 State7 캡처/이전 World 정리·복원이다.
