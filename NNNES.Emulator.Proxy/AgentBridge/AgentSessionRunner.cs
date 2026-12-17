using System.Buffers.Binary;
using System.Net.Sockets;

namespace NNNES.Emulator.Proxy.AgentBridge;

public sealed class AgentSessionRunner
{
    Nes[] _instances;

    public AgentSessionRunner(Nes instance) : this([instance])
    {

    }

    public AgentSessionRunner(Nes[] instances)
    {
        _instances = instances;
    }

    public void Run(TcpClient client)
    {
        using var stream = client.GetStream();

        WriteFrame(stream, [AgentMessages.Hello, AgentMessages.ProtocolVersion]);
    }

    private void WriteFrame(Stream stream, byte[] payload)
    {
        Span<byte> header = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, payload.Length);
        stream.Write(header);
        stream.Write(payload);
        stream.Flush();
    }

    private byte[] ReadFrame(Stream stream)
    {
        Span<byte> header = stackalloc byte[4];
        stream.ReadExactly(header);
        var length = BinaryPrimitives.ReadInt32LittleEndian(header);
        
        if(length is < 1 or > 1_000_000)
        {
            throw new InvalidDataException($"Invalid message length {length}.");
        }

        var payload = new byte[length];
        stream.ReadExactly(payload);
        return payload;
    }
}
