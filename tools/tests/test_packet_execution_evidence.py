#!/usr/bin/env python3
"""실제1424 보고 형식과 명시 반례로 Native/guest0 판정의 거부 경계를 검사한다."""
import copy
import json
from pathlib import Path
import sys
import tempfile
import unittest

TOOLS = Path(__file__).resolve().parents[1]  # 독립 unittest discover에서도 실제 제품 도구를 가져온다.
ROOT = TOOLS.parent  # 커밋된 실제 보고만 fixture 원형으로 읽는다.
sys.path.insert(0, str(TOOLS))
from packet_execution_evidence import PacketEvidenceError, prove_rejected_attempt, prove_retained_attempt, read_execution, guest_diagnostic
from cpp_lan_opponent import prepare_mod_probe_user, fields, player_identity
from cpp_mod_frozen_recovery import visible_button
from build_mod_lan_probe import load_probe_fixture
from mod_mismatch_cases import KINDS, variant_package


def values():
    """실제 빈 Client/양수 정상 node를 복사해 검사 전용 거부 입력을 명시적으로 만든다."""
    data = json.loads((ROOT / "cpppj/packet-execution-1424.json").read_text(encoding="utf8"))["actual"]["mod-live"]["observations"]["host"]
    empty, normal = copy.deepcopy(data["before"]), copy.deepcopy(data["game"])
    node = copy.deepcopy(normal["nodes"][0])  # 원형은 실제 양수 정상 로비이며 아래 변형을 실제 거부 실행으로 부르지 않는다.
    node.update(generation=1, admissionRequired=True, admissionReady=False, rejected=True, closed=True,
                rejectionCode="modContentMismatch", rejectionId="lan.tcp-probe", nativeConnect=0,
                connectPacketStored=1, queued=0, dispatched=0, queuedByType=[], dispatchedByType=[], lastQueuedEntry=0, lastDispatchedEntry=0)
    rejected = copy.deepcopy(empty)
    rejected.update(count=1, nodes=[node])
    return empty, rejected, normal


def report(data, active=0, seed=0, session=""):
    """실제 보고의 필수 두 행만 직렬화하며 게임/패킷 성공값은 주입하지 않는다."""
    return "packet_execution\t" + json.dumps(data) + "\nmod_diag\t" + json.dumps(dict(active=active, forcedOff=False, seed=seed, sessionId=session)) + "\n"


