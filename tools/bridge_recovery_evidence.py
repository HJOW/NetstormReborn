#!/usr/bin/env python3
"""단일 상대의 pattern0/quality2 다리 복구를 실제 Native 관측 사슬로만 판정한다."""
import argparse
import json
import math
from pathlib import Path

LIFE_MASK = 0x78  # 원본 raw WORD의 수명 네 비트이며 다른 비트는 그대로 보존해야 한다.
FRAME_FLAGS = {35: 0, 37: 0x20}  # Frames0의 이 관문용 원본 프레임이다. 같은 코드인38은 첫 검색 결과가 아니다.
CRACK_LIFE = 5  # 독립 원본 Life fixture의5→4에서만35→37이 일어난다.
STAGES = {"written", "received", "popped", "decayBegin", "decayEnd", "destroyed"}  # 현재 고정 관측기의 사건 이름이다.


class BridgeEvidenceError(ValueError):
    """필요한 증거가 없거나 모순돼 권한별 차이로 분리할 수 없음을 나타낸다."""


def _require(condition, message):
    """실패를 참/거짓 기본값으로 대체하지 않고 정확한 조사 실패로 반환한다."""
    if not condition:
        raise BridgeEvidenceError(message)


def _integer(value, minimum, maximum, name):
    """bool이나 문자열을 정수로 절삭하지 않고 Native 범위의 값만 허용한다."""
    _require(type(value) is int and minimum <= value <= maximum, f"{name}: 정수 범위/종류 오류")
    return value


def _number(value):
    """제공한 유한 시각만 검사하며 시각으로 프로세스 사이 사건 순서를 추정하지 않는다."""
    _require(type(value) in (int, float), "gameSeconds: 숫자 종류 오류")
    try:
        valid = math.isfinite(value)
    except OverflowError:
        valid = False
    _require(valid, "gameSeconds: 유한하지 않은 값")


def _rows(report, key):
    """같은 보고의 정확한 TSV 키만 읽고 다른 관측 행을 해석하지 않는다."""
    return [line.split("\t")[1:] for line in report.splitlines() if line.startswith(key + "\t")]  # 같은 이름의 중복은 호출자가 따로 거부한다.


def _one(rows, name):
    """필수 행/사건은 정확히 한 개여야 하며 누락/중복을 성공으로 추정하지 않는다."""
    _require(len(rows) == 1, f"{name}: 행/사건 누락 또는 중복")
    return rows[0]


def _unique_object(pairs):
    """진단 JSON의 중복 키가 이전 값을 숨기지 못하도록 거부한다."""
    result = {}  # 입력의 각 이름을 한 번만 보유하는 현재 객체다.
    for key, value in pairs:  # 중첩 JSON 객체도 같은 중복 규칙을 적용한다.
        _require(key not in result, "관측 JSON 중복 키")
        result[key] = value
    return result


def _trace(report, sid, host):
    """유실 없는 고정 링과 현재 역할·각 사건의 실제 Native 타입을 검증한다."""
    role = _one(_rows(report, "raw_network_role"), "현재 역할")
    _require(role == (["1", "1"] if host else ["0", "0"]), "관측 구간의 현재 host/client 역할 불일치")
    row = _one(_rows(report, "bridge_recovery"), "다리 관측")
    _require(len(row) == 1, "다리 관측 TSV 열 오류")
    try:
        trace = json.loads(row[0], object_pairs_hook=_unique_object)
    except (ValueError, TypeError) as error:
        raise BridgeEvidenceError(f"다리 관측 JSON 오류: {error}") from error
    _require(type(trace) is dict, "다리 관측 객체 없음")
    _require(_integer(trace.get("watchedSid"), 1, 65535, "watchedSid") == sid, "관측 SID 불일치")
    _require(_integer(trace.get("invalid"), 0, (1 << 64) - 1, "invalid") == 0, "관측 오류 존재")
    _require(_integer(trace.get("overwritten"), 0, (1 << 64) - 1, "overwritten") == 0, "관측 구간 유실")
    events = trace.get("events")  # 원래 순서의 목록이며 정렬하거나 누락 행을 만들어 넣지 않는다.
    _require(type(events) is list and 0 < len(events) <= 256, "관측 사건 목록/용량 오류")
    _require(_integer(trace.get("written"), 1, 256, "written") == len(events), "전체 사건 계수 불일치")
    for index, event in enumerate(events, 1):  # 프레임 시각 역행을 허용하고 기록 sequence만 연속으로 요구한다.
        _require(type(event) is dict, "관측 사건 객체 오류")
        _require(_integer(event.get("sequence"), 1, 256, "sequence") == index, "관측 순서 누락/중복")
        _require(_integer(event.get("sid"), 1, 65535, "사건 SID") == sid, "다른 SID의 사건 혼입")
        _require(type(event.get("stage")) is str and event["stage"] in STAGES, "지원하지 않는 관측 사건")
        word = _integer(event.get("word"), 0, 65535, "WORD")
        _require(((word & LIFE_MASK) >> 3) <= 7, "원본 관문 범위 밖의 이전/전송 수명")
        frame = _integer(event.get("frame"), -(1 << 31), (1 << 31) - 1, "frame")
        _require(frame in FRAME_FLAGS, "pattern0/quality2 외 프레임 또는 원본 첫 검색 결과가 아닌 프레임")
        _integer(event.get("target"), -(1 << 31), (1 << 31) - 1, "target")
        _integer(event.get("flags"), 0, (1 << 32) - 1, "flags")
        _number(event.get("gameSeconds"))
        _require(type(event.get("frameBoss")) is bool and type(event.get("frameServer")) is bool, "프레임 권한 종류 오류")
    return events


