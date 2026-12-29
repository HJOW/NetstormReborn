# 21차 캠페인 스테이지 초안 수치표 (2026-12-29)

[공통 자료](../assets/keep-your-island/README.md)에서 뽑은 표다. 보통 난이도 기준이며 처치 수입은 적을 모두 전투로 파괴했을 때의 값이다. 자료를 고치면 아래 명령으로 다시 만든다.

```powershell
python tools/keep_island_check.py --table
```

- 유닛 이름 뒤의 `+숫자`는 강화 단계다. 표시가 없으면 0단계다.
- 난이도별 적 HP는 이 표의 HP 합계에 0.6 / 0.8 / 1.0 / 1.25 / 1.5를 곱한 값이다.
- 신전 HP는 5000이다. "신전 피해 합계"는 그 웨이브의 적이 모두 신전에 닿았을 때의 피해다.
- 경로 길이, 간헐천 위치, 시작 자금은 2026-12-29 사용자 요청으로 바꿨다(CM-KYIS-04). 웨이브 구성은 그대로다.
- 균형은 계산으로 잡은 초안이다. 체감 난이도는 사용자가 직접 플레이해 확인한다.

### KeepIsland1 (경로 128칸 × 1, 간헐천 4개·12000 SP, 지상 속도 2.0~3.4)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×5 | 5 | 250 | 500 | 250 | 250 |
| 2 | sunWalker×6 | 6 | 300 | 600 | 300 | 550 |
| 3 | rainWalker×2 | 2 | 400 | 400 | 250 | 800 |
| 4 | windWalker×3, sunWalker×4 | 7 | 500 | 850 | 650 | 1450 |
| 5 | sunWalker×9, windWalker×2 | 11 | 650 | 1200 | 750 | 2200 |
| 6 | rainWalker×3, sunFlyer×7 | 10 | 950 | 1300 | 725 | 2925 |
| 7 | rainWalker×4, sunWalker×8 | 12 | 1200 | 1600 | 900 | 3825 |
| 8 | windWalker×9, rainWalker×3 | 12 | 1500 | 1950 | 1725 | 5550 |
| 9 | sunWalker+2×7, sunBalloon×7 | 14 | 1820 | 2100 | 1575 | 7125 |
| 10 | sunWalker+1×12, bulf×1, sunBalloon+1×3 | 16 | 2420 | 2562 | 1385 | 8510 |

### KeepIsland2 (경로 256칸 × 1, 간헐천 5개·15000 SP, 지상 속도 2.0~3.9)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×5 | 5 | 250 | 500 | 250 | 250 |
| 2 | sunWalker×6 | 6 | 300 | 600 | 300 | 550 |
| 3 | rainWalker×2 | 2 | 400 | 400 | 250 | 800 |
| 4 | windWalker×3, sunWalker×4 | 7 | 500 | 850 | 650 | 1450 |
| 5 | sunWalker×8, windWalker×2 | 10 | 600 | 1100 | 700 | 2150 |
| 6 | rainWalker×2, sunFlyer×7 | 9 | 750 | 1100 | 600 | 2750 |
| 7 | rainWalker×3, sunWalker×7 | 10 | 950 | 1300 | 725 | 3475 |
| 8 | windWalker×9, rainWalker×2 | 11 | 1300 | 1750 | 1600 | 5075 |
| 9 | sunWalker+1×11, sunFlyer+1×8 | 19 | 1710 | 2375 | 1140 | 6215 |
| 10 | sunWalker+1×12, bulf×1, sunBalloon+1×3 | 16 | 2420 | 2562 | 1385 | 7600 |
| 11 | rainWalker×9, windWalker×9 | 18 | 2700 | 3150 | 2475 | 10075 |
| 12 | windWalker+1×10, sunBalloon+1×7 | 17 | 3060 | 3188 | 3060 | 13135 |
| 13 | sunWalker+3×8, windWalker+1×7 | 15 | 3660 | 2912 | 2060 | 15195 |
| 14 | rainWalker+1×7, sunWalker+2×9 | 16 | 3960 | 3100 | 1725 | 16920 |
| 15 | bulf×3, rainFlyer+1×7 | 10 | 4290 | 3250 | 1215 | 18135 |
| 16 | windWalker+2×11, rainWalker×9 | 20 | 5320 | 4275 | 3600 | 21735 |
| 17 | sunWalker+4×7, windWalker+2×7 | 14 | 6090 | 3325 | 2450 | 24185 |
| 18 | sunWalker+4×7, rainFlyer+2×6 | 13 | 6730 | 3550 | 1775 | 25960 |
| 19 | rainWalker+2×8, windWalker+2×9 | 17 | 8000 | 4425 | 3521 | 29481 |
| 20 | windWalker+3×7, bulf×4, windBalloon×3 | 14 | 9365 | 5900 | 3500 | 32981 |