class PacketExecutionEvidenceTests(unittest.TestCase):
    """Node0 증명을 active0이나 Native 일부 타입 무시로 대체하지 못하는지 확인한다."""
    def setUp(self):
        """이 검사만 변경할 빈/거부/실제 양수 보고 사본을 준비한다."""
        self.empty, self.bad, self.normal = values()  # 서로 공유하지 않는 독립 입력이다.

    def prove(self, bad=None):
        """새 incoming 로비 접속의 실제 전체 필드를 공개 API로 검사한다."""
        return prove_rejected_attempt(report(self.empty), report(self.bad if bad is None else bad), "modContentMismatch", "lan.tcp-probe", "lobby", True)

    def test_stored_copy_is_not_receiver_entry_and_reads_are_pure(self):
        """보관1과 모든 Native0은 양립하며 반복 판정으로 보고가 변하지 않는다."""
        before = copy.deepcopy(self.bad)
        first = self.prove()
        self.assertEqual(first["generations"], [1])
        self.assertEqual(first["nodes"][0]["connectPacketStored"], 1)
        self.assertEqual(self.prove(), first)
        self.assertEqual(self.bad, before)

    def test_any_native_attempt_or_receiver_type_refuses_absence(self):
        """Native1과27h/63h를 포함한 단 한 F 진입도 거부한다."""
        for key, kind in (("nativeConnect", 0), ("queued", 1), ("queued", 0x27), ("dispatched", 0x63), ("dispatched", 137)):  # 각각 별도의 유효 합계 보고를 만든다.
            with self.subTest(key=key, kind=kind):
                value = copy.deepcopy(self.bad)
                node = value["nodes"][0]
                node[key] = 1
                if key != "nativeConnect":
                    node[key + "ByType"] = [dict(type=kind, count=1)]
                with self.assertRaises(PacketEvidenceError):
                    self.prove(value)

    def test_active_zero_after_guest_fault_never_proves_no_execution(self):
        """현재 active0이어도 생성/등록/시작 중 어느 진입이 남으면 부재가 아니다."""
        for counts in ((1, 0, 0), (1, 1, 0), (1, 1, 1)):  # 실제 오류로 즉시 사라질 수 있는 각 phase를 구별한다.
            value = copy.deepcopy(self.bad)
            value.update(zip(("guestCreateEntered", "guestRegisterEntered", "guestStartEntered"), counts))
            with self.assertRaises(PacketEvidenceError):
                self.prove(value)

    def test_loss_and_wrong_scalar_types_are_refused(self):
        """관측 손실이나 정수인 척한 bool/문자열도 성공0으로 바꾸지 않는다."""
        # 손실 계수나 자료형이 틀린 값을 하나씩 넣어 증거가 거부되는지 확인한다.
        for key, value in (("invalid", 1), ("dropped", 1), ("overflow", True), ("overflow", 0), ("version", True), ("count", "1"), ("guestCreateEntered", 0.0)):
            with self.subTest(key=key):  # 한 장부 필드만 바꾸고 나머지 증거는 보존한다.
                altered = copy.deepcopy(self.bad)
                altered[key] = value
                with self.assertRaises(PacketEvidenceError):
                    self.prove(altered)

    def test_wrong_admission_identity_and_missing_new_generation_are_refused(self):
        """닫히지 않은/수락된/다른 원인/다른 방향의 접속을 원하는 거부로 분류하지 않는다."""
        # 접속 상태나 정체성 필드를 하나씩 바꿔 원하는 거부로 분류되지 않는지 본다.
        for key, value in (("closed", False), ("rejected", False), ("admissionReady", True), ("admissionRequired", False), ("incoming", False), ("channel", "game"), ("rejectionCode", "modRuntimeMismatch"), ("rejectionId", "other.mod"), ("token", 0), ("generation", 2), ("incoming", 1)):
            with self.subTest(key=key):  # 각 상태/정체성의 반례를 별도로 검사한다.
                altered = copy.deepcopy(self.bad)
                altered["nodes"][0][key] = value
                with self.assertRaises(PacketEvidenceError):
                    self.prove(altered)
        with self.assertRaises(PacketEvidenceError):
            self.prove(self.empty)

    def test_cannot_select_only_one_rejected_node_and_ignore_another_new_native(self):
        """같은 시도에서 새로 생긴 다른 수락 노드도 검사해야 한다."""
        added = copy.deepcopy(self.normal["nodes"][0])
        added["generation"] = 2
        self.bad["nodes"].append(added)
        self.bad["count"] = 2
        with self.assertRaises(PacketEvidenceError):
            self.prove()

    def test_retained_proof_allows_later_legitimate_vm_but_not_changed_rejection(self):
        """정상 상대 시작 뒤 VM1은 허용하되 원래 거부 세대의 내용은 그대로여야 한다."""
        proof = self.prove()
        later = copy.deepcopy(self.bad)
        added = copy.deepcopy(self.normal["nodes"][0])
        added["generation"] = 2
        later.update(count=2, nodes=later["nodes"] + [added], guestCreateEntered=1, guestRegisterEntered=1, guestStartEntered=1)
        self.assertTrue(prove_retained_attempt(proof, report(later, 1, 9, "session-1"))["retained"])
        later["nodes"][0]["connectPacketStored"] = 0
        with self.assertRaises(PacketEvidenceError):
            prove_retained_attempt(proof, report(later, 1, 9, "session-1"))

    def test_running_host_uses_delta_and_same_vm_not_absolute_global_zero(self):
        """이미 실행 중인 정상 F/VM을 지우지 않고 새 거부 node와 VM 증가0을 확인한다."""
        before = self.normal
        after = copy.deepcopy(before)
        node = copy.deepcopy(self.bad["nodes"][0])
        node.update(generation=3, channel="game")
        after.update(count=3, nodes=after["nodes"] + [node])
        args = ("modContentMismatch", "lan.tcp-probe", "game", True)
        proof = prove_rejected_attempt(report(before, 1, 9, "session-1"), report(after, 1, 9, "session-1"), *args, guest="unchanged")
        self.assertEqual(proof["generations"], [3])
        # VM 재시작, 비활성, seed나 세션 변경 사례를 각각 거부하는지 확인한다.
        for altered, active, seed, session in ((dict(after, guestCreateEntered=2), 1, 9, "session-1"), (after, 0, 9, "session-1"), (after, 1, 10, "session-1"), (after, 1, 9, "session-2")):
            with self.subTest(active=active, seed=seed, session=session):  # VM 재시작/오류/seed 변경을 각각 거부한다.
                with self.assertRaises(PacketEvidenceError):
                    prove_rejected_attempt(report(before, 1, 9, "session-1"), report(altered, active, seed, session), *args, guest="unchanged")

    def test_type_array_sum_order_and_utf8_rejection_fields_are_strict(self):
        """전체 계수/타입 목록 모순이나 잘못된 고정 문자열을 허용하지 않는다."""
        # 계수와 목록의 모순, 잘못된 문자열 값이 거부되는지 하나씩 확인한다.
        for key, value in (("queuedByType", [dict(type=1, count=1)]), ("lastQueuedEntry", 1), ("rejectionId", "x" * 65), ("rejectionCode", "\ud800"), ("rejectionId", "a\0b")):
            with self.subTest(key=key):  # 문자열 인코딩 오류도 공개 증거 오류로 반환한다.
                altered = copy.deepcopy(self.bad)
                altered["nodes"][0][key] = value
                with self.assertRaises(PacketEvidenceError):
                    self.prove(altered)

    def test_duplicate_or_missing_report_and_json_keys_are_refused(self):
        """뒤의0 값으로 앞의 양수 키를 덮거나 필수 행을 보충할 수 없다."""
        text = report(self.bad)
        # 보고 누락·중복과 중복 JSON 키 등 깨진 텍스트가 거부되는지 확인한다.
        for altered in ("", text + text, text.replace('"guestCreateEntered": 0', '"guestCreateEntered": 1, "guestCreateEntered": 0', 1), text.replace('"forcedOff": false', '"forcedOff": true', 1)):
            with self.subTest(altered=altered[:60]):  # 깨진 보고는 게임 성공 표식으로 대체하지 않는다.
                with self.assertRaises(PacketEvidenceError):
                    prove_rejected_attempt(report(self.empty), altered, "modContentMismatch", "lan.tcp-probe", "lobby", True)

    def test_committed_actual_four_lobby_rejections_replay_without_success_flags(self):
        """실제1425 보고 원문만 재생해 거부·Cancel·정상 상대 뒤 보존을 독립 판정한다."""
        audit = json.loads((ROOT / "cpppj/mod-mismatch-lobby-1425.json").read_text(encoding="utf8"))
        self.assertEqual(set(audit["reports"]), set(KINDS))
        for kind in KINDS:  # audit의 passed 값을 읽지 않고 실제 필수 행과 사건 계수만 검증한다.
            rows = audit["reports"][kind]
            code = {"list": "modListMismatch", "version": "modVersionMismatch", "content": "modContentMismatch", "runtime": "modRuntimeMismatch"}[kind]
            mid = "" if kind == "runtime" else "lan.tcp-probe"
            host = prove_rejected_attempt(rows["hostBefore"], rows["hostRejected"], code, mid, "lobby", True)
            bad = prove_rejected_attempt(rows["badBefore"], rows["badRejected"], code, mid, "lobby", False)
            self.assertTrue(prove_retained_attempt(bad, rows["badCancelled"])["retained"])
            self.assertTrue(prove_retained_attempt(host, rows["hostPositive"])["retained"])