def _value(event):
    """WORD/프레임은 부분 마스크가 아닌 전체 값으로 연결한다."""
    return event["word"], event["frame"]


def _decays(events, value, prefix=False):
    """원본의 초기0→7과 정상1단계 감소/정확한 Crack 전환으로만 사슬을 재생한다."""
    _require(len(events) % 2 == 0, "끝나지 않은 감소 사건")
    pairs = []  # 관측된 전후 쌍만 결과에 보존한다.
    cracks = 0  # 실제35→37 경계를 통과한 관측 쌍 수다.
    for index in range(0, len(events), 2):  # 다른 종류의 사건을 건너뛰지 않는다.
        begin, end = events[index:index + 2]
        _require(begin["stage"] == "decayBegin" and end["stage"] == "decayEnd", "정상 감소 전후 이외 사건")
        _require(begin["flags"] == end["flags"] == 3, "감소 경계의 현재 boss/server 권한 불일치")
        _require(all(event["frameBoss"] and event["frameServer"] for event in (begin, end)), "감소 프레임의 host 권한 불일치")  # 두 실제 경계의 문맥도 각각 검사한다.
        _require(begin["target"] == end["target"], "감소량 전후 불일치")
        if value is None:
            value = _value(begin)  # 관측 시작 이전 상태를 추정하지 않고 첫 제공 값을 시작점으로 쓴다.
        _require(_value(begin) == value, "감소 사슬의 이전 값 불일치")
        old_word, old_frame = value
        previous = (old_word & LIFE_MASK) >> 3
        reduction = begin["target"]  # 원문 signed DWORD의 실제 입력이다.
        initialization = prefix and previous == 0 and reduction == -7
        _require(initialization or reduction == 1, "이 단일 다리 관문의 초기화/정상 감소량 이외 입력")
        remaining = previous - reduction
        _require(1 <= remaining <= 7, "정상 감소 뒤 수명 범위/삭제 경계")
        expected_word = (old_word & ~LIFE_MASK) | ((remaining * 8) & LIFE_MASK)
        expected_frame = old_frame
        if previous >= CRACK_LIFE > remaining and old_frame == 35:
            expected_frame = 37  # 독립 원본 fixture4366행의 첫 검색 결과만 허용한다.
            cracks += 1
        _require(_value(end) == (expected_word, expected_frame), "원본 수명 비트 보존/Crack 전환 불일치")
        value = _value(end)
        pairs.append({"beginSequence": begin["sequence"], "endSequence": end["sequence"], "before": [old_word, old_frame], "after": list(value), "reduction": reduction})
    return value, pairs, cracks


