using Netstorm.Client;
using Netstorm.Core.Original;
using Netstorm.Net;

// 일반 로그인 서버의 실제 파일·SP·표시와 계속 진행하는 원문 진단을 같은 Game에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSessionLogin.inc의 기존 파일/SP/진단/재접속 정리 경계다. 미션 World 설치는 해당 후속 부모가 제공한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 준비 Session의 장치를 값으로 구성하며 파일·SP·로그 출력은 선택된 호출 때만 실행한다.</summary>
    public MissionLoginHooks<PacketConnection> CreateNativeGeneralBattleLoginServerEffects(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        return new()
        {
            LoadCurrentFort = owner => ReloadNativeGeneralBattleFort(session, owner),
            LoadFortImage = (owner, image) => { OpenNativeGeneralBattleRemoteFort(session, owner); ReadNativeGeneralBattleRemoteFort(session, owner, image.Span); },
            SetSp = (owner, amount) =>
            {
                RequireNativeGeneralBattleFortSession(session);
                RawFortMoneyLoad.SetPlayerSpAmount(unchecked((int)owner), amount, session.Sp, new()
                {
                    ClientActive = () => _gameplay.Player.PlayerKnown, LocalOwner = () => _gameplay.Player.BattleOwner,
                    Editor = () => _gameplay.World.Editor != 0 ? 1u : 0u,
                }, RefreshNativeGeneralBattleLogin);
            },
            Assertion = WriteNativeGeneralBattleLoginAssertion,
            Log = text => Console.Error.Write(text),
            CleanupReconnectClients = () => CleanupNativeGeneralBattleReconnectClients(session),
        };
    }

    /// <summary>
    /// 원문 004a7510의 실제 재접속 정리를 같은 실제 Game/Session 장치로 실행한다.
    /// 고정 SID 5..14999를 원문 순서로 순회하며 현재 비용 환급과 가상 파괴를 수행한다.
    /// 최초 비용표와 현재 TYPE 표를 혼동하지 않고 일반 VirtualCount 대체 경로를 쓰지 않는다.
    /// </summary>
    /// <param name="session">같은 실제 준비 Session이다.</param>
    public void CleanupNativeGeneralBattleReconnectClients(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        RawSurfaceStorage storage = _surfaceGlobals.Storage;
        if (!storage.UsesNativeTransmissionDevices())
        {
            throw new InvalidOperationException("재접속 정리의 실제 Native 전송 장치 미연결");
        }

        if (!ReferenceEquals(session.Pool, storage.Pool))
        {
            throw new ArgumentException("재접속 정리의 같은 실제 Pool 필요", nameof(session));
        }

        RawSquidReward reward = storage.Reward();
        var virtuals = new NativeFortSaveVirtual(_surfaceGlobals);
        RunNativeGeneralBattleReconnectCleanup(
            session.Pool,
            storage.Types,
            reward,
            virtuals.Level,
            (sid, flags) => session.DestroyWorldObject(sid, flags),
            () => session.MissionPlayer.BattleOwner);
    }

    /// <summary>
    /// 원문 004a7510의 고정 순회·비용 환급·조건 재조회·가상 파괴를 실제 장치에 적용한다.
    /// 비용/로컬 owner 인자 평가 순서는 순수 CPP 기준으로 고정한다: 비용을 먼저 구하고 owner를 읽는다.
    /// 일반 VirtualCount 대체 경로로 대신하지 않으며 최초 표와 현재 표를 구별한다.
    /// </summary>
    /// <param name="pool">같은 실제 풀이다.</param>
    /// <param name="types">현재 TYPE 표다.</param>
    /// <param name="reward">실제 보상 몸체이며 최초 비용표 대여를 사용한다.</param>
    /// <param name="level">같은 현재 가상 80 조회이며 NativeFortSaveVirtual.Level을 사용한다.</param>
    /// <param name="destroy">같은 실제 가상 파괴다.</param>
    /// <param name="battleOwner">현재 로컬 owner 조회다. 매 슬롯마다 다시 읽는다.</param>
    public static void RunNativeGeneralBattleReconnectCleanup(
        RawSidPool pool,
        IReadOnlyList<OriginalTypeRecord> types,
        RawSquidReward reward,
        Func<uint, uint> level,
        Action<int, uint> destroy,
        Func<uint> battleOwner)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(reward);
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(destroy);
        ArgumentNullException.ThrowIfNull(battleOwner);
        if (pool.Capacity < 15000)
        {
            throw new InvalidOperationException("PATCH 재접속 client SID 물리 누락");
        }

        // 원문 5..14999의 고정 순서를 지키고 각 효과 뒤 같은 실제 슬롯의 현재 필드를 다시 읽는다.
        for (uint number = 5; number < 15000; number++)
        {
            ReadOnlySpan<byte> raw = pool.Slot((int)number);
            if ((raw[11] & 7U) != 0 || raw[10] < 70 || (raw[40] & 1U) == 0)
            {
                continue;
            }

            uint type = raw[10];
            // 원문 호출식의 비용/로컬 owner 평가 순서를 순수 CPP 기준으로 고정한다.
            int units = reward.TypeCostUnits(type);
            uint owner = battleOwner();
            reward.AddSp(owner, (float)units);
            // 실제 AddSp 뒤 현재 TYPE/조건을 재조회한다.
            ReadOnlySpan<byte> after = pool.Slot((int)number);
            uint currentType = after[10];
            if (currentType >= (uint)types.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(pool), "재접속 정리 현재 TYPE 물리 범위");
            }

            if ((types[(int)currentType].Flags2 & 0x4000U) != 0 && (after[40] & 8U) != 0 && level(number) > 0)
            {
                continue;
            }

            destroy((int)number, 0);
        }
    }
    /// <summary>원문 std::clog처럼 필터 없이 진단을 출력하고 현재 게임 값을 바꾸거나 예외를 던지지 않는다.</summary>
    private static void WriteNativeGeneralBattleLoginAssertion(string expression) => Console.Error.WriteLine("AI 원본 진단: " + expression);
    /// <summary>로그인 refresh의 전체 무효화 뒤 현재 메뉴 Refresh의 다시 그리기/전체 무효화를 원문 순서로 실행한다.</summary>
    private void RefreshNativeGeneralBattleLogin()
    {
        NativeRenderer.InvalidateAll();
        if (_mainMenu is not null) { _menuDirty = true; NativeRenderer.InvalidateAll(); }
    }

    /// <summary>
    /// State15 서버 인수: 같은 LAN client 수송을 host로 승격하고 서버 권한·63h·flag/타이머·즉시16을 원문 순서로 실행한다.
    /// </summary>
    /// <param name="session">같은 준비된 일반 전투 Session이다.</param>
    /// <remarks>
    /// 사용법은 로그인 상태 분배기 State15가 이 Game 장치를 부를 때 한 번 실행한다.
    /// 2026-12-06 1.806에서 b3e host 승격과 State15를 연결했다. 근거: cpppj RawCampaignSessionLogin.inc의 TakeServer.
    /// </remarks>
    public void TakeNativeGeneralBattleServer(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        if (session.CampaignTransport.Transport.ConnectionCallbackActive())
            throw new InvalidOperationException("수신 callback 복귀 전 State15 서버 인수 금지");
        session.CampaignTransport.Transport.PromoteToLanHost(session.PlayerRecords, () => _gameplay.Authority.Server);
        WriteNativeDiagnosticLog(0x1d, "Server takeover\n");
        _localState.SavedGame.Value = true;
        session.CampaignTransport.Registry.CloseAll();
        _gameplay.Authority.Server = true; _gameplay.Authority.Boss = true;
        NativeWarnings.Remove(1, 0, 0);
        var startup = _startup ?? throw new InvalidOperationException("서버 인수의 실제 시작 설정 없음");
        int port = 6799; startup.Configuration.ReadInt("gameServerPort", ref port);
        session.CampaignTransport.Serve(unchecked((uint)port));
        byte[] address = new byte[20];
        System.Text.Encoding.ASCII.GetBytes("zlocal,*\0").CopyTo(address, 0);
        session.CampaignTransport.Connect(address, unchecked((uint)port));
        byte[] packet = new byte[8];
        packet[1] = 0x63; System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2, 2), 8);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4, 4), _gameplay.Subscribers?.MySubscriber.Value ?? 0);
        _ = session.CampaignTransport.Send(9, packet);
        Memory<byte> records = session.PlayerRecords;
        // 머리 정보가 있는 플레이어 기록마다 접속 플래그를 확인한다.
        for (uint owner = 1; owner < 9; owner++)
        {
            int at = unchecked((int)(owner * 180));
            if (System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(records.Span.Slice(at + 0x2c, 4)) == 0) continue;
            uint flags = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(records.Span.Slice(at + 0x50, 4));
            if ((flags & 2u) != 0 && (flags & 1u) == 0) flags |= 0x102u;
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(records.Span.Slice(at + 0x50, 4), flags & 0x702u);
        }
        if (!_gameplay.Authority.Server) WriteNativeGeneralBattleLoginAssertion("server");
        session.Pool.RebuildServer();
        session.GeneralBattleLogin.Timer.Run(true);
        uint savedTicks = _localState.GameTicks.Value;
        RawClockSyncReset.Reset(_localState.ClockSynchronization);
        _gameplay.MapRevision.Value = unchecked(_gameplay.MapRevision.Value + 1);
        (_nativeBattleLoginState ?? throw new InvalidOperationException("서버 인수의 실제 로그인 분배기 없음")).Request(16);
        _localState.GameTicks.Value = savedTicks;
    }
}
