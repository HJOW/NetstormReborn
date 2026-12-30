# -*- coding: utf-8 -*-
"""DN-AUDIT-3-01용으로 남은 미등록 C#·CPP 파일을 사유별로 분류해 JSON으로 저장한다.

실행: python dotnetpj/tools/classify_dn_audit.py
입력: docs/dotnet-audit-2358-inventory.json (DN-AUDIT-1 도구가 갱신한 최신 인벤토리)
출력: docs/dotnet-audit-2364-classification.json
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
# 분류 결과를 저장할 JSON 파일 경로이다.
OUTPUT = os.path.join(ROOT, "docs", "dotnet-audit-2364-classification.json")

# PORT_MAP.tsv에 새로 추가한 21행이다. (DN-AUDIT-3-01)
ADDED_ROWS = [
    ("cpppj/src/client/DifficultyUnlockPersistence.cpp", "Netstorm.Client/DifficultyRules.cs", "port"),
    ("cpppj/src/client/DifficultyUnlockPersistence.h", "Netstorm.Client/DifficultyRules.cs", "port"),
    ("cpppj/src/client/RawMenuControls.cpp", "Netstorm.Client/Host/HostGumpDecoration.cs", "port"),
    ("cpppj/src/client/RawMenuHtml.inc", "Netstorm.Client/Host/HostHtmlFactory.cs", "port"),
    ("cpppj/src/client/UberGump.cpp", "Netstorm.Client/Host/HostMissionInput.cs", "port"),
    ("cpppj/src/client/UberGump.cpp", "Netstorm.Game/ClientHostGame.Difficulty.cs", "port"),
    ("cpppj/src/client/SaveFortNameDialog.h", "Netstorm.Client/Host/SaveFortDialogContext.cs", "port"),
    ("cpppj/src/o/RawSquidContainedUnpop.cpp", "Netstorm.Core/Original/RawContainedLinkTables.Data.cs", "port"),
    ("cpppj/src/o/ContentNoticeVtables.inc", "Netstorm.Core/Original/RawContainedLinkTables.Data.cs", "port"),
    ("cpppj/src/client/RawSurfaceIce.cpp", "Netstorm.Core/Original/RawSurfaceStorage.Ice.cs", "port"),
    ("cpppj/src/client/RawCampaignSession.cpp", "Netstorm.Client/Host/HostSession.AiBrains.cs", "session"),
    ("cpppj/src/client/RawCampaignMissionStartBindings.cpp", "Netstorm.Client/Host/HostSession.AiBrains.cs", "session"),
    ("cpppj/src/client/RawCampaignSession.cpp", "Netstorm.Client/Host/HostSession.ArcherCombat.cs", "session"),
    ("cpppj/src/client/RawCampaignSession.cpp", "Netstorm.Client/Host/HostSession.PlayerTechnology.cs", "session"),
    ("cpppj/src/client/ClientMain.cpp", "Netstorm.Game/ClientHostGame.LoadingScreen.cs", "port"),
    ("cpppj/src/app/main.cpp", "Netstorm.Game/HostErrorLog.cs", "port"),
    ("cpppj/src/client/RotationKeyInput.cpp", "Netstorm.Game/ClientHostGame.MissionKeys.cs", "port"),
    ("cpppj/src/client/GameTimeDisplay.cpp", "Netstorm.Game/ClientHostGame.MissionKeys.cs", "port"),
    ("cpppj/src/client/ConstructionHistoryKey.cpp", "Netstorm.Game/ClientHostGame.MissionKeys.cs", "port"),
    ("cpppj/src/client/LostPositionKey.cpp", "Netstorm.Game/ClientHostGame.MissionKeys.cs", "port"),
    ("cpppj/src/client/Screen.cpp", "Netstorm.Game/ClientHostGame.FrameOutput.cs", "port"),
    # DN-PMAP-2에서 남긴 DaisDeletion·EditorIsland 매핑도 함께 반영한다.
    ("cpppj/src/client/RawSurfaceDaisDeletion.cpp", "Netstorm.Client/ClientSurfaceGlobals.DaisDeletion.cs", "port"),
    ("cpppj/src/client/RawSurfaceDaisDeletion.cpp", "Netstorm.Client/Host/HostSession.DaisDeletion.cs", "port"),
    ("cpppj/src/client/RawCampaignEditorIsland.inc", "Netstorm.Game/ClientHostGame.EditorIsland.cs", "port"),
    ("cpppj/src/client/EditorIslandDialog.cpp", "Netstorm.Game/ClientHostGame.EditorIsland.cs", "port"),
]

# C# 미등록 잔여 분류 규칙과 사유다. 위에서부터 먼저 맞는 규칙을 쓴다.
CSHARP_RULES = [
    ("BUILD_METADATA", "빌드 메타데이터(AssemblyInfo)로 대응 CPP 파일이 없다.",
     lambda p: os.path.basename(p) == "AssemblyInfo.cs"),
    ("PLATFORM_API_REPLACEMENT", "Windows 호스트·DirectX 12 출력처럼 DN 플랫폼/API 경계로 대체한 파일이라 CPP와 1:1 대응이 없다.",
     lambda p: p in {
         "Netstorm.Game/Dx12ScreenPresenter.cs", "Netstorm.Game/HostButtonSound.cs",
         "Netstorm.Game/HostOriginalCursor.cs", "Netstorm.Client/Host/HostRestartArguments.cs"}),
    ("DN_ASSET_MODEL", "DN 자산 형식·인덱스·색상 모델 계층으로 CPP의 Raw* 로더/전역과 다대다 관계라 억지 매핑하지 않는다.",
     lambda p: p.startswith("Netstorm.Assets/")),
    ("DN_CORE_RULES", "DN 규칙 모델(Netstorm.Core/Rules)로 CPP의 전투·생산·배치 규칙이 여러 파일에 흩어져 있어 1:1 대응이 없다.",
     lambda p: p.startswith("Netstorm.Core/Rules/")),
    ("DN_CORE_SIMULATION", "DN 시뮬레이션 계층(Netstorm.Core/Simulation)으로 CPP RawCampaignSession/RawWorld 계열과 다대다 관계다.",
     lambda p: p.startswith("Netstorm.Core/Simulation/")),
    ("DN_CORE_LAYER", "DN 브리지·표시·오디오·원본 보조 계층으로 CPP 기능이 다른 파일에 흡수되어 1:1 파일 대응이 없다.",
     lambda p: p.startswith(("Netstorm.Core/Bridges/", "Netstorm.Core/Display/", "Netstorm.Core/Audio/", "Netstorm.Core/Original/"))),
    ("HOST_ADAPTER_PARTIAL", "DN 호스트 어댑터·부분 파일로 기존 CPP 세션/클라이언트 흐름을 여러 C# partial로 나눈 파일이다.",
     lambda p: p.startswith(("Netstorm.Client/", "Netstorm.Game/"))),
]

# CPP .cpp 파일의 기능별 분류 집합이다.
CLIENT_DIAGNOSTIC = {
    "BridgeRecoveryDiagnostics.cpp", "CampaignTestPlay.cpp", "CampaignTestSpectator.cpp",
    "CaptureInput.cpp", "ClientCaptureSequence.cpp", "GifScreenshot.cpp", "NativeJoinTestBattle.cpp",
    "PacketExecutionDiagnostics.cpp", "RawAiDebugMenu.cpp", "RawCaptureSequence.cpp",
    "RendererDiagnostics.cpp", "ObjectDumpDisk.cpp", "RawObjectDump.cpp", "ClientAllocationFailure.cpp",
}
# 클라이언트의 자산·설정 파일 입출력으로 분류하는 cpppj 파일 이름들이다.
CLIENT_ASSET_IO = {
    "ConfigFileRead.cpp", "ClientOptionsDisk.cpp", "FontCacheFile.cpp", "FontFaceEncoding.cpp",
    "NativeFontCacheFile.cpp", "IndexedBitmapFile.cpp", "RawIndexedBitmap.cpp", "NativeShapeFile.cpp",
    "StartupFiles.cpp", "TypeFileRead.cpp", "XlatFileRead.cpp", "Gump.cpp", "GameAssets.cpp", "ReadOnlyFileMap.cpp",
}
# 그래픽 보조 기능으로 분류하는 클라이언트 파일 이름들이다.
CLIENT_GRAPHICS_SUPPORT = {"FsrConstants.cpp", "ScreenModeTransition.cpp", "ScreenMouseKey.cpp"}
# 제품에 연결되지 않은 클라이언트 파일과 그에 관련된 작업 ID·설명의 표이다.
CLIENT_UNCONNECTED_EXTRA_IDS = {
    "PauseKeyInput.cpp": "DN-BRKEY-1-02(일부 키 코드와 관련)",
    "RawSurfaceDecoration.cpp": "DN-AUDIT-3-02/미연결 후보",
    "RawSurfaceFlare.cpp": "DN-AUDIT-3-02/미연결 후보",
    "RawSurfacePriest.cpp": "DN-AUDIT-3-02/미연결 후보",
    "RawSurfaceResidenceRegular.cpp": "DN-AUDIT-3-02/미연결 후보",
    "RawSurfaceVortex.cpp": "DN-MP-11/미연결 후보",
    "ThemeTechnologyCommand.cpp": "지식 테마 후속",
    "TechnologyListMenu.cpp": "기술 목록 UI 후속",
    "TechnicalHelp.cpp": "도움말 UI 잔여",
    "TechnicalHelpClient.cpp": "도움말 UI 잔여",
    "HelpListDisk.cpp": "도움말 UI 잔여",
    "ExternalHelpClient.cpp": "도움말 UI 잔여",
    "TextClipboard.cpp": "클립보드 UI 잔여",
    "CampaignUserInputServices.cpp": "R6-02 입력 후속",
    "RitualChoiceInput.cpp": "R6-04 의식 고리",
    "RawAiDebugMenu.cpp": "AI 디버그 메뉴 도구",
    "CurrentTypeHitPoints.cpp": "전투 표시 후속",
    "FortSubscriberClient.cpp": "거주 구역 후속",
    "NativeFortPreparation.cpp": "저장/준비 흐름 후속",
}
# 자산 입출력 사유(O)로 분류하는 cpppj 파일 이름들이다.
O_ASSET_IO = {"Islandbuilder.cpp", "RawConfigFileLoad.cpp", "RawXlat.cpp", "Xlat.cpp", "StartupArchiveFiles.cpp", "Win32FileError.cpp"}
# 개별 작업 ID가 지정된 파일 이름과 ID의 표이다.
O_NAMED_IDS = {
    "RawVortexAscend.cpp": "DN-MP-11",
    "RawBridgeDecay.cpp": "다리 소멸 후속",
    "RawCarrierTransfer.cpp": "운반체 전달 후속",
    "RawGeyserCapture.cpp": "간헐천 포획 후속",
    "RawThunderCannonCapture.cpp": "썬더 캐논 포획 후속",
    "RawSunAviaryCapture.cpp": "선 에이비어리 포획 후속",
    "RawThemeTechnology.cpp": "지식 테마 후속",
    "RawSmokeEffect.cpp": "R6-01 냉각 김",
    "SmokeVisualSystem.cpp": "R6-01 냉각 김",
    "RawMissionFrameGate.cpp": "프레임 게이트 후속",
}


def classify_csharp(path: str) -> tuple[str, str]:
    """C# 미등록 파일 하나를 분류한다."""
    # 분류 규칙을 순서대로 적용해 처음 맞는 분류와 사유를 돌려준다.
    for category, reason, predicate in CSHARP_RULES:
        if predicate(path):
            return category, reason
    return "OTHER_UNCLASSIFIED", "수동 분류가 필요하다."


