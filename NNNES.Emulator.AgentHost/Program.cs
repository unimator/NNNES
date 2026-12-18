using System.Net.Sockets;
using NNNES.Emulator.Proxy;
using NNNES.Emulator.Proxy.AgentBridge;
using NNNES.Emulator.Proxy.AgentBridge.Evaluation;

if (args.Length == 0 || args.Any(arg => arg is "--help" or "-h"))
{
    Console.WriteLine("Usage: NNNES.Emulator.AgentHost <rom.nes> [--ports 8765 8766 ...]");
    return args.Length == 0 ? 2 : 0;
}

try
{
    var romPath = Path.GetFullPath(args[0]);
    var ports = ReadPorts(args);
    var romBytes = File.ReadAllBytes(romPath);

    using var cartridge = new NesCartridge(romBytes);
    var nes = new Nes();
    nes.SetCartridge(cartridge);

    var tcpClients = new List<TcpClient>();

    foreach(var port in ports)
    {
        Console.WriteLine($"Connecting to Python service at localhost:{port}...");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var client = new TcpClient();
        await client.ConnectAsync("127.0.0.1", port, timeout.Token);

        tcpClients.Add(client);
    }

    try
    {
        var marioEvaluationRules = new SMBEvaluationRules();
        var session = new AgentSessionRunner(nes, marioEvaluationRules);
        session.Run(tcpClients.ToArray());
        Console.WriteLine("Python service closed the session.");
        return 0;
    }
    finally
    {
        nes.Dispose();

        foreach(var client in tcpClients)
        {
            client.Dispose();
        }
    }
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}

static int[] ReadPorts(string[] arguments)
{
    if(arguments.Length < 1 || !arguments.Any(arg => arg.Equals("--ports")))
    {
        var configuredPort = Environment.GetEnvironmentVariable("NNNES_AGENT_PORT");
        var defaultPort = int.TryParse(configuredPort, out var environmentPort) && environmentPort is > 0 and <= 65535
            ? environmentPort
            : AgentSessionRunner_old.DefaultPort;

        return [defaultPort];
    }

    var result = new List<int>();

    var portsArgIndex = arguments.IndexOf("--ports");

    for (var i = portsArgIndex + 1; i < arguments.Length; i++)
    {
        if (int.TryParse(arguments[i], out var port) && port is > 0 and <= 65535)
            result.Add(port);
    }

    return result.ToArray();
}