### KeepIsland3 (경로 384칸 × 1, 간헐천 7개·21000 SP, 지상 속도 2.0~4.1)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×5 | 5 | 250 | 500 | 250 | 250 |
| 2 | sunWalker×6 | 6 | 300 | 600 | 300 | 550 |
| 3 | rainWalker×2 | 2 | 400 | 400 | 250 | 800 |
| 4 | windWalker×3, sunWalker×3 | 6 | 450 | 750 | 600 | 1400 |
| 5 | sunWalker×7, windWalker×2 | 9 | 550 | 1000 | 650 | 2050 |
| 6 | rainWalker×2, sunFlyer×5 | 7 | 650 | 900 | 500 | 2550 |
| 7 | rainWalker×3, sunWalker×6 | 9 | 900 | 1200 | 675 | 3225 |
| 8 | windWalker×7, rainWalker×2 | 9 | 1100 | 1450 | 1300 | 4525 |
| 9 | sunWalker+1×8, sunFlyer+1×5 | 13 | 1170 | 1625 | 780 | 5305 |
| 10 | sunWalker+1×8, bulf×1, sunBalloon×3 | 12 | 1820 | 1950 | 1055 | 6360 |
| 11 | rainWalker×5, windWalker×6 | 11 | 1600 | 1900 | 1525 | 7885 |
| 12 | windWalker×11, sunBalloon×8 | 19 | 1900 | 2850 | 2850 | 10735 |
| 13 | sunWalker+2×9, windWalker×7 | 16 | 2140 | 2400 | 1725 | 12460 |
| 14 | rainWalker×8, sunWalker+1×9 | 17 | 2410 | 2725 | 1540 | 14000 |
| 15 | bulf×2, sunBalloon+1×6 | 8 | 2680 | 2125 | 1330 | 15330 |
| 16 | windWalker+1×11, rainWalker×5 | 16 | 2980 | 3062 | 2605 | 17935 |
| 17 | sunWalker+3×7, windWalker+1×7 | 14 | 3360 | 2712 | 1960 | 19895 |
| 18 | sunWalker+3×8, rainFlyer+1×6 | 14 | 4020 | 3100 | 1520 | 21415 |
| 19 | rainWalker+1×8, windWalker+1×8 | 16 | 4320 | 3500 | 2640 | 24055 |
| 20 | windWalker+1×12, bulf×2, windBalloon×1 | 15 | 4415 | 3850 | 2710 | 26765 |
| 21 | sunWalker+3×10, rainBalloon+1×6 | 16 | 5160 | 4250 | 2800 | 29565 |
| 22 | rainWalker+1×10, sunWalker+3×7 | 17 | 5700 | 3900 | 2200 | 31765 |
| 23 | bulf×5, sunWalker+3×7 | 12 | 6100 | 3900 | 1325 | 33090 |
| 24 | windWalker+3×7, rainBalloon+1×7 | 14 | 6720 | 4725 | 4200 | 37290 |
| 25 | sunWalker+4×8, windWalker+2×8 | 16 | 6960 | 3800 | 2800 | 40090 |
| 26 | sunWalker+4×9, rainWalker+1×8 | 17 | 7830 | 4250 | 2325 | 42415 |
| 27 | rainWalker+2×8, windBalloon×5 | 13 | 8395 | 5400 | 2996 | 45411 |
| 28 | windWalker+3×10, bulf×4 | 14 | 9200 | 5000 | 3500 | 48911 |
| 29 | sunWalker+4×12, windWalker+3×6 | 18 | 10200 | 4800 | 3300 | 52211 |
| 30 | rainWalker+2×8, windBalloon×10, bulf+1×3 | 21 | 15990 | 10275 | 4946 | 57157 |
| 31 | bulf×9, sunWalker+4×7 | 16 | 11050 | 6250 | 2000 | 59157 |
| 32 | windWalker+4×7, rainWalker+2×7 | 14 | 12180 | 4725 | 3934 | 63091 |
| 33 | sunWalker+4×15, sunFlyer+4×10 | 25 | 13750 | 6250 | 3125 | 66216 |
| 34 | sunWalker+4×18, rainWalker+2×8 | 26 | 15020 | 6900 | 3746 | 69962 |
| 35 | rainWalker+3×9, windWalker+3×9 | 18 | 16200 | 6300 | 4950 | 74912 |
| 36 | windWalker+4×9, sunBalloon+4×6 | 15 | 16500 | 5625 | 5625 | 80537 |
| 37 | sunWalker+4×18, windWalker+4×6 | 24 | 16500 | 6750 | 4500 | 85037 |
| 38 | rainWalker+3×11, sunWalker+4×13 | 24 | 20350 | 7650 | 4375 | 89412 |
| 39 | bulf+1×9, sunBalloon+4×8 | 17 | 21760 | 8625 | 4350 | 93762 |
| 40 | windWalker+4×10, bulf+2×3, windBalloon+2×2 | 15 | 22872 | 7800 | 5211 | 98973 |

