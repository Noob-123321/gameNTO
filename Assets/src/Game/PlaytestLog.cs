using System;
using System.Collections;
using System.Text;
using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Диагностика для плейтеста сборки. Включается только аргументами командной строки:
    ///   -playtest       пишет состояние цикла в Player.log раз в секунду;
    ///   -auto           дополнительно проходит цикл отсека до финала и перезапуска.
    /// Автопилот дергает те же точки входа, что и клик игрока: GameSession.Interact по id
    /// и DocumentCollector.Collect для бумаг. Без аргументов класс не создаётся.
    /// </summary>
    public class PlaytestLog : MonoBehaviour
    {
        private float next;
        private readonly StringBuilder sb = new StringBuilder(512);
        private static bool auto;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ReadArgs()
        {
            auto = false;
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], "-auto", StringComparison.OrdinalIgnoreCase))
                    auto = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!Requested) return;
            if (FindAnyObjectByType<PlaytestLog>() != null) return;
            var go = new GameObject("PlaytestLog");
            DontDestroyOnLoad(go);
            go.AddComponent<PlaytestLog>();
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

        private void Start()
        {
            if (auto) StartCoroutine(AutoRun());
        }

        private void Update()
        {
            var s = GameSession.Instance;
            if (s == null || s.State == null) return;
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1f;

            var st = s.State;
            Debug.Log("[PLAYTEST] t=" + st.elapsed.ToString("0.0") +
                      " oxy=" + st.oxygen.ToString("0.0") +
                      " pres=" + st.pressure.ToString("0.0") +
                      " valve=" + (st.valveOpen ? 1 : 0) +
                      " comp=" + (st.compressorOn ? 1 : 0) +
                      " reactor=" + (st.reactorOn ? 1 : 0) +
                      " docs=" + s.DigitsCollected + "/" + s.DocumentsTotal +
                      " safe=" + (s.SafeOpened ? 1 : 0) +
                      " breach=" + (st.breachOpen ? "open" : st.breachPatched ? "patched" : "none") +
                      " exit=" + (s.ExitOpened ? 1 : 0) +
                      " scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);

            var cam = Camera.main;
            if (cam == null) return;

            sb.Length = 0;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            sb.Append("[AIM] mouse=").Append(mouse != null ? mouse.position.ReadValue().ToString("F0") : "none")
              .Append(" focus=").Append(Application.isFocused ? 1 : 0)
              .Append(" fps=").Append(Mathf.RoundToInt(1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime)))
              .Append(" cam=").Append(cam.transform.position.ToString("F2"))
              .Append(" yaw=").Append(cam.transform.eulerAngles.y.ToString("F0"))
              .Append(" screen=").Append(Screen.width).Append("x").Append(Screen.height);
            Debug.Log(sb.ToString());

            string[] ids = { "airValve", "compressor", "reactorSwitch", "documentSafe", "exitDoor", "supplyCrate", "breachPatch" };
            string[] names = { "Console_AirValve", "Console_Compressor", "Console_Reactor", "Save", "door", "SupplyCrate", "BreachPatch" };
            for (int i = 0; i < ids.Length; i++) LogAim(cam, ids[i], names[i]);
            LogAim(cam, "list1", "list1");
            LogAim(cam, "list2", "list2");
            LogAim(cam, "list3", "list3");
        }

        private static void LogAim(Camera cam, string id, string objectName)
        {
            var go = GameObject.Find(objectName);
            if (go == null) return;
            var v = cam.WorldToScreenPoint(go.transform.position);
            bool visible = v.z > 0f && v.x > 0f && v.y > 0f && v.x < Screen.width && v.y < Screen.height;
            Debug.Log("[AIM] " + id + " x=" + Mathf.RoundToInt(v.x) + " y=" + Mathf.RoundToInt(v.y) +
                      " visible=" + (visible ? 1 : 0));
        }

        // ---------------- автопроход цикла ----------------

        private IEnumerator AutoRun()
        {
            yield return WaitSession();
            var s = GameSession.Instance;
            Debug.Log("[AUTO] start");
            if (s.Hud != null) s.Hud.DismissTutorial();
            yield return new WaitForSeconds(0.5f);

            Collect("list1");
            yield return new WaitForSeconds(0.6f);
            Collect("list2");
            yield return new WaitForSeconds(0.6f);
            Collect("list3");
            yield return new WaitForSeconds(0.8f);
            Debug.Log("[AUTO] docs=" + s.DigitsCollected + "/" + s.DocumentsTotal);

            // Вентиль, чтобы не потерять кислород на старте.
            s.Interact("airValve");
            yield return new WaitForSeconds(2f);

            // Компрессор до давления под запуск реактора.
            s.Interact("compressor");
            yield return new WaitForSeconds(2f);
            while (s.State.pressure < 58f && s.State.oxygen > 5f) yield return new WaitForSeconds(0.2f);
            s.Interact("compressor");
            Debug.Log("[AUTO] pressure=" + s.State.pressure.ToString("0.0") + " oxy=" + s.State.oxygen.ToString("0.0"));

            s.Interact("reactorSwitch");
            yield return new WaitForSeconds(1f);
            Debug.Log("[AUTO] reactor=" + (s.State.reactorOn ? 1 : 0));

            s.Interact("documentSafe");
            yield return new WaitForSeconds(1f);
            s.SubmitCode(s.Code, s.GetDevice("documentSafe"));
            yield return new WaitForSeconds(1.5f);
            Debug.Log("[AUTO] safe=" + (s.SafeOpened ? 1 : 0));

            // Пробоина: ждём её открытия и гасим. Пока она открыта — компрессор держит давление.
            float guard = 0f;
            while (!s.State.breachOpen && s.State.elapsed < 200f && guard < 200f)
            {
                guard += 0.5f;
                yield return new WaitForSeconds(0.5f);
            }
            if (s.State.breachOpen)
            {
                Debug.Log("[AUTO] breach opened at t=" + s.State.elapsed.ToString("0.0"));
                if (s.State.valveOpen) s.Interact("airValve");
                if (!s.State.compressorOn) s.Interact("compressor");
                yield return new WaitForSeconds(0.6f);
                s.Interact("breachPatch");
                yield return new WaitForSeconds(0.6f);
                Debug.Log("[AUTO] breach patched=" + (s.State.breachPatched ? 1 : 0));
            }

            // Держим цикл живым до финала, затем открываем шлюз.
            guard = 0f;
            while (s.IsRunning && guard < 300f && !s.ExitOpened)
            {
                guard += 0.5f;
                float oxy = s.State.oxygen;
                float pres = s.State.pressure;

                // Приоритет: давление. При низком давлении вентиль закрыт, компрессор работает.
                if (pres < 48f)
                {
                    if (s.State.valveOpen) s.Interact("airValve");
                    if (!s.State.compressorOn && oxy > 12f) s.Interact("compressor");
                }
                else if (oxy < 40f)
                {
                    if (!s.State.valveOpen) s.Interact("airValve");
                    if (s.State.compressorOn && pres > 60f) s.Interact("compressor");
                }
                else
                {
                    if (s.State.valveOpen && pres < 62f) s.Interact("airValve");
                    if (!s.State.compressorOn && pres < 70f && oxy > 55f) s.Interact("compressor");
                    if (s.State.compressorOn && pres > 88f) s.Interact("compressor");
                }

                if (!s.State.reactorOn && pres >= 60f) s.Interact("reactorSwitch");

                // Когда всё готово — шлюз.
                if (s.SafeOpened && s.State.reactorOn && !s.State.breachOpen)
                {
                    s.TryExit();
                    guard = 999f;
                }
                yield return new WaitForSeconds(0.5f);
            }

            Debug.Log("[AUTO] end running=" + (s.IsRunning ? 1 : 0) +
                      " exit=" + (s.ExitOpened ? 1 : 0) +
                      " oxy=" + s.State.oxygen.ToString("0.0") +
                      " pres=" + s.State.pressure.ToString("0.0") +
                      " t=" + s.State.elapsed.ToString("0.0"));
            yield return new WaitForSeconds(3f);

            // Рестарт: проверяем, что цикл поднимается заново.
            s.Restart();
            yield return new WaitForSeconds(3f);
            var s2 = GameSession.Instance;
            Debug.Log("[AUTO] restart ok=" + (s2 != null && s2.IsRunning ? 1 : 0) +
                      " oxy=" + (s2 != null ? s2.State.oxygen.ToString("0.0") : "-") +
                      " pres=" + (s2 != null ? s2.State.pressure.ToString("0.0") : "-") +
                      " docs=" + (s2 != null ? s2.DigitsCollected : -1));
            yield return new WaitForSeconds(2f);
            Debug.Log("[AUTO] done");
        }

        private IEnumerator WaitSession()
        {
            float guard = 0f;
            while (GameSession.Instance == null && guard < 20f)
            {
                guard += 0.25f;
                yield return new WaitForSeconds(0.25f);
            }
        }

        private static void Collect(string objectName)
        {
            var go = GameObject.Find(objectName);
            if (go == null) return;
            var c = go.GetComponent<DocumentCollector>();
            if (c != null) c.Collect();
            var v = go.GetComponent<InspectableVaporize>();
            if (v != null) Destroy(v);
            go.SetActive(false);
        }
    }
}
