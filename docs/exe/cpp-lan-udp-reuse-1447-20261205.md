# CP1447 — 실제 Root 발견·접속과 종료 경계

CP1446의 UDP 첫 bind 공유를 실제 R.exe와 Netstorm.exe 두 프로세스로 검증하면서, 기존 Native 메타 연결 경로의 compact 응답 지연 복제와 메타 그림 삭제 연결 누락도 수정한다. 작업·마지막 디컴파일 PC는 HJOW-Athlon이다. 기존 디컴파일 결과를 사용했고 원문 변경·재디컴파일·원본 실행은 없다.

## 원본과의 차이 및 실제 수정

- **UDP 첫 bind 공유:** CP1446의 Windows 10/11 호환 변경을 유지한다. TCP listener와 기존 bind 실패 뒤 재시도·오류 보고·Close는 원문대로다.
- **완성 compact 응답의 지연 복제:** 원문 Client 관찰기는 송신 방향1에서 존1개당47BYTE로 길이를 쓴다. 제공 R의 10.71 응답은 존3BYTE이며 기존 CPP 수신기는 이 형식을 지원했다. 지연 큐도 복제 전에 observer1을 호출하므로 실제28BYTE 응답의 길이가72로 바뀌고 예외가 났다. `ObserveCompatibleRootLoginReply`는 실제 길이=선언 길이이며 기존 strict10.71 compact 판정을 만족한 완성 응답에서만 길이를 보존한다. 원문 `ObserveRootLoginReply`와 넓은 송신 scratch의47BYTE 계산, 지연 FIFO·고정 F 배송은 유지한다. EL E1713의 동일한 호환 처리를 적용했다([EL 원인·기존 CPP 재현](../elecpj-meta-connection-1713-20261204.md)).
- **메타 그림 공통 삭제:** 로그인 뒤 종료에서 `effect=0 sid=14 type=108`의 파생 삭제 미연결을 확인했다. `RawCampaignLifetimeBindings`의 공통 삭제 대상에 TYPE108/109/161과 실제 VT `0050c9f0`의 조합만 추가한다. 원본 생성자 `00479180`과 `AssetDeletionVtables.inc`의 +14=`004b0950`·+18=`004b0840`을 대조했고 기존 가상 삭제·Pre/Post·SID 반납 본문을 사용한다. 빈 성공 처리나 임시 World로 대신하지 않는다.
- **오류 문맥:** 지연 패킷 오류에 타입·선택 타입·선언/물리 길이를, 미연결 삭제 오류에 효과·SID·TYPE를 추가한다.

## 검증 진입점

현재11.01 일반 LAN 메뉴는 직접 대기실을 사용하므로 Native 서버 검색 상태34/35에 자연 메뉴로 들어가지 않는다. CLI UI script 전용 `test-local-server-search / local`을 추가해 **일반 Fort State4/6에서만** 실제 다음19·로컬 서버 선택을 예약한다. 이후 실제 State34~38·UDP66h 발견·TCP 로그인·서버 생성은 제품 본문이 수행한다. MCP에서는 이 검사 동작을 거부하며 월드·ACK·검색 결과·승리 상태는 주입하지 않는다. 이 검사를 일반 메뉴의 자연 검색 동선 검증으로 세지 않는다.

`tools/cpp_root_discovery.py`는 설치 사본과 전용 사용자 홈을 만들고 실제 두 프로세스의 OS TCP/UDP 소유·목적지·상태와 CLI 보고·BMP·원시 로그를 보존한다. Python `psutil`은 개발 검사에만 필요하다. 입력과 종료는 유한 프레임의 제품 CLI가 수행한다. 서버는 검사 종료 후 도구가 생성·추적한 PID만 강제 정리하며 정상 종료0으로 세지 않는다. 실제 두 PC·물리 LAN은 사용자 확인 범위로 남긴다.

```powershell
python -X utf8 tools/cpp_root_discovery.py --exe cpppj/build/bin/Release/Netstorm.exe --root cpppj/build/bin/Release/R.exe --game extracted/cpp-reset-all-1325/game --output extracted/new-root-prestarted --mode prestarted
python -X utf8 tools/cpp_root_discovery.py --exe cpppj/build/bin/Release/Netstorm.exe --root cpppj/build/bin/Release/R.exe --game extracted/cpp-reset-all-1325/game --output extracted/new-root-launch --mode launch --port 18730
```

결과 경로는 없는 새 경로여야 한다. prestarted는 실제 R의 UDP bind를 OS에서 확인한 뒤 Client를 시작한다. launch는 서버 없이 시작해 State37의 제품 서버 실행과38의 자기 주소 접속을 검사한다. 두 모드 모두 TCP ESTABLISHED와 State26/28/29/33·Client 종료0을 요구하고, prestarted는34/35/36, launch는34/35/37/38도 요구한다. 검사 설정·사본 외 파일은 변경하지 않는다.

## 최초 실패와 교정

- `cpp-udp-reuse-1447-prestarted/`: 새 Fort가4 대신6에 머무는 정상 계약을 검사 진입점이 거부했다. 허용을 일반 Fort4/6으로 고쳤다.
- `prestarted-2/`·`prestarted-3/`: 실제 UDP 발견·TCP 로그인 뒤 compact 지연 길이 초과. `prestarted-3`에서 타입15·선택15·선언72·물리28을 기록했다.
- `prestarted-4/`·`prestarted-5/`: compact 수정 뒤 정상 로그인 대기·TCP 연결을 유지했으나 종료의 메타 그림 삭제에서 실패했다.
- `launch-1/`: 실제 내부 서버 실행·접속 뒤 TYPE108 PreDestroy 미연결을 기록했다. 도구의 OS 조회/Client 종료 경합도 발견해 종료된 자기 자식의 소켓 조회를 빈 목록으로 처리하고 실제 종료 코드를 따로 수집하도록 고쳤다.
- 새 지연 집중 검사 최초4건 중3통과·분배 장치 누락1실패. 검사 장치를 보완한 뒤4/4 통과했다. 제품의 지연 배송/관찰기 동작을 약화하지 않았다.

