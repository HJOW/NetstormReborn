using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// RawCampaignSession.cpp의 실제 피해 전역/Player AI 통지를 같은 Session에 조립한다.
namespace Netstorm.Client.Host;

/// <summary>기존 현재 Player/권한·미션 전역과 실제 AI 메모리를 재사용하는 피해 준비다.</summary>
public sealed partial class HostSession
{
    /// <summary>사제와 일반 피격이 공유하는 실제 현재 모드/레벨 상태다.</summary>
    private PriestDamageState? _worldPriestDamageState;
    /// <summary>같은 현재 서버/owner/주 섬을 조회하는 일반 피해 상태다.</summary>
    private DamageableHitState? _worldGeneralDamageState;
    /// <summary>같은 실제 AI 소유 메모리/TYPE를 쓰는 피해 반응이다.</summary>
    private RawAiDamage? _worldAiDamage;
    /// <summary>현재9개 Player의 AI DWORD를 읽는 단일 소유자 통지다.</summary>
    private RawPlayerDamageNotice? _worldPlayerDamageNotice;
    /// <summary>설치된 같은 사제/일반 피해 전역을 빌린다.</summary>
    public PriestDamageState WorldPriestDamageState
    {
        get { RequireWorldEffectLifetime(); return _worldPriestDamageState ?? throw new InvalidOperationException("실제 피해 전역 미설치"); }
    }
    /// <summary>현재 실제 일반 피해 전역을 빌리고 별도 사본을 만들지 않는다.</summary>
    public DamageableHitState WorldGeneralDamageState
    {
        get { RequireWorldEffectLifetime(); return _worldGeneralDamageState ?? throw new InvalidOperationException("실제 일반 피해 전역 미설치"); }
    }
    /// <summary>현재 큰 하위를 요구할 때까지 실행하지 않고 같은 주소/AI 본체만 준비한다.</summary>
    public void BuildDamageOwnerWorldDevices(Action<int, string> log)
    {
        ArgumentNullException.ThrowIfNull(log); RequireWorldEffectLifetime();
        if (_worldPlayerDamageNotice is not null) throw new InvalidOperationException("실제 피해 소유자 장치 중복 설치");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("피해 통지의 실제 현재 TYPE 미연결");
        var priest = new PriestDamageState
        {
            SharedBoss = () => Gameplay.Authority.Boss,
            SharedInvulnerable = new(() => GameAux.MissionSettings[2]),
            LevelCorrectionDisabled = WorldGlobals.MissionPost, LevelCorrectionDisabledRead = () => WorldGlobals.MissionPost,
        };
        var general = new DamageableHitState
        {
            Levels = priest, Checking = new(() => AiChecking.Read()),
            ServerRead = () => Gameplay.Authority.Server, LocalOwnerRead = () => unchecked((byte)MissionPlayer.BattleOwner),
            PrimaryIslandRead = owner => BinaryPrimitives.ReadInt32LittleEndian(PlayerRecords.AsSpan(owner * 180 + 0x78, 4)),
        };
        var ai = new RawAiDamage(AiBrainMemory, Pool, types, new()
        {
            Home = sid => { RequireWorldEffectLifetime(); return new Sid(FlyerBody.Home(sid.Value)); },
            Log = (token, value) =>
            {
                RequireWorldEffectLifetime();
                if (value.Type >= types.Count) throw new ArgumentOutOfRangeException(nameof(value), "AI 피격 로그 현재TYPE 범위 오류");
                byte[] raw = AiBrainMemory.Bytes(token); if (BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(0xb00, 4)) == 0) return;
                int number = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(0x260, 4));
                string text = $"I hate {(value.More ? "MORE " : "")}{types[(int)value.Type].Name} at ({value.X},{value.Y})\n";
                log(29, $"AI{number}: {text}\n");
            },
        });
        _worldPlayerDamageNotice = new(PlayerRecords, OwnerMode, (token, victim, attacker) =>
        {
            RequireWorldEffectLifetime(); ai.Notice(token, new Sid(checked((ushort)victim)), new Sid(checked((ushort)attacker)));
        });
        _worldPriestDamageState = priest; _worldGeneralDamageState = general; _worldAiDamage = ai;
    }
    /// <summary>같은 현재 Player/AI와 실제 피해 반응으로 소유자 통지를 전달한다.</summary>
    public void NoticeWorldOwnerDamage(int owner, int victim, int attacker)
    {
        RequireWorldEffectLifetime(); (_worldPlayerDamageNotice ?? throw new InvalidOperationException("실제 소유자 피해 통지 미설치")).Notice(owner, victim, attacker);
    }
    /// <summary>실제 Player 고정뷰 반납 전에 이 Session의 피해 참조만 지운다.</summary>
    private void ReleaseDamageOwnerWorld()
    {
        ReleaseGeneralDamageWorld();
        ReleasePriestDamageWorld();
        _worldPlayerDamageNotice = null; _worldAiDamage = null; _worldGeneralDamageState = null; _worldPriestDamageState = null;
    }
}
