public static class Validate
{
    public static string Main()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(LastSignal.EditorTools.CoastalIslandBuilder.ScenePath);
        var problems = LastSignal.EditorTools.SceneValidator.ValidateOpenScene(requireMission: false);
        return problems.Count == 0 ? "VALID (systems only): no problems" : string.Join("\n", problems);
    }
}
