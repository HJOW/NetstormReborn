#!/usr/bin/env python3
"""다리 사슬의 제한적 증명이 다른 공유 월드 차이를 숨기지 못하는지 검사한다."""
import copy
import unittest

from test_bridge_recovery_evidence import SID, native_reports, render_report
from bridge_recovery_evidence import BridgeEvidenceError
from cpp_lan_opponent import compare_recovery_worlds


class LanRecoveryComparisonTests(unittest.TestCase):
    """게임 실행 없이 실제 관측 보고에 별도 객체 차이를 넣어 상위 비교의 거부 경계를 검사한다."""

    def setUp(self):
        """독립 실제 관측 사본과 비교할 다른 공유/로컬 객체를 준비한다."""
        self.host, self.client = native_reports()  # 각각 이 검사만 소유하는 보고 사본이다.
        other = copy.deepcopy(self.host["object"])  # 다른 공유 다리의 행은 동일한 열 형식을 재사용한다.
        other[0] = str(SID + 1)
        shared = "object\t" + "\t".join(other)
        connector = other.copy()  # 로컬 파생물은 SID 대신 나머지 전체 필드의 다중집합으로 비교한다.
        connector[:2] = ["123", "bridgeconnector"]
        for peer in (self.host, self.client):  # 두 초기 보고에는 같은 추가 객체/다리 필드/로컬 표면을 넣는다.
            peer["extra"] = [shared, f"raw_bridge_fields\t{SID + 1}\t16\t32", "object\t" + "\t".join(connector)]

    def compare(self, watched=SID):
        """봇이 사용하는 상위 API로 다른 공유 객체까지 함께 판정한다."""
        return compare_recovery_worlds(render_report(self.host), render_report(self.client), watched)

    def test_only_observed_bridge_authority_difference_is_accepted(self):
        """원래 보고의 한 SID 차이와 나머지 객체의 완전 일치를 함께 요구한다."""
        self.assertEqual(self.compare()["classification"], "authority-local")

    def test_unwatched_path_keeps_strict_comparison(self):
        """관측을 요청하지 않은 경로는 과거처럼 전체 차이를 거부한다."""
        with self.assertRaises(BridgeEvidenceError):
            self.compare(None)

    def test_other_object_or_bridge_field_difference_is_rejected(self):
        """다른 다리의 좌표/WORD도 증명한 한 다리와 함께 마스킹되지 않는다."""
        original = self.client["extra"].copy()  # 각 변형은 나머지 증거를 원래대로 유지한다.
        for index, replacement in ((0, original[0].replace("\t137\t", "\t138\t", 1)),
                                   (1, f"raw_bridge_fields\t{SID + 1}\t24\t32")):  # 서로 다른 좌표/WORD 변형을 각각 검사한다.
            with self.subTest(index=index):  # 좌표 차이와 WORD 차이를 독립적으로 거부한다.
                self.client["extra"] = original.copy()
                self.client["extra"][index] = replacement
                with self.assertRaises(BridgeEvidenceError):
                    self.compare()

    def test_local_surface_multiplicity_is_preserved(self):
        """동일한 로컬 파생물 한 개 누락도 다리 권한 차이와 별도로 거부한다."""
        self.client["extra"].pop()
        with self.assertRaises(BridgeEvidenceError):
            self.compare()

    def test_duplicate_observed_field_is_rejected(self):
        """증명할 다리의 중복 raw 행을 상위 제거 단계가 숨기지 못한다."""
        self.client["extra"].append(f"raw_bridge_fields\t{SID}\t56\t0")
        with self.assertRaises(BridgeEvidenceError):
            self.compare()

    def test_missing_observation_never_passes(self):
        """다리 현재값이 알려져 있어도 송수신 사슬이 없으면 성공을 추정하지 않는다."""
        del self.client["trace"]
        with self.assertRaises(BridgeEvidenceError):
            self.compare()


if __name__ == "__main__":
    unittest.main()