### KeepIsland4 (경로 256칸 × 2, 간헐천 6개·18000 SP, 지상 속도 2.0~3.7)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×6 | 6 | 300 | 600 | 300 | 300 |
| 2 | sunWalker×6 | 6 | 300 | 600 | 300 | 600 |
| 3 | rainWalker×2 | 2 | 400 | 400 | 250 | 850 |
| 4 | windWalker×2, sunWalker×2 | 4 | 300 | 500 | 400 | 1250 |
| 5 | sunWalker×6, windWalker×2 | 8 | 500 | 900 | 600 | 1850 |
| 6 | rainWalker×2, sunWalker×4 | 6 | 600 | 800 | 450 | 2300 |
| 7 | rainWalker×2, sunWalker×4 | 6 | 600 | 800 | 450 | 2750 |
| 8 | windWalker×4, rainWalker×2 | 6 | 800 | 1000 | 850 | 3600 |
| 9 | sunWalker×10, sunFlyer×6 | 16 | 800 | 1600 | 800 | 4400 |
| 10 | sunWalker×8, bulf×2, sunBalloon×2 | 12 | 2200 | 2100 | 950 | 5350 |
| 11 | rainWalker×4, windWalker×4 | 8 | 1200 | 1400 | 1100 | 6450 |
| 12 | windWalker×8, sunBalloon×6 | 14 | 1400 | 2100 | 2100 | 8550 |
| 13 | sunWalker+1×10, windWalker×6 | 16 | 1500 | 2150 | 1500 | 10050 |
| 14 | rainWalker×6, sunWalker×12 | 18 | 1800 | 2400 | 1350 | 11400 |
| 15 | bulf×2, sunBalloon×8 | 10 | 2400 | 2200 | 1450 | 12850 |
| 16 | windWalker×14, rainWalker×4 | 18 | 2200 | 2900 | 2600 | 15450 |
| 17 | sunWalker+2×10, windWalker×8 | 18 | 2400 | 2700 | 1950 | 17400 |
| 18 | sunWalker+2×10, rainFlyer×8 | 18 | 2800 | 3100 | 1550 | 18950 |
| 19 | rainWalker×10, windWalker×10 | 20 | 3000 | 3500 | 2750 | 21700 |
| 20 | windWalker×14, bulf×2, windBalloon×2 | 18 | 4310 | 4300 | 2950 | 24650 |
| 21 | sunWalker+2×14, rainFlyer×10 | 24 | 3740 | 4100 | 2050 | 26700 |
| 22 | rainWalker×12, sunWalker+2×8 | 20 | 3680 | 3600 | 2100 | 28800 |
| 23 | bulf×4, sunWalker+2×10 | 14 | 4800 | 3500 | 1250 | 30050 |
| 24 | windWalker+1×16, rainBalloon×10 | 26 | 4880 | 6000 | 5380 | 35430 |
| 25 | sunWalker+3×12, windWalker+1×10 | 22 | 5400 | 4275 | 3000 | 38430 |
| 26 | sunWalker+3×12, rainWalker×10 | 22 | 5600 | 4400 | 2450 | 40880 |
| 27 | rainWalker+1×10, windBalloon×4 | 14 | 6220 | 4900 | 2700 | 43580 |
| 28 | windWalker+2×14, bulf×4 | 18 | 7680 | 5150 | 3650 | 47230 |
| 29 | sunWalker+4×10, windWalker+2×8 | 18 | 8060 | 4300 | 3050 | 50280 |
| 30 | rainWalker+1×10, windBalloon×8, bulf×4 | 22 | 12040 | 9300 | 4400 | 54680 |

