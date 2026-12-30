using Netstorm.Core.Original;

// 미션 Fort 로그인 뒤 게임 모듈 적재의 기도 본체를 두는 네임스페이스다. 2026-12-08 1.937에서 R6 SL-9 (d)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 로그인 체인 뒤 `Load`의 PriestPrayer 본체를 잇는 세션 부분이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 실제 자산 정의에서 기도 속성 표를 만들어 사제 기도 수신을 연결한다.</summary>
    /// <param name="definitions">같은 순서의 실제 자산 정의다. 70번대 블록에 원문 기도 속성을 보충한다.</param>
    /// <param name="hooks">같은 실제 기도·이동·내용물 장치다. 호출자가 실제 Game 장치를 공급한다.</param>
    /// <remarks>2026-12-08 1.937에서 추가했다. 근거: cpppj `src/client/RawCampaignPrayer.inc` 3~4행의 기도 속성 표와
    /// `InstallNativePriestPrayerDevices`(H-1f1b21e)의 표 조립이다. Native 저장소·건설 owner 없이 받는 몸체만 잇고,
    /// 전송·의식·이동·내용물 실행과 panic 이동 7종은 호출자가 공급한다.
    /// 적재 `Load`의 PriestPrayer 단계는 이 연결을 전제로 한다.</remarks>
    public void BuildMissionFortPrayerDevices(IReadOnlyList<RiftTypeDefinition> definitions, PriestPrayerHooks hooks)
    {
        // 묶음 인자가 없으면 기도 수신을 연결하지 않는다
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(hooks);
        if (70 + definitions.Count > OriginalConstructors.TypeCount)
        {
            throw new ArgumentException("미션 기도 정의가 실제 188TYPE 범위를 넘는다", nameof(definitions));
        }

        // 188TYPE 중 70번대 블록에 원문 기도 속성만 보충한다
        var types = new List<PriestPrayerType>(OriginalConstructors.TypeCount);
        // 전체 TYPE 수만큼 빈 기도 속성을 만든다.
        for (int index = 0; index < OriginalConstructors.TypeCount; ++index)
        {
            types.Add(new());
        }

        // 자산 순서대로 기도 시간과 기본 프레임을 채운다
        for (int block = 0; block < definitions.Count; ++block)
        {
            RiftTypeDefinition definition = definitions[block];
            types[70 + block].PrayTime = unchecked((int)(definition.Number("praytime") ?? 0));
            types[70 + block].DefaultFrame = definition.SpecialFrames.DefaultFrame;
        }

        BuildPriestPrayerWorldDevices(types, hooks);
    }

    /// <summary>같은 세션에서 조립한 사제 기도 본체를 빌린다. 조립 전 조회는 거부한다.</summary>
    /// <remarks>2026-12-08 1.937에서 추가했다. 다른 월드 본체 조회와 같은 모양이며 적재 `Load`의 PriestPrayer 확인이 쓴다.</remarks>
    public RawPriestPrayer WorldPriestPrayer => _worldPriestPrayer ?? throw new InvalidOperationException("실제 사제 기도 미연결");

    /// <summary>같은 세션에서 조립한 사제 기도 본체를 확인한다.</summary>
    /// <remarks>2026-12-08 1.937에서 추가했다. 기도 본체는 <c>BuildMissionFortPrayerDevices</c>가 조립하므로,
    /// 여기서는 조립 확인만 하고 본체 적재로 바꾸지 않는다.</remarks>
    private void AssertMissionFortPrayerAssembled()
    {
        // 사제 기도 본체가 없으면 기도 미조립으로 거부한다
        if (_worldPriestPrayer is null)
        {
            throw new InvalidOperationException("미션 적재 PriestPrayer 미조립(R6)");
        }
    }
}
