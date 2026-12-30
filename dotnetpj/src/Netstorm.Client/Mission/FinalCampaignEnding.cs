using Netstorm.Client.Display;
using Netstorm.Client.Input;

// 캠페인 미션을 준비하고 진행하는 네임스페이스다. 이 파일에는 FinalEndingContext, FinalCampaignEnding 형식이 있다.
namespace Netstorm.Client.Mission;

/// <summary>최종 캠페인 엔딩을 무장할지 판정할 때 읽는 이번 실행의 실제 미션 문맥이다.</summary>
/// <remarks>저장된 완료 값이 아니라 지금 열린 미션의 값만 넣는다. 근거: cpppj client/FinalCampaignEnding.h의 FinalEndingContext. 2026-12-19 2.284 DN-END-01에서 추가했다.</remarks>
/// <param name="Mission">현재 Guide 미션 이름이다.</param>
/// <param name="Campaign">일반 캠페인 미션(MissionPost)인지다.</param>
/// <param name="Demo">데모 실행인지다.</param>
/// <param name="TestBattle">Edit의 Test Battle인지다.</param>
/// <param name="Editor">편집 모드인지다.</param>
/// <param name="Lan">LAN 전투인지다.</param>
public readonly record struct FinalEndingContext(string Mission, bool Campaign, bool Demo, bool TestBattle, bool Editor, bool Lan);

/// <summary>11.01 최종 승리 안내 확인 뒤의 전체 화면 엔딩 수명과 종료 입력을 관리한다.</summary>
/// <remarks>
/// 사용법: 성공 안내가 실제로 만들어지면 <see cref="Arm"/>, 입력 큐의 MissionAbort 확인은 <see cref="Confirm"/>,
/// 이후 모든 입력은 <see cref="Input"/>에 먼저 전달한다. 미션 교체·종료 때는 <see cref="Reset"/>한다.
/// 근거: cpppj client/FinalCampaignEnding.h·cpp와 docs/final-campaign-ending-1101-contract.md. 2026-12-19 2.284 DN-END-01에서 추가했다.
/// </remarks>
public sealed class FinalCampaignEnding
{
    /// <summary>원본 입력 코드에서 수정 키 비트를 뺀 명령 부분의 마스크다.</summary>
    private const uint CommandMask = 0x03ffffff;
    /// <summary>무장을 허용하는 공식 최종 미션 이름이다.</summary>
    private const string FinalMission = "finalconfrontation";
    /// <summary>무장을 허용하는 성공 조건 섹션 이름이다.</summary>
    private const string VictorySection = "badteamdead";
    /// <summary>종료 입력으로 세는 왼쪽·오른쪽·Esc·Enter·Space의 현재 누름 상태다.</summary>
    private readonly bool[] _down = new bool[5];
    /// <summary>엔딩 표시 동안만 보관하는 victory 그림이다.</summary>
    private IndexedImage? _image;

    /// <summary>성공 안내 확인을 기다리는지 여부다.</summary>
    public bool Armed { get; private set; }
    /// <summary>전용 화면과 입력이 활성 상태인지 여부다.</summary>
    public bool Active { get; private set; }
    /// <summary>이번 미션에서 엔딩을 이미 한 번 호출했는지 여부다.</summary>
    public bool Shown { get; private set; }

    /// <summary>실제 만들어진 승패 안내가 공식 최종 미션의 성공일 때만 확인 대기 상태로 만든다.</summary>
    /// <param name="context">이번 실행의 미션 문맥이다.</param>
    /// <param name="section">실제 열린 안내의 섹션 이름이다.</param>
    public void Arm(in FinalEndingContext context, string section)
    {
        ArgumentNullException.ThrowIfNull(section);
        if (Active || Shown) return;
        Armed = string.Equals(context.Mission, FinalMission, StringComparison.OrdinalIgnoreCase) && context.Campaign && !context.Demo
            && !context.TestBattle && !context.Editor && !context.Lan && string.Equals(section, VictorySection, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>무장한 상태에서 MissionAbort 확인(인자1) 사건을 받으면 그림을 한 번 읽고 엔딩을 시작한다.</summary>
    /// <param name="input">입력 큐의 현재 사건이다.</param>
    /// <param name="load">victory 그림을 읽는 함수다. 실패하면 무장 상태를 보존하고 예외를 전달한다.</param>
    /// <returns>사건을 엔딩이 소비했으면 참이다.</returns>
    public bool Confirm(InputEvent input, Func<IndexedImage> load)
    {
        ArgumentNullException.ThrowIfNull(load);
        if (!Armed || Shown || (input.Code & CommandMask) != MissionGuideInput.AbortCommand || input.Y != 1) return false;
        IndexedImage image = load();
        if (image.Width <= 0 || image.Height <= 0 || image.Indices.Length != (long)image.Width * image.Height)
            throw new InvalidOperationException("최종 엔딩 그림 크기 오류");
        _image = image; Armed = false; Active = Shown = true;
        return true;
    }

    /// <summary>모든 누름·뗌을 추적하고, 엔딩 중 새로 누른 종료 입력이면 엔딩을 끝낸다.</summary>
    /// <param name="input">입력 큐의 현재 사건이다.</param>
    /// <returns>이 사건으로 엔딩이 끝났으면 참이다.</returns>
    public bool Input(InputEvent input)
    {
        uint code = input.Code & CommandMask;
        // 명령과 확정 문자 본문은 종료 키로 해석하지 않는다.
        int key = code switch
        {
            InputCode.LeftButton => 0,
            InputCode.RightButton => 1,
            27u or (27u << InputCode.VirtualKeyShift) => 2,
            13u or (13u << InputCode.VirtualKeyShift) => 3,
            32u or (32u << InputCode.VirtualKeyShift) => 4,
            _ => -1,
        };
        if (key < 0) return false;
        bool pressed = (input.Code & InputCode.Release) == 0;
        bool fresh = pressed && !_down[key];
        _down[key] = pressed;
        if (!Active || !fresh || (input.Code & (InputCode.Alt | InputCode.Control)) != 0) return false;
        Active = false; _image = null;
        return true;
    }

    /// <summary>화면 전체를 최근접으로 채운 불투명 인덱스 그림을 만든다. 가로·세로는 따로 늘인다.</summary>
    /// <param name="width">화면 가로 픽셀 수다.</param>
    /// <param name="height">화면 세로 픽셀 수다.</param>
    /// <returns>화면 크기의 새 그림이다.</returns>
    public IndexedImage Fit(int width, int height)
    {
        IndexedImage source = Active && _image is not null && width > 0 && height > 0
            ? _image
            : throw new InvalidOperationException("최종 엔딩 표시 수명/화면 크기 오류");
        var result = new IndexedImage { Width = width, Height = height, Indices = new byte[checked(width * height)] };
        // 원본의 모든 행을 화면 높이에 맞추며 마지막 행도 포함한다.
        for (int y = 0; y < height; y++)
        {
            int sourceRow = (int)((long)y * source.Height / height) * source.Width;
            int targetRow = y * width;
            // 가로도 독립 최근접으로 전체 화면을 채운다.
            for (int x = 0; x < width; x++)
                result.Indices[targetRow + x] = source.Indices[sourceRow + (int)((long)x * source.Width / width)];
        }

        return result;
    }

    /// <summary>미션 교체·종료 때 그림·무장·누름 기록을 함께 비운다.</summary>
    public void Reset()
    {
        _image = null; Armed = Active = Shown = false; Array.Clear(_down);
    }
}
