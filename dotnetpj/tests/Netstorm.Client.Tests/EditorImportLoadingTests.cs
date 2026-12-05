using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Scripting;

// 최초 Edit 이관 로딩의 start/progress/close 순서를 실제 목록 갱신으로 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>
/// DN-EDLOAD-2의 표시 경계가 이관이 필요할 때만 호출되고4파일 진행과 마지막100%로 닫히는지 확인한다.
/// 2026-12-05 1.792에서 판정/진행/표시 경계를 연결하며 추가했다. 실제 GUI 표시는 별도 검증이다.
/// </summary>
public sealed class EditorImportLoadingTests
{
    /// <summary>목록이 읽는 처음 두 섹션만 채운 최소 Fort 이미지를 만든다.</summary>
    private static byte[] Image(byte kind)
    {
        var bytes = new List<byte> { 0x46, 0 };
        // 고정 35섹션 중 목록이 읽는 처음 두 섹션만 채운다.
        for (int index = 0; index < 35; index++)
        {
            byte[] section = index == 0 ? [1, 0, 0, 0, 2, 0, (byte)'M', (byte)'e'] : index == 1 ? new byte[28] : [];
            if (index == 1) section[17] = kind;
            int length = section.Length + 2; bytes.Add((byte)length); bytes.Add((byte)(length >> 8)); bytes.AddRange(section);
        }
        return [.. bytes];
    }

    /// <summary>실제 원본 Fort 6개를 임시 원본에 복사하고 목록 갱신을 통해 로딩 이벤트를 확인한다.</summary>
    [Fact]
    public void EnumerateStartsProgressAndClosesOnlyWhenImportNeeded()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        string[] names = ["F1", "F2", "F3", "F4", "F5", "F6"];
        using var temp = new EditorTempRoot(); var startup = new HostStartupScene(data);
        // 목록 분류가 읽는 최소 두 섹션 이미지를 6개 둔다.
        for (int index = 0; index < names.Length; index++) temp.Seed($"d/{names[index]}.fort", Image((byte)(index + 1)));
        int copied = names.Length;
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        using var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var events = new List<string>();
        var loading = new EditorImportLoading(() => events.Add("start"), (done, total) => events.Add($"p{done}/{total}"), () => events.Add("close"));
        using var selection = new HostEditorSelection(startup, new ScriptStringRing(), _ => { }, workspace: workspace, importLoading: loading);
        _ = selection.Catalog.List.Refresh(2);
        Assert.Equal("start", events[0]); Assert.Equal("close", events[^1]);
        Assert.Contains("p0/" + copied, events); Assert.Contains("p" + copied + "/" + copied, events);
        // 두 번째 갱신은 이관할 항목이 없어 시작/진행/닫기를 다시 호출하지 않는다.
        int before = events.Count; selection.Catalog.State.Dirty++; _ = selection.Catalog.List.Refresh(2);
        Assert.Equal(before, events.Count);
    }
}
