# 21차 캠페인 스테이지 초안 수치표 (2026-12-29)

[공통 자료](../assets/keep-your-island/README.md)에서 뽑은 표다. 보통 난이도 기준이며 처치 수입은 적을 모두 전투로 파괴했을 때의 값이다. 자료를 고치면 아래 명령으로 다시 만든다.

```powershell
python tools/keep_island_check.py --table
```

- 유닛 이름 뒤의 `+숫자`는 강화 단계다. 표시가 없으면 0단계다.
- 난이도별 적 HP는 이 표의 HP 합계에 0.6 / 0.8 / 1.0 / 1.25 / 1.5를 곱한 값이다.
- 신전 HP는 5000이다. "신전 피해 합계"는 그 웨이브의 적이 모두 신전에 닿았을 때의 피해다.
- 경로 길이, 간헐천 위치, 시작 자금은 2026-12-29 사용자 요청으로 바꿨다(CM-KYIS-04). 적의 수는 같은 날 3배로 늘렸고 30마리가 넘는 웨이브는 세 조로 나뉜다(CM-KYIS-08). 표는 조를 합친 값이다. HP 합계에는 웨이브마다 6%씩 느는 보너스가 들어 있다(CM-KYIS-10).
- 균형은 계산으로 잡은 초안이다. 체감 난이도는 사용자가 직접 플레이해 확인한다.

### KeepIsland1 (경로 128칸 × 1, 간헐천 8개·24000 SP, 지상 속도 2.0~3.4)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×15 | 15 | 750 | 1500 | 750 | 750 |
| 2 | sunWalker×18 | 18 | 954 | 1800 | 900 | 1650 |
| 3 | rainWalker×6 | 6 | 1344 | 1200 | 750 | 2400 |
| 4 | windWalker×9, sunWalker×12 | 21 | 1770 | 2550 | 1950 | 4350 |
| 5 | sunWalker×27, windWalker×6 | 33 | 2418 | 3600 | 2250 | 6600 |
| 6 | rainWalker×9, sunFlyer×21 | 30 | 3705 | 3900 | 2175 | 8775 |
| 7 | rainWalker×12, sunWalker×24 | 36 | 4896 | 4800 | 2700 | 11475 |
| 8 | windWalker×27, rainWalker×9 | 36 | 6390 | 5850 | 5175 | 16650 |
| 9 | sunWalker+2×21, sunBalloon×21 | 42 | 8085 | 6300 | 4725 | 21375 |
| 10 | sunWalker+1×36, bulf×3, sunBalloon+1×9 | 48 | 11193 | 7688 | 4155 | 25530 |

### KeepIsland2 (경로 256칸 × 1, 간헐천 10개·30000 SP, 지상 속도 2.0~3.9)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×15 | 15 | 750 | 1500 | 750 | 750 |
| 2 | sunWalker×18 | 18 | 954 | 1800 | 900 | 1650 |
| 3 | rainWalker×6 | 6 | 1344 | 1200 | 750 | 2400 |
| 4 | windWalker×9, sunWalker×12 | 21 | 1770 | 2550 | 1950 | 4350 |
| 5 | sunWalker×24, windWalker×6 | 30 | 2232 | 3300 | 2100 | 6450 |
| 6 | rainWalker×6, sunFlyer×21 | 27 | 2925 | 3300 | 1800 | 8250 |
| 7 | rainWalker×9, sunWalker×21 | 30 | 3876 | 3900 | 2175 | 10425 |
| 8 | windWalker×27, rainWalker×6 | 33 | 5538 | 5250 | 4800 | 15225 |
| 9 | sunWalker+1×33, sunFlyer+1×24 | 57 | 7581 | 7125 | 3420 | 18645 |
| 10 | sunWalker+1×36, bulf×3, sunBalloon+1×9 | 48 | 11193 | 7688 | 4155 | 22800 |
| 11 | rainWalker×27, windWalker×27 | 54 | 12960 | 9450 | 7425 | 30225 |
| 12 | windWalker+1×30, sunBalloon+1×21 | 51 | 15249 | 9562 | 9180 | 39405 |
| 13 | sunWalker+3×24, windWalker+1×21 | 45 | 18894 | 8738 | 6180 | 45585 |
| 14 | rainWalker+1×21, sunWalker+2×27 | 48 | 21156 | 9300 | 5175 | 50760 |
| 15 | bulf×9, rainFlyer+1×21 | 30 | 23685 | 9750 | 3645 | 54405 |
| 16 | windWalker+2×33, rainWalker×27 | 60 | 30324 | 12825 | 10800 | 65205 |
| 17 | sunWalker+4×21, windWalker+2×21 | 42 | 35805 | 9975 | 7350 | 72555 |
| 18 | sunWalker+4×21, rainFlyer+2×18 | 39 | 40791 | 10650 | 5325 | 77880 |
| 19 | rainWalker+2×24, windWalker+2×27 | 51 | 49926 | 13275 | 10563 | 88443 |
| 20 | windWalker+3×21, bulf×12, windBalloon×9 | 42 | 60126 | 17700 | 10500 | 98943 |

