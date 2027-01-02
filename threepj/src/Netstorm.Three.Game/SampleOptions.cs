using System.Globalization;
using Netstorm.Assets;

// 3D 샘플의 창·입력·그리기를 담는 네임스페이스다. 2027-01-02 threepj 샘플에서 추가했다.
namespace Netstorm.Three.Game;

/// <summary>
/// 실행 옵션이다. 평소에는 비워 두고, 화면 확인 때만 쓴다.
/// --data 폴더 / --size 1280x720 / --view x,z,높이,방향(도),각도(도) / --select 타입 / --walk x,z / --action pray|dead / --frames 수 / --screenshot 파일.png
/// </summary>
public sealed class SampleOptions
{
    /// <summary>netstorm.tarc가 있는 폴더다.</summary>
    public string Data { get; private set; } = "";
    /// <summary>창 너비다.</summary>
    public int Width { get; private set; } = 1280;
    /// <summary>창 높이다.</summary>
    public int Height { get; private set; } = 720;
    /// <summary>처음 시점이다. (가로, 세로, 높이, 방향, 각도) 다섯 값이며 비어 있으면 기본 시점이다.</summary>
    public float[] View { get; private set; } = [];
    /// <summary>시작할 때 골라 둘 타입 이름이다.</summary>
    public string? Select { get; private set; }
    /// <summary>시작할 때 사제나 --select로 고른 골렘을 보낼 (가로, 세로) 칸이다. 비어 있으면 가만히 있는다.</summary>
    public float[] Walk { get; private set; } = [];
    /// <summary>시작할 때 사제가 할 동작이다. pray(기도) 또는 dead(쓰러짐)이며 비어 있으면 대기다.</summary>
    public string? Action { get; private set; }
    /// <summary>화면을 저장하고 끝낼 프레임 번호다.</summary>
    public int Frames { get; private set; } = 60;
    /// <summary>화면을 저장할 PNG 경로다. 비어 있으면 계속 실행한다.</summary>
    public string? Screenshot { get; private set; }

    /// <summary>명령줄을 읽는다. 모르는 옵션은 오류로 알린다.</summary>
    /// <param name="args">명령줄 인수다.</param>
    public static SampleOptions Parse(string[] args)
    {
        var options = new SampleOptions();
        // 옵션 이름과 값을 둘씩 읽는다
        for (int i = 0; i + 1 < args.Length; i += 2)
        {
            string value = args[i + 1];
            switch (args[i])
            {
                case "--data": options.Data = value; break;
                case "--size": (options.Width, options.Height) = (int.Parse(value.Split('x')[0]), int.Parse(value.Split('x')[1])); break;
                case "--view": options.View = Numbers(value); break;
                case "--select": options.Select = value; break;
                case "--walk": options.Walk = Numbers(value); break;
                case "--action": options.Action = value; break;
                case "--frames": options.Frames = int.Parse(value); break;
                case "--screenshot": options.Screenshot = value; break;
                default: throw new ArgumentException($"알 수 없는 옵션: {args[i]}");
            }
        }
        if (options.Data.Length == 0) options.Data = GameDataLocator.FindDataDirectory() ?? throw new DirectoryNotFoundException("게임 데이터 폴더(assets/game-data)를 찾지 못했습니다. --data로 지정하세요.");
        return options;
    }

    /// <summary>쉼표로 나눈 숫자들을 읽는다.</summary>
    /// <param name="text">예: 110,120,30</param>
    private static float[] Numbers(string text) => [.. text.Split(',').Select(part => float.Parse(part, CultureInfo.InvariantCulture))];
}
