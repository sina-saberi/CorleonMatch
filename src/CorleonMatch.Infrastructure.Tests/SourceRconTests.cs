using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using CorleonMatch.Agent.GameServer;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class SourceRconTests
{
    private const string Password = "isolated-protocol-test";

    private static async Task<(int Id, int Type, string Body)> Read(NetworkStream stream)
    {
        var header=new byte[4];await stream.ReadExactlyAsync(header);
        var size=BinaryPrimitives.ReadInt32LittleEndian(header);
        Assert.InRange(size,10,4096);
        var payload=new byte[size];await stream.ReadExactlyAsync(payload);
        return (BinaryPrimitives.ReadInt32LittleEndian(payload),BinaryPrimitives.ReadInt32LittleEndian(payload.AsSpan(4)),
            Encoding.UTF8.GetString(payload,8,size-10));
    }

    private static async Task Write(NetworkStream stream,int id,int type,string body)
    {
        var text=Encoding.UTF8.GetBytes(body);var bytes=new byte[text.Length+14];
        BinaryPrimitives.WriteInt32LittleEndian(bytes,text.Length+10);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4),id);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8),type);text.CopyTo(bytes,12);
        // Exercise transport fragmentation too, not only logical response fragments.
        await stream.WriteAsync(bytes.AsMemory(0,3));await stream.WriteAsync(bytes.AsMemory(3));
    }

    private static async Task Auth(NetworkStream stream)
    {
        var auth=await Read(stream);Assert.Equal((1,3,Password),auth);
        await Write(stream,1,0,"");await Write(stream,1,2,"");
    }

    private static TcpListener Listen()
    {
        var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();return listener;
    }

    [Fact]
    public async Task EarlyEmptyAcknowledgementCannotTruncateCommandFragments()
    {
        using var listener=Listen();var port=((IPEndPoint)listener.LocalEndpoint).Port;
        var server=Task.Run(async()=>
        {
            using var client=await listener.AcceptTcpClientAsync();await using var stream=client.GetStream();
            await Auth(stream);Assert.Equal((2,2,"status"),await Read(stream));
            var echo=await Read(stream);Assert.Equal(3,echo.Id);Assert.Equal(2,echo.Type);Assert.StartsWith("echo CORLEON_RCON_END_",echo.Body);
            await Write(stream,3,0,"");await Write(stream,2,0,"map : de_dust2\n");
            await Write(stream,2,0,"players : 2\n");await Write(stream,3,0,echo.Body[5..]+"\n");
        });
        var result=await SourceRcon.ExecuteAsync("127.0.0.1",port,Password,"status");
        await server;Assert.Equal("map : de_dust2\nplayers : 2\n",result);
    }

    [Fact]
    public async Task RedirectedOutputAndFragmentedEchoStillPreserveCommandText()
    {
        using var listener=Listen();var port=((IPEndPoint)listener.LocalEndpoint).Port;
        var server=Task.Run(async()=>
        {
            using var client=await listener.AcceptTcpClientAsync();await using var stream=client.GetStream();
            await Auth(stream);await Read(stream);var echo=await Read(stream);var marker=echo.Body[5..];
            await Write(stream,3,0,"map : de_dust2\n"+marker[..12]);
            await Write(stream,3,0,marker[12..]+"\n");
        });
        Assert.Equal("map : de_dust2\n",await SourceRcon.ExecuteAsync("127.0.0.1",port,Password,"status"));
        await server;
    }

    [Fact]
    public async Task AuthenticationFailureDoesNotDispatchACommand()
    {
        using var listener=Listen();var port=((IPEndPoint)listener.LocalEndpoint).Port;
        var server=Task.Run(async()=>
        {
            using var client=await listener.AcceptTcpClientAsync();await using var stream=client.GetStream();
            await Read(stream);await Write(stream,-1,2,"");
            var end=new byte[1];Assert.Equal(0,await stream.ReadAsync(end));
        });
        await Assert.ThrowsAsync<InvalidOperationException>(()=>SourceRcon.ExecuteAsync("127.0.0.1",port,Password,"cm_start"));
        await server;
    }

    [Fact]
    public async Task InvalidFrameCannotBecomeASuccessfulResponse()
    {
        using var listener=Listen();var port=((IPEndPoint)listener.LocalEndpoint).Port;
        var server=Task.Run(async()=>
        {
            using var client=await listener.AcceptTcpClientAsync();await using var stream=client.GetStream();
            await Auth(stream);await Read(stream);await Read(stream);
            var header=new byte[4];BinaryPrimitives.WriteInt32LittleEndian(header,4097);await stream.WriteAsync(header);
        });
        await Assert.ThrowsAsync<InvalidDataException>(()=>SourceRcon.ExecuteAsync("127.0.0.1",port,Password,"status"));
        await server;
    }

    [Fact]
    public async Task DiscoveryNeverProbesAListenerOwnedByAnotherProcess()
    {
        using var listener=Listen();var port=((IPEndPoint)listener.LocalEndpoint).Port;
        Assert.Null(await OwnedServerPorts.FindRconAsync(int.MaxValue,port,Password,null,CancellationToken.None));
        Assert.False(listener.Pending());
        if(OperatingSystem.IsWindows())Assert.Contains(port,OwnedServerPorts.List(Environment.ProcessId));
        else Assert.Empty(OwnedServerPorts.List(Environment.ProcessId));
    }

    [Fact]
    public async Task ShiftedOwnedPortRequiresAuthenticationAndExpectedMap()
    {
        using var listener=Listen();var port=((IPEndPoint)listener.LocalEndpoint).Port;
        if(!OperatingSystem.IsWindows())
        {
            Assert.Null(await OwnedServerPorts.FindRconAsync(Environment.ProcessId,port-1,Password,"de_dust2",CancellationToken.None));
            return;
        }
        var server=Task.Run(async()=>
        {
            for(var i=0;i<2;i++)
            {
                using var client=await listener.AcceptTcpClientAsync();await using var stream=client.GetStream();
                await Auth(stream);Assert.Equal((2,2,"status"),await Read(stream));var echo=await Read(stream);
                await Write(stream,2,0,"map : de_dust2 at: 0 x\n");await Write(stream,3,0,echo.Body[5..]);
            }
        });
        Assert.Null(await OwnedServerPorts.FindRconAsync(Environment.ProcessId,port-1,Password,"de_inferno",CancellationToken.None));
        var found=await OwnedServerPorts.FindRconAsync(Environment.ProcessId,port-1,Password,"de_dust2",CancellationToken.None);
        Assert.Equal(port,found?.Port);await server;
    }
}
