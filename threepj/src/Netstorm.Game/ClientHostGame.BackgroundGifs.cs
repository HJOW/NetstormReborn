using System.Text;
using Netstorm.Client.Display;

// State3 전체 HUD가 같은 실제 GIF 파일·원시 입력·팔레트 장치를 빌린다.
namespace Netstorm.Client.Host;

/// <summary>UberHud.inc의 배경 GIF와 전체 fort 팔레트 부모를 현재 장기 Game에 설치한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 실제 트리의 배경 GIF 노드·소유 원시 이미지 장치다.</summary>
    private HostBackgroundGifs? _nativeBackgroundGifs;
    /// <summary>현재 장기 소유자만 반환하며 조회로 창이나 파일을 만들지 않는다.</summary>
    public HostBackgroundGifs NativeBackgroundGifs => _nativeBackgroundGifs ?? throw new InvalidOperationException("실제 배경 GIF 공장 미설치");
    /// <summary>현재 VFS 파일을 원문 정확 길이/선행 치수/Decode-before-close 순서로 읽는다.</summary>
    private IndexedImage ReadNativeBackgroundGif(string path, ref int width, ref int height)
    {
        IndexedImage image = GifFileRead.ReadImage(
            (_startup ?? throw new InvalidOperationException("실제 GIF 파일의 시작 장치 없음")).Files, path, ref width, ref height, () => new WindowsBaseFileDevice());
        _driver.Screen.Enhanced.Attach(image.Indices, path); // 「향상된 에셋」의 두 배 그림이 있으면 잇는다. 2026-12-25 DN-ENH-3
        return image;
    }
    /// <summary>첫 전체 HUD 생성 전에 같은 노드/일시 Draw/가상 입력과 정규화 없는 원시 큐를 연결한다.</summary>
    private void InitializeNativeBackgroundGifs()
    {
        if (_nativeBackgroundGifs is not null) throw new InvalidOperationException("실제 배경 GIF 공장 중복 설치");
        var startup = _startup ?? throw new InvalidOperationException("실제 배경 GIF의 시작 장치 없음");
        var tree = (_mainMenu ?? throw new InvalidOperationException("실제 배경 GIF의 공통 트리 없음")).Tree;
        _nativeBackgroundGifs = new(tree, startup.Configuration, startup.Files.Exists, ReadNativeBackgroundGif,
            tree.EventHooks.Handle ?? throw new InvalidOperationException("실제 배경 GIF 기본 사건 장치 없음"),
            (code, first, second) => _driver.Input.Push(code, unchecked((int)first), unchecked((int)second)), readTitle: startup.Files.ReadAllBytes);
    }
    /// <summary>004b6100의 이름 비교/구름 반납·생성·이동/실제 File 팔레트 clear1/고정9표/dirty 전체 부모다.</summary>
    public void ChangeNativeFortPalette(ReadOnlySpan<byte> name)
    {
        var startup = _startup ?? throw new InvalidOperationException("전체 fort 팔레트의 실제 시작 장치 없음");
        startup.Cloud.Transition(name, startup.Files, startup.Configuration, _gameRandom, new()
        {
            Log = (kind, message) => ErrorLog.Note($"Palette {kind} {message}"),
            LoadPalette = (path, clear) =>
            {
                int end = path.IndexOf((byte)0); if (end < 0) throw new ArgumentOutOfRangeException(nameof(path), "전체 팔레트 현재 경로 NUL 누락");
                LoadNativeStartupPalette(_driver.Screen, Encoding.Latin1.GetString(path[..end]), clear);
            },
            BuildMaps = () => { (_startupColors ?? throw new InvalidOperationException("전체 fort 팔레트의 실제 고정9표 없음")).Rebuild(_driver.Screen); RefreshPaletteConsumers(); },
        });
    }
}