def classify_cpp(path: str) -> tuple[str, str]:
    """CPP 미등록 파일 하나를 분류한다."""
    extension = os.path.splitext(path)[1]
    if extension == ".h":
        return "HEADER_ONLY", "헤더 파일이며 구현 .cpp 또는 C# partial에 흡수되어 별도 C# 행을 두지 않는다."
    if extension in (".inc", ".in"):
        return "INCLUDE_FRAGMENT", "포함·생성 설정 조각(.inc/.in)으로 독립 CPP 번역 단위가 아니다."
    name = os.path.basename(path)
    if path.startswith("cpppj/src/root/"):
        return "ROOT_SERVER", "CPP 루트/서버 계층이며 DN Netstorm.Net 로컬 TCP 부분집합·Windows 호스트로 대체되어 1:1 이식 대상이 아니다."
    if path.startswith("cpppj/src/app/"):
        return "APP_INSPECTION_MCP", "조사·MCP·프레임 바인딩 도구로 DN 4차 MCP/후속 도구 범위다."
    if path.startswith("cpppj/src/platform/"):
        if name.startswith(("Mod", "Script")):
            return "MODDING_SCRIPT", "14차 모딩·스크립트 경계로 사용자 결정 대기다."
        return "PLATFORM_TOOLS", "CPP 플랫폼 도구·파일 출력 계층으로 .NET/Windows 호스트로 대체되거나 별도 후속이다."
    if path.startswith("cpppj/src/client/"):
        if "Mod" in name or name.startswith("LanBattle"):
            if name.startswith("LanBattle"):
                return "LAN_RECOVERY_LOBBY", "DN-MP-02-01(LAN 대기실) 또는 DN-MP-05/10 LAN 흐름과 연결되는 미이식 파일이다."
            return "MODDING_SCRIPT", "14차 모딩·스크립트 경계로 사용자 결정 대기다."
        if "Lan" in name or "Recovery" in name:
            return "LAN_RECOVERY_LOBBY", "DN-MP-02-01/DN-MP-08/DN-MP-10 LAN·재접속 흐름과 연결되는 미이식/후속 파일이다."
        if name in CLIENT_DIAGNOSTIC:
            return "CLIENT_DIAGNOSTIC", "검증·진단·자동 테스트·캡처 도구라 제품 본선 기능과 별도 범위다."
        if name in CLIENT_ASSET_IO:
            return "ASSET_FILE_IO", "자산·파일·옵션 파서로 DN 자산 계층의 다른 클래스/다대다 구현이다."
        if name in CLIENT_GRAPHICS_SUPPORT:
            return "GRAPHICS_API_SUPPORT", "그래픽/화면 전환 부가 경계로 DN-GFX/DN-RES 구현과 연결되며 독립 1:1 파일 대응이 없다."
        note = CLIENT_UNCONNECTED_EXTRA_IDS.get(name, "미연결·미이식 또는 DN 다른 파일에 부분 구현된 클라이언트 기능 후보")
        return "CLIENT_FEATURE_REMAINING", note
    if path.startswith("cpppj/src/o/"):
        if name in O_ASSET_IO:
            return "ASSET_FILE_IO", "파일·자산·압축 해제 호환 계층으로 DN 자산 계층에 다른 이름/다대다로 구현되어 있다."
        note = O_NAMED_IDS.get(name, "미연결·미이식 또는 DN 시뮬레이션 계층에 다른 이름으로 부분 구현된 후보")
        return "RAW_FEATURE_REMAINING", note
    return "OTHER_UNCLASSIFIED", "수동 분류가 필요하다."


