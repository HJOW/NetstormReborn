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
- 6번째 웨이브부터의 HP 합계는 2026-12-30에 커졌다(웨이브마다 6% → 8%, CM-KYIS-16).

### KeepIsland1 (경로 128칸 × 1, 간헐천 8개·24000 SP, 지상 속도 2.0~3.4)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×15 | 15 | 750 | 1500 | 750 | 750 |
| 2 | sunWalker×18 | 18 | 954 | 1800 | 900 | 1650 |
| 3 | rainWalker×6 | 6 | 1344 | 1200 | 750 | 2400 |
| 4 | windWalker×9, sunWalker×12 | 21 | 1770 | 2550 | 1950 | 4350 |
| 5 | sunWalker×27, windWalker×6 | 33 | 2418 | 3600 | 2250 | 6600 |
| 6 | rainWalker×9, sunFlyer×21 | 30 | 3762 | 3900 | 2175 | 8775 |
| 7 | rainWalker×12, sunWalker×24 | 36 | 5040 | 4800 | 2700 | 11475 |
| 8 | windWalker×27, rainWalker×9 | 36 | 6660 | 5850 | 5175 | 16650 |
| 9 | sunWalker+2×21, sunBalloon×21 | 42 | 8526 | 6300 | 4725 | 21375 |
| 10 | sunWalker+1×36, bulf×3, sunBalloon+1×9 | 48 | 11919 | 7688 | 4155 | 25530 |

### KeepIsland2 (경로 256칸 × 1, 간헐천 10개·30000 SP, 지상 속도 2.0~3.9)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×15 | 15 | 750 | 1500 | 750 | 750 |
| 2 | sunWalker×18 | 18 | 954 | 1800 | 900 | 1650 |
| 3 | rainWalker×6 | 6 | 1344 | 1200 | 750 | 2400 |
| 4 | windWalker×9, sunWalker×12 | 21 | 1770 | 2550 | 1950 | 4350 |
| 5 | sunWalker×24, windWalker×6 | 30 | 2232 | 3300 | 2100 | 6450 |
| 6 | rainWalker×6, sunFlyer×21 | 27 | 2970 | 3300 | 1800 | 8250 |
| 7 | rainWalker×9, sunWalker×21 | 30 | 3990 | 3900 | 2175 | 10425 |
| 8 | windWalker×27, rainWalker×6 | 33 | 5772 | 5250 | 4800 | 15225 |
| 9 | sunWalker+1×33, sunFlyer+1×24 | 57 | 7980 | 7125 | 3420 | 18645 |
| 10 | sunWalker+1×36, bulf×3, sunBalloon+1×9 | 48 | 11919 | 7688 | 4155 | 22800 |
| 11 | rainWalker×27, windWalker×27 | 54 | 13932 | 9450 | 7425 | 30225 |
| 12 | windWalker+1×30, sunBalloon+1×21 | 51 | 16524 | 9562 | 9180 | 39405 |
| 13 | sunWalker+3×24, windWalker+1×21 | 45 | 20634 | 8738 | 6180 | 45585 |
| 14 | rainWalker+1×21, sunWalker+2×27 | 48 | 23304 | 9300 | 5175 | 50760 |
| 15 | bulf×9, rainFlyer+1×21 | 30 | 26259 | 9750 | 3645 | 54405 |
| 16 | windWalker+2×33, rainWalker×27 | 60 | 33822 | 12825 | 10800 | 65205 |
| 17 | sunWalker+4×21, windWalker+2×21 | 42 | 40194 | 9975 | 7350 | 72555 |
| 18 | sunWalker+4×21, rainFlyer+2×18 | 39 | 46026 | 10650 | 5325 | 77880 |
| 19 | rainWalker+2×24, windWalker+2×27 | 51 | 56625 | 13275 | 10563 | 88443 |
| 20 | windWalker+3×21, bulf×12, windBalloon×9 | 42 | 68550 | 17700 | 10500 | 98943 |