class RecoveryClosedFollowupTests(unittest.TestCase):
    """실제 복구 거부의 뒤따른 연결도 모든 Native0과 정확한 최초 사유를 요구한다."""

    def setUp(self):
        """1426 최초 비교 실패의 실제 보고 원문을 읽고 매번 독립 사본으로 검사한다."""
        self.rows = json.loads((ROOT / "cpppj/mod-mismatch-recovery-1426.json").read_text(encoding="utf8"))["comparisonFailure"]

    def prove(self, before=None, after=None):
        """신규 외래 프로세스의 실제 게임 거부와 미합의 반납 범위를 판정한다."""
        return prove_rejected_attempt(self.rows["foreignBefore"] if before is None else before,
            self.rows["foreignRejected"] if after is None else after, "modListMismatch", "lan.tcp-other", "game", None, closed_followups=True)

    def test_actual_primary_and_all_closed_followups_are_retained(self):
        """host EOF·외래 정리 반납을 최초 불일치와 구별하고 어느 세대도 버리지 않는다."""
        foreign = self.prove()
        host = prove_rejected_attempt(self.rows["hostBefore"], self.rows["hostRejected"], "modListMismatch", "lan.tcp-other", "game", None, guest="unchanged", closed_followups=True)
        self.assertEqual(foreign["primaryGenerations"], [1])
        self.assertEqual(foreign["closedFollowups"], [dict(generation=2, disposition="closed-unadmitted")])
        self.assertEqual(host["primaryGenerations"], [3])
        self.assertEqual(host["closedFollowups"], [dict(generation=4, disposition="admission-eof")])
        self.assertEqual(len(foreign["nodes"]), 2)
        self.assertEqual(len(host["nodes"]), 2)
        with self.assertRaises(PacketEvidenceError):
            prove_rejected_attempt(self.rows["foreignBefore"], self.rows["foreignRejected"], "modListMismatch", "lan.tcp-other", "game", None)

    def test_followup_positive_native_or_admission_can_never_be_hidden(self):
        """후속 세대의 한 진입·합의·열린 상태도 부재로 판정하지 않는다."""
        original = read_execution(self.rows["foreignRejected"])
        # 후속 세대에 진입이나 열린 상태 흔적이 하나라도 있으면 거부되는지 확인한다.
        for key, value in (("nativeConnect", 1), ("connectPacketStored", 1), ("queued", 1), ("dispatched", 1), ("admissionReady", True), ("admissionRequired", False), ("closed", False)):
            with self.subTest(key=key):  # 전체 새 세대를 검증하는지 양수 반례로 확인한다.
                altered = copy.deepcopy(original)
                node = altered["nodes"][1]
                node[key] = value
                if key in ("queued", "dispatched"):
                    node[key + "ByType"] = [dict(type=0x27, count=1)]
                with self.assertRaises(PacketEvidenceError):
                    self.prove(after=report(altered))

    def test_followup_without_exact_earlier_primary_is_refused(self):
        """거부 코드/ID 불일치·최초 EOF·다른 오류를 후속 닫힘으로 숨길 수 없다."""
        original = read_execution(self.rows["foreignRejected"])
        # 앞선 최초 거부가 정확하지 않은 변형들이 후속 닫힘으로 인정되지 않는지 본다.
        for index, changes in ((0, dict(rejectionId="wrong")), (0, dict(rejected=False, rejectionCode="", rejectionId="")), (0, dict(rejectionCode="modAdmissionClosed", rejectionId="")), (1, dict(rejected=True, rejectionCode="modVersionMismatch", rejectionId="lan.tcp-other"))):
            with self.subTest(index=index, changes=changes):  # 정확한 최초 거부가 있어야 제한된 두 후속 상태를 허용한다.
                altered = copy.deepcopy(original)
                altered["nodes"][index].update(changes)
                with self.assertRaises(PacketEvidenceError):
                    self.prove(after=report(altered))

    def test_followup_mode_never_applies_to_lobby_or_a_single_direction(self):
        """복구 전용 분류로 기존 로비의 엄격한 거부 계약을 넓히지 않는다."""
        # 복구 전용 후속 닫힘 분류가 로비나 한 방향에는 적용되지 않는지 확인한다.
        for channel, incoming in (("lobby", None), ("game", True), ("game", False)):
            with self.subTest(channel=channel, incoming=incoming):  # 명시 실제 복구 양방향 범위만 허용한다.
                with self.assertRaises(PacketEvidenceError):
                    prove_rejected_attempt(self.rows["foreignBefore"], self.rows["foreignRejected"], "modListMismatch", "lan.tcp-other", channel, incoming, closed_followups=True)

    def test_committed_four_recovery_reports_replay_without_success_flags(self):
        """네 실제 복구 보고로 거부/전체 후속0/정리/Back/원래 B 복구를 독립 대조한다."""
        audit = json.loads((ROOT / "cpppj/mod-mismatch-recovery-1426.json").read_text(encoding="utf8"))
        self.assertEqual(set(audit["reports"]), set(KINDS))
        for kind in KINDS:  # 결과의 passed 불리언 대신 커밋한 실제 행과 고정 구성 fixture를 읽는다.
            rows = audit["reports"][kind]
            code = {"list": "modListMismatch", "version": "modVersionMismatch", "content": "modContentMismatch", "runtime": "modRuntimeMismatch"}[kind]
            mid = "" if kind == "runtime" else ("lan.tcp-other" if kind == "list" else "lan.tcp-probe")
            host = prove_rejected_attempt(rows["hostBefore"], rows["hostRejected"], code, mid, "game", None, guest="unchanged", closed_followups=True)
            foreign = prove_rejected_attempt(rows["foreignBefore"], rows["foreignRejected"], code, mid, "game", None, closed_followups=True)
            for name in ("foreignCleaned", "foreignDismissed"):  # 같은 세대 전체가 World/오류 창 반납 뒤에도 남아야 한다.
                self.assertTrue(prove_retained_attempt(foreign, rows[name])["retained"])
                self.assertFalse(any(line.startswith("world\t") for line in rows[name].splitlines()))
            self.assertIn("page\tmod-lan-error\n", rows["foreignCleaned"])
            self.assertIn(code, "\n".join(line for line in rows["foreignCleaned"].splitlines() if line.startswith("raw_html_body\t")))
            self.assertNotIn(code, "\n".join(line for line in rows["foreignDismissed"].splitlines() if line.startswith("raw_html_body\t")))
            self.assertTrue(prove_retained_attempt(host, rows["hostPositive"])["retained"])
            fixed = []  # 두 실제 참가자의 고정 전투 사본과 현재 VM을 순서대로 읽는다.
            # 두 참가자의 복구 보고를 읽어 게스트 진입과 VM 진단 값을 확인한다.
            for owner, name in enumerate(("hostPositive", "recoveredPositive"), 1):
                data = read_execution(rows[name])
                self.assertEqual([data[key] for key in ("guestCreateEntered", "guestRegisterEntered", "guestStartEntered")], [1, 1, 1])
                vm = json.loads(next(line.split("\t", 1)[1] for line in rows[name].splitlines() if line.startswith("mod_diag\t")))
                lan = json.loads(next(line.split("\t", 1)[1] for line in rows[name].splitlines() if line.startswith("mod_lan\t")))
                self.assertEqual(vm["active"], 1)
                self.assertEqual(vm["snapshot"]["state"]["localOwner"], owner)
                self.assertTrue(lan["ready"] and lan["seedKnown"])
                self.assertEqual(vm["seed"], lan["seed"])
                self.assertEqual(lan["configSha256"], audit["runs"][kind]["fixture"]["b"]["sha256"])
                fixed.append(lan)
            self.assertEqual(fixed[0], fixed[1])
            sp = [next(line.split("\t")[2:] for line in rows[name].splitlines() if line.startswith("raw_sp\t")) for name in ("hostPositive", "recoveredPositive")]
            self.assertEqual(sp[0], sp[1])
            self.assertEqual(len(sp[0]), 8)


