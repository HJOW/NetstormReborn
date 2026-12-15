# 세 참가자 실제 표면 목록 수집 — WB E2374

E2373의 관측 실행본으로 같은 C++ 실행의 host·peer·remote 세 창을 각각 새 `extracted/e2374-surface-lan/<역할>/UserData`에 격리해 로컬 로비와 전투 시작을 진행했다. 사제 포획·희생이나 적 공격은 수행하지 않았다. 세 프로세스가 모두 종료0이며 사용한 원본 설정 파일의 전후 바이트가 세 역할 모두 같았다. AGENTS.md의 실행 확인 예외 호스트 `HJOW-Athlon`을 사용했다.

각 참가자의 begin·settled에서 같은 요청의 Session·Client 전역·Gameplay·하위 owner·TYPE·공간·State·Registry·표면 목록/섬을 수집했다. 표면 목록 원문 길이는 host 8,863/9,036, peer 8,879/9,036, remote 9,036/9,036바이트다. 초기 시점은 서로 다른 프레임이므로 서로 같다고 가정하지 않는다. `elecpj/tests/fixtures/cpp-lan-socket-input-e2374/`에 같은 실행의 93파일·2,599,903바이트를 보존했다(패커의 자료 본문은 92파일·2,575,438바이트이며 manifest가 추가된다).

Node26·22에서 실제 자료의 모든 압축/원문/응답 해시와 표면 목록 판독 및 관련 손상 검사가 각각 3/3, Electron lint·대응표·경계가 통과했다. `core.autocrlf=true` 임시 체크아웃에서도 93파일 SHA-256이 모두 같았다. 원본 수집·패커 로그는 `extracted/e2374-surface-lan/`, `extracted/e2374-pack.log`다.

자료 수집과 무결성은 완료했지만 같은 입력을 JS에서 재생하여 표면·상태·연결이 일치하는지는 아직 검증하지 않았다. 다른 표면 및 건설 전역도 남았다.