### KeepIsland3 (경로 384칸 × 1, 간헐천 14개·42000 SP, 지상 속도 2.0~4.1)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×15 | 15 | 750 | 1500 | 750 | 750 |
| 2 | sunWalker×18 | 18 | 954 | 1800 | 900 | 1650 |
| 3 | rainWalker×6 | 6 | 1344 | 1200 | 750 | 2400 |
| 4 | windWalker×9, sunWalker×9 | 18 | 1593 | 2250 | 1800 | 4200 |
| 5 | sunWalker×21, windWalker×6 | 27 | 2046 | 3000 | 1950 | 6150 |
| 6 | rainWalker×6, sunFlyer×15 | 21 | 2574 | 2700 | 1500 | 7650 |
| 7 | rainWalker×9, sunWalker×18 | 27 | 3780 | 3600 | 2025 | 9675 |
| 8 | windWalker×21, rainWalker×6 | 27 | 4884 | 4350 | 3900 | 13575 |
| 9 | sunWalker+1×24, sunFlyer+1×15 | 39 | 5460 | 4875 | 2340 | 15915 |
| 10 | sunWalker+1×24, bulf×3, sunBalloon×9 | 36 | 8964 | 5850 | 3165 | 19080 |
| 11 | rainWalker×15, windWalker×18 | 33 | 8256 | 5700 | 4575 | 23655 |
| 12 | windWalker×33, sunBalloon×24 | 57 | 10260 | 8550 | 8550 | 32205 |
| 13 | sunWalker+2×27, windWalker×21 | 48 | 12075 | 7200 | 5175 | 37380 |
| 14 | rainWalker×24, sunWalker+1×27 | 51 | 14160 | 8175 | 4620 | 42000 |
| 15 | bulf×6, sunBalloon+1×18 | 24 | 16398 | 6375 | 3990 | 45990 |
| 16 | windWalker+1×33, rainWalker×15 | 48 | 18966 | 9188 | 7815 | 53805 |
| 17 | sunWalker+3×21, windWalker+1×21 | 42 | 22176 | 8138 | 5880 | 59685 |
| 18 | sunWalker+3×24, rainFlyer+1×18 | 42 | 27504 | 9300 | 4560 | 64245 |
| 19 | rainWalker+1×24, windWalker+1×24 | 48 | 30600 | 10500 | 7920 | 72165 |
| 20 | windWalker+1×36, bulf×6, windBalloon×3 | 45 | 32310 | 11550 | 8130 | 80295 |
| 21 | sunWalker+3×30, rainBalloon+1×18 | 48 | 39006 | 12750 | 8400 | 88695 |
| 22 | rainWalker+1×30, sunWalker+3×21 | 51 | 44460 | 11700 | 6600 | 95295 |
| 23 | bulf×15, sunWalker+3×21 | 36 | 49044 | 11700 | 3975 | 99270 |
| 24 | windWalker+3×21, rainBalloon+1×21 | 42 | 55650 | 14175 | 12600 | 111870 |
| 25 | sunWalker+4×24, windWalker+2×24 | 48 | 59304 | 11400 | 8400 | 120270 |
| 26 | sunWalker+4×27, rainWalker+1×24 | 51 | 68586 | 12750 | 6975 | 127245 |
| 27 | rainWalker+2×24, windBalloon×15 | 39 | 75555 | 16200 | 8988 | 136233 |
| 28 | windWalker+3×30, bulf×12 | 42 | 85008 | 15000 | 10500 | 146733 |
| 29 | sunWalker+4×36, windWalker+3×18 | 54 | 96696 | 14400 | 9900 | 156633 |
| 30 | rainWalker+2×24, windBalloon×30, bulf+1×9 | 63 | 155430 | 30825 | 14838 | 171471 |
| 31 | bulf×27, sunWalker+4×21 | 48 | 110058 | 18750 | 6000 | 177471 |
| 32 | windWalker+4×21, rainWalker+2×21 | 42 | 124236 | 14175 | 11802 | 189273 |
| 33 | sunWalker+4×45, sunFlyer+4×30 | 75 | 143550 | 18750 | 9375 | 198648 |
| 34 | sunWalker+4×54, rainWalker+2×24 | 78 | 160404 | 20700 | 11238 | 209886 |
| 35 | rainWalker+3×27, windWalker+3×27 | 54 | 176904 | 18900 | 14850 | 224736 |
| 36 | windWalker+4×27, sunBalloon+4×18 | 45 | 184140 | 16875 | 16875 | 241611 |
| 37 | sunWalker+4×54, windWalker+4×18 | 72 | 188100 | 20250 | 13500 | 255111 |
| 38 | rainWalker+3×33, sunWalker+4×39 | 72 | 236874 | 22950 | 13125 | 268236 |
| 39 | bulf+1×27, sunBalloon+4×24 | 51 | 258498 | 25875 | 13050 | 281286 |
| 40 | windWalker+4×30, bulf+2×9, windBalloon+2×6 | 45 | 277206 | 23400 | 15633 | 296919 |

