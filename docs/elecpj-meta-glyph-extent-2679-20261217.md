# E2679 메타 존 글리프 크기

현재 TYPE과 SHP의 첫 프레임에서 부호 있는 픽셀 폭과 높이를 읽고 각각 16·11로 0 방향 정수 절삭한 최대값을 구한다. 프레임 진단 복귀 뒤에는 해당 TYPE의 현재 SHP를 다시 조회하며 물리 부재를 성공으로 바꾸지 않는다.

cpppj `MetaSceneGlyphExtent`를 실제 `RawSurfaceStorage`에 연결한 독립 관측기의 여덟 결과와 실제 Client SHP, 진단 중 교체를 확인했다. Node 26.13.0·22.23.5 각 4/4, Electron lint·빌드·대응표·경계 통과. 실제 존 배치와 메타 장면 결선은 EL-9-20에 남는다.
