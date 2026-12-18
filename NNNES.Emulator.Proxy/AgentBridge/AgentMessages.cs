namespace NNNES.Emulator.Proxy.AgentBridge;

public static class AgentMessages
{
    public const byte Hello = 0x01;

    public const byte ProtocolVersion = 0x01;

    public const byte ResetCommand = 0x10;

    public const byte StepCommand = 0x11;
    
    public const byte ShutdownCommand = 0x12;

    public const byte Error = 0x99;

}
