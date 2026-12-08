// Invokes the explicit Last Signal setup tool. Arg: true to rebuild the scene (backs up first).
public static class RunSetup
{
    public static string Main(bool rebuild) => LastSignal.EditorTools.LastSignalSetup.BuildFoundation(rebuild);
}
