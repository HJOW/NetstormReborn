# 타이틀 고해상도 자산 생성 — CP1442

2026-12-02 사용자 요청의 네 판본 적용 중 **자산 생성 단위**다. AGENTS.md와 세 LEFT_JOBS를 다시 읽었다. 현재/마지막 디컴파일 호스트는 HJOW-Athlon이며 원문 변경·재디컴파일은 없다. 제품 RGB 표시·실행 검증은 다음 **CP1443**에서 수행한 뒤 DN1.440·WB/EL E1603에 적용한다.

원본 639×480 GIF를 공식 Real-ESRGAN portable20220424의 일반 이미지용 `realesrgan-x4plus`, `-s 4 -t 128 -j 1:1:1`로 AMD Radeon Vega8에서 로컬 처리했다(정상 종료0). FFmpeg Lanczos로1278×960 RGB PNG를 만들고 같은 픽셀의 비압축24비트 BMP를 생성했다. 도구·모델은 `extracted/title-upscale-1442/realesrgan`에만 있으며 배포하지 않는다. 유료 API·구독·이미지 전송은 사용하지 않았다.

채택본은 [PNG 마스터](../../assets/enhanced/titleMenu-1278.png)와 [배포 BMP](../../assets/game-data/d/titleMenu2x.bmp)다. [출처·SHA-256·재현 명령](../../assets/enhanced/README.md)을 동봉했다. 원본 GIF에 있던 점무늬가 감소했고 로고 철자·실루엣·번개 위치·섬 배치를 시각 비교했다. AI의 미세 디테일 추정이 원화를 정확히 복원했다는 판정은 아니다.

같은 결과를 원본 팔레트로 양자화한 시험본(`title-indexed.gif`, Git 제외)은 하늘과 금색 로고에 넓은 색 띠가 생겨 기각했다. 따라서 제품은 기존 GIF/8비트 논리 화면을 보존하고 별도 RGB 계층을 UI 가림과 함께 최종 출력에 합치는 방식으로 구현 중이다. 메뉴 입력·기존 화면 높이 맞춤은 유지한다. **이 단위는 이미지 파일 생성 완료이며, 네 제품 적용 완료나 실행 검증 완료가 아니다.**

원시 모델 로그·4배 중간본·기각한 팔레트 비교본·보호 파일2815개 기준 해시는 `extracted/title-upscale-1442/`에 있다. 기존 원본/CD·AGENTS·fixture는 수정하지 않았다. 신규 자산만 공통 관리 경로에 추가했다.
