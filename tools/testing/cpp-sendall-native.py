#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""원본 10.78 All 명령·잔액 비교·정수 절삭을 격리 x86에서 관측한다(게임 미실행)."""
import argparse
from pathlib import Path
import struct
import sys

# 기존 보호 PE 입력 실행기의 명시 장치와 쓰기 제한을 재사용한다.
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools'))
from cpp_bridge_ritual_runtime import save
from decomp_send_money import Oracle as MoneyOracle
from decomp_production_shortcuts import PE_PATH, PE_SHA, digest
from unicorn.x86_const import UC_X86_REG_ESP, UC_X86_REG_FPSW
from decomp_production_shortcuts import END

# 실제 잔액 getter·CanAfford·CRT _ftol의 원본 함수 범위다(상한 제외).
NATIVE = ((0x40ee90, 0x40eebb), (0x425e90, 0x425ec6), (0x4e49c0, 0x4e4a35))


class AllOracle(MoneyOracle):
    """잔액 저장소 읽기만 명시 장치로 두고 전액 조건/절삭은 원본을 실행한다."""
    def __init__(self):
        """원본 몸체를 수정하지 않고 추가 허용 범위의 바이트를 보관한다."""
        super().__init__()
        self.balance = 0.0  # 각 사례가 제공하는 유한 float 잔액이다.
        self.money_reads = 0  # 원본 getter·CanAfford의 저장소 읽기 수다.
        self.final_fpsw = 0  # 정수 전용 부모와 달리 부동소수 비교가 남기는 상태다.
        # 실행 종료 뒤 추가 원본 함수도 기존 불변 검사에 포함한다.
        for low, high in NATIVE:
            self.original[low] = bytes(self.mu.mem_read(low, high-low))

    def instruction(self, mu, address, size, data):
        """명시 SP 저장소 외에는 기존 송금 실행/외부 효과 경계를 유지한다."""
        if address == END:
            self.final_fpsw = mu.reg_read(UC_X86_REG_FPSW)
            # 원문 실행이 끝난 뒤에만 부모의 정수 전용 상태 검사 입력을 복원한다.
            # 원래 비교 상태는 별도 결과로 보존하며 본체 실행에는 영향을 주지 않는다.
            mu.reg_write(UC_X86_REG_FPSW, 0)
        if any(low <= address < high for low, high in NATIVE):
            self.instructions += 1
            return
        if address == 0x40ec50:
            stack = mu.reg_read(UC_X86_REG_ESP)
            assert self.number(stack+4) == 1
            mu.mem_write(self.number(stack+8), struct.pack('<f', self.balance))
            self.money_reads += 1
            self.returned()
            return
        super().instruction(mu, address, size, data)

    def observe_all(self, amount, flags, precision):
        """원본 일반 입력의 All 사건을 한 번 실행하고 실제 효과만 반환한다."""
        self.balance = amount
        self.money_reads = 0
        self.number(0x595344, 1)  # 현재 로컬 Player가 알려진 정상 게임 입력이다.
        row = dict(code=0x02000118, target=2, local=1, flags=flags, afford=1,
                   guide=0, gump=0, console=0, pause=0, mission=1, single=1, diagnostic=0)
        result = self.observe(row, precision)
        return dict(amount=amount, flags=flags, precision=precision,
                    moneyReads=self.money_reads, finalFpsw=self.final_fpsw, **result)


def main():
    """기존 fixture를 덮어쓰지 않고 새 경로에 원본 실행 결과를 기록한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    output = args.output.resolve()
    assert not output.exists(), output
    assert digest(PE_PATH) == PE_SHA
    oracle, rows = AllOracle(), []  # 사례별 원본 관측과 명시 입력이다.
    # 같은 전액/빈 잔액/소수점·AI/연결 Player 입력을 두 x87 정밀도로 재생한다.
    for flags in (0x20, 1):
        # 금액 경계별 실제 원본 효과를 보관하고 정밀도 차이도 숨기지 않는다.
        for amount in (0.0, 0.75, 1.0, 775.0, 1234.75):
            pair = [oracle.observe_all(amount, flags, control) for control in (0x27f, 0x37f)]
            assert pair[0]['effects'] == pair[1]['effects'], pair
            assert all(row['completed'] and int(row['stackdelta']) == 0 and row['moneyReads'] == 3 for row in pair), pair
            rows.extend(pair)
    save(output, dict(originalSha256=PE_SHA, nativeBodiesUnchanged=True, rows=rows,
                      scope='All 일반 입력·원본 getter/CanAfford/_ftol, SP 저장소와 차감/송신은 명시 장치',
                      gameExecutions=0, realNetworkExecutions=0))
    print(f'원본 All 격리 관측 {len(rows)}회 완료')


if __name__ == '__main__':
    main()
