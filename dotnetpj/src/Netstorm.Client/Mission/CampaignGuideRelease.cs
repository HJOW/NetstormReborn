using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 현재 Guide 자료의 실제 소유 슬롯을 World/입력/시계 수명과 별도로 유지한다.
namespace Netstorm.Client.Mission;

/// <summary>UberGump의 현재 Script/Runtime/요청 슬롯과 재사용하지 않는 저장 토큰이다.</summary>
public sealed class CampaignGuideMissionStorage
{
    /// <summary>Config에 등록한 현재 실제 대본이며 생성 실패 뒤에도 반납까지 보유한다.</summary>
    public MissionScript? Script;
    /// <summary>현재 대본과 같은 Guide 필드이며 기본 Mission 반납보다 먼저 비운다.</summary>
    public GuideMissionRuntime? Runtime;
    /// <summary>현재 Guide가 소유한 지연 Fort/Zone 이미지다. 배송 중 다른 참조는 별도로 살아 있다.</summary>
    public MissionFortLoadRequest? Request;
    /// <summary>현재 World 설치가 빌린 미션 수명 token이며 반납 시0을 쓴다.</summary>
    public UIntBox WorldMissionToken { get; } = new();
    /// <summary>같은 Client 수명에서 되감지 않는 마지막 저장 token이다.</summary>
    public uint LastSaveToken;
}

/// <summary>CampaignGuideRelease.cpp의 같은 실제 Client/Guide/Player/Config 반납 부모다.</summary>
public static class CampaignGuideRelease
{
    /// <summary>현재 Session의 일반 AI 해제를 사용한다. World가 없으면 실제9기록의 여덟 brain이 이미 NULL인지 방문한다.</summary>
    private static void RemoveCurrentGuideBrains(ClientGameplayGlobals game)
    {
        ReadOnlyMemory<byte> records = game.PlayerRecords.Records;
        if (game.Borrowed())
        {
            var session = game.RequireSession();
            if (!((ReadOnlyMemory<byte>)session.PlayerRecords).Equals(records)) throw new InvalidOperationException("Guide AI 반납의 실제 Client Player 소유자 불일치");
            session.RemoveCurrentGuideBrains(); return;
        }
        if (records.Length != PlayerParticipation.PlayerCount * PlayerParticipation.PlayerStride)
            throw new InvalidOperationException("Guide AI 반납의 현재 실제 Player9 물리 미초기화");
        // 원문처럼 중립0을 제외한 현재1~8의 실제 B0 DWORD를 순서대로 확인한다.
        for (uint owner = 1; owner < PlayerParticipation.PlayerCount; owner++)
            if (BinaryPrimitives.ReadUInt32LittleEndian(records.Span.Slice(checked((int)owner * PlayerParticipation.PlayerStride + PlayerParticipation.BrainOffset), 4)) != 0)
                throw new InvalidOperationException("Guide AI 반납의 현재 비NULL brain 실제 소유자 미연결");
    }

    /// <summary>같은 미션의 지연 요청→Tutorial 제한/번호/AI→Runtime/대본/Native 모드/Config를 반납한다. World·UI·Pause·음악은 호출자가 소유한다.</summary>
    public static void Release(ClientSurfaceGlobals surface, ClientStateTransitionQueue pending, ConfigInterface configuration,
        CampaignGuideMissionStorage owner, uint[] restrictions, TutorialMissionReleaseGlobals tutorial)
    {
        ArgumentNullException.ThrowIfNull(surface); ArgumentNullException.ThrowIfNull(owner);
        MissionFortRequest.ReleaseLoad(pending, ref owner.Request);
        // 안내 실행 객체와 월드 미션 토큰을 비우고 스크립트를 반납한다.
        void ReleaseBase()
        {
            owner.Runtime = null; owner.WorldMissionToken.Value = 0;
            GuideMissionScriptLifetime.ReleaseWithMode(ref owner.Script, value => surface.Storage.Links.Mission = value, configuration);
        }
        if (owner.Runtime is { Guided: true } runtime)
        {
            var game = surface.Gameplay;
            var start = new MissionStartGlobals { SharedDenySalvage = game.DenySalvageBox, SharedDenyAscend = game.DenyAscendBox, Aux = new() { Shared = game.GameAux } };
            RawTutorialMissionRelease.ReleaseUsingCurrentBrains(start, runtime.Gate, tutorial,
                allow => TotalMade.SetAllowAll(restrictions, unchecked((int)allow)), () => RemoveCurrentGuideBrains(game), ReleaseBase);
        }
        else ReleaseBase();
    }
}
