using NNNES.Emulator.Proxy.AgentBridge.Evaluation;
using System.Buffers.Binary;
using System.Net.Sockets;

namespace NNNES.Emulator.Proxy.AgentBridge;

public sealed class AgentSessionRunner : IDisposable
{
    private Nes[] _instances;

    private IEvaluationRules _evaluationRules;

    private List<Thread> _threads = new List<Thread>();

    private bool _isRunning = true;

    private Exception _exception = null;

    public AgentSessionRunner(Nes instance, IEvaluationRules evaluationRules) 
        : this([instance], evaluationRules)
    {

    }

    public AgentSessionRunner(Nes[] instances, IEvaluationRules evaluationRules)
    {
        _instances = instances;
        _evaluationRules = evaluationRules ?? throw new ArgumentNullException(nameof(evaluationRules));
    }

    public void Run(TcpClient client) => Run([client]);

    public void Run(TcpClient[] clients)
    {
        ReserveThreads(clients);

        _threads.ToList().ForEach(t => t.Join());
    }

    private void HandleReset(Nes nes, byte[] request)
    {
        if (request.Length != 1)
            throw new InvalidDataException("The reset command has an invalid length.");

        _evaluationRules.ResetState(nes);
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
            _isRunning = false;
            throw new InvalidDataException($"Invalid message length {length}.");
        }

        var payload = new byte[length];
        stream.ReadExactly(payload);
        return payload;
    }

    private void ReserveThreads(TcpClient[] clients)
    {
        if(clients.Length != _instances.Length)
        {
            throw new InvalidOperationException($"Number of TCP connections ({clients.Length}) must match number of NES instances ({_instances.Length})");
        }

        for(var i = 0; i < _instances.Length; ++i)
        {
            var index = i;

            var thread = new Thread(() =>
            {
                using var stream = clients[index].GetStream();
                WriteFrame(stream, [AgentMessages.Hello, AgentMessages.ProtocolVersion]);

                var nes = _instances[index];

                while (_isRunning)
                {
                    var request = ReadFrame(stream);

                    if (request.Length == 0)
                        throw new InvalidDataException("The Python service sent an empty command.");

                    switch(request[0])
                    {
                        case AgentMessages.ResetCommand:
                            HandleReset(nes, request);
                            break;
                    }
                }
            })
            {
                IsBackground = true
            };
            
            thread.Start();
            _threads.Add(thread);
        }
    }

    private void DisposeThreads()
    {
        _isRunning = false;

        _threads.ToList().ForEach(t => t.Join());
    }

    public void Dispose()
    {
        DisposeThreads();
    }
}
