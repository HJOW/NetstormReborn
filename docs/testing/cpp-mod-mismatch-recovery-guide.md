# 실제 MOD 게임 TCP 복구 불일치 검사

`tools/cpp_mod_mismatch_recovery.py`는 정상 A 전투에서 게임이 쓴 기존 ID 복구 자료를 다른 MOD 구성의 B 전투에 실제로 복구한다. 파일 내용이나 프로토콜 선언을 변조하지 않는다. 같은 B의 원래 참가자가 정상 복구하는 양성 대조도 수행한다.

게임 실행이 가능한 Windows 검사 환경에서 사용한다. 일반 실행 확인 규칙은 AGENTS.md를 따른다. 하네스는 자체 사용자 저장과 자신이 시작한 프로세스만 관리한다. 사용자의 기존 저장이나 설치 MOD는 수집하지 않는다.

```powershell
python -X utf8 tools/cpp_mod_mismatch_recovery.py --exe cpppj/build/bin/Release/Netstorm.exe --game extracted/cpp-reset-all-1325/game --output extracted/my-mod-recovery-run --case all
```

출력 디렉터리는 새 경로여야 한다. 목록(`list`), 버전(`version`), 원문(`content`), 실행 자료(`runtime`)를 각각 지정할 수 있다. 로비/게임/상대 포트는 기본16800/16799/16801이며 서로 다른 포트로 변경할 수 있다.

먼저 실제 A의 host/bot을 시작해 정기976바이트 Native 저장과 별도 원문 기록을 얻고 둘을 정상 종료한다. 각 B에서는 동일한 B 구성으로 정상 시작한 뒤 원래 bot을 정상 종료하고, A 사용자 디렉터리의 새 복사본으로 시작 복구 질문의 Yes를 누른다. runtime 사례는 EXE가 같은 별도 실행 디렉터리의 API 주석만 변경한다. 원본 설치 파일은 건드리지 않는다.

네 거부 코드와 대상 ID, 해당 새 TCP 세대의 Native Connect/보관/큐/F 진입0, 새 프로세스의 guest 생성/등록/시작0, 살아 있는 host의 VM 계수 불변을 대조한다. 거부 뒤 실제 World 정리와 오류 창 Back 뒤에도 같은 거부 기록이 남아야 한다. 이어 원래 B 저장으로 새 프로세스를 시작해 owner2/구성/seed/VM과 공유 객체·접속부·8칸 SP를 엄격하게 대조한다. guest 생성/등록/시작은 이 정상 복구에서 각각1회여야 한다.

원문의 서버 선택 재시도로 최초 거부 뒤 새 TCP가 생길 수 있다. 정확한 최초 코드/ID를 먼저 요구하고, 뒤따른 EOF 거부(`modAdmissionClosed`)와 World 정리의 미합의 반납만 별도로 분류한다. 이 세대들도 모두 닫힘·합의 미완료·Native 접속 원문 보관/Connect/큐/F 진입0이어야 한다. 최초 거부 이전의 닫힘, 다른 원인이나 한 건의 진입도 통과시키지 않는다. 기존 로비 검사의 엄격한 사유 대조에는 이 복구 전용 분류를 적용하지 않는다.

이미 만든 A를 다른 사례에 재사용하려면 `--source-checkpoint <이전 출력/source>`를 지정한다. 같은 EXE SHA-256·포트·실행 구성과 원본 두 파일의 크기/해시를 확인한다. 제품 바이너리가 바뀌면 새 A를 만든다. 실패 출력은 보존하고 다음 시도에 새 출력 경로를 사용한다.

`result.json`과 사례별 `result.json`에 판정·지문·정상 복구 결과·프로세스 종료 코드가 저장된다. 각 프로세스 폴더에는 실제 TSV/PNG 관측, 표준 오류와 사용자 로그가 있다. `packet_execution` 행의 해석과 범위는 [진입 계수 안내](cpp-packet-execution-guide.md)를 따른다. 부재 판정은 거부된 해당 TCP 세대의 기록 범위이며 비TCP 전체 실행 부재를 뜻하지 않는다.

이 검사는 로컬 TCP의 기존 ID 복구 경로를 다룬다. 새 ID의 중도 참가나 물리 LAN·자연 플레이를 검증하지 않는다. [로비 불일치 검사](cpp-mod-mismatch-lobby-guide.md)는 별도 관문이다.
