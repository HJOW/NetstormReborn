using Netstorm.Core.Original;

// RawCampaignSession의 Dude 대피가 같은 실제 Motion/음향·밀어내기를 사용하게 한다.
namespace Netstorm.Client.Host;

/// <summary>현재 속도 metadata·장기 정지/도착과 실제 소리/공간 경계를 조립한다.</summary>
public sealed partial class HostMissionAudio
{
    /// <summary>같은 실제 Session의 기존 Motion 부모에 Dude/음향·현재 건설 밀어내기만 결합한다.</summary>
    public void BindDudeMotion(HostSession session, IReadOnlyList<RiftTypeDefinition> definitions)
    {
        if (!ReferenceEquals(session, _soundSession)) throw new InvalidOperationException("Dude 이동 소리의 같은 실제 미션 필요");
        _ = session.WorldDudeNotice; RawDudeBehavior behavior = session.WorldDudeBehavior;
        HostMotionEffects effects = session.BuildMotionRootEffects(definitions);
        session.BuildMotionRootDevices(definitions, effects with
        {
            Path = effects.Path with
            {
                DudeHalt = behavior.Halt, DudeArrival = behavior.Arrival,
                SoundId = sid =>
                {
                    string? name = definitions[session.Pool.Slot(sid)[10] - 70].String("stepSound"); return string.IsNullOrEmpty(name) ? 0u : _list.Lookup(name);
                },
                StepSound = (_, x, y, token) => _player.PlayOnceAt(x, y, token, 0, 0),
                StartBlocked = (point, type, owner) => { _ = session.DisplaceConstructionUnits(point.X, point.Y, type, owner); },
                ArrivalBlocked = (_, point, type, owner) => { session.DisplaceConstructionUnits(point.X, point.Y, type, owner); },
                // 벌룬 화염은 같은 장기 음향의 위치 재생에 잇는다. 근거: cpppj RawCampaignSession.cpp 3821행 balloonFlame 조립.
                BalloonFlame = (x, y) => _player.PlayOnceAt(x, y, _list.Lookup("balloonFlame.wav"), 0, 0),
            },
        });
    }
}