class FrozenRecoveryAuditTests(unittest.TestCase):
    """최종1428 실제 행으로 관리 삭제/로컬 오류 뒤 고정 복구를 독립 판정한다."""

    def setUp(self):
        """성공 표식 대신 실제 보고 행/설정/독립 구성 벡터를 읽는다."""
        self.audit = json.loads((ROOT / "cpppj/mod-frozen-recovery-1428.json").read_text(encoding="utf8"))  # 실제 관측 원문을 보유한다.

    def value(self, report, key):
        """단일 JSON 보고 행의 개수와 실제 내용을 대조한다."""
        values = fields(report, key)
        self.assertEqual(len(values), 1)
        return json.loads(values[0][0])

    def frozen(self, kind, report, faults):
        """최초 전투/seed와 독립 구성 해시는 유지하고 로컬 오류 부분집합만 구별한다."""
        first = self.value(self.audit["reports"][kind]["initialHost"], "mod_lan")
        current = self.value(report, "mod_lan")
        for key in ("battleId", "configSha256", "seed"):  # 다음 설정 때문에 최초 사본을 재계산할 수 없다.
            self.assertEqual(current[key], first[key])
        self.assertEqual(current["configSha256"], self.audit["runs"][kind]["config"]["sha256"])
        self.assertTrue(current["ready"] and current["seedKnown"] and not current["disposed"])
        self.assertEqual(current["failure"], "")
        self.assertEqual(current["faultedIds"], faults)

    def guest(self, report, count, active):
        """현재 active0만으로 실행 부재를 주장하지 않고 Client 누적 진입을 모두 읽는다."""
        ledger, vm = read_execution(report), guest_diagnostic(report)
        self.assertEqual([ledger[key] for key in ("guestCreateEntered", "guestRegisterEntered", "guestStartEntered")], [count] * 3)
        self.assertEqual(vm["active"], active)

    def final_players_and_sp(self, rows):
        """두 실제 기존 ID/이름/flags와8칸 SP의 정상 복구를 확인한다."""
        required = [dict(owner=1, subscriber=0x610001, name="LocalHost", flags=0x43), dict(owner=2, subscriber=0x610002, name="OpponentBot", flags=0x43)]  # 실제 초기 두 Fort의 정체성이다.
        for name in ("finalHost", "finalRecovered"):  # 어느 참가자 한쪽의 오래된 목록만 읽지 않는다.
            self.assertEqual(player_identity(rows[name]), required)
        self.assertEqual(fields(rows["finalRecovered"], "raw_session")[0][0], "2")
        values = [fields(rows[name], "raw_sp")[0][1:] for name in ("finalHost", "finalRecovered")]
        self.assertEqual(values[0], values[1])
        self.assertEqual(len(values[0]), 8)

    def test_removed_store_keeps_current_and_recovered_guest_with_original_config(self):
        """실제 비활성/삭제 뒤 최초 원문은 살아 있고 복구가 삭제 설치를 되살리지 않는다."""
        rows = self.audit["reports"]["removed"]
        self.assertTrue(visible_button(rows["detailBot"], "Disable"))
        self.assertTrue(visible_button(rows["disabledBot"], "Enable"))
        body_text = "\n".join(value[-1] for value in fields(rows["detailBot"], "raw_html_body"))  # 실제 표시 문자열은 UTF-8이며 글꼴 제어열을 노출하지 않는다.
        self.assertIn("실제 TCP", body_text)
        self.assertIn("·", body_text)
        self.assertNotIn(chr(0x1F), body_text)
        for name in ("initialBot", "disabledBot", "removedBot", "checkpointBot", "finalHost", "finalRecovered"):  # 현재/새 VM의 실제 진입과 고정 사본을 모두 대조한다.
            self.guest(rows[name], 1, 1)
            self.frozen("removed", rows[name], [])
        self.assertEqual(self.audit["settings"]["removed"]["state"]["mods"], [])
        self.assertEqual(self.audit["settings"]["removed"]["managedFiles"], [])
        self.final_players_and_sp(rows)

    def test_reenabled_next_config_never_recreates_faulted_guest_in_same_battle(self):
        """다음 활성 설치가 있어도 같은 전투의 새 프로세스는 guest 생성/등록/시작0이다."""
        rows = self.audit["reports"]["fault"]
        self.guest(rows["initialBot"], 1, 1)
        for name in ("faultBot", "enabledBot", "checkpointBot"):  # 오류 직후부터 재활성/정상 저장까지 이미 실행한 이력1을 유지한다.
            self.guest(rows[name], 1, 0)
            self.frozen("fault", rows[name], ["lan.tcp-probe"])
        self.assertTrue(visible_button(rows["enabledBot"], "Disable"))
        self.guest(rows["resumePrompt"], 0, 0)
        self.guest(rows["finalRecovered"], 0, 0)
        self.frozen("fault", rows["finalRecovered"], ["lan.tcp-probe"])
        self.guest(rows["finalHost"], 1, 1)
        self.frozen("fault", rows["finalHost"], [])
        self.assertEqual(len(self.audit["settings"]["fault"]["state"]["mods"]), 1)
        self.assertIs(self.audit["settings"]["fault"]["state"]["mods"][0]["enabled"], True)
        self.assertIsNone(self.audit["settings"]["fault"]["state"]["mods"][0]["lastError"])
        self.assertTrue(self.audit["runs"]["fault"]["faultErrorRecords"])
        for record in self.audit["runs"]["fault"]["faultErrorRecords"]:  # 시각/예산 오류 대신 의도한 공개 tick 오류였는지 실제 로그로 확인한다.
            self.assertIn("[ERROR] [mod lan.tcp-probe]", record["line"])
            self.assertIn("frozen-recovery-owner2-fault", record["line"])
        self.final_players_and_sp(rows)