### KeepIsland4 (경로 256칸 × 2, 간헐천 12개·36000 SP, 지상 속도 2.0~3.7)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×18 | 18 | 900 | 1800 | 900 | 900 |
| 2 | sunWalker×18 | 18 | 954 | 1800 | 900 | 1800 |
| 3 | rainWalker×6 | 6 | 1344 | 1200 | 750 | 2550 |
| 4 | windWalker×6, sunWalker×6 | 12 | 1062 | 1500 | 1200 | 3750 |
| 5 | sunWalker×18, windWalker×6 | 24 | 1860 | 2700 | 1800 | 5550 |
| 6 | rainWalker×6, sunWalker×12 | 18 | 2376 | 2400 | 1350 | 6900 |
| 7 | rainWalker×6, sunWalker×12 | 18 | 2520 | 2400 | 1350 | 8250 |
| 8 | windWalker×12, rainWalker×6 | 18 | 3552 | 3000 | 2550 | 10800 |
| 9 | sunWalker×30, sunFlyer×18 | 48 | 3744 | 4800 | 2400 | 13200 |
| 10 | sunWalker×24, bulf×6, sunBalloon×6 | 36 | 10824 | 6300 | 2850 | 16050 |
| 11 | rainWalker×12, windWalker×12 | 24 | 6192 | 4200 | 3300 | 19350 |
| 12 | windWalker×24, sunBalloon×18 | 42 | 7560 | 6300 | 6300 | 25650 |
| 13 | sunWalker+1×30, windWalker×18 | 48 | 8454 | 6450 | 4500 | 30150 |
| 14 | rainWalker×18, sunWalker×36 | 54 | 10584 | 7200 | 4050 | 34200 |
| 15 | bulf×6, sunBalloon×24 | 30 | 14688 | 6600 | 4350 | 38550 |
| 16 | windWalker×42, rainWalker×12 | 54 | 13992 | 8700 | 7800 | 46350 |
| 17 | sunWalker+2×30, windWalker×24 | 54 | 15840 | 8100 | 5850 | 52200 |
| 18 | sunWalker+2×30, rainFlyer×24 | 54 | 19158 | 9300 | 4650 | 56850 |
| 19 | rainWalker×30, windWalker×30 | 60 | 21240 | 10500 | 8250 | 65100 |
| 20 | windWalker×42, bulf×6, windBalloon×6 | 54 | 31548 | 12900 | 8850 | 73950 |
| 21 | sunWalker+2×42, rainFlyer×30 | 72 | 28266 | 12300 | 6150 | 80100 |
| 22 | rainWalker×36, sunWalker+2×24 | 60 | 28704 | 10800 | 6300 | 86400 |
| 23 | bulf×12, sunWalker+2×30 | 42 | 38598 | 10500 | 3750 | 90150 |
| 24 | windWalker+1×48, rainBalloon×30 | 78 | 40416 | 18000 | 16140 | 106290 |
| 25 | sunWalker+3×36, windWalker+1×30 | 66 | 46002 | 12825 | 9000 | 115290 |
| 26 | sunWalker+3×36, rainWalker×30 | 66 | 49056 | 13200 | 7350 | 122640 |
| 27 | rainWalker+1×30, windBalloon×12 | 42 | 55980 | 14700 | 8100 | 130740 |
| 28 | windWalker+2×42, bulf×12 | 54 | 70980 | 15450 | 10950 | 141690 |
| 29 | sunWalker+4×30, windWalker+2×24 | 54 | 76404 | 12900 | 9150 | 150840 |
| 30 | rainWalker+1×30, windBalloon×24, bulf×12 | 66 | 117012 | 27900 | 13200 | 164040 |

