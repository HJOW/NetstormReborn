using Netstorm.Core.Original;

// State19의 현재 Fort 경로와 파일 읽기를 같은 Game 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>cpppj/src/client/UberMeta.inc의 메타 Fort 파일 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 편집 작업 공간과 현재 이름을 사용하는 장기 Fort 파일 장치다.</summary>
    private EditorFortFileDevices? _nativeMetaFortFiles;

    /// <summary>현재 Game의 실제 파일 장치를 준비하고 생성만으로 파일을 읽거나 쓰지 않는다.</summary>
    private EditorFortFileDevices NativeMetaFortFiles()
    {
        if (_nativeMetaFortFiles is not null) return _nativeMetaFortFiles;
        var startup = _startup ?? throw new InvalidOperationException("State19 Fort의 실제 설정 없음");
        var editor = _editor ?? throw new InvalidOperationException("State19 Fort의 실제 작업 공간 없음");
        var names = _stateResources.FortNames;
        if (!ReferenceEquals(names, editor.FortNames)) throw new InvalidOperationException("State19 Fort의 현재 이름 소유자 불일치");
        _nativeMetaFortFiles = new(editor.Workspace.Files, startup.Files, startup.Configuration, new()
        {
            CurrentName = names.Current, SelectFileSpec = names.SelectFileSpec, FileSpecKey = names.SelectedFileSpec,
            Resolve = editor.Workspace.Resolve, Prepare = path => { editor.Workspace.Prepare(path); },
            Assertion = line => ErrorLog.RecordAssertion("메타 Fort 파일 원문 진단", @"\Ns\O\Fortspec.cpp", line),
        });
        return _nativeMetaFortFiles;
    }

    /// <summary>현재 이름을 사용해 같은 작업 공간의 Fort 파일을 준비하고 경로를 반환한다.</summary>
    public string PrepareNativeMetaFortPath() => NativeMetaFortFiles().PrepareCurrent();

    /// <summary>선택한 파일을 현재 Game의 장기 Template 슬롯에 실제 파일 장치로 읽는다.</summary>
    /// <param name="owner">현재 선택된 Template 슬롯이다.</param>
    /// <param name="path">같은 작업 공간에서 준비한 경로다.</param>
    public void LoadNativeMetaFort(uint owner, string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        _stateResources.Templates.LoadFile(owner, new FortTemplate(), path, NativeMetaFortLoadHooks());
    }

    /// <summary>같은 작업 namespace의 현재 권한/이름/서명/제목 효과를 빌리며 Native 전체 읽기는 호출자가 명시 선택한다.</summary>
    private TemplateFileLoadHooks NativeMetaFortLoadHooks()
    {
        var editor = _editor ?? throw new InvalidOperationException("State19 Fort의 실제 작업 공간 없음");
        var files = NativeMetaFortFiles();
        return files.BindLoad(new()
        {
            WrongName = () => WriteNativeDiagnosticLog(29, "메타 Fort 파일명 불일치"),
            TooManyTypes = () => WriteNativeDiagnosticLog(29, "메타 Fort TYPE 개수 진단"),
            RejectFile = editor.Workspace.Files.Delete, TypeCount = () => AssetTables.TypeTable.Types.Count,
            CurrentSlot = () => _gameplay.Player.TemplateOwner, RefreshTitle = RefreshNativeWindowTitle,
        });
    }
}