### KeepIsland5 (경로 114칸 × 1, 간헐천 5개·15000 SP, 지상 속도 2.0~3.4)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×4 | 4 | 200 | 400 | 200 | 200 |
| 2 | sunWalker×5 | 5 | 250 | 500 | 250 | 450 |
| 3 | rainWalker×1 | 1 | 200 | 200 | 125 | 575 |
| 4 | windWalker×2, sunWalker×2 | 4 | 300 | 500 | 400 | 975 |
| 5 | sunWalker×4, windWalker×1 | 5 | 300 | 550 | 350 | 1325 |
| 6 | rainWalker×1, sunFlyer×3 | 4 | 350 | 500 | 275 | 1600 |
| 7 | rainWalker×1, sunWalker×3 | 4 | 350 | 500 | 275 | 1875 |
| 8 | windWalker×3, rainWalker×1 | 4 | 500 | 650 | 575 | 2450 |
| 9 | sunWalker×7, sunFlyer×5 | 12 | 600 | 1200 | 600 | 3050 |
| 10 | sunWalker×6, bulf×1, sunBalloon×1 | 8 | 1200 | 1250 | 575 | 3625 |
| 11 | rainWalker×3, windWalker×3 | 6 | 900 | 1050 | 825 | 4450 |
| 12 | windWalker×5, sunBalloon×4 | 9 | 900 | 1350 | 1350 | 5800 |
| 13 | sunWalker+1×7, windWalker×4 | 11 | 1030 | 1475 | 1020 | 6820 |
| 14 | rainWalker×4, sunWalker×8 | 12 | 1200 | 1600 | 900 | 7720 |
| 15 | rainWalker×4, sunBalloon×5 | 9 | 1300 | 1550 | 1250 | 8970 |
| 16 | windWalker×10, rainWalker×3 | 13 | 1600 | 2100 | 1875 | 10845 |
| 17 | sunWalker+2×7, windWalker×6 | 13 | 1720 | 1950 | 1425 | 12270 |
| 18 | sunWalker+2×7, rainFlyer×5 | 12 | 1870 | 2050 | 1025 | 13295 |
| 19 | rainWalker×7, windWalker×8 | 15 | 2200 | 2600 | 2075 | 15370 |
| 20 | windWalker×12, bulf×1, sunBalloon+1×3 | 16 | 2540 | 2862 | 2465 | 17835 |