def main() -> None:
    """최신 인벤토리를 읽어 분류표 JSON을 쓰고 요약을 출력한다."""
    with open(INVENTORY, encoding="utf-8") as stream:
        inventory = json.load(stream)
    cs = []
    cs_counts = collections.Counter()
    # 미등록 C# 파일을 분류하며 분류별 개수를 센다.
    for path in inventory["unmapped_csharp"]:
        category, reason = classify_csharp(path)
        cs.append({"path": path, "category": category, "reason": reason})
        cs_counts[category] += 1
    cpp = []
    cpp_counts = collections.Counter()
    # 미등록 cpppj 파일을 분류하며 분류별 개수를 센다.
    for path in inventory["unmapped_cpp"]:
        category, reason = classify_cpp(path)
        cpp.append({"path": path, "category": category, "reason": reason})
        cpp_counts[category] += 1
    result = {
        "generated": date.today().isoformat(),
        "inventory_generated": inventory.get("generated"),
        "worktree_head": inventory.get("worktree_head"),
        "port_map_rows_added": len(ADDED_ROWS),
        "port_map_added": [
            {"cpp": cpp_path, "csharp": csharp_path, "status": status}
            for cpp_path, csharp_path, status in ADDED_ROWS
        ],
        "summary": {
            "csharp_unmapped": len(cs),
            "cpp_unmapped": len(cpp),
            "csharp_categories": dict(sorted(cs_counts.items())),
            "cpp_categories": dict(sorted(cpp_counts.items())),
        },
        "csharp_unmapped": cs,
        "cpp_unmapped": cpp,
    }
    with open(OUTPUT, "w", encoding="utf-8", newline="\n") as stream:
        json.dump(result, stream, ensure_ascii=False, separators=(",", ":"))
        stream.write("\n")
    print(json.dumps(result["summary"], ensure_ascii=True))
    if cs_counts.get("OTHER_UNCLASSIFIED") or cpp_counts.get("OTHER_UNCLASSIFIED"):
        raise SystemExit("미분류 항목이 남아 있다.")


if __name__ == "__main__":
    main()
