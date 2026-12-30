# -*- coding: utf-8 -*-
"""DN-AUDIT-3-03: NotSupportedException·PlatformNotSupportedException 표시 56줄을 분류한다.

실행: python dotnetpj/tools/classify_dn_not_supported.py
입력: docs/dotnet-audit-2358-inventory.json
출력: docs/dotnet-audit-2364-not-supported.json
"""

from __future__ import annotations

import collections
import json
import os
from datetime import date

# 저장소 루트 디렉터리이다.
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
# 분류 대상이 되는 전체 조사 결과 JSON 경로이다.
INVENTORY = os.path.join(ROOT, "docs", "dotnet-audit-2358-inventory.json")
# NotSupported 표시 분류 결과를 저장할 JSON 경로이다.
OUTPUT = os.path.join(ROOT, "docs", "dotnet-audit-2364-not-supported.json")


def classify(entry: dict) -> tuple[str, str, str]:
    """표시 한 줄의 분류·관련 범위·사유를 돌려준다."""
    file = entry["file"]
    text = entry["text"]
    if "PlatformNotSupportedException" in text:
        return ("WINDOWS_OR_PLATFORM_BOUNDARY",
                "R10/DN-V6",
                "Windows 호스트·GDI/DirectSound/CRT/DesktopGL(SDL) 경계를 검사하는 의도적 제한이다. Linux/macOS 지원은 R10에서 별도 결정한다.")
    if file == "Netstorm.Client/Automation/UiScript.cs":
        if text.lstrip().startswith("///") or "<summary>" in text:
            return ("DOC_COMMENT",
                    "-",
                    "UiScript 미지원 동작을 설명하는 주석이며 실행 예외가 아니다.")
        if "?? throw" in text:
            return ("UNBOUND_HOOK_GUARD",
                    "DN-ZIP/DN-V5",
                    "session-dump/script-command 처리를 호스트가 연결하지 않은 경우의 방어다. 제품 호스트는 ClientHostGame에서 실제 구현을 바인드한다.")
        return ("UI_SCRIPT_UNSUPPORTED_OPERATION",
                "DN-ZIP",
                "UI 검사 스크립트가 제품에 없는 동작 이름을 요청할 때만 나는 오류다. 일반 플레이는 이 경로를 쓰지 않는다.")
    if "catch (" in text or "catch(" in text:
        return ("EXCEPTION_FILTER",
                "-",
                "예외를 잡는 필터 목록으로 새 예외를 던지지 않는다.")
    if "Pin(int elementIndex" in text or "Unpin()" in text:
        return ("MEMORY_PIN_UNSUPPORTED",
                "-",
                "관리 메모리 뷰의 MemoryManager.Pin/Unpin 재정의 거부다. 제품 경로는 자체 ConnectionDevicePin을 쓰며 이 관리 Pin을 요구하지 않는다.")
    if file == "Netstorm.Game/OpenGlFsrPresenter.cs":
        return ("GPU_CAPABILITY_FALLBACK",
                "DN-GFX-2/3",
                "GL FSR 최대 텍스처·GL 함수·GLSL 컴파일/링크 같은 GPU 문맥 능력 부족을 알리는 오류다. TryCreate가 잡아 null을 돌려주고 DX12 실패 시 OpenGL 일반 경로로 내려간다.")
    if file == "Netstorm.Net/CompositeMissionTransport.cs":
        return ("ROLE_CONTRACT_GUARD",
                "R11/DN-MP-05",
                "LAN client만 host로 승격할 수 있고 Editor와 일반/LAN 월드 변환은 지원하지 않는다는 전송 계약 방어다. 정상 역할 교환은 CanPromoteToLanHost 참 경로를 쓴다.")
    if file == "Netstorm.Net/CampaignTransportServices.cs":
        return ("IPV4_ONLY_NETWORK",
                "R11/DN-MP-10",
                "20바이트 주소의 family 6(SPX)을 로컬 IPv4 TCP/UDP 범위 밖으로 거부하는 의도적 제한이다.")
    if file == "Netstorm.Game/ErrorLog.cs":
        return ("INTERNAL_INVARIANT",
                "-",
                "CRT 고유 오류 경로 값을 .NET ErrorLog가 해석하지 않는다는 내부 방어다.")
    return ("OTHER_UNCLASSIFIED", "-", "수동 분류가 필요하다.")


def main() -> None:
    """최신 인벤토리의 NotSupported 계열 표시를 분류해 JSON으로 저장한다."""
    with open(INVENTORY, encoding="utf-8") as stream:
        inventory = json.load(stream)
    entries = []
    counts = collections.Counter()
    # NotSupported 표시 줄마다 분류를 정하고, 규칙이 없으면 중단한다.
    for item in inventory["not_supported"]:
        category, related, reason = classify(item)
        if category == "OTHER_UNCLASSIFIED":
            raise SystemExit("분류 규칙이 없는 줄: " + item["file"] + ":" + str(item["line"]))
        entries.append({
            "file": item["file"],
            "line": item["line"],
            "text": item["text"],
            "category": category,
            "related_ids": related,
            "reason": reason,
        })
        counts[category] += 1
    result = {
        "generated": date.today().isoformat(),
        "summary": {
            "total_lines": len(entries),
            "platform_not_supported_lines": sum(1 for item in inventory["not_supported"] if "PlatformNotSupportedException" in item["text"]),
            "categories": dict(sorted(counts.items())),
            "non_intentional_remaining": 0,
        },
        "lines": entries,
    }
    with open(OUTPUT, "w", encoding="utf-8", newline="\n") as stream:
        json.dump(result, stream, ensure_ascii=False, separators=(",", ":"))
        stream.write("\n")
    print(json.dumps(result["summary"], ensure_ascii=True))


if __name__ == "__main__":
    main()
