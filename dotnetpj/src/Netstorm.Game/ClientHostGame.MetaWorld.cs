using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;

// State19의 현재 Client 장치를 메타 World 수명에 인계한다.
namespace Netstorm.Client.Host;

/// <summary>cpppj/src/client/UberMeta.inc의 메타 World 준비 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 World의 표면·Kernel·카메라·화면 수집을 제품 프레임 순서대로 진행한다.</summary>
    /// <param name="session">현재 Game이 보유하는 실제 World Session이다.</param>
    private void RunNativeWorldFrame(HostSession session)
    {
        session.RunPinnedWorldFrame(() =>
        {
            // 같은 현재 지도·카메라를 월드 표시와 효과에 전달한다.
            PublishNativeCameraWorldView(session);
            _missionBurning?.PrepareFrame(_clientClock.Frame.Value.Game, unchecked((uint)_clientClock.Frame.Value.Number));
            // 전투 애니메이션의 현재 프레임 경과를 실제 게임 시계에서 공급한다. (2026-12-18 2.271)
            session.SetMissionFrameDelta(_clientClock.Frame.Value.Delta);
            session.RunMissionFrame(_clientClock.Clock.IsPaused());
        });
        ApplyMissionCameraFrame(session);
        RenderMissionWorldFrame();
    }

    /// <summary>초기화된 Player·CS·표면을 재설정하지 않고 실제 메타 Session과 Runtime을 준비한다.</summary>
    /// <returns>같은 Game이 소유하는 설치 전 메타 Session이다.</returns>
    public HostSession PrepareNativeMetaWorld()
    {
        if (BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Current.Span) != 19 || _editor is null)
            throw new InvalidOperationException("State19 메타 World의 실제 현재 상태와 편집 소유자 필요");
        var storage = _surfaceGlobals.Storage;
        if (_missionSession is not null || _missionRuntime is not null || _gameplay.Borrowed() || storage.Borrowed())
            throw new InvalidOperationException("State19 메타 World의 이전 Runtime 반납 필요");
        if (!storage.OwnerMode.Challenge || _challenge.Current == 0 || !_gameplay.PlayerRecords.Initialized)
            throw new InvalidOperationException("State19 메타 World의 실제 모드·CS·Player 준비 필요");
        var menu = _mainMenu ?? throw new InvalidOperationException("State19 메타 World의 실제 UI 없음");
        var assets = AssetTables; RawSurfaceStorage.Use? pendingSurface = storage.AcquirePrepared();
        HostSession? session = null; HostMissionRuntime? runtime = null;
        try
        {
            session = new HostSession(_kernel, _gameRandom, _crtRandom, sharedSp: _spGlobals.Store, sharedCrtBox: _spCrtBox,
                sharedGameplay: _gameplay, sharedLists: _sidLists, pool: storage.Pool, sharedLocal: _localState,
                sharedConnections: _connections, sharedPlayerRecords: _gameplay.PlayerRecords, adoptInitializedPlayers: true,
                sharedProcessTime: _clientClock.GameTime, sharedPlayerProcesses: _surfaceGlobals.Processes,
                sharedTemplates: _stateResources.Templates, sharedWorldFrames: assets.Frames, sharedSurface: _surfaceGlobals, sharedConstruction: _surfaceGlobals.Construction);
            // 메타 객체의 실제 공장·지형·가상 삭제와 현재 표면을 같은 Session에 연결한다.
            session.BuildTerrainPopDevices(storage.Types, assets.Shapes, storage.FactoryExecutor(), storage.Hash, storage.Spots);
            // 공유 프레임을 쓰는 실제 Game 경로는 FillWorldFrames를 부를 수 없으므로 정의만 먼저 빌린다.
            // 2026-12-10 1.966에서 R6-live4b 회귀 수정용으로 추가했다.
            session.BindWorldTypeDefinitions(assets.Definitions);
            session.BuildFortObjectDevices(storage.Types, assets.Frames); session.BuildWorldGraphDevices(storage.Types);
            session.BuildIslandPostPopDevices(storage.Types, assets.Frames); session.BuildPriestWorldDevices();
            session.PrepareNativeStatePlayerLinks();
            _ = session.BuildWorldDeletionRootDevices();
            session.BuildTerrainBinding(storage.Types, session.TerrainDiagnostics, new()
            {
                SetResidenceOwner = session.SetFortObjectOwner,
                Assertion = reason => WriteNativeDiagnosticLog(29, $"메타 섬 진단:{reason}"),
            });
            // 메타 객체 메뉴의 기본 이름(TypeName·DN-CP1456-1b)이 전투 Load 없이 현재 언어·설정을 읽는다.
            // 음향 없는 메타 세션에서도 이름 장치를 묶는다(전체 패킷 장치는 미션 경로에서 잇는다).
            var metaNames = new RawSquidName(session.Pool, storage.Types, new SquidNameHooks
            {
                Language = () => ClientSurfaceGlobals.RootLanguageNumber(_startup.Configuration.Configuration.Get("currentLanguage") ?? "english"),
                Translate = bytes => Encoding.Latin1.GetBytes(TranslateNativeChatText(ExtendedText.DecodeDisplayText(bytes.Span))),
                Substitute = bytes => ExtendedText.EncodeDisplayText(_startup.Configuration.SubstituteLocal(ExtendedText.DecodeDisplayText(bytes.Span))),
                // 신전·워크샾처럼 레벨이 붙는 이름은 현재 가상 레벨을 읽는다. 2026-12-19 2.310: 없어서 AI 사제 이동의 이름 기록에서 종료했다.
                Level = sid => new NativeFortSaveVirtual(_surfaceGlobals).Level(unchecked((uint)sid)),
            });
            session.BindSquidPacketDevices(storage, metaNames, new HostSquidPacketEffects
            {
                Tell = bytes => ShowNativeConstructionTell(Encoding.Latin1.GetString(bytes.Span)),
                Log = WriteNativeDiagnosticLog,
                Command = (code, first, second) => _driver.Input.PushCommand(code, unchecked((int)first), unchecked((int)second)),
                ScreenSize = () => ClientSurfaceGlobals.RootScreenSize(_driver.Screen),
                VirtualDestroy = session.DestroyWorldObject,
            });
            // 추방·이탈한 참가자 좌석의 폭발(ClientMetaSlotEffects.Explode)이 쓰는 지면 충돌 본체다. cpppj는 일반 Session 결선의 hits(RawCampaignHitBindings)로
            // 메타 Session에서도 GroundImpact를 쓴다. 메타 지도에는 Dude가 없어 cpp의 주변 Dude 통지(Around)도 대상이 없으므로 빈 동작으로 넘긴다.
            // 2026-12-24 DN 2.417: 그전에는 설치하지 않아 elecpj 방장이 DN을 추방하면 "지면 충돌 실제 본체 미설치"로 종료했다(H-1f3a2 교차 실행).
            session.BuildGunImpactDevices(notifyDudes: (_, _) => { });
            // 현재 메타 Session의 카메라 Reset이 같은 화면과 Renderer에 즉시 반영된다.
            BindMissionCameraDevices(session);
            runtime = HostMissionRuntime.CreatePrepared(session, storage, pendingSurface, menu, assets); pendingSurface = null;
            session.EnablePreparedMetaGameMenus(); // 실제 메타 표면·Player·사제 준비 뒤 같은 메뉴 관문을 연다.
            _missionSession = session; _missionRuntime = runtime;
            return session;
        }
        catch
        {
            // 부분 조립 실패에서는 같은 Player 소비자와 외곽 대여만 순서대로 반납한다.
            session?.ReleasePlayerRecordViews(); runtime?.Dispose(); pendingSurface?.Dispose();
            throw;
        }
    }
}
