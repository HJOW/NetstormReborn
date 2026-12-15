# WebGL2 미지원 별도 프로세스 시작 — WB E2407

EL-6-06의 실제 별도 프로세스 시작을 `elecpj/tools/smoke-upscale-no-webgl.mjs`로 검사했다. 새 사용자 데이터에 1920×1080 업스케일 설정을 저장한 뒤 Electron을 `--disable-webgl --disable-3d-apis --disable-gpu --disable-software-rasterizer`로 시작했다. 첫 문서에서 실제 `canvas.getContext('webgl2')`가 null임을 확인했으며 prototype 교체, 문서 재시작이나 성공값 주입은 하지 않았다.

첫 화면은 1280×720으로 복구되고 설정 파일에도 저장됐다. FSR은 꺼진 미지원 상태로 표시되고 고해상도 항목은 일곱 개의 일반 해상도 목록에서 제외됐으며, 직접 1920×1080 적용 요청도 거부됐다. 페이지 오류·콘솔 오류·관측된 HTTP 요청은 없었고 Electron은 종료0이다. 새 경로에서 두 차례 통과했으며 정식 도구의 보고서·화면은 `extracted/e2407-webgl-final/report.json`, `extracted/e2407-webgl-final/menu.png`다. 도구 실행 전 AGENTS.md의 창 실행 확인 또는 호스트 예외를 적용한다.

Electron lint·대응표·공유 경계가 통과했다. 이는 WebGL2 미지원 시작만 마친 것이며 SwiftShader 출력·다른 전투 프레임 및 안티앨리어싱 등 EV-9의 나머지는 별도로 남는다.