### KeepIsland3 (경로 384칸 × 1, 간헐천 14개·42000 SP, 지상 속도 2.0~4.1)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×15 | 15 | 750 | 1500 | 750 | 750 |
| 2 | sunWalker×18 | 18 | 954 | 1800 | 900 | 1650 |
| 3 | rainWalker×6 | 6 | 1344 | 1200 | 750 | 2400 |
| 4 | windWalker×9, sunWalker×9 | 18 | 1593 | 2250 | 1800 | 4200 |
| 5 | sunWalker×21, windWalker×6 | 27 | 2046 | 3000 | 1950 | 6150 |
| 6 | rainWalker×6, sunFlyer×15 | 21 | 2535 | 2700 | 1500 | 7650 |
| 7 | rainWalker×9, sunWalker×18 | 27 | 3672 | 3600 | 2025 | 9675 |
| 8 | windWalker×21, rainWalker×6 | 27 | 4686 | 4350 | 3900 | 13575 |
| 9 | sunWalker+1×24, sunFlyer+1×15 | 39 | 5187 | 4875 | 2340 | 15915 |
| 10 | sunWalker+1×24, bulf×3, sunBalloon×9 | 36 | 8418 | 5850 | 3165 | 19080 |
| 11 | rainWalker×15, windWalker×18 | 33 | 7680 | 5700 | 4575 | 23655 |
| 12 | windWalker×33, sunBalloon×24 | 57 | 9462 | 8550 | 8550 | 32205 |
| 13 | sunWalker+2×27, windWalker×21 | 48 | 11037 | 7200 | 5175 | 37380 |
| 14 | rainWalker×24, sunWalker+1×27 | 51 | 12864 | 8175 | 4620 | 42000 |
| 15 | bulf×6, sunBalloon+1×18 | 24 | 14790 | 6375 | 3990 | 45990 |
| 16 | windWalker+1×33, rainWalker×15 | 48 | 16986 | 9188 | 7815 | 53805 |
| 17 | sunWalker+3×21, windWalker+1×21 | 42 | 19761 | 8138 | 5880 | 59685 |
| 18 | sunWalker+3×24, rainFlyer+1×18 | 42 | 24354 | 9300 | 4560 | 64245 |
| 19 | rainWalker+1×24, windWalker+1×24 | 48 | 26952 | 10500 | 7920 | 72165 |
| 20 | windWalker+1×36, bulf×6, windBalloon×3 | 45 | 28338 | 11550 | 8130 | 80295 |
| 21 | sunWalker+3×30, rainBalloon+1×18 | 48 | 34056 | 12750 | 8400 | 88695 |
| 22 | rainWalker+1×30, sunWalker+3×21 | 51 | 38658 | 11700 | 6600 | 95295 |
| 23 | bulf×15, sunWalker+3×21 | 36 | 42456 | 11700 | 3975 | 99270 |
| 24 | windWalker+3×21, rainBalloon+1×21 | 42 | 47985 | 14175 | 12600 | 111870 |
| 25 | sunWalker+4×24, windWalker+2×24 | 48 | 50952 | 11400 | 8400 | 120270 |
| 26 | sunWalker+4×27, rainWalker+1×24 | 51 | 58725 | 12750 | 6975 | 127245 |
| 27 | rainWalker+2×24, windBalloon×15 | 39 | 64467 | 16200 | 8988 | 136233 |
| 28 | windWalker+3×30, bulf×12 | 42 | 72312 | 15000 | 10500 | 146733 |
| 29 | sunWalker+4×36, windWalker+3×18 | 54 | 82008 | 14400 | 9900 | 156633 |
| 30 | rainWalker+2×24, windBalloon×30, bulf+1×9 | 63 | 131460 | 30825 | 14838 | 171471 |
| 31 | bulf×27, sunWalker+4×21 | 48 | 92820 | 18750 | 6000 | 177471 |
| 32 | windWalker+4×21, rainWalker+2×21 | 42 | 104496 | 14175 | 11802 | 189273 |
| 33 | sunWalker+4×45, sunFlyer+4×30 | 75 | 120450 | 18750 | 9375 | 198648 |
| 34 | sunWalker+4×54, rainWalker+2×24 | 78 | 134274 | 20700 | 11238 | 209886 |
| 35 | rainWalker+3×27, windWalker+3×27 | 54 | 147744 | 18900 | 14850 | 224736 |
| 36 | windWalker+4×27, sunBalloon+4×18 | 45 | 153450 | 16875 | 16875 | 241611 |
| 37 | sunWalker+4×54, windWalker+4×18 | 72 | 156420 | 20250 | 13500 | 255111 |
| 38 | rainWalker+3×33, sunWalker+4×39 | 72 | 196581 | 22950 | 13125 | 268236 |
| 39 | bulf+1×27, sunBalloon+4×24 | 51 | 214113 | 25875 | 13050 | 281286 |
| 40 | windWalker+4×30, bulf+2×9, windBalloon+2×6 | 45 | 229176 | 23400 | 15633 | 296919 |

