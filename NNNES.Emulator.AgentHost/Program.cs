using System.Net.Sockets;
using NNNES.Emulator.Proxy;
using NNNES.Emulator.Proxy.AgentBridge;

if (args.Length == 0 || args.Any(arg => arg is "--help" or "-h"))
{
    Console.WriteLine("Usage: NNNES.Emulator.AgentHost <rom.nes> [--port 8765]");
    return args.Length == 0 ? 2 : 0;
}

try
{
    var romPath = Path.GetFullPath(args[0]);
    var port = ReadPort(args);
    var romBytes = File.ReadAllBytes(romPath);

    using var cartridge = new NesCartridge(romBytes);
    var nes = new Nes();
    nes.SetCartridge(cartridge);

    Console.WriteLine($"Connecting to Python service at localhost:{port}...");
    using var client = new TcpClient();
    client.Connect("127.0.0.1", port);

    try
    {
        var session = new AgentSessionRunner(nes);
        session.Run(client);
        Console.WriteLine("Python service closed the session.");
        return 0;
    }
    finally
    {
        nes.Dispose();
    }
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}

static int ReadPort(string[] arguments)
{
    for (var i = 1; i < arguments.Length; i++)
    {
        if (arguments[i] == "--port" && i + 1 < arguments.Length && int.TryParse(arguments[i + 1], out var port) && port is > 0 and <= 65535)
            return port;
    }

    var configuredPort = Environment.GetEnvironmentVariable("NNNES_AGENT_PORT");
    return int.TryParse(configuredPort, out var environmentPort) && environmentPort is > 0 and <= 65535
        ? environmentPort
        : AgentSessionRunner_old.DefaultPort;
}
