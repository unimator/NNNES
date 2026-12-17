using System.Buffers.Binary;
using System.Net.Sockets;
using NNNES.Emulator.Proxy;

namespace NNNES.Emulator.Proxy.AgentBridge;

public sealed class AgentSessionRunner_old
{
    public const int DefaultPort = 8765;
    public const int CompactFrameCellCount = 32 * 30;

    private const byte Hello = 0x01;
    private const byte ResetCommand = 0x10;
    private const byte StepCommand = 0x11;
    private const byte ShutdownCommand = 0x12;
    private const byte Observation = 0x81;
    private const byte Error = 0xFF;
    private const byte ProtocolVersion = 3;

    private readonly Nes _instance;
    private static readonly object _streamSync = new();
    private readonly Action? _frameUpdated;

    public AgentSessionRunner_old(Nes instance, Action? frameUpdated = null)
    {
        _instance = instance;
        _frameUpdated = frameUpdated;
    }

    public void Run(TcpClient client)
    {
        using var stream = client.GetStream();
        WriteFrame(stream, new byte[]
        {
            Hello,
            ProtocolVersion,
            (byte)(_frameUpdated == null ? 0 : 1)
        });

        var tasks = new List<Task>();
        while (true)
        {
            var request = ReadFrame(stream);
            if (request.Length == 0)
                throw new InvalidDataException("The Python service sent an empty command.");

            switch (request[0])
            {
                case ResetCommand:
                    tasks.Add(Task.Run(() => HandleReset(stream, request)));
                    break;
                case StepCommand:
                    tasks.Add(Task.Run(() => HandleStep(stream, request)));
                    break;
                case ShutdownCommand:
                    if (request.Length != 1)
                        throw new InvalidDataException("The shutdown command has an invalid length.");
                    Task.WaitAll(tasks.ToArray());
                    return;
                case Error:
                    throw new InvalidDataException(System.Text.Encoding.UTF8.GetString(request.AsSpan(1)));
                default:
                    WriteError(stream, $"Unknown command type 0x{request[0]:X2}.");
                    throw new InvalidDataException($"Unknown command type 0x{request[0]:X2}.");
            }
        }
    }

    private void HandleReset(Stream stream, byte[] request)
    {
        if (request.Length != 9) throw new InvalidDataException("The reset command has an invalid length.");
        var slot = BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(1, 4));
        var requestId = BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(5, 4));

        ushort[] cells;
        GameState state;
        ResetGameToWorldOneOne();

        _frameUpdated?.Invoke();
        //WriteObservation(stream, requestId, cells, state, isTerminal: false, levelCleared: false, died: false, deathCount: _episodeDeaths[slot]);
    }

    private void HandleStep(Stream stream, byte[] request)
    {
        if (request.Length != 12)
            throw new InvalidDataException("The step command must contain a button mask and frame count.");

        var slot = BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(1, 4));
        var requestId = BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(8, 4));
        //var (nes, sync) = GetSlot(slot);
        var buttonMask = request[5];
        var frameCount = BinaryPrimitives.ReadUInt16LittleEndian(request.AsSpan(6, 2));
        if ((buttonMask & 0x0C) != 0)
            throw new InvalidDataException("The policy may only select A, B, Up, Down, Left, and Right.");
        if (frameCount is < 1 or > 120)
            throw new InvalidDataException("The action frame count must be between 1 and 120.");

        ushort[] cells;
        GameState state;
        bool died;
        bool levelCleared;
        //lock (sync)
        {
            _instance.SetControllerState(0, buttonMask);
            AdvanceFrames(_instance, frameCount);
            state = ReadGameState(_instance);

            levelCleared = state.World != 0 || state.Level != 0;
            died = !levelCleared && IsDeathRegistered(state);
            if (died)
            {
                //if (_episodeDeaths[slot] < ushort.MaxValue)
                //    _episodeDeaths[slot]++;
                //(cells, state) = ResetGameToWorldOneOne(nes);
            }
            else
            {
                cells = _instance.CopyCompactFrameCells();
            }
        }

        var isTerminal = levelCleared;
        _frameUpdated?.Invoke();
        //WriteObservation(stream, requestId, cells, state, isTerminal, levelCleared, died, _episodeDeaths[slot]);
    }

    private (ushort[] Cells, GameState State) ResetGameToWorldOneOne()
    {
        _instance.Reset();
        _instance.SetControllerState(0, 0);
        AdvanceFrames(_instance, 120);

        // Start the one-player game, then release Start before returning the first observation.
        _instance.SetControllerState(0, 0x08);
        _instance.NextFrame();
        _instance.SetControllerState(0, 0);
        AdvanceFrames(_instance, 60);

        return (_instance.CopyCompactFrameCells(), ReadGameState(_instance));
    }

    private static bool IsDeathRegistered(GameState state) =>
        state.OperMode == 3 || state.Timer <= 350;

    private static void AdvanceFrames(Nes nes, int count)
    {
        for (var i = 0; i < count; i++)
            nes.NextFrame();
    }

    private static GameState ReadGameState(Nes nes) => new(
        (byte)nes.ReadByte(0x075F), (byte)nes.ReadByte(0x075C), (byte)nes.ReadByte(0x006D),
        (byte)nes.ReadByte(0x0086), (byte)nes.ReadByte(0x075A), (byte)nes.ReadByte(0x0770), ReadGameTimer(nes));

    private static int ReadGameTimer(Nes nes)
    {
        // SMB stores the displayed timer as three digit values, not as one integer.
        var hundreds = (byte)nes.ReadByte(0x07F8);
        var tens = (byte)nes.ReadByte(0x07F9);
        var ones = (byte)nes.ReadByte(0x07FA);
        return hundreds * 100 + tens * 10 + ones;
    }

    private static void WriteObservation(
        Stream stream,
        uint requestId,
        ushort[] cells,
        GameState state,
        bool isTerminal,
        bool levelCleared,
        bool died,
        ushort deathCount)
    {
        var payload = new byte[5 + CompactFrameCellCount * sizeof(ushort) + 11];
        payload[0] = Observation;
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(1, 4), requestId);
        var offset = 5;
        foreach (var cell in cells)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(offset, 2), cell);
            offset += sizeof(ushort);
        }

        payload[offset++] = state.World;
        payload[offset++] = state.Level;
        payload[offset++] = state.PlayerPage;
        payload[offset++] = state.PlayerX;
        payload[offset++] = state.Lives;
        payload[offset++] = state.OperMode;
        payload[offset++] = isTerminal ? (byte)1 : (byte)0;
        payload[offset++] = levelCleared ? (byte)1 : (byte)0;
        payload[offset++] = died ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(offset, 2), deathCount);
    }

    private static void WriteError(Stream stream, string message) =>
        WriteFrame(stream, new[] { Error }.Concat(System.Text.Encoding.UTF8.GetBytes(message)).ToArray());

    private static void WriteFrame(Stream stream, byte[] payload)
    {
        Span<byte> header = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, payload.Length);
        stream.Write(header);
        stream.Write(payload);
        stream.Flush();
    }

    private static byte[] ReadFrame(Stream stream)
    {
        Span<byte> header = stackalloc byte[4];
        stream.ReadExactly(header);
        var length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length is < 1 or > 1_000_000)
            throw new InvalidDataException($"Invalid message length {length}.");

        var payload = new byte[length];
        stream.ReadExactly(payload);
        return payload;
    }

    private readonly record struct GameState(byte World, byte Level, byte PlayerPage, byte PlayerX, byte Lives, byte OperMode, int Timer);
}