### KeepIsland4 (경로 256칸 × 2, 간헐천 12개·36000 SP, 지상 속도 2.0~3.7)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×18 | 18 | 900 | 1800 | 900 | 900 |
| 2 | sunWalker×18 | 18 | 954 | 1800 | 900 | 1800 |
| 3 | rainWalker×6 | 6 | 1344 | 1200 | 750 | 2550 |
| 4 | windWalker×6, sunWalker×6 | 12 | 1062 | 1500 | 1200 | 3750 |
| 5 | sunWalker×18, windWalker×6 | 24 | 1860 | 2700 | 1800 | 5550 |
| 6 | rainWalker×6, sunWalker×12 | 18 | 2340 | 2400 | 1350 | 6900 |
| 7 | rainWalker×6, sunWalker×12 | 18 | 2448 | 2400 | 1350 | 8250 |
| 8 | windWalker×12, rainWalker×6 | 18 | 3408 | 3000 | 2550 | 10800 |
| 9 | sunWalker×30, sunFlyer×18 | 48 | 3552 | 4800 | 2400 | 13200 |
| 10 | sunWalker×24, bulf×6, sunBalloon×6 | 36 | 10164 | 6300 | 2850 | 16050 |
| 11 | rainWalker×12, windWalker×12 | 24 | 5760 | 4200 | 3300 | 19350 |
| 12 | windWalker×24, sunBalloon×18 | 42 | 6972 | 6300 | 6300 | 25650 |
| 13 | sunWalker+1×30, windWalker×18 | 48 | 7746 | 6450 | 4500 | 30150 |
| 14 | rainWalker×18, sunWalker×36 | 54 | 9612 | 7200 | 4050 | 34200 |
| 15 | bulf×6, sunBalloon×24 | 30 | 13248 | 6600 | 4350 | 38550 |
| 16 | windWalker×42, rainWalker×12 | 54 | 12540 | 8700 | 7800 | 46350 |
| 17 | sunWalker+2×30, windWalker×24 | 54 | 14124 | 8100 | 5850 | 52200 |
| 18 | sunWalker+2×30, rainFlyer×24 | 54 | 16962 | 9300 | 4650 | 56850 |
| 19 | rainWalker×30, windWalker×30 | 60 | 18720 | 10500 | 8250 | 65100 |
| 20 | windWalker×42, bulf×6, windBalloon×6 | 54 | 27672 | 12900 | 8850 | 73950 |
| 21 | sunWalker+2×42, rainFlyer×30 | 72 | 24684 | 12300 | 6150 | 80100 |
| 22 | rainWalker×36, sunWalker+2×24 | 60 | 24960 | 10800 | 6300 | 86400 |
| 23 | bulf×12, sunWalker+2×30 | 42 | 33402 | 10500 | 3750 | 90150 |
| 24 | windWalker+1×48, rainBalloon×30 | 78 | 34824 | 18000 | 16140 | 106290 |
| 25 | sunWalker+3×36, windWalker+1×30 | 66 | 39522 | 12825 | 9000 | 115290 |
| 26 | sunWalker+3×36, rainWalker×30 | 66 | 42000 | 13200 | 7350 | 122640 |
| 27 | rainWalker+1×30, windBalloon×12 | 42 | 47784 | 14700 | 8100 | 130740 |
| 28 | windWalker+2×42, bulf×12 | 54 | 60348 | 15450 | 10950 | 141690 |
| 29 | sunWalker+4×30, windWalker+2×24 | 54 | 64812 | 12900 | 9150 | 150840 |
| 30 | rainWalker+1×30, windBalloon×24, bulf×12 | 66 | 98964 | 27900 | 13200 | 164040 |

