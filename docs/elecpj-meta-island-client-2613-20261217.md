# E2613 메타 섬 Rig Client 결선

- 같은 Client의 실제 Pool·ProcessHost·Kernel과 현재 카메라·viewport·CS를 섬 Rig에 연결했다. 객체 Unpop/Pop, QA, Gump 등록 조회/삭제, World 삭제는 호출 시점의 실제 장치를 사용하고 World 삭제는 현재 Runtime을 pin한다. Client 반납 뒤 재호출은 거부한다.
- 별도 창 없이 실제 Client와 Fort World를 구성한 시험에서 Pool 객체에 Rig 부착, 같은 Rig 재사용, 실제 화면·객체 장치의 프레임 실행과 반납을 확인했다. 대상 객체의 TYPE과 참가자 참조는 시험에서 구성했으며 자연 메타 장면 입력은 아니다. Node26·22 관련 각 4/4, Electron lint·빌드·대응표·경계 통과.
- 실제 Gump 자식과 kill의 Client 종단 및 참가자 생성·메타 장면의 제품 호출은 EL-9-20·22에 남는다.
