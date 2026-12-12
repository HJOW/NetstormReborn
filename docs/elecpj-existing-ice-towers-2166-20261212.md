# 기존 편집 지도의 아이스 타워 조사 (E2166)

사용자 지시에 따라 편집기에서 유닛이나 다리를 새로 배치하지 않는다. NB33을 조사하기 위해 `elecpj/tools/scan-existing-ice-towers.mjs`로 `originals/d`의 loose fort 433개를 읽기만 하고 출하 TYPE 해시 변환과 Chaff·Territory 저장 객체를 해석했다. 파싱 오류는 0개였고 완성/성장 아이스 TYPE 147/150이 저장된 파일 82개는 모두 State 종류 2였다.

예를 들어 `KQ2.fort`에는 기존 완성형 1개, `mewsie3.fort`에도 1개, `TEST02.fort`에는 2개가 있다. 이 중 KQ2 SHA-256은 `be799171ba9864781f404ad8f2fff0ddaeb234a19b436dfea8c1150e7b2676c9`다. 조사 JSON의 위치는 저장 청크 **내** 셀 값이며 월드 절대 좌표가 아니다. 전체 결과는 `extracted/e2166-existing-ice-final.json`이고 재생은 `node elecpj/tools/scan-existing-ice-towers.mjs <새 JSON 결과 파일>`이다. Electron lint가 통과했다.

이것은 기존 객체가 든 후보를 찾은 정적 조사다. 실제 편집 화면의 삭제 경로와 타워가 만든 섬의 상태·재저장을 아직 확인하지 않았으므로 NB33을 완료로 세지 않는다. 원본 파일과 기존 맵은 쓰거나 수정하지 않았다.
