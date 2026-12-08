public static class Validate
{
    public static string Main()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(LastSignal.EditorTools.LastSignalSetup.ScenePath);
        var problems = LastSignal.EditorTools.SceneValidator.ValidateOpenScene();
        return problems.Count == 0 ? "VALID: no problems" : string.Join("\n", problems);
    }
}
