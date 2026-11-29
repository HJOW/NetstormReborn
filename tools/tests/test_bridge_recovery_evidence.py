#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""1422 실제 관측을 줄인 보고로 다리 복구 증명의 인과 관계와 거부 경계를 검사한다."""
import copy
import json
from pathlib import Path
import sys
import unittest

TOOLS = Path(__file__).resolve().parents[1]  # 저장소 루트에서 unittest discover로 실행해도 실제 도구를 가져온다.
ROOT = TOOLS.parent  # portable 자료는 커밋된 audit만 읽으며 로컬 extracted/게임 경로는 사용하지 않는다.
AUDIT = ROOT / "cpppj" / "bridge-recovery-observation-1422.json"  # 원본 관측의 성공/실패를 함께 보존한 자료다.
SID = 15270  # 실제 1422 TCP 복구에서 관측한 단일 동적 다리 번호다.
sys.path.insert(0, str(TOOLS))
from bridge_recovery_evidence import BridgeEvidenceError, prove_bridge_recovery


def native_reports():
    """커밋된 사건 값을 복사하되 성공 불리언 없이 실제 object/raw/trace 보고만 만든다."""
    audit = json.loads(AUDIT.read_text(encoding="utf-8"))
    causal = audit["causalEvidence"]
    # audit의 sourceFullSync 이전 두 사건은 실제 host/restart-settled.tsv의 독립 값이다.
    prefix = [
        {"flags": 3, "frame": 35, "frameBoss": True, "frameServer": True,
         "gameSeconds": 3399579.95, "sequence": 1, "sid": SID,
         "stage": "decayBegin", "target": -7, "word": 0},
        {"flags": 3, "frame": 35, "frameBoss": True, "frameServer": True,
         "gameSeconds": 3399579.95, "sequence": 2, "sid": SID,
         "stage": "decayEnd", "target": -7, "word": 56},
    ]
    host_events = prefix + [copy.deepcopy(causal["sourceFullSync"])]
    for pair in causal["hostAfterSyncDecayPairs"]:  # 실제 다섯 쌍을 원래 순서 그대로 붙인다.
        host_events.extend(copy.deepcopy(pair))
    object_row = copy.deepcopy(audit["actual"]["extraBuild"]["bridges"][0][0])
    host_object = object_row.copy()
    client_object = object_row.copy()
    host_object[8] = str(causal["hostCurrent"]["frame"])
    client_object[8] = str(causal["clientCurrent"]["frame"])
    host = {
        "role": [1, 1],
        "object": host_object,
        "raw": [SID, causal["hostCurrent"]["word"], causal["hostCurrent"]["frameFlags"]],
        "trace": {"watchedSid": SID, "written": 13, "overwritten": 0, "invalid": 0,
                  "events": host_events},
    }
    client = {
        "role": [0, 0],
        "object": client_object,
        "raw": [SID, causal["clientCurrent"]["word"], causal["clientCurrent"]["frameFlags"]],
        "trace": {"watchedSid": SID, "written": 2, "overwritten": 0, "invalid": 0,
                  "events": [copy.deepcopy(causal["received"]), copy.deepcopy(causal["popped"])]},
    }
    return host, client


def render_report(peer):
    """MCP의 실제 탭 행을 직렬화하며 누락/중복 행도 명시적으로 검사할 수 있게 둔다."""
    rows = []
    for key, prefix in (("role", "raw_network_role"), ("object", "object"), ("raw", "raw_bridge_fields")):  # 실제 고정 열 행만 원래 이름으로 쓴다.
        if key in peer:  # 시험이 지운 행은 조용히 재생성하지 않는다.
            rows.append(prefix + "\t" + "\t".join(str(value) for value in peer[key]))
    if "trace" in peer:
        rows.append("bridge_recovery\t" + json.dumps(peer["trace"], ensure_ascii=False, separators=(",", ":")))
    rows.extend(peer.get("extra", []))
    return "\n".join(rows) + "\n"


def renumber(peer):
    """의미 결함을 순번/개수 오류로 가리지 않도록 변형 뒤 장부만 다시 연속으로 맞춘다."""
    for sequence, event in enumerate(peer["trace"]["events"], 1):  # 실제 관측과 같은 1 기반 연속 번호다.
        event["sequence"] = sequence
    peer["trace"]["written"] = len(peer["trace"]["events"])


