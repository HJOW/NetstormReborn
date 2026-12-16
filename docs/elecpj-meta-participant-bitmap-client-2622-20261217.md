# E2622 메타 참가자 bitmap Client·Session 결선

- 실제 일반 Fort/Editor World 설치 시 같은 Session과 외곽 지형 owner를 약한 키로 연결한다. Client bitmap 호출은 현재 Session과 Runtime을 pin하고 같은 owner의 독립14×14 생성기를 부른 뒤 정상·예외 모두 pin을 반납한다. 다른 Session이나 등록되지 않은 owner는 대체하지 않는다.
- 실제 Client·일반 Fort World에서 편집 모드 없이 두 차례 동일 bitmap, 원본 Pool·난수 보존, pin 반납과 Client 종료 후 접근 거부를 확인했다. Node26·22 일반 Fort 관련 각 9/9, Electron lint·빌드·대응표·경계 통과.
- 메타 World 생성 경로가 아직 구현되지 않아 그 Session의 owner 등록 및 20h 생성 수신의 실제 호출은 EL-9-17·20·22에 남는다. 이 시험은 합성 참가자 기록을 사용하며 메타 장면 종단이 아니다.
