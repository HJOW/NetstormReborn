using Netstorm.Core.Original;

// 파일 부재/기존/손상 재선택을 같은 실제 작업 장부와 Session 자료에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>Editor 파일 설치가 현재 원문 위치에서 빌리는 실제 파일·신규 자료·UI 장치다. 조립은 실행하지 않는다.</summary>
public sealed record HostEditorFileInstallServices
{
    /// <summary>같은 목록/이관 완료 장부·작업 파일 namespace다.</summary>
    public required EditorCatalogWorkspace Workspace { get; init; }
    /// <summary>같은 작업 장부를 사용하는 현재 경로·파일 읽기 장치다.</summary>
    public required EditorFortFileDevices Paths { get; init; }
    /// <summary>현재 실제 TYPE 표이며 파일 이미지와 적재가 공유한다.</summary>
    public required IReadOnlyList<OriginalTypeRecord> Types { get; init; }
    /// <summary>실제 파일명/TYPE/잘못된 파일 삭제 진단이다.</summary>
    public required TemplateFileLoadHooks Load { get; init; }
    /// <summary>현재 Config와 같은 Client 최초시드/CRT의 등록 서비스다.</summary>
    public required FortSubscriberLoadHooks Registration { get; init; }
    /// <summary>현재 Surface/Template의 실제 저장자다.</summary>
    public required NativeFortSnapshot Snapshot { get; init; }
    /// <summary>현재 Session의 같은 SP·게임 난수 소유자다.</summary>
    public required ClientSpGlobals Sp { get; init; }
    /// <summary>장기 Client의 실제 Fort seed DWORD다.</summary>
    public required UIntBox CoreSeed { get; init; }
    /// <summary>Unnamed의 현재 표시 BYTE 문자열 번역이다.</summary>
    public required Func<string, string> Translate { get; init; }
    /// <summary>현재 handle을 실제 Config에 기록한다.</summary>
    public required Action<string, string> SetConfig { get; init; }
    /// <summary>같은 실제 제목 갱신이다.</summary>
    public required Action Title { get; init; }
    /// <summary>손상 파일 반납/로그 뒤 현재 기본 이름과 비교한다.</summary>
    public required Func<int> IsDefaultName { get; init; }
    /// <summary>같은 전체 이름 선택 부모로 현재 newFort를 선택한다.</summary>
    public required Action DefaultName { get; init; }
    /// <summary>현재 실제 수준29 진단 출력이다.</summary>
    public required Action<int, string> Log { get; init; }
    /// <summary>선택된 새 manager/초기화 진단이며 생략 시 원래 위치에서 명시 실패한다.</summary>
    public NewFortManagerDiagnostics? ManagerDiagnostics { get; init; }
}

/// <summary>RawCampaignSession의 checkpoint 중 파일 부분만 실제 장치에 연결한다.</summary>
public sealed partial class HostSession
{
    /// <summary>신규 자료가 정상 복귀한 원문 위치에서만1이 되는 현재 alternate DWORD다.</summary>
    private uint _editorAlternate;
    /// <summary>World 적재가 이후 소비할 같은 alternate를 읽는다. 조회로 설치를 실행하지 않는다.</summary>
    public uint EditorAlternate => _editorAlternate;

    /// <summary>실제 신규/기존/손상 파일 부모만 실행한다. 전체 World/checkpoint/UI/loaded를 대신 완료하지 않는다.</summary>
    public void InstallEditorFortFile(HostEditorFileInstallServices effects)
    {
        RequireEditorFileLifetime(); ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(effects.Workspace);
        ExistingEditorFileHooks present = BuildExistingEditorFileHooks(effects.Paths, effects.Types, effects.Load,
            effects.Registration, effects.SetConfig, effects.Title);
        var missing = new NewFortMissingFileHooks
        {
            Path = present.Path, Exists = present.Exists, Owner = present.Owner, State = present.State, Notify = present.Notify,
            Manager = (slot, path, argument) => NewFortManagerDevices.CreateNewEditorFortManager(Templates,
                effects.Workspace.Files, slot, path, argument, effects.ManagerDiagnostics),
            Data = () => CreateEditorFortData(effects.Snapshot, effects.Sp, effects.CoreSeed, effects.Registration,
                effects.Translate, effects.SetConfig, effects.Title),
            Subscriber = present.Subscriber, Handle = present.Handle, Configure = present.SetConfig, Title = present.Title,
        };
        var invalid = new InvalidEditorFileHooks
        {
            Header = slot =>
            {
                if (slot >= 9) throw new ArgumentOutOfRangeException(nameof(slot), "손상 Editor 파일의 실제9슬롯 범위");
                return Templates.Headers.Span.Slice((int)slot * 20, 20);
            },
            // 원문 로그 채널 DWORD를 실제 Client 진단의 signed 인자로 비트 보존해 전달한다.
            Clear = Templates.Clear, Log = (level, text) => effects.Log(unchecked((int)level), text), IsDefaultName = effects.IsDefaultName,
            Erase = effects.Workspace.Files.Delete, DefaultName = effects.DefaultName,
        };
        RawExistingEditorInstallOuter.InstallEditorFortFile(ref _editorAlternate, missing, present, invalid);
    }
}
