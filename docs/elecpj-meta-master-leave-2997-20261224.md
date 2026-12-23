# E2997 메타 링 Battlemaster(CPP) 이탈 뒤 elecpj 생존 확인 (EL-CP1549-1) (2026-12-24)

작업 PC HJOW-Athlon(실행 확인 예외 호스트). 개발 실행 elecpj와 cpppj Release(제품 1555, `cpppj/build/bin/Release`), 영어, 실제 창, 같은 PC.

## 방법

`elecpj/tools/smoke-meta-cpp-cross.mjs`에 `CROSS_RING_CPP_LEAVE=1` 변형을 더했다. ring-seat 흐름에서 마지막 착석 화면 뒤 CPP가 `CROSS_RING_FRAMES`(기본 2100) 끝에 스스로 정상 종료해 링을 떠나기를 기다리고, 그 뒤 15초 동안 elecpj의 State·오류를 1초마다 기록하고 화면을 남긴다.

```
CROSS_CASE=ring-seat CROSS_LANGUAGE=1 CROSS_RING_ORDER=cpp-first CROSS_CPP_RING=297,178 CROSS_RING_CPP_LEAVE=1 CROSS_BASE_PORT=18960 node elecpj/tools/smoke-meta-cpp-cross.mjs extracted/el-cp1549-leave-1
```

`cpp-first`라 CPP가 먼저 앉아 Battlemaster가 된다. 서버는 elecpj 내장 서버다.

## 결과

- 통과. CPP 메타 State `…26,27,28,29,33`, elecpj `…37,38,26,27,28,29,33`, TCP 양끝 일치, 남은 포트 0.
- 착석 화면(2000): `CppMeta`(첫 행, 그 아래 빨간 `BATTLEMASTER`)와 `ElecMeta`가 같은 링 7.
- CPP 정상 종료(0) 뒤 15.4초: elecpj State `[33]`만, 페이지 오류·콘솔 오류 0, 화면에는 `ElecMeta` 혼자 링에 남았다.
- E2993의 방어(`master >= 0`일 때만 접속) 뒤 master가 떠나는 실제 상황에서 elecpj가 끝나지 않는다. 같은 상황의 원래 결함(CPP1549 재현: `CS 참가자40기록 물리 범위`)은 master −1 순간의 캐시 변경 분기다.

원시 화면·보고는 Git 제외 `extracted/el-cp1549-leave-1`이다.
