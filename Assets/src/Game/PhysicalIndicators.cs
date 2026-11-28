using System.Collections.Generic;
using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Физические лампы приборов: ряд ламп давления на компрессоре, лампы реактора
    /// и слоты документов на сейфе. Материал создаётся один раз, цвет меняется
    /// через MaterialPropertyBlock.
    /// Сегменты Oxy_Segment_1..4 не трогаем: их ведёт OxygenCells панели кислорода,
    /// иначе два скрипта перетирают цвет друг друга.
    /// </summary>
    public sealed class PhysicalIndicators : MonoBehaviour
    {
        private static readonly Color Green = new Color(0.36f, 0.86f, 0.42f);
        private static readonly Color Amber = new Color(0.95f, 0.72f, 0.25f);
        private static readonly Color Red = new Color(0.9f, 0.3f, 0.28f);
        private static readonly Color Dark = new Color(0.035f, 0.045f, 0.05f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private GameSession session;
        private readonly List<Lamp> pressureLamps = new List<Lamp>(4);
        private Lamp reactorPower;
        private Lamp reactorAlarm;
        private readonly List<Lamp> documentLamps = new List<Lamp>(3);
        private MaterialPropertyBlock block;
        private bool devicesBuilt;

        public void Setup(GameSession s)
        {
            session = s;
            block = new MaterialPropertyBlock();
        }

        /// <summary>Вызывается из GameHud.Tick каждый кадр.</summary>
        public void Tick(GameSession s, ShipState state)
        {
            if (session == null) session = s;
            if (session == null || state == null) return;

            // Приборы строятся в GameSession.Start уже после Hud.Build,
            // поэтому лампы вешаем при первом кадре, когда устройства зарегистрированы.
            if (!devicesBuilt) BuildDeviceLamps();

            ApplyPressure(session);
            ApplyReactor(session, state);
            ApplyDocuments(session);
        }

        // ---------------- давление: ряд ламп на компрессоре ----------------

        private void ApplyPressure(GameSession s)
        {
            if (pressureLamps.Count == 0) return;

            float level = Mathf.Clamp01(s.PressurePercent);
            int litCount = Mathf.CeilToInt(level * pressureLamps.Count);
            Color lit = litCount >= 3 ? Green : litCount == 2 ? Amber : Red;
            bool critical = level < 0.15f && litCount > 0;
            bool blinkOff = critical && Mathf.PingPong(Time.time * 3f, 1f) > 0.5f;

            for (int i = 0; i < pressureLamps.Count; i++)
            {
                bool on = i < litCount;
                if (on && i == 0 && blinkOff) on = false;
                SetLamp(pressureLamps[i], on ? lit : Dark, on ? 2.2f : 0f);
            }
        }

        // ---------------- реактор: питание и авария ----------------

        private void ApplyReactor(GameSession s, ShipState state)
        {
            bool alarm = state.breachOpen || state.pressure <= s.Config.ship.reactor.shutdownPressure;
            SetLamp(reactorPower, state.reactorOn ? Green : Dark, state.reactorOn ? 2.0f : 0f);

            bool blink = alarm && Mathf.PingPong(Time.time * 2.4f, 1f) > 0.5f;
            SetLamp(reactorAlarm, alarm && !blink ? Red : Dark, alarm && !blink ? 2.2f : 0f);
        }

        // ---------------- документы: три слота на сейфе ----------------

        private void ApplyDocuments(GameSession s)
        {
            int collected = Mathf.Clamp(s.DigitsCollected, 0, documentLamps.Count);
            for (int i = 0; i < documentLamps.Count; i++)
                SetLamp(documentLamps[i], i < collected ? Green : Dark, i < collected ? 2.0f : 0f);
        }

        // ---------------- сборка ламп ----------------

        private void BuildDeviceLamps()
        {
            // Лампы лежат в сцене (объект Indicators). Код ничего не создаёт,
            // а только находит готовые линзы и включает/выключает их цвет.
            pressureLamps.Clear();
            for (int i = 0; i < 4; i++)
                pressureLamps.Add(FindLamp("PressureLamp_" + (i + 1)));

            reactorPower = FindLamp("ReactorPowerLamp");
            reactorAlarm = FindLamp("ReactorAlarmLamp");

            documentLamps.Clear();
            for (int i = 0; i < 3; i++)
                documentLamps.Add(FindLamp("DocumentLamp_" + (i + 1)));

            devicesBuilt = true;
        }

        /// <summary>Ищет готовую лампу сцены по имени и её линзу. Ничего не создаёт.</summary>
        private static Lamp FindLamp(string name)
        {
            var all = Resources.FindObjectsOfTypeAll<Renderer>();
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (r == null || r.name != "Lens") continue;
                var parent = r.transform.parent;
                if (parent == null || parent.name != name) continue;
                if (!parent.gameObject.scene.IsValid()) continue;
                return new Lamp { renderer = r, block = new MaterialPropertyBlock() };
            }
            return null;
        }

        private static void SetLamp(Lamp lamp, Color color, float emission)
        {
            if (lamp == null) return;
            if (lamp.renderer == null) return;
            if (lamp.block == null) lamp.block = new MaterialPropertyBlock();
            lamp.block.Clear();
            lamp.block.SetColor(BaseColorId, color);
            lamp.block.SetColor(ColorId, color);
            lamp.block.SetColor(EmissionColorId, color * emission);
            lamp.renderer.SetPropertyBlock(lamp.block);
        }

        private sealed class Lamp
        {
            public Renderer renderer;
            public MaterialPropertyBlock block;
        }
    }
}
