# E2615 섬 Rig Gump 등록 범위 오류

- E2613의 실제 Client 장치가 Gump 등록 배열 밖 번호를 빈 항목으로 처리하던 차이를 수정했다. cpppj `RawMenuControls::BindMetaDisplayGumps`와 같이 범위 밖을 오류로 보고, 배열 안의 빈 등록은 그대로 빈 결과로 둔다.
- 실제 Client·Fort World의 섬 Rig에 범위 밖 Gump ID를 가진 종속 Form을 연결해 선택 시 오류가 발생하고 부분 변경 뒤 시험 Form이 정리되는 것을 확인했다. Node26·22 관련 각 4/4, Electron lint·빌드·대응표·경계 통과. 정상 메타 화면의 Gump·kill 종단은 EL-9-20에 남는다.
