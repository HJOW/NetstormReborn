#!/usr/bin/env python3
"""유실 없는 Client 장부로 새 TCP 거부와 guest 진입 부재만 증명한다."""
import json

U64 = (1 << 64) - 1  # 원본 진단 계수의 최대 정수이며 bool/문자열은 허용하지 않는다.
GUEST = ("guestCreateEntered", "guestRegisterEntered", "guestStartEntered")  # 실제 game runner의 세 진입 경계다.
COUNTERS = ("nativeConnect", "connectPacketStored", "queued", "dispatched")  # 보관과 실제 Native 진입을 구별한다.


class PacketEvidenceError(ValueError):
    """누락/모순 증거를 성공0으로 보충하지 않고 명시적으로 거절한다."""


def require(condition, message):
    """증명에 필요한 조건을 만족하지 못하면 호출자에게 원인을 반환한다."""
    if not condition:
        raise PacketEvidenceError(message)


def integer(value, maximum=U64):
    """진단 정수는 실제 JSON 정수와 범위로 확인하고 암묵 변환하지 않는다."""
    require(type(value) is int and 0 <= value <= maximum, "진단 정수 종류/범위 오류")
    return value


def unique_object(pairs):
    """같은 JSON 키를 뒤 값으로 덮어 가짜0을 만들 수 없게 한다."""
    result = {}  # 이 객체에 실제로 나타난 이름만 보유한다.
    for key, value in pairs:  # 중첩 객체도 같은 중복 규칙을 사용한다.
        require(key not in result, "진단 JSON 중복 키")
        result[key] = value
    return result


def row_json(report, key):
    """정확한 보고 키 한 행의 JSON만 읽는다."""
    rows = [line.split("\t")[1:] for line in report.splitlines() if line.startswith(key + "\t")]  # 다른 보고 행은 해석하지 않는다.
    require(len(rows) == 1 and len(rows[0]) == 1, "진단 행 누락/중복/열 오류: " + key)
    try:
        value = json.loads(rows[0][0], object_pairs_hook=unique_object)
    except (ValueError, TypeError) as error:
        raise PacketEvidenceError("진단 JSON 오류: " + key) from error
    require(type(value) is dict, "진단 객체 누락: " + key)
    return value


def type_counts(rows, total):
    """양수 희소 타입 배열은 정렬/중복/합계까지 확인한다."""
    require(type(rows) is list, "타입별 진단 배열 오류")
    previous, summed = 0, 0  # type0은 미지원이며 첫 항목도1 이상이어야 한다.
    for row in rows:  # 실제 타입 범위1..137의 한 번씩만 허용한다.
        require(type(row) is dict, "타입별 진단 객체 오류")
        kind, count = integer(row.get("type"), 137), integer(row.get("count"))
        require(kind > previous and count > 0, "타입 배열 중복/순서/빈 계수 오류")
        previous, summed = kind, summed + count
    require(summed == total, "전체/타입별 실제 진입 계수 불일치")


def read_execution(report):
    """고정 장부의 종류/연속 세대/손실과 모든 보존 필드를 검증한다."""
    value = row_json(report, "packet_execution")
    for key, expected in (("version", 1), ("capacity", 128), ("typeCount", 138)):  # 다른 관측 버전을 추정해서 읽지 않는다.
        require(integer(value.get(key)) == expected, "장부 버전/폭 불일치")
    require(integer(value.get("dropped")) == integer(value.get("invalid")) == 0 and value.get("overflow") is False, "손실/오류/포화된 관측")
    count = integer(value.get("count"), 128)
    nodes = value.get("nodes")  # 보고가 제공한 발급 순서를 그대로 사용한다.
    require(type(nodes) is list and len(nodes) == count, "접속 장부 개수 오류")
    for key in GUEST:  # VM 생성 시도를 포함한 모든 진입 계수는 필수다.
        integer(value.get(key))
    require(value[GUEST[0]] >= value[GUEST[1]] >= value[GUEST[2]], "guest 생성/등록/시작 누계 모순")
    unbound = integer(value.get("unboundDispatched"))
    type_counts(value.get("unboundByType"), unbound)
    integer(value.get("lastUnboundEntry"), (1 << 32) - 1)
    for generation, node in enumerate(nodes, 1):  # 재사용 token과 별개인 연속 세대 번호다.
        require(type(node) is dict and integer(node.get("generation")) == generation, "접속 세대 누락/중복/역순")
        require(integer(node.get("token"), (1 << 32) - 1) > 0 and node.get("channel") in ("game", "lobby", "meta"), "접속 token/경로 오류")
        for key in ("incoming", "admissionRequired", "admissionReady", "rejected", "closed"):  # 정수1을 역할 bool로 허용하지 않는다.
            require(type(node.get(key)) is bool, "접속 역할/상태 종류 오류")
        for key, maximum in (("rejectionCode", 63), ("rejectionId", 64)):  # 실제 고정 배열의 바이트 한도를 지킨다.
            text = node.get(key)
            require(type(text) is str and "\0" not in text, "거부 코드/ID 종류 오류")
            try:
                size = len(text.encode("utf8"))
            except UnicodeEncodeError as error:
                raise PacketEvidenceError("거부 코드/ID UTF-8 오류") from error
            require(size <= maximum, "거부 코드/ID 범위 오류")
        for key in COUNTERS:  # 초기 보관이 있어도 queued/dispatch와 섞지 않는다.
            integer(node.get(key))
        for counter, types, entry in (("queued", "queuedByType", "lastQueuedEntry"), ("dispatched", "dispatchedByType", "lastDispatchedEntry")):  # 선택 타입/F와 실제 전체 진입 수를 연결한다.
            type_counts(node.get(types), node[counter])
            integer(node.get(entry), (1 << 32) - 1)
            require(node[counter] != 0 or node[entry] == 0, "진입0인데 마지막F가 남은 모순")
    return value


