# E1682 — CCh·공유 파일의 고정 실제 함수 표

EL-9a4d2d와 EL-9a5b3b를 `elecpj/src/root/server-components.js`의 두 최종 생성 함수로 조립한다. CCh는 E1661~1681의 모든 실제 본문 표를 생성 시 한 번 고정하고 외부 대체 operations 인자를 받지 않는다. 공유 파일은 실제 길드 조회/입력과 E1678 관리 본문을 같은 표/뉴스/저장 owner에 고정한다. 생성은 IO/등록/별도 참가자/임의 장치를 만들지 않는다.

이 생성 함수는 실제 OS 시계/allocator/주소·전송·사용자 파일 장치를 상위 owner에서 빌린다. 누락 hook/선택 실패를 빈 handler나 성공 결과로 바꾸지 않는다. 앱 서버 기동·Lifecycle/main 전체는 이 단위의 범위가 아니며 후속 EL-9a1e3이다.

```powershell
node --test elecpj/tests/root-server-components.test.mjs
```

고정 표의 실제 TCP2peer Ready→Start→EndParticipant를 독립 CPP E1668의 전체 상태/scratch/난수/입력/이벤트·두 EOF BYTE와 대조한다. 같은 고정 부모에서 실제87h 길드 생성/사용자 파일·88h 방송→관리자 SHUTUP/실제 chatlist 저장→현재 파일 재읽기를 검사한다. 함수 표 외부 교체 거부와 선택 장치 누락/저장 실패 접두도 확인한다. 집중3/3(3.151초)을 통과했다. E1681~1685 고정본 lint·Electron 전체682/682(611.6676009초), 실패·취소·미실행0을 통과했다. E1686 이후 새 본문은 미포함이다.
