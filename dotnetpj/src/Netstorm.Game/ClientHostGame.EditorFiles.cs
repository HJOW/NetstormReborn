using System.Text;
using Netstorm.Core.Original;

// 실제 Game의 파일 선택·이름 변경·등록을 같은 Editor Session과 작업 장부에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>원문 파일 부모에 현재 Game의 장기 이름·저장·Subscriber 장치를 제공한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>다른 Game/반납/최종 공개 Session을 파일 준비와 이름 변경의 선행 효과 전에 거부한다.</summary>
    private void RequireNativeEditorFileSession(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(session, _missionSession) || _missionRuntime is null || session.PlayerRecordViewsReleased
            || session.NativeLoaded || !ReferenceEquals(session, _gameplay.RequireSession()))
            throw new InvalidOperationException("Editor 파일의 같은 실제 Game 소유 설치 전 Session 필요");
    }

    /// <summary>Save as가 읽기 전용 표지를 지우는 현재 Template 머리 20바이트를 빌려준다.</summary>
    private Memory<byte> NativeSaveAsHeader()
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("Save as의 현재 편집 세션 없음");
        uint owner = _gameplay.Player.TemplateOwner;
        if (owner >= 9) throw new ArgumentOutOfRangeException(nameof(owner), "Save as의 현재 Template 범위");
        return session.Templates.Headers.Slice(checked((int)owner * 20), 20);
    }

    /// <summary>편집 Save as의 확정이다. 새 이름의 nsmap을 만들고 원래 맵은 그대로 둔다. 저장하지 않은 시나리오도 함께 담는다.</summary>
    /// <param name="name">새 맵 이름이다.</param>
    /// <remarks>
    /// 근거: cpppj src/client/UberEditor.inc::OpenSaveFortNameDialog의 setName이다. 원문은 이전 작업본을 지우지만 맵 저장소가 그 요청을 막는다(2.518).
    /// 파일 충돌·권한 실패는 게임을 끝내지 않고 안내한다. 2026-12-20 2.327에서 추가했다.
    /// </remarks>
    private void SaveNativeEditorFortAs(string name)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("Save as의 현재 편집 세션 없음");
        var editor = _editor ?? throw new InvalidOperationException("Save as의 편집 작업본 없음");
        try
        {
            NsmapDocument? pending = _scenario is { } scenario && scenario.Map == editor.Maps.Name ? scenario.Document : null;
            editor.Maps.SaveAs(name, pending, () => SetNativeEditorFortName(session, name));
            CloseScenario(true);
            FlushMapNotice();
        }
        catch (Exception error) when (error is NsmapException or ArgumentException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            ShowMapNotice(MapErrorText(name, error));
        }
    }

    /// <summary>CRT 이름 비교처럼 첫 NUL 앞 ASCII 대문자만 접고 한글 등 UTF-8 이름의 나머지 문자는 보존한다.</summary>
    private static string FoldNativeEditorName(string name) => string.Concat(name.TakeWhile(value => value != '\0')
        .Select(value => value is >= 'A' and <= 'Z' ? (char)(value + 32) : value));

    /// <summary>현재 이름의 전체 원문 부모를 실행한다. 준비 factory가 설치한 writer와 같은 Workspace로 Snapshot/Notify/이전 파일 삭제를 수행한다.</summary>
    public void SelectNativeEditorFortName(HostSession session, string name)
    {
        RequireNativeEditorFileSession(session);
        SetNativeEditorFortName(session, name);
    }

    /// <summary>편집 중인 현재 이름을 바꾸고 원문 순서로 저장·이전 작업본 삭제를 실행한다.</summary>
    /// <remarks>설치 중 선택과 설치 뒤 Save as가 함께 쓴다. 2026-12-20 2.327에서 분리했다.</remarks>
    private void SetNativeEditorFortName(HostSession session, string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var startup = _startup ?? throw new InvalidOperationException("Editor 이름의 실제 Config 없음");
        var editor = _editor ?? throw new InvalidOperationException("Editor 이름의 실제 작업 장부 없음");
        var names = _stateResources.FortNames;
        if (!ReferenceEquals(names, editor.FortNames)) throw new InvalidOperationException("Editor 이름의 장기 owner 불일치");
        var devices = new FortCurrentNameDevices(names, session.Templates, startup.Configuration, new()
        {
            Owner = () => _gameplay.Player.TemplateOwner, Fort = () => _surfaceGlobals.Storage.OwnerMode.Fort ? 1u : 0u,
            Editor = () => _gameplay.World.Editor, Mission = () => CurrentMissionScript is null ? 0u : 1u,
            Dirty = () => names.Catalog.Dirty, SetDirty = value => names.Catalog.Dirty = value,
        }, new()
        {
            Snapshot = () => SnapshotNativeCurrent(false), Notify = NotifyNativeFort,
            State = slot => session.CurrentPlayerTemplateState(slot).Span,
            RefreshTitle = RefreshNativeWindowTitle,
            Assertion = line => ErrorLog.RecordAssertion("Fort 현재 이름 원문 진단", @"\Ns\O\Fortspec.cpp", line),
        }, editor.Workspace.Files, editor.Workspace.Resolve);
        int end = name.IndexOf('\0');
        devices.Set(Encoding.UTF8.GetBytes((end < 0 ? name : name[..end]) + '\0'));
    }

    /// <summary>재접속 State7에서 대기 Fort 이름을 원문 00460980 전체 이름 부모로 선택한다.</summary>
    /// <param name="session">같은 준비된 일반 전투 Session이다.</param>
    /// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 cpppj `SelectReconnectFortForState`를 이식해 재접속 시 pending Fort 선택을 복원했다.</remarks>
    public void SelectNativeReconnectFortName(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        Span<byte> current = _localState.State.Current.Span;
        if (System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(current) != 7
            || System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(current.Slice(0x84, 4)) == 0)
        {
            throw new InvalidOperationException("복구 Fort 이름 선택의 실제 State7/재접속 표식 누락");
        }
        var startup = _startup ?? throw new InvalidOperationException("복구 Fort 이름의 실제 Config 없음");
        var editor = _editor ?? throw new InvalidOperationException("복구 Fort 이름의 실제 작업 장부 없음");
        var names = _stateResources.FortNames;
        if (!ReferenceEquals(names, editor.FortNames)) throw new InvalidOperationException("복구 Fort 이름의 장기 owner 불일치");
        var devices = new FortCurrentNameDevices(names, session.Templates, startup.Configuration, new()
        {
            Owner = () => _gameplay.Player.TemplateOwner, Fort = () => _surfaceGlobals.Storage.OwnerMode.Fort ? 1u : 0u,
            Editor = () => _gameplay.World.Editor, Mission = () => CurrentMissionScript is null ? 0u : 1u,
            Dirty = () => names.Catalog.Dirty, SetDirty = value => names.Catalog.Dirty = value,
        }, new()
        {
            Snapshot = () => SnapshotNativeCurrent(false), Notify = NotifyNativeFort,
            State = slot => session.CurrentPlayerTemplateState(slot).Span,
            RefreshTitle = RefreshNativeWindowTitle,
            Assertion = line => ErrorLog.RecordAssertion("Fort 현재 이름 원문 진단", @"\Ns\O\Fortspec.cpp", line),
        }, _gameplay.World.Editor != 0 ? editor.Workspace.Files : null, editor.Workspace.Resolve);
        byte[] pending = names.PendingBytes().ToArray();
        int end = Array.IndexOf(pending, (byte)0);
        if (end < 0) throw new InvalidOperationException("복구 Fort 대기 이름의 NUL 누락");
        devices.Set(pending.AsSpan(0, end + 1));
    }

    /// <summary>기존/부재/손상 재선택의 장치를 빌린다. 생성만으로 파일 준비·등록·이름 변경·저장을 실행하지 않는다.</summary>
    public HostEditorFileInstallServices BuildNativeEditorFileServices(HostSession session)
    {
        RequireNativeEditorFileSession(session);
        var startup = _startup ?? throw new InvalidOperationException("Editor 파일의 실제 Config 없음");
        var editor = _editor ?? throw new InvalidOperationException("Editor 파일의 실제 작업 장부 없음");
        var names = _stateResources.FortNames;
        var paths = new EditorFortFileDevices(editor.Workspace.Files, startup.Files, startup.Configuration, new()
        {
            CurrentName = names.Current, SelectFileSpec = names.SelectFileSpec, FileSpecKey = names.SelectedFileSpec,
            Resolve = editor.Workspace.Resolve,
            // 실제 파일을 준비한 뒤 편집할 nsmap을 연다. 일반 Fort는 기존 .fort를 그대로 쓴다. (2026-12-31 2.518)
            Prepare = path => { editor.Workspace.Prepare(path); if (_gameplay.World.Editor != 0) editor.Maps.Open(names.Current()); },
            Assertion = line => ErrorLog.RecordAssertion("Editor 파일 원문 진단", @"\Ns\O\Fortspec.cpp", line),
        });
        return new()
        {
            Workspace = editor.Workspace, Paths = paths, Types = _surfaceGlobals.Storage.Types,
            Load = new()
            {
                WrongName = () => WriteNativeDiagnosticLog(29, "Editor 파일명 불일치"),
                TooManyTypes = () => WriteNativeDiagnosticLog(29, "Editor TYPE 개수 진단"),
                RejectFile = editor.Workspace.Files.Delete,
            },
            Registration = BuildNativeFortSubscriberRegistration(), Snapshot = CreateNativeFortSnapshot(),
            Sp = _spGlobals, CoreSeed = _stateResources.FortCoreSeed, Translate = TranslateNativeChatText,
            SetConfig = (key, value) => startup.Configuration.Set(key, ExtendedText.DecodeDisplayText(Encoding.Latin1.GetBytes(value))),
            Title = RefreshNativeWindowTitle, Log = WriteNativeDiagnosticLog,
            IsDefaultName = () =>
            {
                string configured = startup.Configuration.PathSpec("newFort");
                return FoldNativeEditorName(names.Current()) == FoldNativeEditorName(configured) ? 1 : 0;
            },
            DefaultName = () => FortCurrentNameDevices.SelectConfiguredNewFort(startup.Configuration,
                name => SelectNativeEditorFortName(session, name)),
        };
    }

    /// <summary>현재 실제 파일 부모만 실행한다. World/checkpoint·자동 State·최종 NativeLoaded는 후속 부모가 담당한다.</summary>
    public void InstallNativeEditorFortFile(HostSession session) => session.InstallEditorFortFile(BuildNativeEditorFileServices(session));
}