### KeepIsland6 (경로 256칸 × 4, 간헐천 8개·24000 SP, 지상 속도 2.0~4.1)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×6 | 6 | 300 | 600 | 300 | 300 |
| 2 | sunWalker×8 | 8 | 400 | 800 | 400 | 700 |
| 3 | rainWalker×4 | 4 | 800 | 800 | 500 | 1200 |
| 4 | windWalker×4, sunWalker×4 | 8 | 600 | 1000 | 800 | 2000 |
| 5 | sunWalker×8, windWalker×2 | 10 | 600 | 1100 | 700 | 2700 |
| 6 | rainWalker×2, sunFlyer×6 | 8 | 700 | 1000 | 550 | 3250 |
| 7 | rainWalker×4, sunWalker×8 | 12 | 1200 | 1600 | 900 | 4150 |
| 8 | windWalker×8, rainWalker×4 | 12 | 1600 | 2000 | 1700 | 5850 |
| 9 | sunWalker+1×10, sunFlyer×12 | 22 | 1500 | 2450 | 1200 | 7050 |
| 10 | sunWalker×16, bulf×2, sunBalloon×4 | 22 | 2800 | 3200 | 1650 | 8700 |
| 11 | rainWalker×8, windWalker×8 | 16 | 2400 | 2800 | 2200 | 10900 |
| 12 | windWalker×12, sunBalloon×8 | 20 | 2000 | 3000 | 3000 | 13900 |
| 13 | sunWalker+2×10, windWalker×8 | 18 | 2400 | 2700 | 1950 | 15850 |
| 14 | rainWalker×8, sunWalker+1×10 | 18 | 2500 | 2850 | 1600 | 17450 |
| 15 | bulf×4, sunBalloon×12 | 16 | 4400 | 3800 | 2300 | 19750 |
| 16 | windWalker+1×12, rainWalker×4 | 16 | 2960 | 3050 | 2660 | 22410 |
| 17 | sunWalker+2×14, windWalker×12 | 26 | 3440 | 3900 | 2850 | 25260 |
| 18 | sunWalker+2×16, rainFlyer×10 | 26 | 4060 | 4400 | 2200 | 27460 |
| 19 | rainWalker×16, windWalker×16 | 32 | 4800 | 5600 | 4400 | 31860 |
| 20 | windWalker+1×12, bulf×4, windBalloon×4 | 20 | 7980 | 6650 | 3860 | 35720 |
| 21 | sunWalker+3×10, rainBalloon×10 | 20 | 5000 | 5000 | 3500 | 39220 |
| 22 | rainWalker+1×10, sunWalker+2×12 | 22 | 5520 | 4300 | 2400 | 41620 |
| 23 | bulf×4, sunWalker+2×12 | 16 | 5120 | 3800 | 1400 | 43020 |
| 24 | windWalker+2×12, rainBalloon×12 | 24 | 6240 | 6300 | 5700 | 48720 |
| 25 | sunWalker+3×16, windWalker+2×8 | 24 | 7360 | 5000 | 3400 | 52120 |
| 26 | sunWalker+4×10, rainWalker×14 | 24 | 8300 | 5300 | 3000 | 55120 |
| 27 | rainWalker+1×12, windBalloon×4 | 16 | 6940 | 5400 | 3000 | 58120 |
| 28 | windWalker+3×8, bulf×4 | 12 | 8000 | 4400 | 2900 | 61020 |
| 29 | sunWalker+4×12, windWalker+2×10 | 22 | 9800 | 5250 | 3750 | 64770 |
| 30 | rainWalker+1×14, windBalloon×10, bulf×4 | 28 | 14790 | 11500 | 5600 | 70370 |
| 31 | bulf×8, sunWalker+3×12 | 20 | 10000 | 6400 | 2200 | 72570 |
| 32 | windWalker+3×12, rainWalker+1×12 | 24 | 11520 | 6600 | 5400 | 77970 |
| 33 | sunWalker+4×14, sunFlyer+4×10 | 24 | 13200 | 6000 | 3000 | 80970 |
| 34 | sunWalker+4×16, rainWalker+1×14 | 30 | 13840 | 7500 | 4100 | 85070 |
| 35 | rainWalker+2×16, windWalker+3×8 | 24 | 15040 | 7200 | 5392 | 90462 |
| 36 | windWalker+4×8, sunBalloon+3×12 | 20 | 16000 | 6600 | 6600 | 97062 |
| 37 | sunWalker+4×20, windWalker+3×10 | 30 | 17000 | 8000 | 5500 | 102562 |
| 38 | rainWalker+3×10, sunWalker+4×12 | 22 | 18600 | 7000 | 4000 | 106562 |
| 39 | bulf×16, sunBalloon+3×12 | 28 | 20000 | 11600 | 5600 | 112162 |
| 40 | windWalker+4×8, bulf×8, windBalloon×8 | 24 | 20440 | 11800 | 6400 | 118562 |
