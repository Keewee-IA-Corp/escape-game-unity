using System.Linq;
using System.Threading.Tasks;
using KiriNoShima.Core;
using KiriNoShima.Narrative;
using KiriNoShima.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mises en situation de la phase 8 (Play mode), pour les captures et les sondes :
/// clic sur un bouton par son libellé, carnet, pause, langue, indice…
/// </summary>
public static class Phase8States
{
    /// <summary>Clique le bouton actif dont le libellé (traduit) est donné.</summary>
    public static string Click(string label)
    {
        var b = Object.FindObjectsByType<Button>().FirstOrDefault(x => x.isActiveAndEnabled && x.interactable
            && x.GetComponentInChildren<TextMeshProUGUI>()?.text == label);
        if (b == null)
        {
            var all = string.Join(" | ", Object.FindObjectsByType<Button>().Where(x => x.isActiveAndEnabled).Select(x => x.GetComponentInChildren<TextMeshProUGUI>()?.text));
            return $"bouton « {label} » introuvable ; visibles : {all}";
        }
        b.onClick.Invoke();
        return "clic : " + label;
    }

    static async Task Seconds(float s)
    {
        float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < s) await Task.Delay(50);
    }

    /// <summary>Clique un bouton puis attend.</summary>
    public static async Task<string> ClickWait(string label, float seconds)
    {
        string r = Click(label);
        await Seconds(seconds);
        return r + $" (+{seconds} s) ; scène={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} menu={GameSession.InMenu} mode={GameSession.Mode}";
    }

    public static async Task<string> Wait(float seconds) { await Seconds(seconds); return "frame " + Time.frameCount; }

    public static string Notebook(bool open)
    {
        var n = KiriNoShima.UI.Notebook.Instance;
        if (n == null) return "pas de carnet";
        if (open) n.Open(); else n.Close();
        return "carnet " + (n.IsOpen ? "ouvert" : "fermé") + $" ; indices : {string.Join(", ", GameManager.Instance.State.clues)}";
    }

    public static string Pause(bool on) { GamePause.Set(on); return "pause=" + GamePause.IsPaused; }

    public static string Language(string lang)
    {
        Loc.SetLanguage(lang == "en" ? Loc.Language.English : Loc.Language.French);
        return "langue=" + Loc.Current;
    }

    public static string Hint()
    {
        var h = Object.FindAnyObjectByType<HintSystem>();
        h.Give(requested: true);
        var st = GameManager.Instance.State;
        return $"indice demandé ; niveaux=[{string.Join(",", st.hintLevels)}] ; utilisés={st.hintsUsed}";
    }

    public static string AddClues()
    {
        foreach (var k in new[] { "clue.plate", "clue.reflection", "clue.poem", "clue.print" }) Clues.Add(k);
        return "indices : " + string.Join(", ", GameManager.Instance.State.clues);
    }

    public static string Solve(int element)
    {
        GameManager.Instance.SolveRune((Element)element);
        return $"rune {(Element)element} ; runes={GameManager.Instance.State.SolvedCount}";
    }

    public static string SetTime(float seconds) { GameManager.Instance.State.playTime = seconds; return "temps=" + seconds; }

    public static string Ending()
    {
        var st = GameManager.Instance.State; st.playTime = 2537f; st.hintsUsed = 2;
        GameResult.Record(st);
        UnityEngine.SceneManagement.SceneManager.LoadScene("Ending");
        return "scène Ending";
    }

    public static string Dismiss() { MainMenu.DismissForTests(); return "menu fermé ; menu=" + GameSession.InMenu; }

    public static string State()
    {
        var gm = GameManager.Instance; var st = gm.State;
        var p = Object.FindAnyObjectByType<KiriNoShima.Player.FirstPersonController>();
        return $"scène={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} restauré={gm.Restored} runes={st.SolvedCount} porte={st.doorOpened} " +
               $"coffret={st.altarOpened} défi={st.challenge} temps={st.playTime:F0}s brouillard={st.fogMargin:F1} sauvegarde={SaveSystem.HasSave} " +
               $"joueur={p.transform.position} bloqué={p.IsBlocked} menu={GameSession.InMenu} pause={GamePause.IsPaused} modal={UIState.ModalOpen}";
    }
}