class ValidatedMismatchPackageTests(unittest.TestCase):
    """실제 WB 정적 검증과 새 사용자 파일 준비의 경계를 검사한다."""
    def test_four_variants_are_wb_valid_and_keep_the_original_fixture(self):
        """공통 원문을 직접 변경하지 않고 각 차이를 실제 검증기로 정규화한다."""
        base = load_probe_fixture()
        original = copy.deepcopy(base)
        for kind in KINDS:  # runtime은 패키지가 같으며 나머지는 정확한 선언/원문 차이가 있다.
            normalized, package = variant_package(base, kind)
            self.assertEqual(json.loads(normalized), package)
            self.assertEqual(normalized == base[0], kind == "runtime")
        self.assertEqual(base, original)

    def test_new_user_keeps_actual_variant_and_refuses_path_escape(self):
        """모드 ID가 기존 파일을 덮거나 새 사용자 밖 경로를 만들 수 없다."""
        variant = variant_package(load_probe_fixture(), "list")
        with tempfile.TemporaryDirectory(prefix="netstorm-mod-mismatch-") as name:
            root = Path(name).resolve()  # 자동 정리 전에 실제 임시 경로가 지정한 temp 루트 안인지 확인한다.
            self.assertTrue(root.is_relative_to(Path(tempfile.gettempdir()).resolve()))
            user = root / "user"
            prepare_mod_probe_user(user, variant)
            self.assertEqual((user / "Mods/lan.tcp-other/main.js").read_text(encoding="utf8"), variant[1]["modules"]["main.js"])
            package = copy.deepcopy(variant[1])
            package["manifest"]["id"] = "../escape"
            with self.assertRaises(AssertionError):
                prepare_mod_probe_user(root / "bad", (json.dumps(package), package))
            self.assertFalse((root / "escape").exists())


if __name__ == "__main__":
    unittest.main()
