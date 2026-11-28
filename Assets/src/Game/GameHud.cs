using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Glubina
{
    /// <summary>
    /// HUD и маршрутизация мыши.
    /// Вся иерархия интерфейса лежит в сцене (Glubina_Station) объектом HUD_Canvas и его детьми.
    /// Скрипт ничего не создаёт: он находит готовые объекты и управляет ими
    /// (показ, текст, прозрачность). Если объект не найден — пишет ошибку в консоль.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        private const string RootName = "HUD_Canvas";

        private GameSession session;
        private Canvas canvas;

        private Text objectiveLabel;
        private CanvasGroup objectiveGroup;
        private Coroutine objectiveFade;
        private string shownObjective;

        private Text hoverLabel;
        private bool hoverHiddenByClick;

        private Transform logRoot;
        private Text[] logSlots;
        private readonly List<Text> visibleLines = new List<Text>();

        private Transform assistantRoot;
        private Text assistantLabel;

        private Transform tutorialPanel;
        private Transform keypadPanel;
        private Transform keypadShade;
        private Transform endingPanel;
        private Text keypadDisplay;
        private Image[] codeSlotLines;
        private int codeLength = 3;
        private string keypadBuffer = "";
        private float shakeTimer;
        private RectTransform keypadRect;
        private float clickCooldown;

        private Text demoCaption;
        private Image flashImage;
        private Coroutine flashRoutine;

        private PhysicalIndicators indicators;

        private static readonly Color Accent = new Color(0.66f, 0.85f, 0.45f);
        private static readonly Color Warn = new Color(0.95f, 0.72f, 0.25f);
        private static readonly Color Bad = new Color(0.9f, 0.3f, 0.28f);
        private static readonly Color Dim = new Color(0.78f, 0.81f, 0.83f);

        // ---------- Поиск готовой иерархии ----------

        private T FindComp<T>(string path) where T : Component
        {
            if (canvas == null) return null;
            var t = canvas.transform.Find(path);
            if (t == null)
            {
                Debug.LogError("[HUD] В сцене нет объекта " + RootName + "/" + path + ". Добавьте его в сцену Glubina_Station.");
                return null;
            }
            var c = t.GetComponent<T>();
            if (c == null)
                Debug.LogError("[HUD] На объекте " + RootName + "/" + path + " нет компонента " + typeof(T).Name + ".");
            return c;
        }

        private Transform FindTr(string path)
        {
            if (canvas == null) return null;
            var t = canvas.transform.Find(path);
            if (t == null)
                Debug.LogError("[HUD] В сцене нет объекта " + RootName + "/" + path + ". Добавьте его в сцену Glubina_Station.");
            return t;
        }

        public void Build(GameSession s)
        {
            session = s;

            var root = GameObject.Find(RootName);
            if (root == null)
            {
                Debug.LogError("[HUD] В сцене нет Canvas с именем " + RootName + ". Интерфейс не будет работать.");
                return;
            }

            canvas = root.GetComponent<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[HUD] На объекте " + RootName + " нет компонента Canvas.");
                return;
            }

            EnsureEventSystem();

            // Строка задачи.
            objectiveGroup = FindComp<CanvasGroup>("Objective");
            objectiveLabel = FindComp<Text>("Objective/ObjectiveLabel");

            // Строка наведения на приборе.
            hoverLabel = FindComp<Text>("HoverLabel");
            if (hoverLabel != null) hoverLabel.gameObject.SetActive(false);

            // Лог событий: семь готовых строк, скрипт только заполняет их по кругу.
            logRoot = FindTr("Log");
            logSlots = new Text[7];
            for (int i = 0; i < logSlots.Length; i++)
            {
                logSlots[i] = FindComp<Text>("Log/LogLine" + i);
                if (logSlots[i] != null) logSlots[i].gameObject.SetActive(false);
            }

            // Панель бортового помощника.
            assistantRoot = FindTr("Assistant");
            assistantLabel = FindComp<Text>("Assistant/Text");

            var hintBtn = FindComp<Button>("Assistant/HintButton");
            if (hintBtn != null)
                hintBtn.onClick.AddListener(() =>
                {
                    if (LoopAssistant.Instance != null) LoopAssistant.Instance.RequestHint();
                });

            // Обучение, замок и финал лежат в сцене выключенными.
            tutorialPanel = FindTr("Tutorial");
            if (tutorialPanel != null) tutorialPanel.gameObject.SetActive(false);

            keypadShade = FindTr("KeypadShade");
            if (keypadShade != null) keypadShade.gameObject.SetActive(false);

            keypadPanel = FindTr("Keypad");
            keypadRect = keypadPanel as RectTransform;
            if (keypadPanel != null)
            {
                keypadPanel.gameObject.SetActive(false);
                keypadDisplay = FindComp<Text>("Keypad/Display");

                codeSlotLines = new Image[3];
                for (int i = 0; i < codeSlotLines.Length; i++)
                    codeSlotLines[i] = FindComp<Image>("Keypad/Slot_" + i);

                string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "OK" };
                foreach (string k in keys)
                {
                    var btn = FindComp<Button>("Keypad/Key_" + k);
                    if (btn == null) continue;
                    string captured = k;
                    btn.onClick.AddListener(() => OnKey(captured));
                }

                var close = FindComp<Button>("Keypad/CloseButton");
                if (close != null) close.onClick.AddListener(CloseKeypad);
            }

            endingPanel = FindTr("Ending");
            if (endingPanel != null)
            {
                endingPanel.gameObject.SetActive(false);
                var again = FindComp<Button>("Ending/Box/RestartButton");
                if (again != null) again.onClick.AddListener(() => { if (session != null) session.Restart(); });
            }

            demoCaption = FindComp<Text>("DemoCaption");
            if (demoCaption != null) demoCaption.gameObject.SetActive(false);

            flashImage = FindComp<Image>("Flash");
            if (flashImage != null) flashImage.gameObject.SetActive(false);

            indicators = gameObject.GetComponent<PhysicalIndicators>();
            if (indicators == null) indicators = gameObject.AddComponent<PhysicalIndicators>();
            indicators.Setup(s);
        }

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            // EventSystem — служебный объект сцены, не визуальный элемент.
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            go.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
        }

        public void SetAssistantText(string text)
        {
            if (assistantLabel != null) assistantLabel.text = text;
        }

        public void Tick(ShipState s, GameSession sess)
        {
            // Клики первыми: закрытие подсказок не должно зависеть от обновления приборов и наведения.
            HandleClicks(sess);
            HandleKeypadKeys();

            UpdateObjective(sess, s);
            UpdateHover();
            if (indicators != null) indicators.Tick(sess, s);

            if (tutorialPanel != null && tutorialPanel.gameObject.activeSelf && sess.DigitsCollected > 0)
                HideTutorial();

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                if (keypadRect != null)
                    keypadRect.anchoredPosition = new Vector2(Mathf.Sin(Time.time * 70f) * 9f, 0f);
                if (shakeTimer <= 0f && keypadRect != null) keypadRect.anchoredPosition = Vector2.zero;
            }
            if (clickCooldown > 0f) clickCooldown -= Time.deltaTime;
        }

        private string CurrentObjective(GameSession sess, ShipState s)
        {
            if (s.breachOpen) return "Закрыть пробоину.";
            if (sess.ExitOpened) return "Вы выбрались.";
            if (sess.SafeOpened) return s.reactorOn ? "Открыть шлюз." : "Запустить реактор.";
            if (sess.DigitsCollected < sess.DocumentsTotal)
                return "Найти документы: " + sess.DigitsCollected + " из " + sess.DocumentsTotal + ".";
            return "Ввести код в сейф.";
        }

        private void UpdateObjective(GameSession sess, ShipState s)
        {
            if (objectiveLabel == null || objectiveGroup == null) return;
            string next = CurrentObjective(sess, s);
            if (next == shownObjective) return;
            shownObjective = next;
            if (objectiveFade != null) StopCoroutine(objectiveFade);
            objectiveFade = StartCoroutine(FadeObjective(next));
        }

        private IEnumerator FadeObjective(string text)
        {
            objectiveGroup.alpha = 0f;
            objectiveLabel.text = text;
            float elapsed = 0f;
            while (elapsed < 0.22f)
            {
                elapsed += Time.unscaledDeltaTime;
                objectiveGroup.alpha = Mathf.SmoothStep(0f, 1f, elapsed / 0.22f);
                yield return null;
            }
            objectiveGroup.alpha = 1f;
            objectiveFade = null;
        }

        private void UpdateHover()
        {
            if (hoverLabel == null) return;

            var pointer = UnityEngine.InputSystem.Mouse.current;
            // После клика подсказка не должна висеть на приборе: она вернётся, только когда мышь сдвинут.
            if (hoverHiddenByClick)
            {
                if (pointer != null && pointer.delta.ReadValue().sqrMagnitude > 4f) hoverHiddenByClick = false;
                else
                {
                    hoverLabel.gameObject.SetActive(false);
                    return;
                }
            }

            if (keypadPanel != null && keypadPanel.gameObject.activeSelf)
            {
                hoverLabel.gameObject.SetActive(false);
                return;
            }
            if (endingPanel != null && endingPanel.gameObject.activeSelf)
            {
                hoverLabel.gameObject.SetActive(false);
                return;
            }
            if (tutorialPanel != null && tutorialPanel.gameObject.activeSelf)
            {
                hoverLabel.gameObject.SetActive(false);
                return;
            }
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                hoverLabel.gameObject.SetActive(false);
                return;
            }

            Camera cam = Camera.main;
            if (pointer == null || cam == null)
            {
                hoverLabel.gameObject.SetActive(false);
                return;
            }

            Ray ray = cam.ScreenPointToRay(pointer.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 200f))
            {
                hoverLabel.gameObject.SetActive(false);
                return;
            }

            var dev = hit.collider.GetComponentInParent<Device>();
            if (dev == null || dev.Config == null || string.IsNullOrEmpty(dev.Config.title))
            {
                hoverLabel.gameObject.SetActive(false);
                return;
            }

            hoverLabel.text = dev.Config.title + "  ·  " + HintFor(dev.Config.id);
            hoverLabel.gameObject.SetActive(true);
        }

        /// <summary>
        /// Что прибор делает и к чему приведёт. Требование задания: объяснять цель,
        /// состояние системы и последствия через интерфейс и объекты, а не только окном на старте.
        /// </summary>
        private static string HintFor(string id)
        {
            switch (id)
            {
                case "airValve": return "даёт кислород, сажает давление";
                case "compressor": return "поднимает давление, тратит кислород";
                case "reactorSwitch": return "включается при достаточном давлении";
                case "documentSafe": return "нужен код из документов";
                case "exitDoor": return "выход, когда всё собрано";
                case "supplyCrate": return "запас для отсека";
                case "breachPatch": return "закрывает пробоину, держит давление";
                default: return "";
            }
        }

        private void HandleKeypadKeys()
        {
            if (keypadPanel == null || !keypadPanel.gameObject.activeSelf) return;

            // Escape и Backspace — привычный выход, чтобы панель можно было закрыть без прицела мышью.
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) CloseKeypad();
            else if (kb.backspaceKey.wasPressedThisFrame && keypadBuffer.Length > 0)
            {
                keypadBuffer = keypadBuffer.Substring(0, keypadBuffer.Length - 1);
                RefreshKeypadDisplay();
            }
        }

        private void HandleClicks(GameSession sess)
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

            // Модальные экраны сами обрабатывают мышь через кнопки.
            if (keypadPanel != null && keypadPanel.gameObject.activeSelf) return;
            if (endingPanel != null && endingPanel.gameObject.activeSelf) return;

            // Обучение закрывается ЛЮБЫМ кликом — в том числе по самой панели.
            // Раньше здесь стояла проверка IsPointerOverGameObject, и панель съедала клик:
            // игрок щёлкал по тексту, курсор считался «над UI», обработчик выходил, обучение висело.
            if (tutorialPanel != null && tutorialPanel.gameObject.activeSelf)
            {
                HideTutorial();
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (clickCooldown > 0f) return;
            clickCooldown = 0.05f;
            hoverHiddenByClick = true;

            Camera cam = Camera.main;
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 200f)) return;

            var assistant = hit.collider.GetComponentInParent<LoopAssistant>();
            if (assistant != null)
            {
                assistant.RequestHint();
                return;
            }

            var dev = hit.collider.GetComponentInParent<Device>();
            if (dev == null || dev.Config == null) return;
            session.Interact(dev.Config.id);
        }

        // ---------- Обучение ----------

        public void ShowTutorial()
        {
            if (tutorialPanel == null) return;
            tutorialPanel.gameObject.SetActive(true);
            tutorialPanel.SetAsLastSibling();
        }

        private void HideTutorial()
        {
            if (tutorialPanel == null) return;
            tutorialPanel.gameObject.SetActive(false);
        }

        public void DismissTutorial() => HideTutorial();
        public bool TutorialVisible => tutorialPanel != null && tutorialPanel.gameObject.activeSelf;
        public Canvas Canvas => canvas;

        // ---------- Лог ----------

        public void Log(string text) => AddLine(text, Dim);
        public void LogWarning(string text) => AddLine("!  " + text, Warn);
        public void LogError(string text) => AddLine("!!  " + text, Bad);

        private void AddLine(string text, Color color)
        {
            if (logSlots == null || logSlots.Length == 0) return;

            // Слоты переиспользуются: строки не создаются, а заполняются по кругу.
            Text slot = null;
            for (int i = 0; i < logSlots.Length; i++)
            {
                if (logSlots[i] == null) continue;
                if (!visibleLines.Contains(logSlots[i])) { slot = logSlots[i]; break; }
            }
            if (slot == null)
            {
                slot = visibleLines[0];
                visibleLines.RemoveAt(0);
            }

            slot.text = text;
            var c = color;
            c.a = 1f;
            slot.color = c;
            slot.gameObject.SetActive(true);
            visibleLines.Add(slot);

            LayoutLog();
        }

        private void LayoutLog()
        {
            float y = -10f;
            for (int i = visibleLines.Count - 1; i >= 0; i--)
            {
                var l = visibleLines[i];
                if (l == null) continue;
                float h = Mathf.Max(22f, l.preferredHeight + 2f);
                l.rectTransform.anchoredPosition = new Vector2(8f, y);
                int age = visibleLines.Count - 1 - i;
                var c = l.color;
                c.a = Mathf.Clamp01(1f - age * 0.13f);
                l.color = c;
                y -= h;
            }
        }

        // ---------- Эффекты ----------

        public void Pulse(Device d)
        {
            // Раньше здесь включалась эмиссия на приборе — в тёмном отсеке это читалось
            // как «свет из ниоткуда». Подтверждение приходит строкой в логе, без свечения.
        }

        public void FlashScreen(Color color, float seconds)
        {
            if (flashImage == null) return;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashOnce(color, seconds));
        }

        private IEnumerator FlashOnce(Color color, float seconds)
        {
            // Без ярких заливок: только едва заметное затемнение, иначе это читается как источник света.
            flashImage.color = new Color(color.r, color.g, color.b, Mathf.Min(color.a, 0.08f));
            flashImage.gameObject.SetActive(true);
            yield return new WaitForSeconds(Mathf.Min(seconds, 0.25f));
            flashImage.gameObject.SetActive(false);
            flashRoutine = null;
        }

        // ---------- Кодовый замок ----------

        public void OpenKeypad(GameSession sess, Device safe)
        {
            if (keypadPanel == null) return;
            if (keypadPanel.gameObject.activeSelf) return;

            HiddenUi.SetCursor(true);
            keypadBuffer = "";
            codeLength = string.IsNullOrEmpty(sess != null ? sess.Code : null) ? 3 : sess.Code.Length;

            if (keypadShade != null) keypadShade.gameObject.SetActive(true);
            keypadPanel.gameObject.SetActive(true);
            keypadPanel.SetAsLastSibling();
            if (keypadShade != null) keypadShade.SetAsLastSibling();

            RefreshKeypadDisplay();
        }

        private void OnKey(string k)
        {
            if (k == "C") keypadBuffer = "";
            else if (k == "OK")
            {
                if (session != null) session.SubmitCode(keypadBuffer, session.GetDevice("documentSafe"));
                return;
            }
            else if (keypadBuffer.Length < codeLength) keypadBuffer += k;

            RefreshKeypadDisplay();

            // После последней цифры ввод завершается сам: жать «OK» отдельно не нужно.
            if (keypadBuffer.Length == codeLength && session != null)
                session.SubmitCode(keypadBuffer, session.GetDevice("documentSafe"));
        }

        private void RefreshKeypadDisplay()
        {
            if (keypadDisplay != null)
                keypadDisplay.text = keypadBuffer;

            if (codeSlotLines == null) return;
            for (int i = 0; i < codeSlotLines.Length; i++)
            {
                if (codeSlotLines[i] == null) continue;
                var c = codeSlotLines[i].color;
                c.a = i < keypadBuffer.Length ? 0f : 0.45f;
                codeSlotLines[i].color = c;
            }
        }

        public void ShakeKeypad() => shakeTimer = 0.36f;

        /// <summary>Сброс введённых цифр после неверного кода: панель остаётся открытой.</summary>
        public void ResetKeypadInput()
        {
            keypadBuffer = "";
            RefreshKeypadDisplay();
        }

        public void SetDemoCaption(string text)
        {
            if (demoCaption == null) return;
            if (string.IsNullOrEmpty(text))
            {
                demoCaption.gameObject.SetActive(false);
                return;
            }
            demoCaption.text = text;
            demoCaption.gameObject.SetActive(true);
        }

        public void CloseKeypad()
        {
            // Восстановление состояния делаем ДО скрытия и без обращений к детям панели:
            // исключение в середине метода оставило бы игрока без курсора.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            HiddenUi.SetCursor(false);

            if (keypadPanel != null) keypadPanel.gameObject.SetActive(false);
            if (keypadShade != null) keypadShade.gameObject.SetActive(false);
            keypadBuffer = "";
            shakeTimer = 0f;
            if (keypadRect != null) keypadRect.anchoredPosition = Vector2.zero;
        }

        // ---------- Финал ----------

        public void ShowEnding(string title, string text, GameSession sess)
        {
            if (endingPanel == null) return;

            HiddenUi.SetCursor(true);

            // Тексты финала — данные из game.json, их подставляет GameSession.End.
            var t1 = FindComp<Text>("Ending/Box/Title");
            var t2 = FindComp<Text>("Ending/Box/Body");
            if (t1 != null) t1.text = title;
            if (t2 != null) t2.text = text;

            endingPanel.gameObject.SetActive(true);
            endingPanel.SetAsLastSibling();
        }
    }

    /// <summary>Курсор для оверлейного интерфейса.</summary>
    public static class HiddenUi
    {
        public static void SetCursor(bool free)
        {
            // Геймплей этого проекта играется мышью по краям экрана, курсор ВСЕГДА виден.
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Confined;
            Cursor.visible = true;
        }
    }
}