### KeepIsland5 (경로 114칸 × 1, 간헐천 10개·30000 SP, 지상 속도 2.0~3.4)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×12 | 12 | 600 | 1200 | 600 | 600 |
| 2 | sunWalker×15 | 15 | 795 | 1500 | 750 | 1350 |
| 3 | rainWalker×3 | 3 | 672 | 600 | 375 | 1725 |
| 4 | windWalker×6, sunWalker×6 | 12 | 1062 | 1500 | 1200 | 2925 |
| 5 | sunWalker×12, windWalker×3 | 15 | 1116 | 1650 | 1050 | 3975 |
| 6 | rainWalker×3, sunFlyer×9 | 12 | 1386 | 1500 | 825 | 4800 |
| 7 | rainWalker×3, sunWalker×9 | 12 | 1470 | 1500 | 825 | 5625 |
| 8 | windWalker×9, rainWalker×3 | 12 | 2220 | 1950 | 1725 | 7350 |
| 9 | sunWalker×21, sunFlyer×15 | 36 | 2808 | 3600 | 1800 | 9150 |
| 10 | sunWalker×18, bulf×3, sunBalloon×3 | 24 | 5904 | 3750 | 1725 | 10875 |
| 11 | rainWalker×9, windWalker×9 | 18 | 4644 | 3150 | 2475 | 13350 |
| 12 | windWalker×15, sunBalloon×12 | 27 | 4860 | 4050 | 4050 | 17400 |
| 13 | sunWalker+1×21, windWalker×12 | 33 | 5805 | 4425 | 3060 | 20460 |
| 14 | rainWalker×12, sunWalker×24 | 36 | 7056 | 4800 | 2700 | 23160 |
| 15 | rainWalker×12, sunBalloon×15 | 27 | 7956 | 4650 | 3750 | 26910 |
| 16 | windWalker×30, rainWalker×9 | 39 | 10176 | 6300 | 5625 | 32535 |
| 17 | sunWalker+2×21, windWalker×18 | 39 | 11352 | 5850 | 4275 | 36810 |
| 18 | sunWalker+2×21, rainFlyer×15 | 36 | 12795 | 6150 | 3075 | 39885 |
| 19 | rainWalker×21, windWalker×24 | 45 | 15576 | 7800 | 6225 | 46110 |
| 20 | windWalker×36, bulf×3, sunBalloon+1×9 | 48 | 18591 | 8588 | 7395 | 53505 |

### KeepIsland6 (경로 256칸 × 4, 간헐천 16개·48000 SP, 지상 속도 2.0~4.1)

| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | sunWalker×18 | 18 | 900 | 1800 | 900 | 900 |
| 2 | sunWalker×24 | 24 | 1272 | 2400 | 1200 | 2100 |
| 3 | rainWalker×12 | 12 | 2688 | 2400 | 1500 | 3600 |
| 4 | windWalker×12, sunWalker×12 | 24 | 2124 | 3000 | 2400 | 6000 |
| 5 | sunWalker×24, windWalker×6 | 30 | 2232 | 3300 | 2100 | 8100 |
| 6 | rainWalker×6, sunFlyer×18 | 24 | 2772 | 3000 | 1650 | 9750 |
| 7 | rainWalker×12, sunWalker×24 | 36 | 5040 | 4800 | 2700 | 12450 |
| 8 | windWalker×24, rainWalker×12 | 36 | 7104 | 6000 | 5100 | 17550 |
| 9 | sunWalker+1×30, sunFlyer×36 | 66 | 7008 | 7350 | 3600 | 21150 |
| 10 | sunWalker×48, bulf×6, sunBalloon×12 | 66 | 13776 | 9600 | 4950 | 26100 |
| 11 | rainWalker×24, windWalker×24 | 48 | 12384 | 8400 | 6600 | 32700 |
| 12 | windWalker×36, sunBalloon×24 | 60 | 10800 | 9000 | 9000 | 41700 |
| 13 | sunWalker+2×30, windWalker×24 | 54 | 13542 | 8100 | 5850 | 47550 |
| 14 | rainWalker×24, sunWalker+1×30 | 54 | 14688 | 8550 | 4800 | 52350 |
| 15 | bulf×12, sunBalloon×36 | 48 | 26928 | 11400 | 6900 | 59250 |
| 16 | windWalker+1×36, rainWalker×12 | 48 | 18840 | 9150 | 7980 | 67230 |
| 17 | sunWalker+2×42, windWalker×36 | 78 | 22704 | 11700 | 8550 | 75780 |
| 18 | sunWalker+2×48, rainFlyer×30 | 78 | 27780 | 13200 | 6600 | 82380 |
| 19 | rainWalker×48, windWalker×48 | 96 | 33984 | 16800 | 13200 | 95580 |
| 20 | windWalker+1×36, bulf×12, windBalloon×12 | 60 | 58404 | 19950 | 11580 | 107160 |
| 21 | sunWalker+3×30, rainBalloon×30 | 60 | 37800 | 15000 | 10500 | 117660 |
| 22 | rainWalker+1×30, sunWalker+2×36 | 66 | 43056 | 12900 | 7200 | 124860 |
| 23 | bulf×12, sunWalker+2×36 | 48 | 41172 | 11400 | 4200 | 129060 |
| 24 | windWalker+2×36, rainBalloon×36 | 72 | 51660 | 18900 | 17100 | 146160 |
| 25 | sunWalker+3×48, windWalker+2×24 | 72 | 62712 | 15000 | 10200 | 156360 |
| 26 | sunWalker+4×30, rainWalker×42 | 72 | 72708 | 15900 | 9000 | 165360 |
| 27 | rainWalker+1×36, windBalloon×12 | 48 | 62460 | 16200 | 9000 | 174360 |
| 28 | windWalker+3×24, bulf×12 | 36 | 73920 | 13200 | 8700 | 183060 |
| 29 | sunWalker+4×36, windWalker+2×30 | 66 | 92898 | 15750 | 11250 | 194310 |
| 30 | rainWalker+1×42, windBalloon×30, bulf×12 | 84 | 143736 | 34500 | 16800 | 211110 |
| 31 | bulf×24, sunWalker+3×36 | 60 | 99600 | 19200 | 6600 | 217710 |
| 32 | windWalker+3×36, rainWalker+1×36 | 72 | 117504 | 19800 | 16200 | 233910 |
| 33 | sunWalker+4×42, sunFlyer+4×30 | 72 | 137808 | 18000 | 9000 | 242910 |
| 34 | sunWalker+4×48, rainWalker+1×42 | 90 | 147828 | 22500 | 12300 | 255210 |
| 35 | rainWalker+2×48, windWalker+3×24 | 72 | 164256 | 21600 | 16176 | 271386 |
| 36 | windWalker+4×24, sunBalloon+3×36 | 60 | 178560 | 19800 | 19800 | 291186 |
| 37 | sunWalker+4×60, windWalker+3×30 | 90 | 193800 | 24000 | 16500 | 307686 |
| 38 | rainWalker+3×30, sunWalker+4×36 | 66 | 216504 | 21000 | 12000 | 319686 |
| 39 | bulf×48, sunBalloon+3×36 | 84 | 237600 | 34800 | 16800 | 336486 |
| 40 | windWalker+4×24, bulf×24, windBalloon×24 | 72 | 247728 | 35400 | 19200 | 355686 |