### KeepIsland5 (경로 114칸 × 1, 간헐천 10개·30000 SP, 지상 속도 2.0~3.4)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×12 | 12 | 600 | 1200 | 600 | 600 |
| 2 | sunWalker×15 | 15 | 795 | 1500 | 750 | 1350 |
| 3 | rainWalker×3 | 3 | 672 | 600 | 375 | 1725 |
| 4 | windWalker×6, sunWalker×6 | 12 | 1062 | 1500 | 1200 | 2925 |
| 5 | sunWalker×12, windWalker×3 | 15 | 1116 | 1650 | 1050 | 3975 |
| 6 | rainWalker×3, sunFlyer×9 | 12 | 1365 | 1500 | 825 | 4800 |
| 7 | rainWalker×3, sunWalker×9 | 12 | 1428 | 1500 | 825 | 5625 |
| 8 | windWalker×9, rainWalker×3 | 12 | 2130 | 1950 | 1725 | 7350 |
| 9 | sunWalker×21, sunFlyer×15 | 36 | 2664 | 3600 | 1800 | 9150 |
| 10 | sunWalker×18, bulf×3, sunBalloon×3 | 24 | 5544 | 3750 | 1725 | 10875 |
| 11 | rainWalker×9, windWalker×9 | 18 | 4320 | 3150 | 2475 | 13350 |
| 12 | windWalker×15, sunBalloon×12 | 27 | 4482 | 4050 | 4050 | 17400 |
| 13 | sunWalker+1×21, windWalker×12 | 33 | 5319 | 4425 | 3060 | 20460 |
| 14 | rainWalker×12, sunWalker×24 | 36 | 6408 | 4800 | 2700 | 23160 |
| 15 | rainWalker×12, sunBalloon×15 | 27 | 7176 | 4650 | 3750 | 26910 |
| 16 | windWalker×30, rainWalker×9 | 39 | 9120 | 6300 | 5625 | 32535 |
| 17 | sunWalker+2×21, windWalker×18 | 39 | 10122 | 5850 | 4275 | 36810 |
| 18 | sunWalker+2×21, rainFlyer×15 | 36 | 11328 | 6150 | 3075 | 39885 |
| 19 | rainWalker×21, windWalker×24 | 45 | 13728 | 7800 | 6225 | 46110 |
| 20 | windWalker×36, bulf×3, sunBalloon+1×9 | 48 | 16305 | 8588 | 7395 | 53505 |

