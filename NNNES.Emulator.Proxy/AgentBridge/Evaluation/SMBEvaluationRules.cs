namespace NNNES.Emulator.Proxy.AgentBridge.Evaluation;

public class SMBEvaluationRules : IEvaluationRules
{
    public void ResetState(Nes instance)
    {
        instance.Reset();
        instance.SetControllerState(0, 0);
        AdvanceFrames(instance, 120);

        instance.SetControllerState(0, 0x08);
        instance.NextFrame();
        instance.SetControllerState(0, 0);
        AdvanceFrames(instance, 60);
    }

    private void AdvanceFrames(Nes nes, int count)
    {
        for (var i = 0; i < count; i++)
            nes.NextFrame();
    }
}