def set_current(peer, word, frame, flags):
    """현재 object/raw 행을 함께 바꿔 사건 사슬 자체의 잘못을 독립적으로 검사한다."""
    peer["object"][8] = str(frame)
    peer["raw"][1:] = [word, flags]


class BridgeRecoveryEvidenceTests(unittest.TestCase):
    """게임/패킷/성공 상태를 만들지 않고 관측 문자열의 실제 Native 관계만 대조한다."""

    def setUp(self):
        """각 검사는 독립 사본을 가져 이전 변형이나 비교기의 내부 상태를 재사용하지 않는다."""
        self.host, self.client = native_reports()  # 이 검사만 소유하는 두 보고의 구조화된 사본이다.

    def prove(self, host=None, client=None, sid=SID):
        """오직 공개 문자열 API만 호출하며 구현의 parser/수학 helper는 사용하지 않는다."""
        return prove_bridge_recovery(render_report(self.host if host is None else host),
                                     render_report(self.client if client is None else client), sid)

    def rejected(self, host=None, client=None, sid=SID):
        """불완전/모순 증거는 다른 예외나 불리언 대신 공개 증거 오류로 종료되어야 한다."""
        with self.assertRaises(BridgeEvidenceError):
            self.prove(host, client, sid)

    def test_real_1422_causal_observation_is_authority_local(self):
        """원래 strict 실패를 숨기지 않고 56/35 송수신 뒤 host 16/37까지의 다섯 감소를 증명한다."""
        result = self.prove()
        self.assertEqual(result["sid"], SID)
        self.assertEqual(result["classification"], "authority-local")
        self.assertEqual((result["wire"]["word"], result["wire"]["frame"]), (56, 35))
        self.assertEqual((result["host"]["word"], result["host"]["frame"], result["host"]["frameFlags"]), (16, 37, 32))
        self.assertEqual((result["client"]["word"], result["client"]["frame"], result["client"]["frameFlags"]), (56, 35, 0))
        self.assertEqual(result["postSyncDecayCount"], 5)
        self.assertEqual(result["crackCount"], 1)

    def test_equal_current_values_still_require_the_real_wire_chain(self):
        """후속 감소가 없는 실제 prefix/원문/수신/Pop 사슬만 exact로 분류한다."""
        self.host["trace"]["events"] = self.host["trace"]["events"][:3]
        renumber(self.host)
        set_current(self.host, 56, 35, 0)
        result = self.prove()
        self.assertEqual(result["classification"], "exact")
        self.assertEqual(result["postSyncDecayCount"], 0)
        self.assertEqual(result["crackCount"], 0)
        del self.client["trace"]
        self.rejected()

    def test_life_only_difference_is_proven_before_the_crack_threshold(self):
        """7→6→5의 명시된 감소만 있는 경우에는 프레임이 같아도 authority 차이를 설명한다."""
        self.host["trace"]["events"] = self.host["trace"]["events"][:7]
        renumber(self.host)
        set_current(self.host, 40, 35, 0)
        result = self.prove()
        self.assertEqual(result["classification"], "authority-local")
        self.assertEqual(result["postSyncDecayCount"], 2)
        self.assertEqual(result["crackCount"], 0)

    def test_native_prefix_can_initialize_then_decrease_before_full_sync(self):
        """원문 이전 0→7 초기화와 7→6 감소를 모두 설명한 뒤 수명6을 전송할 수 있다."""
        events = self.host["trace"]["events"]
        source = copy.deepcopy(events[2])
        source["word"] = 48
        self.host["trace"]["events"] = events[:2] + copy.deepcopy(events[3:5]) + [source] + events[5:]
        renumber(self.host)
        for event in self.client["trace"]["events"]:  # 두 독립 수신 경계도 실제 전송된 수명6으로 일치시킨다.
            event["word"] = 48
        set_current(self.client, 48, 35, 0)
        result = self.prove()
        self.assertEqual(result["wire"]["word"], 48)
        self.assertEqual(result["postSyncDecayCount"], 4)

    def test_finite_process_times_and_native_rollback_do_not_define_sequence(self):
        """서로 다른 프로세스 시각과 역행하는 숫자 시각을 순번 오류로 오판하지 않는다."""
        for peer in (self.host, self.client):  # 시각 크기가 아니라 원래 연속 sequence만 유지한다.
            for index, event in enumerate(peer["trace"]["events"]):  # 사건마다 더 작은 유한 정수 시각을 공급해도 기록 순번은 그대로다.
                event["gameSeconds"] = 1000 - index * 10
        self.assertEqual(self.prove()["classification"], "authority-local")

    def test_report_inputs_and_repeated_reads_are_unchanged(self):
        """비교 전후의 원문 문자열/구조화 사본과 반복 결과가 모두 동일하다."""
        before = copy.deepcopy((self.host, self.client))
        reports = (render_report(self.host), render_report(self.client))
        first = prove_bridge_recovery(*reports, SID)
        second = prove_bridge_recovery(*reports, SID)
        self.assertEqual(first, second)
        self.assertEqual((self.host, self.client), before)
        self.assertEqual((render_report(self.host), render_report(self.client)), reports)

    def test_masked_current_differences_without_the_causal_trace_are_rejected(self):
        """수명/프레임만 무시하거나 성공 표지를 덧붙여도 없어진 감소 증거를 대신하지 못한다."""
        for variant in ("no-traces", "no-decay", "success-claim"):  # 수명 차이를 설명할 증거가 없는 세 형태를 대조한다.
            with self.subTest(variant=variant):
                host, client = native_reports()
                if variant == "no-traces":
                    del host["trace"]
                    del client["trace"]
                else:
                    host["trace"]["events"] = host["trace"]["events"][:3]
                    renumber(host)
                    if variant == "success-claim":
                        host["trace"].update(success=True, passed=True, observationVerified=True)
                self.rejected(host, client)

    def test_received_and_popped_order_flags_and_payload_are_independent(self):
        """수신/Pop을 맞바꾸거나 한 경계의 WORD/프레임/flags만 바꾸면 원문과 연결되지 않는다."""
        for variant in ("swapped-events", "swapped-labels", "received-word", "popped-word", "received-frame", "popped-frame", "received-flags", "popped-flags", "extra-pop"):  # 수신 경계마다 별도 변조를 검사한다.
            with self.subTest(variant=variant):
                host, client = native_reports()
                events = client["trace"]["events"]
                if variant == "swapped-events":
                    events.reverse()
                    renumber(client)
                elif variant == "swapped-labels":
                    events[0]["stage"], events[1]["stage"] = events[1]["stage"], events[0]["stage"]
                elif variant == "extra-pop":
                    events.append(copy.deepcopy(events[1]))
                    renumber(client)
                else:
                    boundary, field = variant.split("-")
                    event = events[0 if boundary == "received" else 1]
                    event[field] = {"word": 48, "frame": 37, "flags": 0}[field]
                self.rejected(host, client)

    def test_incomplete_sequence_counter_and_loss_are_rejected(self):
        """빈 관측/중간 누락/중복 순번/장부 오류/유실을 둘 중 어느 보고에서도 허용하지 않는다."""
        for side in ("host", "client"):  # 두 보고 모두 완전한 관측 장부를 제출해야 한다.
            for variant in ("empty", "gap", "duplicate", "wrong-written", "invalid", "overwritten", "wrong-watch", "event-sid"):  # 한 장부 신호만 독립적으로 훼손한다.
                with self.subTest(side=side, variant=variant):
                    host, client = native_reports()
                    trace = (host if side == "host" else client)["trace"]
                    if variant == "empty":
                        trace.update(events=[], written=0)
                    elif variant == "gap":
                        trace["events"][0]["sequence"] = 2
                    elif variant == "duplicate":
                        trace["events"][1]["sequence"] = trace["events"][0]["sequence"]
                    elif variant == "wrong-written":
                        trace["written"] += 1
                    elif variant in ("invalid", "overwritten"):
                        trace[variant] = 1
                    elif variant == "wrong-watch":
                        trace["watchedSid"] = SID + 1
                    else:
                        trace["events"][0]["sid"] = SID + 1
                    self.rejected(host, client)

    def test_only_one_full_sync_and_complete_host_decay_pairs_are_allowed(self):
        """일반 전송/추가 원문/다른 단계/미완 쌍/파괴는 연속 장부가 있어도 증명 범위 밖이다."""
        for variant in ("normal-written", "extra-written", "unpaired-prefix", "unpaired-tail", "received-on-host", "destroyed"):  # 장부를 맞춘 뒤에도 지원하지 않는 사건 구조는 거부해야 한다.
            with self.subTest(variant=variant):
                host, client = native_reports()
                events = host["trace"]["events"]
                if variant == "normal-written":
                    events[2]["flags"] = 0
                elif variant == "extra-written":
                    events.append(copy.deepcopy(events[2]))
                elif variant == "unpaired-prefix":
                    del events[0]
                elif variant == "unpaired-tail":
                    events.pop()
                else:
                    events[-1]["stage"] = "received" if variant == "received-on-host" else "destroyed"
                renumber(host)
                self.rejected(host, client)

    def test_authority_and_boundary_flags_cannot_change(self):
        """현재 역할과 각 사건의 실제 역할/flags를 별도로 확인해 중간 권한 변경을 거부한다."""
        for side in ("host", "client"):  # 어느 프로세스의 현재 역할이 뒤집혀도 잘못된 증거다.
            host, client = native_reports()
            peer = host if side == "host" else client
            peer["role"] = [0, 0] if side == "host" else [1, 1]
            with self.subTest(side=side, field="role"):
                self.rejected(host, client)
        for side, index in (("host", 0), ("host", 2), ("host", 8), ("client", 0), ("client", 1)):  # 서로 다른 실제 호출 경계의 Frame 문맥을 고른다.
            for field in ("frameBoss", "frameServer", "flags"):  # prefix/원문/Crack/수신/Pop 경계를 독립 변형한다.
                with self.subTest(side=side, index=index, field=field):
                    host, client = native_reports()
                    event = (host if side == "host" else client)["trace"]["events"][index]
                    event[field] = not event[field] if field != "flags" else event[field] ^ 4
                    self.rejected(host, client)

    def test_native_subtraction_and_post_sync_reduction_one_are_required(self):
        """감소량/결과가 맞지 않거나 범위 밖 수명을 만든 경우를 비트 마스크로 정상화하지 않는다."""
        for variant in ("wrong-result", "pair-target", "zero-reduction", "two-reduction", "negative-reduction", "signed-overflow", "non-life-bit"):  # 결과 마스크와 입력 감소량의 독립 오류를 검사한다.
            with self.subTest(variant=variant):
                host, client = native_reports()
                events = host["trace"]["events"]
                if variant == "wrong-result":
                    events[4]["word"] = 40
                elif variant == "pair-target":
                    events[4]["target"] = 2
                elif variant == "non-life-bit":
                    for event in events[4:]:  # 잘못 바뀐 비수명 비트를 이후 사슬과 현재 값까지 일관되게 운반한다.
                        event["word"] |= 1
                    set_current(host, 17, 37, 32)
                else:
                    host["trace"]["events"] = events[:5]
                    begin, end = host["trace"]["events"][-2:]
                    target, word = {"zero-reduction": (0, 56), "two-reduction": (2, 40),
                                    "negative-reduction": (-1, 64), "signed-overflow": (-2147483648, 56)}[variant]
                    begin["target"] = end["target"] = target
                    end["word"] = word
                    set_current(host, word, 35, 0)
                    renumber(host)
                self.rejected(host, client)

    def test_continuity_is_required_between_prefix_source_and_every_decay(self):
        """각 쌍을 따로 보면 정상이어도 앞 쌍의 끝/원문과 연결되지 않으면 거부한다."""
        for variant in ("prefix-source", "source-first-decay", "between-decays"):  # 인접한 세 종류의 사슬 연결을 각각 끊는다.
            with self.subTest(variant=variant):
                host, client = native_reports()
                events = host["trace"]["events"]
                if variant == "prefix-source":
                    host["trace"]["events"] = events[:2] + copy.deepcopy(events[3:5]) + events[2:]
                    renumber(host)
                else:
                    index = 3 if variant == "source-first-decay" else 5
                    events[index]["word"] = 56
                    events[index + 1]["word"] = 48
                    if index == 3:
                        events[index]["word"] = 48
                        events[index + 1]["word"] = 40
                self.rejected(host, client)

    def test_prefix_initialization_is_exact_and_not_an_unbounded_life_increase(self):
        """초기화 -7 대신 -8로 수명8을 만든 사슬은 현재/송수신까지 같아도 지원하지 않는다."""
        events = self.host["trace"]["events"][:3]
        events[0]["target"] = events[1]["target"] = -8
        events[1]["word"] = events[2]["word"] = 64
        self.host["trace"]["events"] = events
        renumber(self.host)
        set_current(self.host, 64, 35, 0)
        for event in self.client["trace"]["events"]:  # 잘못된 수명8을 받은 두 경계의 값도 같게 만든다.
            event["word"] = 64
        set_current(self.client, 64, 35, 0)
        self.rejected()

    def test_life_one_is_valid_but_zero_requires_destroy_outside_this_proof(self):
        """수명2→1의 완료는 설명하되 1→0을 정상 DecayEnd로 꾸민 사슬은 거부한다."""
        events = self.host["trace"]["events"]
        pair = copy.deepcopy(events[-2:])
        pair[0]["word"], pair[1]["word"] = 16, 8
        events.extend(pair)
        renumber(self.host)
        set_current(self.host, 8, 37, 32)
        self.assertEqual(self.prove()["postSyncDecayCount"], 6)
        pair = copy.deepcopy(pair)
        pair[0]["word"], pair[1]["word"] = 8, 0
        events.extend(pair)
        renumber(self.host)
        set_current(self.host, 0, 37, 32)
        self.rejected()

    def test_crack_is_the_native_threshold_change_to_first_match_37(self):
        """5→4에서만 35→37이고 동등 코드인38/Hard 품질/역변화/누락 Crack은 거부한다."""
        for variant in ("missing-crack", "premature-crack", "frame38", "hard-quality", "reverse-frame"):  # 원문 임계점/첫 검색/품질/방향을 바꾸는 오류다.
            with self.subTest(variant=variant):
                host, client = native_reports()
                events = host["trace"]["events"]
                if variant == "missing-crack":
                    for event in events[8:]:  # 잘못된35가 현재 값까지 유지되더라도 임계점 Crack은 필수다.
                        event["frame"] = 35
                    set_current(host, 16, 35, 0)
                elif variant == "premature-crack":
                    host["trace"]["events"] = events[:5]
                    host["trace"]["events"][-1]["frame"] = 37
                    renumber(host)
                    set_current(host, 48, 37, 32)
                elif variant == "reverse-frame":
                    for event in events[10:]:  # 이미 금 간 뒤의 37→35 복귀는 Native 감소가 만들지 않는다.
                        event["frame"] = 35
                    set_current(host, 16, 35, 0)
                else:
                    frame, flags = (38, 32) if variant == "frame38" else (39, 64)
                    for event in events[8:]:  # 원문 첫 검색 결과37을 임의의 유사/Hard 프레임으로 대체하지 않는다.
                        event["frame"] = frame
                    set_current(host, 16, frame, flags)
                self.rejected(host, client)

    def test_current_values_must_equal_pop_and_the_last_native_event(self):
        """현재 life/frame/프레임 flags는 사슬 끝과 각각 같아야 하며 다른 값은 면제하지 않는다."""
        for side in ("host", "client"):  # 현재 값은 양쪽 모두 자기 마지막 관측 경계와 대조한다.
            for field in ("word", "frame", "frame-flags"):  # 전체 WORD와 프레임과 원본 flags를 별도로 변조한다.
                with self.subTest(side=side, field=field):
                    host, client = native_reports()
                    peer = host if side == "host" else client
                    if field == "word":
                        peer["raw"][1] = 24 if side == "host" else 48
                    elif field == "frame":
                        peer["object"][8] = "35" if side == "host" else "37"
                    else:
                        peer["raw"][2] = 0 if side == "host" else 32
                    self.rejected(host, client)

    def test_every_other_current_object_field_must_match(self):
        """SID/자산/owner/HP/위치/목표/나머지 원문 열을 frame8과 함께 마스킹하지 않는다."""
        for index in range(15):  # 실제 object15열 중 frame8을 제외한 모든 필드를 개별 변형한다.
            if index == 8:
                continue
            with self.subTest(index=index):
                host, client = native_reports()
                host["object"][index] += "1"
                self.rejected(host, client)
        self.host["object"][1] = self.client["object"][1] = "sunWalker"
        self.rejected()

    def test_missing_duplicate_or_malformed_report_rows_are_rejected(self):
        """필수 행 누락/중복/깨진 JSON이나 열 구조는 정상 증거로 복구하지 않는다."""
        for side in ("host", "client"):  # 어느 보고의 필수 행도 생략할 수 없다.
            for key in ("role", "object", "raw", "trace"):  # 실제 네 종류의 보고 행을 차례로 검사한다.
                for variant in ("missing", "duplicate"):  # 누락과 모호한 중복을 각각 재현한다.
                    with self.subTest(side=side, key=key, variant=variant):
                        host, client = native_reports()
                        peer = host if side == "host" else client
                        if variant == "missing":
                            del peer[key]
                        else:
                            one_row = {key: copy.deepcopy(peer[key])}
                            peer["extra"] = render_report(one_row).splitlines()
                        self.rejected(host, client)
        for row in ("bridge_recovery\t{", "bridge_recovery\t[]", "raw_bridge_fields\t15270\t16", "raw_network_role\t1"):  # 원문 행 자체의 형식 결함을 재현한다.
            with self.subTest(row=row):
                host, client = native_reports()
                del host["trace" if row.startswith("bridge_recovery") else "raw" if row.startswith("raw_bridge") else "role"]
                host["extra"] = [row]
                self.rejected(host, client)

    def test_sid_types_bounds_and_event_numeric_types_are_strict(self):
        """불리언/문자열/소수/범위 밖 값을 SID나 원문 정수로 암묵 변환하지 않는다."""
        for sid in (0, -1, 65536, True, float(SID), str(SID), None):  # 공개 API도 정상 범위의 실제 정수 SID만 받는다.
            with self.subTest(sid=sid):
                self.rejected(sid=sid)
        for field, value in (("sequence", True), ("sequence", 1.0), ("sid", str(SID)), ("word", -1),
                             ("word", 65536), ("word", 56.0), ("word", True), ("frame", "35"),
                             ("frame", 35.0), ("target", False), ("target", 2147483648),
                             ("target", -2147483649), ("flags", -1), ("flags", 4294967296),
                             ("flags", True), ("frameBoss", 1), ("frameServer", 1), ("stage", 0),
                             ("stage", []), ("stage", {})):  # 각 필드가 요구한 Native 타입/폭을 넘지 못하게 한다.
            with self.subTest(field=field, value=value):
                host, client = native_reports()
                host["trace"]["events"][0][field] = value
                self.rejected(host, client)

    def test_out_of_scope_wire_life_cannot_decrease_into_valid_range(self):
        """초기화 prefix 없이 수명8을 전송한 뒤7로 줄여도 유효 사슬로 분류하지 않는다."""
        source = copy.deepcopy(self.host["trace"]["events"][2])  # 실제 Written의 문맥만 보존하고 경계 밖 수명을 넣는다.
        begin, end = copy.deepcopy(self.host["trace"]["events"][3:5])
        source["word"] = begin["word"] = 64
        end["word"] = 56
        self.host["trace"]["events"] = [source, begin, end]
        renumber(self.host)
        for event in self.client["trace"]["events"]:  # 수신/Pop도 같은 전체64로 맞춰 단순 전송 불일치로 실패하지 않게 한다.
            event["word"] = 64
        set_current(self.host, 56, 35, 0)
        set_current(self.client, 64, 35, 0)
        self.rejected()

    def test_trace_structure_counts_and_finite_time_types_are_strict(self):
        """배열/장부/시각의 잘못된 유형과 NaN/무한대를 증거에 섞을 수 없다."""
        for field, value in (("watchedSid", True), ("watchedSid", float(SID)), ("written", 13.0),
                             ("written", True), ("invalid", False), ("overwritten", "0"),
                             ("events", None), ("events", {})):  # 장부도 정수와 사건 배열을 암묵 변환하지 않는다.
            with self.subTest(field=field, value=value):
                host, client = native_reports()
                host["trace"][field] = value
                self.rejected(host, client)
        for value in (True, "3399579.95", None, float("nan"), float("inf"), float("-inf")):  # 유한 int/float 이외 값은 시각 증거가 아니다.
            with self.subTest(gameSeconds=value):
                host, client = native_reports()
                host["trace"]["events"][0]["gameSeconds"] = value
                self.rejected(host, client)
        for field in ("sequence", "stage", "sid", "word", "frame", "target", "flags", "gameSeconds", "frameBoss", "frameServer"):  # 모든 사건 필드의 누락을 한 번씩 확인한다.
            with self.subTest(missing=field):
                host, client = native_reports()
                del host["trace"]["events"][0][field]
                self.rejected(host, client)


if __name__ == "__main__":
    unittest.main()  # 별도 게임/프로세스 없이 공개 비교기만 검사한다.
