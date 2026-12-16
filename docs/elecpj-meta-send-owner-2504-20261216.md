# E2504 현재 메타 송신 소유자

- `NetstormNetworkClient`가 준비된 같은 `MetaConnectionRuntime`에 1fh 상태 writer와 67h 자료 인자를 전달한다. 미준비 조회는 연결을 만들지 않고 오류를 내며 종료·세대 교체도 기존 수명 관문에서 거절한다.
- 실제 Client fixture에서 미준비·동일 Runtime 전달·종료 뒤 거절을 Node 26.13.0·22.23.3 각 1/1 확인했다. Electron lint·build·대응표·경계 검사 통과. 패킷 자체의 실제 TCP 검사는 E2455 근거를 사용하며 NSInfo UI 호출자는 아직 연결하지 않았다.