### KeepIsland6 (경로 256칸 × 4, 간헐천 16개·48000 SP, 지상 속도 2.0~4.1)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×18 | 18 | 900 | 1800 | 900 | 900 |
| 2 | sunWalker×24 | 24 | 1272 | 2400 | 1200 | 2100 |
| 3 | rainWalker×12 | 12 | 2688 | 2400 | 1500 | 3600 |
| 4 | windWalker×12, sunWalker×12 | 24 | 2124 | 3000 | 2400 | 6000 |
| 5 | sunWalker×24, windWalker×6 | 30 | 2232 | 3300 | 2100 | 8100 |
| 6 | rainWalker×6, sunFlyer×18 | 24 | 2730 | 3000 | 1650 | 9750 |
| 7 | rainWalker×12, sunWalker×24 | 36 | 4896 | 4800 | 2700 | 12450 |
| 8 | windWalker×24, rainWalker×12 | 36 | 6816 | 6000 | 5100 | 17550 |
| 9 | sunWalker+1×30, sunFlyer×36 | 66 | 6654 | 7350 | 3600 | 21150 |
| 10 | sunWalker×48, bulf×6, sunBalloon×12 | 66 | 12936 | 9600 | 4950 | 26100 |
| 11 | rainWalker×24, windWalker×24 | 48 | 11520 | 8400 | 6600 | 32700 |
| 12 | windWalker×36, sunBalloon×24 | 60 | 9960 | 9000 | 9000 | 41700 |
| 13 | sunWalker+2×30, windWalker×24 | 54 | 12378 | 8100 | 5850 | 47550 |
| 14 | rainWalker×24, sunWalker+1×30 | 54 | 13344 | 8550 | 4800 | 52350 |
| 15 | bulf×12, sunBalloon×36 | 48 | 24288 | 11400 | 6900 | 59250 |
| 16 | windWalker+1×36, rainWalker×12 | 48 | 16872 | 9150 | 7980 | 67230 |
| 17 | sunWalker+2×42, windWalker×36 | 78 | 20244 | 11700 | 8550 | 75780 |
| 18 | sunWalker+2×48, rainFlyer×30 | 78 | 24594 | 13200 | 6600 | 82380 |
| 19 | rainWalker×48, windWalker×48 | 96 | 29952 | 16800 | 13200 | 95580 |
| 20 | windWalker+1×36, bulf×12, windBalloon×12 | 60 | 51228 | 19950 | 11580 | 107160 |
| 21 | sunWalker+3×30, rainBalloon×30 | 60 | 33000 | 15000 | 10500 | 117660 |
| 22 | rainWalker+1×30, sunWalker+2×36 | 66 | 37452 | 12900 | 7200 | 124860 |
| 23 | bulf×12, sunWalker+2×36 | 48 | 35628 | 11400 | 4200 | 129060 |
| 24 | windWalker+2×36, rainBalloon×36 | 72 | 44568 | 18900 | 17100 | 146160 |
| 25 | sunWalker+3×48, windWalker+2×24 | 72 | 53880 | 15000 | 10200 | 156360 |
| 26 | sunWalker+4×30, rainWalker×42 | 72 | 62250 | 15900 | 9000 | 165360 |
| 27 | rainWalker+1×36, windBalloon×12 | 48 | 53316 | 16200 | 9000 | 174360 |
| 28 | windWalker+3×24, bulf×12 | 36 | 62880 | 13200 | 8700 | 183060 |
| 29 | sunWalker+4×36, windWalker+2×30 | 66 | 78804 | 15750 | 11250 | 194310 |
| 30 | rainWalker+1×42, windBalloon×30, bulf×12 | 84 | 121566 | 34500 | 16800 | 211110 |
| 31 | bulf×24, sunWalker+3×36 | 60 | 84000 | 19200 | 6600 | 217710 |
| 32 | windWalker+3×36, rainWalker+1×36 | 72 | 98856 | 19800 | 16200 | 233910 |
| 33 | sunWalker+4×42, sunFlyer+4×30 | 72 | 115632 | 18000 | 9000 | 242910 |
| 34 | sunWalker+4×48, rainWalker+1×42 | 90 | 123738 | 22500 | 12300 | 255210 |
| 35 | rainWalker+2×48, windWalker+3×24 | 72 | 137184 | 21600 | 16176 | 271386 |
| 36 | windWalker+4×24, sunBalloon+3×36 | 60 | 148800 | 19800 | 19800 | 291186 |
| 37 | sunWalker+4×60, windWalker+3×30 | 90 | 161160 | 24000 | 16500 | 307686 |
| 38 | rainWalker+3×30, sunWalker+4×36 | 66 | 179676 | 21000 | 12000 | 319686 |
| 39 | bulf×48, sunBalloon+3×36 | 84 | 196800 | 34800 | 16800 | 336486 |
| 40 | windWalker+4×24, bulf×24, windBalloon×24 | 72 | 204816 | 35400 | 19200 | 355686 |
