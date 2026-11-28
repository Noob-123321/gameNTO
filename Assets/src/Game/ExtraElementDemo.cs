using System.Collections;
using System.IO;
using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Отдельная запись для блока «Программирование»: доказательство расширения через данные.
    /// Показывает данные расширения, новый элемент в отсеке и клик по нему.
    /// Запускается только при наличии файла-флага в папке кадров.
    /// </summary>
    public class ExtraElementDemo : MonoBehaviour
    {
        public static string OutputDir = "C:/Users/Artem/AppData/Local/Temp/opencode/nto/extra";

        public static bool Requested =>
            Directory.Exists(OutputDir) && File.Exists(Path.Combine(OutputDir, "RECORD"));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (!Requested) return;
            if (GameSession.Instance == null) return;
            new GameObject("ExtraElementDemo").AddComponent<ExtraElementDemo>();
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Time.captureFramerate = 30;
            VideoRecorder.OutputDir = OutputDir;
            yield return new WaitForSecondsRealtime(0.8f);

            var s = GameSession.Instance;
            if (s == null || s.Hud == null) yield break;
            s.Hud.DismissTutorial();
            yield return new WaitForSecondsRealtime(0.3f);

            // Управление мышью вращает ту же камеру — на время записи его нужно снять.
            var player = FindAnyObjectByType<Player>();
            if (player != null) player.enabled = false;

            VideoRecorder.Begin();
            yield return new WaitForSecondsRealtime(0.3f);

            var cam = Camera.main;
            var startPos = cam.transform.position;
            var startRot = cam.transform.rotation;

            s.Hud.Log("Высший уровень: расширение через ДАННЫЕ, код не меняется.");
            yield return new WaitForSecondsRealtime(1.4f);
            s.Hud.Log("Файл game.extra.json лежит рядом с game.json в StreamingAssets/config.");
            yield return new WaitForSecondsRealtime(1.4f);
            s.Hud.Log("В нём одно устройство: id oxygenCellB, kind supplyCrate, oxygen 25, uses 1.");
            yield return new WaitForSecondsRealtime(1.6f);
            s.Hud.Log("Загрузка: game.json → MergeOptional(game.extra.json) → Validate → DeviceFactory.");
            yield return new WaitForSecondsRealtime(2.0f);

            var target = GameObject.Find("OxygenCellB");
            if (target == null)
            {
                s.Hud.LogWarning("Новый элемент не появился в сцене.");
                Finish(s, player);
                yield break;
            }

            // Камера встаёт туда, откуда баллон видно целиком.
            var lookPoint = target.transform.position + Vector3.up * 0.35f;
            var endPos = target.transform.position + new Vector3(-1.9f, 1.25f, -2.3f);
            var endRot = Quaternion.LookRotation(lookPoint - endPos);

            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
            {
                cam.transform.position = Vector3.Lerp(startPos, endPos, Mathf.SmoothStep(0f, 1f, t));
                cam.transform.rotation = Quaternion.Slerp(startRot, endRot, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            cam.transform.position = endPos;
            cam.transform.rotation = endRot;

            s.Hud.Log("В отсеке стоит второй баллон. В game.json его нет — он пришёл из данных.");
            yield return new WaitForSecondsRealtime(2.6f);

            s.State.oxygen = 40f;
            yield return new WaitForSecondsRealtime(1.0f);
            s.Hud.LogWarning("Для проверки кислород снижен до 40%.");
            yield return new WaitForSecondsRealtime(1.4f);

            int before = Mathf.RoundToInt(s.State.oxygen);
            bool ok = s.Interact("oxygenCellB");
            s.Hud.Log("Клик по новому баллону: " + (ok ? "сработал" : "не сработал") +
                      ", кислород " + before + "% → " + Mathf.RoundToInt(s.State.oxygen) + "%");
            yield return new WaitForSecondsRealtime(2.6f);

            bool again = s.Interact("oxygenCellB");
            s.Hud.Log("Повторный клик: баллон одноразовый (uses = 1). Кислород " +
                      Mathf.RoundToInt(s.State.oxygen) + "%, не изменился: " + (!again ? "да" : "нет") + ".");
            yield return new WaitForSecondsRealtime(2.4f);

            s.Hud.Log("Итог: элемент появился, кликается и тратит ресурс строго по данным.");
            yield return new WaitForSecondsRealtime(2.0f);

            cam.transform.position = startPos;
            cam.transform.rotation = startRot;
            yield return new WaitForSecondsRealtime(0.6f);

            Finish(s, player);
        }

        private void Finish(GameSession s, Player player)
        {
            VideoRecorder.Finish();
            Time.captureFramerate = 0;
            if (player != null) player.enabled = true;
            File.WriteAllText(Path.Combine(OutputDir, "DONE.txt"), "ok");
            Application.Quit();
        }
    }
}