원시 경로는 모두 Git 제외 `extracted/` 아래다. 이전 실패를 최종 성공으로 덮지 않는다.

## 최종 결과

`NetstormCpp`·`NetstormRoot` Release 빌드 종료0·경고/오류0이다. 최종 관련 집중 검사는 **13/13 통과**(실제 Winsock5·compact 관찰기/지연4·기존 수명4, 마지막 수명 사례에 메타3TYPE 생성/삭제/Pre/Post/SID 반납 포함)다. 전체 솔루션·미션 전수·배포 ZIP 관문은 반복하지 않았다.

집중 검사 실행 파일은 배포 제품이 아닌 개발 도구다. 아래처럼 인자 없이 실행하면 각 대상 전체를 검사하며, `--list`는 목록만, `--filter <부분이름>`은 일치하는 사례만 실행한다. 모두 별도 게임 창을 열지 않는다.

```powershell
cpppj/build/bin/Release/netstorm_root_socket_tests.exe
cpppj/build/bin/Release/netstorm_root_reply_delay_tests.exe
cpppj/build/bin/Release/netstorm_campaign_lifetime_tests.exe
```

| 실제 검사 | 결과·근거(`extracted/` 아래) |
| --- | --- |
| 수정 서버 선실행 | `cpp-udp-reuse-1447-prestarted-final/`: 서버 PID2104의 TCP18720·UDP18721 선점 뒤 실제34→35→36→26→28→29→33, 메타맵 화면·자기 이름 표시, Client 종료0. |
| 서버 없는 상태에서 제품 내부 실행 | `cpp-udp-reuse-1447-launch-final/`: 실제34→35→37→38→26→28→29→33, 제품이 생성한 R PID18820과 TCP18730 연결·Client 종료0. |
| 수정 전 R 음성 대조 | `cpp-udp-reuse-1447-before-negative/`: 같은 최종 Client로 옛 R 선실행 시34에서 연결 토큰 오류·Client 종료1·TCP 미성립. 성공 관문에 포함하지 않으며 변경 전후 차이를 확인한 음성 대조다. |
| 기존 직접 TCP 대기실 | `cpp-udp-reuse-1447-direct-lobby/`: 기존 상대 봇의 실제 두 참가자 명단·simulconnect1·서로 다른 게임 포트18879/18881·두 정상 종료0, `passed:true`. |

최종 두 Native 실행의 저장된 OS 관측에서 **Client local/remote와 자기 R accepted 소켓의 remote/local가 각각 일치**함도 대조했다. 도구의 후속 성공 조건에도 이 양끝 대조(`tcpPaired`)를 넣었다. 조건 확인에는 기존 최종 실행의 원시 관측을 사용했고 제품을 다시 실행하지 않았다. R은 각 도구가 자기 PID만 강제 정리했다(선실행 exit1·내부 실행 exit15, 정상 종료0으로 세지 않음). 마지막 OS 확인에서 남은 Netstorm/R 프로세스는 없었다.

최종 보호 검사 `cpp-udp-reuse-1447-protected-final.json`은 AGENTS.md·README.md 전체·originals/originalCD·기존 fixture **2,816파일 변경0**이다. 실제 사용자 저장소는 사용하지 않았고 원본 옵션 복원도 필요하지 않았다. 포획·희생·특정 공격·승리·사람 플레이는 수행하지 않았다.

| 최종 Release 파일 | SHA-256 |
| --- | --- |
| `cpppj/build/bin/Release/R.exe` | `4d5f19b706c69f63cd409f9a1a018eb95878f4e904b9673f48be8e9322d91759` |
| `cpppj/build/bin/Release/Netstorm.exe` | `8c22142dc6347a481b0e77b037ef5a5d61a353c92db65cc5a7e7399a61fecebb` |

다음 배포 ZIP은 위 R.exe를 사용한다. 기존 최신 ZIP1431(제품1428)은 바꾸지 않았다. 기계 판독 요약은 [lan-udp-reuse-1447.json](../../cpppj/lan-udp-reuse-1447.json)에 있다. **CP-UDPREUSE-1~2 완료**이며 실제 두 PC의 발견·물리 LAN과 사용자 직접 확인 항목은 기존대로 남긴다.

## 다른 판본 후속

DN의 `ClientRootLoginReply.Install`은 아직 원문 관찰기만 등록하므로 `DN-CP1447-1`로 strict compact 지연 복제를 등록했다. 메타 수명은 대응 이식 단계의 `DN-CP1447-2`다. EL은 compact E1713·UDP 공유 E1721을 이미 반영했으며, 공유 `raw-campaign-lifetime-bindings.js`의 메타 TYPE/VT 조합 미반영은 `EL-CP1447-META`로 대조·검증하도록 등록했다. WB는 메타 LAN 화면이 없지만 공유 코어를 바꾸면 WB/EL 양쪽 검사가 필요하다. 서버 배포와 교차 접속은 최종 CP1447 R.exe를 사용한다.