def _current(report, sid):
    """현재 객체/다리 행을 중복 없이 읽고 지원하는 실제 프레임/flags를 대조한다."""
    object_row = _one([row for row in _rows(report, "object") if row and row[0] == str(sid)], "현재 다리 객체")  # 실제 관측 SID의 객체만 골라 중복을 검사한다.
    bridge = _one([row for row in _rows(report, "raw_bridge_fields") if row and row[0] == str(sid)], "현재 다리 필드")  # 같은 SID의 전체 WORD/flags 행도 하나여야 한다.
    _require(len(object_row) == 15 and object_row[1].lower() == "bridge" and len(bridge) == 3, "현재 객체 종류/열 오류")
    try:
        owner, frame = int(object_row[2]), int(object_row[8])
        word, flags = int(bridge[1]), int(bridge[2])
    except ValueError as error:
        raise BridgeEvidenceError("현재 다리 정수 필드 오류") from error
    _require(1 <= owner <= 8 and 0 <= word <= 65535 and frame in FRAME_FLAGS, "현재 다리 소유자/WORD/프레임 범위 오류")
    _require(((word & LIFE_MASK) >> 3) <= 7, "원본 관문 범위 밖의 현재 수명")
    _require(flags == FRAME_FLAGS[frame], "현재 다리의 원본 프레임 flags 불일치")
    return object_row, {"word": word, "frame": frame, "frameFlags": flags}


def prove_bridge_recovery(host_report, client_report, sid):
    """단일 관측 SID의 복원 보존과 후속 권한 차이를 증명하며 다른 공유 상태는 판정하지 않는다."""
    _integer(sid, 1, 65535, "기대 SID")
    host = _trace(host_report, sid, True)
    client = _trace(client_report, sid, False)
    written = _one([event for event in host if event["stage"] == "written"], "전체 동기화 writer")  # 전체 호스트 사건에서 원문 생성의 누락/추가를 모두 확인한다.
    _require(written["flags"] == 1 and written["target"] == 0 and written["frameBoss"] and written["frameServer"], "전체 동기화 writer 인자/문맥 불일치")
    _require(len(client) == 2 and client[0]["stage"] == "received" and client[1]["stage"] == "popped", "단일 최초 수신/Pop 이외 client 사건")
    received, popped = client
    _require(received["flags"] == 1 and popped["flags"] == 9 and received["target"] == popped["target"] == 0, "최초 수신 oldState/Pop flags 불일치")
    _require(not any(event["frameBoss"] or event["frameServer"] for event in client), "수신/Pop 프레임의 client 권한 불일치")  # 두 실제 client 사건만 확인한다.
    wire = _value(written)
    _require(_value(received) == wire == _value(popped), "canonical 원문/decoded 수신/Pop 전체 값 불일치")
    split = written["sequence"] - 1
    prefix_value, _, _ = _decays(host[:split], None, True)
    _require(prefix_value is None or prefix_value == wire, "동기화 전 관측과 canonical 원문 불일치")
    final, pairs, cracks = _decays(host[split + 1:], wire)
    host_object, host_current = _current(host_report, sid)
    client_object, client_current = _current(client_report, sid)
    _require(host_object[:8] + host_object[9:] == client_object[:8] + client_object[9:], "수명/Crack 외 객체 필드 불일치")
    _require((host_current["word"], host_current["frame"]) == final, "host 현재값이 후속 감소 사슬과 다름")
    _require((client_current["word"], client_current["frame"]) == wire, "client 현재값이 마지막 Pop과 다름")
    _require(not ((host_current["word"] ^ client_current["word"]) & ~LIFE_MASK), "비수명 WORD 비트 변경")
    return {"sid": sid, "classification": "exact" if host_current == client_current else "authority-local", "wire": {"word": wire[0], "frame": wire[1]}, "host": host_current, "client": client_current, "postSyncDecayCount": len(pairs), "crackCount": cracks, "decays": pairs, "scope": "single-peer-pattern0-quality2-observed-word-frame"}


def main():
    """기존 두 TSV만 읽어 관측 SID의 증거를 JSON으로 저장하며 실제 게임을 실행하지 않는다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--host", required=True, type=Path)
    parser.add_argument("--client", required=True, type=Path)
    parser.add_argument("--sid", required=True, type=int)
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    result = prove_bridge_recovery(args.host.read_text(encoding="utf8"), args.client.read_text(encoding="utf8"), args.sid)
    text = json.dumps(result, ensure_ascii=False, indent=2) + "\n"
    if args.output:
        args.output.write_text(text, encoding="utf8")
    print(text, end="")


if __name__ == "__main__":
    main()
