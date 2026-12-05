using Netstorm.Core.Original;

// 실제 Game의 진행 안내·고정 자산 적재와 Login writer를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 현재 일반 전투 Runtime의 세 writer와 지역 SURROUNDED 수명을 제공한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>준비된 실제 월드에서 현재 HTML 안내와 특수 중앙섬 부모를 세 writer에 연결한다.</summary>
    public HostGeneralBattlePacketWriters PrepareNativeGeneralBattlePacketWriters(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        return session.PrepareGeneralBattlePacketWriters(
            () => ShowNativeLoginWaiting(TranslateNativeChatText("Creating Islands.")),
            () => BuildNativeGeneralBattleSurroundedCentral(session),
            text => WriteNativeDiagnosticLog(29, text), text => WriteNativeDiagnosticLog(29, text));
    }

    /// <summary>현재 선택을 바꾸지 않고 고정 자산을 지역 manager에 실제 Load한 뒤 같은 섬 부모를 실행하고 정상/예외 모두 반납한다.</summary>
    public void BuildNativeGeneralBattleSurroundedCentral(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        var startup = _startup ?? throw new InvalidOperationException("특수 중앙섬의 실제 자산 없음");
        var editor = _editor ?? throw new InvalidOperationException("특수 중앙섬 거부 파일의 실제 작업 공간 없음");
        var temporary = new CampaignTemplateStorage(session.Templates.SerializationGlobals, session.Templates.SectionNamesOwner);
        const string name = @"\D\SURROUNDED.FORT"; // 원문004b3bc0의 실제 고정 파일명이다.
        var hooks = new TemplateFileLoadHooks
        {
            Read = _ => startup.Files.TryReadAllBytes("d/surrounded.fort") ?? [],
            SameName = (first, second) => FoldNativeEditorName(first) == FoldNativeEditorName(second),
            ReadOnly = selected => RawBaseFileReadOnly.Read(startup.Files, selected),
            WrongName = () => WriteNativeDiagnosticLog(29, "Template.cpp 진단 386: 기존 manager 파일 이름 불일치\n"),
            TypeCount = () => _surfaceGlobals.Storage.Types.Count, CurrentSlot = () => 9,
            TooManyTypes = () => WriteNativeDiagnosticLog(29, "numTypes < 256"), RejectFile = selected => editor.Workspace.Files.Delete(editor.Workspace.Resolve(selected)),
        };
        // 일반 Native만 실제 소유 블록/논리 길이 읽기를 선택하며 지역 manager와 같은 VFS를 사용한다.
        hooks = DataManagerFileRead.Bind(hooks, startup.Files, () => new WindowsBaseFileDevice());
        try
        {
            temporary.LoadFile(0, new FortTemplate(), name, hooks);
            session.BuildGeneralBattleSurroundedCentral(temporary, _surfaceGlobals);
            temporary.Clear(0);
        }
        catch { temporary.Clear(0); throw; }
    }
}
