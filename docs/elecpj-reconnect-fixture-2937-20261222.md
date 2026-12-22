# E2937 — 재접속 수집의 재생 자료와 첫 재생 결과 (EL-9-80·81, 2026-12-22)

## 자료 (EL-9-80)

E2928 CPP 수집(`extracted/rc1-runtime`, 수집 실행본 `extracted/lan-deck-build`)을 `elecpj/tests/fixtures/cpp-lan-socket-input-e2937`로 포장했다(151파일).

| 역할 | 참가자 | 담은 관측 |
| --- | --- | --- |
| host | 1 | begin, settled, reconnected |
| peer | 2 | begin, settled, reconnected |
| remote | 3 | begin, settled (복구 저장 뒤 정상 종료) |
| remote2 | 3 | reconnected (시작 복구 질문에 Yes) |

- 포장: `pack-cpp-lan-socket-fixture.py --reconnect` + 기존 관측 옵션 전부, `--capture E2937`.
- 로더: `manifest.reconnect`이면 네 역할과 역할별 관측 시점을 읽는다. 호스트의 LoginBegin 송신은 4번이고, 원격의 두 프로세스는 같은 바이트를 받는다.

## 재생 (EL-9-81)

처음 세 프로세스를 기존 하네스에 태웠다. 기본 검사에는 넣지 않고 아래처럼 켤 때만 돈다.

```powershell
$env:NETSTORM_REPLAY_RECONNECT = "1"; node --test --test-name-pattern e2937 elecpj/tests/cpp-runtime-crt-start.test.mjs
```

**첫 차이:** 호스트의 1688프레임 송신(소켓 SEND, 기록의 2563번째 API, 시각 위치 310634114). 길이 1,357바이트는 같고 **9바이트(오프셋 42·43·44·45·52·53·60·62·68)가 다르다.** 두 번 실행해 같은 위치였다.

```
C++ 73 74 1e 00 2a 64 2f 74 00 00 00 00 11 ef 6c 32 7c 88 0f 00 00 00 6e 00 74 00 01 00 00 00 61 00 02 00 16
JS  73 74 1e 00 02 00 00 00 00 00 00 00 11 ef 00 00 7c 88 0f 00 00 00 00 00 00 00 01 00 00 00 00 00 02 00 16
```

(앞의 `73 74`는 이름 `SceneHost`의 끝 글자다.) 호스트의 `begin` 관측(1683프레임)은 그 앞에서 통과했다. 다른 시점과 `reconnected`까지는 진행하지 못했다.

## 검사 (2026-12-22, 사용자 중단 시점)

- 새 로더 검사를 포함한 `cpp-lan-replay-input`·`cpp-lan-action-input`: 7/7 통과. elecpj lint 오류 없음.
- 로더를 쓰는 검사 38파일 묶음(900초 제한): 131건 중 130건 통과, `cpp-runtime-crt-start` 파일은 제한 시간에 잘렸다.
- 기존 재생 8건 재실행: e2895·e2897·e2900 통과. **e2901·e2914·e2918·e2923·e2924는 미확인**(중단 요청으로 종료).

## 아직 모르는 것

- 다른 9바이트가 의미 있는 필드인지 초기화하지 않은 메모리 잔여인지 판정하지 않았다. 이전 재생(e2895~e2924)은 같은 위치를 통과한다.
- `remote2`의 별도 기동 재생과 `host`·`peer`의 `reconnected` 시점 비교는 이 차이를 판정한 뒤에 이어야 한다(EL-9-11).
