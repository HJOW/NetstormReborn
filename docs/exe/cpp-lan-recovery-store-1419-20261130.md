# CP1419 Native976B와 복구 자료의 파일 거래

작업/마지막 디컴파일 PC는 **HJOW-Athlon**이다. 기존 정밀 디컴파일은 읽기 전용으로 대조했고 원문 변경·재디컴파일·원본/복원 게임 실행은 없었다. REA 스킬의 독립 원본/수명 검토로 정상 Fort 갱신과 Native 파일·callback 잠금 경계를 확인했다.

**5b2c2b2 저장소 기반 완료.** `LanRecoveryStore`는 명시 절대 Native 사용자 경로만 받고 생성/Session 등록에 디스크를 만들지 않는다. `NewSession`은 이전 게시 권한을 반납한다. 공급자는 같은 Session의 고정 원문/seed/로컬 오류/경로를 값으로 주며, 명시 null만 일반 저장이다. 공급자는 mutex 밖에서 읽고 세대/반납을 다시 확인한다. 실제 게임 생성/reader/재접속/Reset All 호출부 연결은5b2c3에 남았다.

실제 CRT 열기 guard는 공급자 검증→같은 저장 디렉터리의 OS 잠금→pending 기록의 flush/게시를 끝내야 true다. Native close 뒤 정상 본문/완전976B/각 CRT 성공 관측·동일 파일 내용·현재 Session/nonce를 모두 확인해 완료한다. 오류/반납은 pending을 유지한다. 일반/명시 빈 LAN/활성 LAN을 구별하고, 같은 Native Session의 전투/seed/원문/경로 변경과 오류 중지 해제를 거부한다. `Refresh`는 Native 파일이 마지막 checkpoint 그대로일 때만 로컬 오류 ID의 단조 추가를 새 세대로 게시한다.

| 명시 경로 | 역할 |
| --- | --- |
| `!state.dat` | 원본 형식976B, 기존 CRT writer 유지 |
| `!state.dat.lan` | NSLREC01/v1 pending 또는 완료 기록 |
| `!state.dat.lan.next` | 같은 디렉터리의 새 기록 |
| `!state.dat.lan.prev` | 교체 중 이전 기록 backup |
| `!state.dat.lan.lock` | Native 본문 전체를 감싸는 독점 잠금, 닫을 때 자동 삭제 |

NSLREC01은 magic8B·version u32=1·kind u32(0 pending/1 일반/2 빈 LAN/3 활성 LAN)·OS nonce16B·Native 길이 u32(0/976)·Native SHA32B·내부 자료 길이 u32/NSLCAP01·전체 본문 SHA32B다. 정수는 little endian, 최소104B·최대8,396,904B다. Native 이름256B도 Native digest에 포함된다. nonce는 OS CNG에서 얻고 Native/모드 RNG에는 쓰지 않는다.

한 기록은 `.next`를 완전히 쓰고 FlushFileBuffers/close한 뒤 같은 디렉터리에서 교체한다. 교체 실패의 next/prev는 보존하고 읽기가 둘 중 하나라도 발견하면 차단한다. `ReplaceFileW`는 실패에 따라 파일 이름 상태가 달라질 수 있어 backup과 잔여 표식을 함께 다룬다. 지원하지 않는 REPLACEFILE_WRITE_THROUGH는 사용하지 않는다. [Microsoft ReplaceFileW 문서](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-replacefilew), [MoveFileExW 문서](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-movefileexw).

읽기는 완료 기록과 정확976B의 버전/owner/이름/8행·SHA를 확인해 한 Native 사본과 내부 자료를 반환한다. LanMods의 전체 guest AST/정규화/현재 신뢰 자산 검증은 호출자가1417 decoder로 마쳐야 한다. 메타데이터와 잔여물이 모두 없을 때만 Legacy다. 자료를 모두 잃은 MOD 저장과 진짜 구형 저장은976B만으로 구별할 표식이 없다. 현재 설치 목록으로 MOD를 추정하는 fallback을 만들지 않는다.

독립 검토에서 최초 집중 실행 전에3건을 교정했다. 같은 Session의 다른 Hooks 거절 완료가 원래 잠금을 반납하던 문제는 factory Binding/정확 begin attempt 귀속으로 막았다. Store owner 만료 완료도 orphan mutex 아래 자기 거래만 반납한다. 메타데이터 삭제는 첫 삭제 전에 같은 OS 잠금을 얻고 lock 자체는 delete-on-close로 정리한다. 각 조건을 실제 Native I/O 안에서 재현하는 회귀를 추가했다.

빌드2회가 성공했고 첫 집중 실행 **42/42**(저장소16·기반18·자료8)을 통과했다. 실제 Native 일반/빈/활성 저장과 seed0·오류 추가, guard 시점 사본/잘못된 다음 context·새 Session 뒤 옛 writer, 실제975B 부분 쓰기·metadata 교체 공유 위반·완료 교체 실패/다음 저장 회복, Native 도중 반납/owner 소멸·반납 뒤 재생성 차단, 부재의 디스크0/Legacy·main 유실 잔여물/Native·기록 손상, 공급자 반납 재진입과 factory/삭제 잠금3회귀를 포함한다. 실제 게임은 실행하지 않았다. Native writer fixture는 기존 관측 검사와 공유하며 기존18사례도 통과했다.

새 창 없는 실행 파일 `cpppj/build/bin/Release/netstorm_lan_recovery_store_tests.exe`는16사례와 `--list`/`--filter`를 지원한다. 원시 자료는 `extracted/cpp-lan-recovery-store-1419/`, 판독 요약은 `cpppj/lan-recovery-store-1419.json`이다. 보호3,232파일은 전후 불변이다.

## 원본 Fort와 복구 권한의 경계

원본004b54e0(`Netstorm.c:144285`)은 Fort 이름만976B에 쓰며 본문은 별도 Changed→0044d8d0이다(`:150829`, `RawPlayerTemplateState.cpp:85`). State13은 Core/통계 등을 바꾸고 Fort를 먼저 저장한다(`:145991`, `RawLocalMissionState.cpp:73`). 976B는 별도10초 Timer/Player/장애 경로라 Fort의 정확 내용 hash를 고정하면 정상 복구도 거부할 수 있다. Fort는 원문 실제 파일 선택/읽기를 유지한다.

디스크 재시작 State9은 자기 Fort를 실제 읽어 **27h**를 보낸다(`RawCampaignSessionLogin.inc:167`). 서버는 기존 subscriber/참여 bit이면 업로드 Fort 적재·새 섬 생성을 건너뛰고 참여 Fort와 현재 World·설정·Ready를 전송한다(`RawMissionLogin.cpp:103,154`; 원본`:132697`). **63h**는 같은 World를 유지하는 State15 자체 접속이다(`Login.inc:352`). 두 경로를 구별한다.

따라서 논리 이름/976B digest/세대는 저장 묶음을 고르고, live 상대와의 battleId/최초 seed 합의는 동일 MOD 전투를 확인한다.5b2c3에서 새 프로세스 MOD를 외부 합의 없이 활성화하지 않으며 같은 프로세스의 원래 World 인수와 구별해야 한다. 검증한 Native 사본을 reader에 인계하고 원래 ID 새 VM/로컬 오류/route·Reset All/삭제를 연결한 뒤 실제 TCP 복구와 전체5b3로 이어간다. CP-MOD-5 완료 뒤 DN 계획 동기화→한/영 제작 문서 순서는 유지한다.
