using UnityEngine;
// Read-only runtime probe for verification: screen size, mode, objectives, prompt, player state.
public static class Probe
{
    public static string Main()
    {
        var s = Object.FindAnyObjectByType<LastSignal.GameSession>();
        if (s == null) return "no session (not in play mode?)";
        var p = s.Player.transform;
        return $"screen={Screen.width}x{Screen.height} mode={s.Mode} ts={Time.timeScale} cursor={Cursor.lockState} ctx={s.Input.Current}\n" +
               $"pos={p.position} yaw={p.eulerAngles.y:0} health={s.State.Survival.Health:0} stamina={s.State.Survival.Stamina:0}\n" +
               $"prompt='{s.UI.Hud.PromptText}' toast='{s.UI.Hud.LastToast}'\nobjectives='{s.UI.Hud.ObjectivesText.Replace("\n"," | ")}'\n" +
               $"facts=[{string.Join(",", s.State.Progression.FactsInOrder)}] items=[{string.Join(",", s.State.Inventory.ItemIdsInPickupOrder)}] agentState={(s.PatrolAgents.Count>0 && s.PatrolAgents[0] && s.PatrolAgents[0].isActiveAndEnabled ? s.PatrolAgents[0].State.ToString() : "off")}";
    }
}
