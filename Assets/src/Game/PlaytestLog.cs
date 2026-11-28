using System;
using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Диагностика для плейтеста сборки: если exe запущен с аргументом -playtest,
    /// раз в секунду пишет состояние цикла в Player.log. Без аргумента ничего не делает.
    /// </summary>
    public class PlaytestLog : MonoBehaviour
    {
        private float next;
        private string lastObjective = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!Requested) return;
            if (FindAnyObjectByType<PlaytestLog>() != null) return;
            new GameObject("PlaytestLog").AddComponent<PlaytestLog>();
        }

        private static bool Requested
        {
            get
            {
                var args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length; i++)
                    if (string.Equals(args[i], "-playtest", StringComparison.OrdinalIgnoreCase))
                        return true;
                return false;
            }
        }

        private void Update()
        {
            var s = GameSession.Instance;
            if (s == null || s.State == null) return;
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1f;

            var st = s.State;
            string line = "[PLAYTEST] t=" + st.elapsed.ToString("0.0") +
                          " oxy=" + st.oxygen.ToString("0.0") +
                          " pres=" + st.pressure.ToString("0.0") +
                          " valve=" + (st.valveOpen ? 1 : 0) +
                          " comp=" + (st.compressorOn ? 1 : 0) +
                          " reactor=" + (st.reactorOn ? 1 : 0) +
                          " docs=" + s.DigitsCollected + "/" + s.DocumentsTotal +
                          " safe=" + (s.SafeOpened ? 1 : 0) +
                          " breach=" + (st.breachOpen ? "open" : st.breachPatched ? "patched" : "none") +
                          " exit=" + (s.ExitOpened ? 1 : 0) +
                          " scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            Debug.Log(line);
        }
    }
}
