using System.Net;
using System.Net.Sockets;
using Netstorm.Client.Host;

// R.exe가 없는 운영체제에서 쓰는 Node.js 서버의 확인과 실제 시작·종료를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Node.js 로컬 서버의 실행 조건과 수명 검사다. 2026-12-28 DN 2.492 R10-11에서 추가했다.</summary>
public sealed class NodeLocalServerProcessTests
{
    /// <summary>서버가 요구하는 22.13 경계와 읽을 수 없는 출력을 가린다.</summary>
    [Theory]
    [InlineData("v22.12.9\n", false)]
    [InlineData("v22.13.0\n", true)]
    [InlineData("v20.19.0", false)]
    [InlineData("v24.24.0\r\n", true)]
    [InlineData("", false)]
    public void VersionBoundary(string text, bool expected) => Assert.Equal(expected, NodeLocalServerProcess.Supported(text));

    /// <summary>서버 파일이 없거나 Node.js가 없으면 실행하지 않고 이유를 돌려주며 여섯 언어 문장이 모두 다르다.</summary>
    [Fact]
    public void MissingPartsAreReported()
    {
        string folder = Directory.CreateTempSubdirectory("netstorm-node-").FullName;
        try
        {
            using var missing = new NodeLocalServerProcess(folder); Assert.Equal(NodeServerProblem.MissingServer, missing.Find());
            string script = NodeLocalServerProcess.ScriptPath(folder); _ = Directory.CreateDirectory(Path.GetDirectoryName(script)!); File.WriteAllText(script, "");
            using var node = new NodeLocalServerProcess(folder, "netstorm-no-such-node"); Assert.Equal(NodeServerProblem.MissingNode, node.Find());
            Assert.False(node.Start(18994, 18995)); Assert.NotEqual("", node.LastOutput());
        }
        finally { Directory.Delete(folder, true); }
        uint[] languages = [0, 2, 3, 4, 5, 7];
        // 두 이유 모두 언어마다 다른 문장이어야 한다.
        foreach (NodeServerProblem problem in new[] { NodeServerProblem.MissingNode, NodeServerProblem.MissingServer })
            Assert.Equal(6, languages.Select(language => NodeLocalServerProcess.Message(problem, language)).Distinct().Count());
    }

    /// <summary>듣고 있는 TCP 포트를 찾아내고 닫으면 없다고 답한다.</summary>
    [Fact]
    public void FindsListeningPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start(); int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        Assert.True(NodeLocalServerProcess.PortInUse(port)); listener.Stop(); Assert.False(NodeLocalServerProcess.PortInUse(port));
    }
}
