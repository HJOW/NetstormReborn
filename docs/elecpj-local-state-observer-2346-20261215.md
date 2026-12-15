# E2346 — LocalState·활동 독립 관측 준비

EL-9-04의 다섯 36DWORD 상태, Zone 패킷의 NULL·미등록·살아 있는 빈 패킷·원문과 토큰 공유 관계, 41DWORD·두 BOOL·시각 10개 원시 비트, 모니터/주변음, 70개 32BYTE 시계 표본, Zone·경고·이름·주소·메타 물리, 연결 활동과 난수 보조값을 읽는다. 장치·난수·시간을 추가 호출하지 않는다. 비교기는 프로세스별 Zone 토큰 숫자 대신 NULL·별칭·상태·원문을 비교하고 원래 숫자를 남긴다. 동기화 연결 토큰은 Registry 결합 전 비0이면 미해결로 표시한다. 다른 전역의 실제 의미와 시각은 임의로 정규화하지 않는다.

창 없는 독립 C++ 실제 owner에서 초기와 서로 다른 명시 입력을 수집했다. 원문 47,391바이트의 SHA-256은 `7d45d7a5fbd00490218364a559c1098925e34dc9930ddbab1695109be61b4f8e`이며 프로브·헤더·연결 라이브러리 해시는 fixture JSON에 있다. C++ Release 빌드, 독립 C++ 원문과 JS 대조·토큰 손상·음수0/신호 NaN·별칭 비교는 Node26/22 각4/4 통과했다. Python 판독기는 C++ 원문 두 개와 손상 거부를 확인했다. Python 검사 첫 시도는 반환 문자열을 행 수로 잘못 판단해 실패했고, 반환 계약에 맞춘 재검사가 통과했다. Electron lint·대응표·공유 경계도 통과했다.

`cmake -S elecpj/tools/observed-local-state-oracle -B extracted/e2346-local-state-build -A x64`와 `cmake --build extracted/e2346-local-state-build --config Release`로 빌드한다. `node elecpj/tools/local-state-oracle.mjs EXE 새TSV`는 기존 파일을 덮어쓰지 않는다. 독립 입력은 실제 LAN 장면이 아니다. 같은 MCP 응답의 수집·보존·재생 결선, Registry와 패킷 장부·복구, EL-9-03 나머지 및 EL-9-05와 실제 세 창 같은 입력 대조는 미완료다. 제품과 공유 웹 소스는 바꾸지 않았다.
