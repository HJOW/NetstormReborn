using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostOptionsFileTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>실제 옵션 파일의 인코딩과 저장 실패 수명을 검사한다.</summary>
public sealed class HostOptionsFileTests
{
    /// <summary>저장된 화면 설정은 명령줄로 지정하지 않은 항목에만 적용되는지 검사한다.</summary>
    [Fact]
    public void SavedScreenOptionsApplyUnlessExplicitlyOverridden()
    {
        var config = new ConfigInterface(null); config.Startup(new());
        config.SetInt("SCREENW", 640); config.SetInt("SCREENH", 480); config.SetInt("maxFPS", 30); config.SetInt("startInFullScreen", 1);
        var restored = HostOptions.Parse([]); restored.ApplyStartupConfiguration(config);
        Assert.Equal(640, restored.Width); Assert.Equal(480, restored.Height); Assert.Equal(75, restored.FramesPerSecond); Assert.True(restored.Fullscreen);
        var explicitOptions = HostOptions.Parse(["--width", "800", "--set", "SCREENH=600;maxFPS=50", "--window"]); explicitOptions.ApplyStartupConfiguration(config);
        Assert.Equal(800, explicitOptions.Width); Assert.Equal(600, explicitOptions.Height); Assert.Equal(75, explicitOptions.FramesPerSecond); Assert.False(explicitOptions.Fullscreen);
    }

    /// <summary>설정 파일 인코딩이 원본 바이트와 유니코드 문자열을 그대로 보존하는지 검사한다.</summary>
    [Fact]
    public void UnicodeAndOriginalBytesRoundTrip()
    {
        // 원본 코드 페이지로 표현되는 설정 줄 예시다.
        const string original = "mQdsTName=\"café €\"\r\n";
        Assert.Equal(ConfigInterface.EncodeConfigFile(original), HostOptionsFile.Encode(original));
        // 한글과 이모지가 들어 있어 UTF-8 저장이 필요한 설정 예시다.
        const string text = "mQdsTfirst=0\r\nInstallDir=\"H:\\한글\\😀\"\r\n";
        byte[] bytes = HostOptionsFile.Encode(text); byte[] plain = (byte[])bytes.Clone(); XorCipher.Apply(plain);
        Assert.Equal(new byte[] { 0xef, 0xbb, 0xbf }, plain[5..8]);
        var config = new Config(new ConfigRegistry()); config.LoadBytes(bytes);
        Assert.Equal("H:\\한글\\😀", config.Get("InstallDir"));
        Assert.ThrowsAny<Exception>(() => HostOptionsFile.Encode("mQdsTbroken=\"\ud800\""));
    }

    /// <summary>설정 저장이 실패하면 변경 표시가 남고 저절로 다시 쓰지 않는지 검사한다.</summary>
    [Fact]
    public void FailedWriteKeepsChangedAndIsNotRetried()
    {
        var config = new ConfigInterface(null); config.Startup(new()); config.Set("InstallDir", "H:\\한글\\😀");
        int writes = 0;
        Assert.Throws<IOException>(() => HostOptionsFile.Save(config, (_, _) => { writes++; throw new IOException(); }));
        Assert.Equal(1, writes); Assert.True(config.Configuration.Changed);
        byte[]? output = null; HostOptionsFile.Save(config, (name, bytes) => { Assert.Equal("d\\options.cfg", name); output = bytes; });
        Assert.False(config.Configuration.Changed); Assert.NotNull(output);
        var restored = new Config(new ConfigRegistry()); restored.LoadBytes(output!);
        Assert.Equal("H:\\한글\\😀", restored.Get("InstallDir"));
    }
}
