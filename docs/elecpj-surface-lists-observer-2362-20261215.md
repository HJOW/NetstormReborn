# E2362 — 표면 정적 SID 목록·섬 독립 관측

기준 커밋 `e8bafdb99`. 같은 Client 장기 표면 소유자의 정적 SID 목록 여덟 개(500·30·100·256·100·16·50·20 DWORD), 개수와 비활성 꼬리 전체, 등록 헤더20칸 및 섬3204BYTE를 읽는다. 섬 padding도 보존하고 목록이 다른 물리에 결합돼 있으면 콜백을 실행하는 대신 오류로 멈춘다. count가 물리 용량보다 큰 원문도 수정하거나 미리 숨기지 않는다.

독립 C++ 프로브의 최초 및 전체 원소에 명시 입력을 쓴 두 관측은 JS 실제 자료형의 같은 입력과 원문 전체가 일치했다. 원문 SHA-256은 `4fcfcfac60c9a68e86604bda0b27b2ebc01e436f2768aea000ac310ce0c2be0d`이며 소스·라이브러리·실행본 해시는 fixture JSON에 있다. C++ Release 빌드, Node26/22 집중 및 기존 섬 런타임 검사 각 12/12, Electron lint·대응표·공유 경계가 통과했다. 빌드 로그는 `extracted/e2362-configure.log`, `extracted/e2362-build.log`다.

이 관측은 독립 입력이며 실제 Client 같은 요청 결선·세 창 LAN 수집·같은 입력 JS 재생은 아직 없다. Player별 공장 목록, ChunkMap, 배치·도장·투표·보상과 그 수명도 이 관측 범위에 포함하지 않는다. 기본 게임과 웹 공유 소스는 변경하지 않았다.

**E2364 형식 교정:** `.gitattributes`에서 원문 TSV는 `-text`, JSON은 `text eol=lf`로 지정했다. `core.autocrlf=true`와 `git checkout-index`로 만든 새 임시 체크아웃의 TSV 27,359바이트·JSON 1,405바이트가 작업 트리와 각각 바이트 일치하고, TSV SHA-256은 JSON 선언과 일치했다. 제품과 관측 원문은 바꾸지 않았으며 비회귀 작업 수에 넣지 않는다.