def guest_diagnostic(report):
    """MOD가 강제로 꺼진 검사를 불일치 검사로 오인하지 않고 실제 활성 캐시도 대조한다."""
    value = row_json(report, "mod_diag")
    integer(value.get("active"), 8)
    integer(value.get("seed"), (1 << 32) - 1)
    require(type(value.get("sessionId")) is str, "MOD 세션 식별자 종류 오류")
    require(value.get("forcedOff") is False, "MOD 강제 꺼짐 상태는 해당 관문의 대상이 아님")
    return value


def prove_rejected_attempt(before_report, after_report, code, mod_id, channel, incoming, guest="zero", *, closed_followups=False):
    """새 TCP 세대의 명시 거부·모든 F0과 guest0/기존 VM 유지 범위를 증명한다."""
    require(type(closed_followups) is bool and (not closed_followups or (channel == "game" and incoming is None)), "후속 닫힘은 실제 게임 복구의 양방향 관측에만 허용")
    before, after = read_execution(before_report), read_execution(after_report)
    require(after["count"] > before["count"], "새 실제 TCP 접속 증거 없음")
    for left, right in zip(before["nodes"], after["nodes"]):  # 이미 있던 세대를 삭제/재번호해 새 거부로 재사용하지 못한다.
        require(all(left[key] == right[key] for key in ("generation", "token", "channel", "incoming", "admissionRequired")), "기존 접속 정체성 변경")
        require(all(right[key] >= left[key] for key in COUNTERS), "기존 Native 진입 계수 초기화")
        require(not left["rejected"] or (right["rejected"] and left["rejectionCode"] == right["rejectionCode"] and left["rejectionId"] == right["rejectionId"]), "기존 거부 기록 소실")
        require(not left["closed"] or right["closed"], "기존 닫힘 기록 소실")
        require(not left["admissionReady"] or right["admissionReady"], "기존 합의 완료 기록 소실")
    added = after["nodes"][before["count"]:]  # 이 실패 시도의 새 접속만 선택한다.
    primary, followups = [], []  # 최초 정확 거부와 그 뒤의 닫힌 미합의 연결을 모두 보존한다.
    for node in added:  # 하나만 골라 정상 진입한 다른 새 접속을 숨기지 않는다.
        require(node["channel"] == channel and (incoming is None or node["incoming"] is incoming), "새 접속의 실제 경로/방향 불일치")
        require(node["admissionRequired"] and node["closed"] and not node["admissionReady"], "Native 이전 닫힌 미합의 접속이 아님")
        if node["rejected"] and node["rejectionCode"] == code and node["rejectionId"] == mod_id:
            primary.append(node["generation"])
        else:
            require(closed_followups and primary, "실제 거부 원인/ID 불일치 또는 최초 거부 전 후속 접속")
            eof = node["rejected"] and node["rejectionCode"] == "modAdmissionClosed" and node["rejectionId"] == ""  # 실제 recv EOF의 별도 거부만 허용한다.
            cancelled = not node["rejected"] and node["rejectionCode"] == node["rejectionId"] == ""  # World 정리가 합의 전 반납한 연결이다.
            require(eof or cancelled, "알 수 없는 후속 거부/취소 원인")
            followups.append(dict(generation=node["generation"], disposition="admission-eof" if eof else "closed-unadmitted"))
        if closed_followups:
            require(node["connectPacketStored"] == 0, "게임 복구 거부/후속 접속에서 Native 접속 원문을 보관함")
        require(node["nativeConnect"] == node["queued"] == node["dispatched"] == 0, "거부 접속에서 Native1/receiver에 이미 진입함")
    require(primary, "정확한 최초 MOD 불일치 거부 없음")
    old_vm, new_vm = guest_diagnostic(before_report), guest_diagnostic(after_report)
    if guest == "zero":
        require(all(before[key] == after[key] == 0 for key in GUEST) and old_vm["active"] == new_vm["active"] == 0, "guest runtime 생성/등록/시작 부재가 아님")
    elif guest == "unchanged":
        require(all(before[key] == after[key] for key in GUEST) and old_vm["active"] > 0 and old_vm["active"] == new_vm["active"], "기존 host의 guest 진입 증가/중지")
        require(type(old_vm.get("sessionId")) is str and old_vm["sessionId"] and all(old_vm.get(key) == new_vm.get(key) for key in ("sessionId", "seed")), "기존 host의 VM/seed 변경")
    else:
        raise PacketEvidenceError("지원하지 않는 guest 증명 범위")
    return dict(classification="rejected-before-native", code=code, id=mod_id, channel=channel, generations=[node["generation"] for node in added], nodes=added, guestMode=guest, beforeGuest={key: before[key] for key in GUEST}, afterGuest={key: after[key] for key in GUEST}, primaryGenerations=primary, closedFollowups=followups)


def prove_retained_attempt(proof, report):
    """실제 취소/정상 상대 입장 뒤에도 원래 거부 세대의 증거가 그대로 남는지 확인한다."""
    after = read_execution(report)
    require(proof.get("classification") == "rejected-before-native" and proof.get("nodes"), "검증한 최초 거부 사슬 없음")
    for original in proof["nodes"]:  # 후속 정상 노드/VM은 허용하되 원래 거부 노드는 지우거나 변경할 수 없다.
        generation = original["generation"]
        require(generation <= after["count"] and after["nodes"][generation - 1] == original, "cleanup/정상 대조 뒤 거부 사슬 변경 또는 소실")
    return dict(generations=proof["generations"], currentNodeCount=after["count"], retained=True)
