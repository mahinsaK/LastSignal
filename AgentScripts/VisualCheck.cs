using UnityEngine;
public static class VisualCheck
{
    public static string Main(string location = "beach")
    {
        var s = Object.FindAnyObjectByType<LastSignal.GameSession>();
        if (s == null || s.State == null) return "Enter Play mode first.";
        Application.runInBackground = true;
        s.BeginPlay();
        s.Player.Teleport(location == "camp" ? new Vector3(1,.05f,-41) : new Vector3(0,.05f,-60), Quaternion.Euler(0,location == "camp" ? -8 : 0,0));
        return "Preview: " + location + "; survivor=" + (s.Player.GetComponentInChildren<LastSignal.SurvivorVisual>()!=null);
    }
}
