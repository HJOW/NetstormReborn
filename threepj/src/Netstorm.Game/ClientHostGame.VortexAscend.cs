using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 신전 상승의 이름·안내·음향·상태 저장·요새 편집 요청을 실제 Game 장치에 잇는다.
// 근거: cpppj src/client/RawCampaignVortex.inc InstallVortexDeparture와 UberGump::RequestFortEditState다.
namespace Netstorm.Client.Host;

/// <summary>같은 Game의 신전 상승 장치 조립이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>객체 명령이 준비된 월드에 신전 상승의 게임 장치를 연결한다. 2026-12-23 DN 2.400(DN-MP-11).</summary>
    /// <param name="session">상승 명령·정기 사건을 받을 현재 Session이다.</param>
    private void BindNativeVortexWorld(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        session.BindVortexWorld(new VortexWorldHooks
        {
            PlayerName = NativeVortexPlayerName,
            Log = WriteNativeDiagnosticLog,
            Sound = name => (_missionAudio ?? throw new InvalidOperationException("신전 상승의 실제 음향 미설치")).PlayGlobal(name),
            SetConfig = (key, value) => (_startup ?? throw new InvalidOperationException("신전 상승의 실제 설정 미설치")).Configuration.Set(key, value),
            Tell = ShowNativeConstructionTell,
            Snapshot = () =>
            {
                uint owner = session.MissionPlayer.TemplateOwner;
                if (_surfaceGlobals.Storage.OwnerMode.Battle) SnapshotNativeBattle(owner);
                if (_surfaceGlobals.Storage.OwnerMode.Fort) SnapshotNativeFort(owner);
            },
            RequestFortEdit = () => RequestNativeVortexFortEdit(session),
            QueueViewMeta = token => _driver.Input.PushCommand(_localState.ViewMetaCommand.Value, unchecked((int)token), unchecked((int)token)),
            ServerSelection = () => _nsInfoGlobals.ServerSelection.Value,
        });
    }

    /// <summary>소유자 번호만 넣은 식별 기록을 현재 Player/Chat 순서로 조회한 이름이다(00484480).</summary>
    private string NativeVortexPlayerName(uint owner)
    {
        byte[] record = new byte[60];
        RawPlayerIdentity.Initialize(record, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(record, owner);
        if (!ResolveNativeChatIdentity(record)) return "SOMEONE";
        ReadOnlySpan<byte> name = record.AsSpan(8, 40);
        int end = name.IndexOf((byte)0);
        if (end < 0) throw new InvalidOperationException("신전 상승의 Player 이름 NUL 누락");
        return Encoding.Latin1.GetString(name[..end]);
    }

    /// <summary>마지막 섬이 떠난 로컬 Player의 편집 State1을 예약한다(004b3560). 전투 State14면 현재 요새 파일을 다시 읽는다.</summary>
    private void RequestNativeVortexFortEdit(HostSession session)
    {
        var state = new FortSelectionGlobals(_localState.State.Next)
        {
            CurrentState = BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Current.Span),
            InBattle = _surfaceGlobals.Storage.OwnerMode.Battle ? 1u : 0u,
            TemplateOwner = session.MissionPlayer.TemplateOwner,
            Owner = session.MissionPlayer.BattleOwner,
        };
        FortSelection.RequestEdit(state, new FortSelectionHooks
        {
            CurrentFortPath = PrepareNativeMetaFortPath,
            LoadFort = (slot, path) =>
            {
                var startup = _startup ?? throw new InvalidOperationException("신전 이탈의 실제 VFS 없음");
                _stateResources.Templates.LoadFile(slot, new FortTemplate(), path,
                    DataManagerFileRead.Bind(NativeMetaFortLoadHooks(), startup.Files, () => new WindowsBaseFileDevice()));
            },
            Core = slot => session.CurrentPlayerTemplateState(slot),
            GameSeconds = () => session.ProcessTime.Value,
            OwnedIslands = owner => unchecked((int)new RawIslandQueries(
                (session.TerrainBinding ?? throw new InvalidOperationException("신전 이탈의 섬 목록 미연결")).Islands, session.IslandModes).CountOwned(owner)),
            Notify = NotifyNativeFort,
        });
    }
}
