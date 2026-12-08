using System;
using System.Collections.Generic;
using Chronogrove.Application;
using Chronogrove.Presentation;
using Chronogrove.Shared;
using Chronogrove.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace Chronogrove.UI
{
    /// <summary>
    /// Self-explanatory, responsive Enchanted Miniature Engineering HUD:
    ///   - 1-card Mission Brief modal explaining the crisis & controls in plain English
    ///   - Live plain-English Objective Tracker in the top bar
    ///   - 3-step live guided prompt (Pick Tool -> Click Tile -> Simulate)
    ///   - Dynamic tool buttons with clear role subtitles (e.g. "Routes Water", "Grows Forest")
    ///   - Results & Solution DNA modal
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChronogroveHudController : MonoBehaviour
    {
        private static readonly Color COL_DEEP_SKY = new Color(0.086f, 0.227f, 0.259f, 0.95f);    // #163A42
        private static readonly Color COL_FOREST = new Color(0.212f, 0.502f, 0.420f, 0.96f);      // #36806B
        private static readonly Color COL_GOLD = new Color(0.898f, 0.722f, 0.357f, 1.0f);         // #E5B85B
        private static readonly Color COL_WATER = new Color(0.318f, 0.737f, 0.824f, 1.0f);        // #51BCD2
        private static readonly Color COL_CREAM = new Color(0.945f, 0.894f, 0.788f, 1.0f);        // #F1E4C9
        private static readonly Color COL_DANGER = new Color(0.851f, 0.447f, 0.310f, 1.0f);       // #D9724F
        private static readonly Color COL_SELECTED = new Color(0.651f, 0.784f, 0.475f, 1.0f);     // #A6C879

        public GameSessionController session;
        public ChronogrovePlayableBootstrap bootstrap;
        public ChronogroveAssetCatalog catalog;

        private Canvas _canvas;
        private Text _headerTitle;
        private Text _goalText;
        private Text _apText;
        private Text _statusBanner;
        private Text _inspectorText;
        private RectTransform _toolRow;
        private GameObject _introPanel;
        private Text _introBody;
        private GameObject _resultsPanel;
        private Text _resultsBody;
        private Font _uiFont;

        private readonly Dictionary<StructureType, Image> _toolButtonImages = new Dictionary<StructureType, Image>();

        private void Awake()
        {
            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildResponsiveCanvas();
        }

        private void OnEnable()
        {
            if (session == null) return;
            session.OnPhaseChanged += HandlePhaseChanged;
            session.OnPlanningUpdated += HandlePlanningUpdated;
            session.OnSimulationCompleted += HandleSimulationCompleted;
            session.OnStatusNotification += HandleStatusNotification;
        }

        private void OnDisable()
        {
            if (session == null) return;
            session.OnPhaseChanged -= HandlePhaseChanged;
            session.OnPlanningUpdated -= HandlePlanningUpdated;
            session.OnSimulationCompleted -= HandleSimulationCompleted;
            session.OnStatusNotification -= HandleStatusNotification;
        }

        private void BuildResponsiveCanvas()
        {
            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            // 1. Top Mission Header + Plain-English Goal Bar
            RectTransform header = CreatePanel("MissionHeader", transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -72f), Vector2.zero, COL_DEEP_SKY);
            _headerTitle = CreateText("Title", header, "CHRONOGROVE", 19, TextAnchor.UpperLeft, COL_GOLD, new Vector2(16f, -34f), new Vector2(-420f, -6f));
            _goalText = CreateText("GoalText", header, "GOAL: Route water from the Fountain to save the Village", 14, TextAnchor.LowerLeft, COL_CREAM, new Vector2(16f, 6f), new Vector2(-420f, -36f));
            _apText = CreateText("APCounter", header, "AP: 6", 20, TextAnchor.MiddleRight, COL_GOLD, new Vector2(-410f, 0f), new Vector2(-290f, 0f));
            CreateButton("BtnHowToPlay", header, "HOW TO PLAY", new Vector2(0.76f, 0.16f), new Vector2(0.87f, 0.84f), COL_WATER, () => { if (_introPanel != null) _introPanel.SetActive(true); });
            CreateButton("BtnNextPuzzle", header, "NEXT ISLAND", new Vector2(0.88f, 0.16f), new Vector2(0.99f, 0.84f), COL_FOREST, () => bootstrap?.LoadNextPuzzle());

            // 2. Live 3-Step Guide Banner
            RectTransform banner = CreatePanel("StatusBanner", transform, new Vector2(0.10f, 1f), new Vector2(0.90f, 1f), new Vector2(0f, -110f), new Vector2(0f, -76f), new Color(0.086f, 0.227f, 0.259f, 0.88f));
            _statusBanner = CreateText("StatusText", banner, "STEP 1: Click a structure tool below (try Aqueduct to carry water!).", 15, TextAnchor.MiddleCenter, COL_GOLD, Vector2.zero, Vector2.zero);

            // 3. Dynamic Construction Tool Palette Row (with plain-English role subtitles!)
            _toolRow = CreatePanel("ToolPaletteRow", transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 64f), new Vector2(0f, 132f), new Color(0.086f, 0.227f, 0.259f, 0.90f));

            // 4. Bottom Action Bar
            RectTransform dock = CreatePanel("BottomDock", transform, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 62f), COL_DEEP_SKY);
            CreateButton("BtnUndo", dock, "UNDO", new Vector2(0.01f, 0.14f), new Vector2(0.12f, 0.86f), COL_FOREST, () => { session?.Undo(); RebuildToolDock(); });
            CreateButton("BtnRedo", dock, "REDO", new Vector2(0.13f, 0.14f), new Vector2(0.24f, 0.86f), COL_FOREST, () => { session?.Redo(); RebuildToolDock(); });
            CreateButton("BtnRotate", dock, "ROTATE (R)", new Vector2(0.25f, 0.14f), new Vector2(0.39f, 0.86f), COL_WATER, () => session?.interactionController?.RotateToolClockwise());
            CreateButton("BtnHint", dock, "HINT", new Vector2(0.40f, 0.14f), new Vector2(0.51f, 0.86f), COL_FOREST, () => { if (session != null) HandleStatusNotification(session.RequestProgressiveHint()); });
            CreateButton("BtnReset", dock, "RESET", new Vector2(0.52f, 0.14f), new Vector2(0.64f, 0.86f), COL_DANGER, () => { session?.RestartPlanning(); RebuildToolDock(); });
            CreateButton("BtnSimulate", dock, "SIMULATE ▶", new Vector2(0.67f, 0.12f), new Vector2(0.99f, 0.88f), COL_GOLD, () => session?.RunSimulationPreview(true));

            // 5. Compact Tile Inspector
            RectTransform inspector = CreatePanel("TileInspector", transform, new Vector2(0f, 0f), new Vector2(0.32f, 0f), new Vector2(12f, 140f), new Vector2(0f, 212f), new Color(0.086f, 0.227f, 0.259f, 0.88f));
            _inspectorText = CreateText("InspectorText", inspector, "Hover or click any island tile to inspect Water, Energy & Elevation.", 13, TextAnchor.MiddleLeft, COL_CREAM, new Vector2(10f, 6f), new Vector2(-10f, -6f));

            // 6. Welcome / Mission Brief Overlay (shows on start so player immediately knows what to do!)
            RectTransform intro = CreatePanel("MissionBriefModal", transform, new Vector2(0.18f, 0.20f), new Vector2(0.82f, 0.82f), Vector2.zero, Vector2.zero, COL_DEEP_SKY);
            _introBody = CreateText("IntroBody", intro, "", 17, TextAnchor.MiddleCenter, COL_CREAM, new Vector2(28f, 90f), new Vector2(-28f, -20f));
            CreateButton("BtnStartMission", intro, "GOT IT — LET'S BUILD!", new Vector2(0.25f, 0.07f), new Vector2(0.75f, 0.20f), COL_GOLD, () =>
            {
                if (_introPanel != null) _introPanel.SetActive(false);
                session?.DismissIntroduction();
            });
            _introPanel = intro.gameObject;
            _introPanel.SetActive(true);

            // 7. Results & Solution DNA Modal
            RectTransform results = CreatePanel("ResultsModal", transform, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), Vector2.zero, Vector2.zero, COL_DEEP_SKY);
            _resultsBody = CreateText("ResultsBody", results, "", 18, TextAnchor.MiddleCenter, COL_CREAM, new Vector2(20f, 84f), new Vector2(-20f, -20f));
            CreateButton("BtnImprove", results, "IMPROVE PLAN", new Vector2(0.05f, 0.06f), new Vector2(0.35f, 0.18f), COL_FOREST, () => session?.ReturnToPlanningFromPreview());
            CreateButton("BtnSubmit", results, "SUBMIT RANKED", new Vector2(0.37f, 0.06f), new Vector2(0.67f, 0.18f), COL_GOLD, () => bootstrap?.SubmitCurrentSolutionToDevvit());
            CreateButton("BtnCloseResults", results, "CLOSE", new Vector2(0.69f, 0.06f), new Vector2(0.95f, 0.18f), COL_WATER, () => { if (_resultsPanel != null) _resultsPanel.SetActive(false); });
            _resultsPanel = results.gameObject;
            _resultsPanel.SetActive(false);
        }

        private static string ToolRoleLabel(StructureType st) => st switch
        {
            StructureType.Aqueduct => "Routes Water",
            StructureType.Cistern => "Stores Water",
            StructureType.Waterwheel => "Water -> Power",
            StructureType.SunSpire => "Sun -> Power",
            StructureType.WindTurbine => "Wind -> Power",
            StructureType.RelayPylon => "Links Power",
            StructureType.SeedShrine => "Grows Forest",
            StructureType.MistCondenser => "Makes Water",
            StructureType.ThermalSpire => "Melts Ice",
            StructureType.StoneBarrier => "Blocks Fire",
            StructureType.SkyBridge => "Bridges Gap",
            _ => "Structure"
        };

        private static string FormatMissionSummary(PuzzleDefinition p)
        {
            if (p == null) return "Restore the floating island!";
            if (p.puzzleId.Contains("parched"))
                return "GOAL: Keep the Village alive (Stability >= 70%) & grow >= 3 Green Tiles";
            if (p.puzzleId.Contains("emberwind"))
                return "GOAL: Stop the Wildfire & protect the Village from burning";
            if (p.puzzleId.Contains("meridian"))
                return "GOAL: Connect the islands with SkyBridges & stabilize the Village";
            return $"GOAL: Complete all {p.objectives?.Length ?? 1} restoration objectives within {p.maxAP} AP";
        }

        public void RebuildToolDock()
        {
            if (_toolRow == null || session?.CurrentPlanning == null) return;
            for (int i = _toolRow.childCount - 1; i >= 0; i--)
            {
                Destroy(_toolRow.GetChild(i).gameObject);
            }
            _toolButtonImages.Clear();

            var inv = session.CurrentPlanning.Inventory;
            var tools = new List<(StructureType st, int count)>();
            foreach (var kv in inv)
            {
                tools.Add(((StructureType)kv.Key, kv.Value));
            }
            if (tools.Count == 0) return;

            float step = 0.98f / tools.Count;
            for (int i = 0; i < tools.Count; i++)
            {
                var (st, count) = tools[i];
                StructureCatalog.TryGetPlayerPlaceable((int)st, out var def);
                string label = $"{st}\n{ToolRoleLabel(st)}\n{def.ApCost} AP  •  x{count}";
                float x0 = 0.01f + i * step;
                float x1 = x0 + step - 0.008f;

                StructureType captured = st;
                Image img = CreateButton($"Tool_{st}", _toolRow, label, new Vector2(x0, 0.08f), new Vector2(x1, 0.92f), count > 0 ? COL_FOREST : new Color(0.28f, 0.30f, 0.32f, 0.8f), () =>
                {
                    if (session?.interactionController == null) return;
                    bool deselect = session.interactionController.selectedTool == captured;
                    session.interactionController.SelectTool(deselect ? StructureType.None : captured, 0);
                    RefreshToolHighlights();
                    UpdateGuidedStepBanner();
                });
                _toolButtonImages[st] = img;
            }
            RefreshToolHighlights();
            UpdateGuidedStepBanner();
        }

        public void RefreshToolHighlights()
        {
            StructureType active = session?.interactionController != null ? session.interactionController.selectedTool : StructureType.None;
            foreach (var kv in _toolButtonImages)
            {
                if (kv.Value == null) continue;
                int stock = session?.CurrentPlanning != null && session.CurrentPlanning.Inventory.TryGetValue((int)kv.Key, out int c) ? c : 0;
                kv.Value.color = kv.Key == active ? COL_SELECTED : (stock > 0 ? COL_FOREST : new Color(0.28f, 0.30f, 0.32f, 0.8f));
            }
        }

        private void UpdateGuidedStepBanner()
        {
            if (_statusBanner == null || session == null) return;
            StructureType active = session.interactionController != null ? session.interactionController.selectedTool : StructureType.None;
            if (session.CommittedActions.Count == 0 && active == StructureType.None)
            {
                _statusBanner.text = "STEP 1: Click a structure tool below (e.g., Aqueduct — Routes Water).";
            }
            else if (active != StructureType.None)
            {
                _statusBanner.text = $"STEP 2: Click an island tile to place {active} ({ToolRoleLabel(active)}). Press R or Right-Click to rotate.";
            }
            else
            {
                _statusBanner.text = "STEP 3: Place more structures or click SIMULATE ▶ (gold button) to watch your plan run!";
            }
        }

        private void HandlePhaseChanged(GameSessionPhase phase)
        {
            if (_resultsPanel != null) _resultsPanel.SetActive(phase == GameSessionPhase.Results);
            if (_introPanel != null && phase == GameSessionPhase.MissionIntroduction)
            {
                _introPanel.SetActive(true);
            }
        }

        private void HandlePlanningUpdated(PlanningState state)
        {
            if (state == null) return;
            if (_apText != null) _apText.text = $"AP: {state.RemainingAP}";
            if (session?.ActivePuzzle != null)
            {
                if (_headerTitle != null) _headerTitle.text = $"CHRONOGROVE  |  {session.ActivePuzzle.puzzleId}";
                if (_goalText != null) _goalText.text = FormatMissionSummary(session.ActivePuzzle);
                if (_introBody != null)
                {
                    _introBody.text =
                        $"WELCOME TO CHRONOGROVE\n\n" +
                        $"{FormatMissionSummary(session.ActivePuzzle)}\n\n" +
                        "HOW TO PLAY IN 3 STEPS:\n" +
                        "1. Pick a tool from the bottom bar (Aqueducts route water, Waterwheels make power, Seed Shrines grow green land).\n" +
                        "2. Click any open island tile to place it (press R or Right-Click to rotate).\n" +
                        "3. Press SIMULATE ▶ to watch the chain reaction restore the island!";
                }
            }
            UpdateGuidedStepBanner();
        }

        private void HandleSimulationCompleted(SimulationResult result, int crowns, SolutionDnaProfile dna)
        {
            if (_resultsBody == null || result == null) return;
            string header = result.Victory ? $"ISLAND RESTORED!  ({crowns} / 3 CROWNS)" : "RESTORATION INCOMPLETE — TRY AGAIN!";
            _resultsBody.text =
                $"{header}\n\n" +
                $"Authoritative Score: {result.TotalScore}\n" +
                $"Strategy Profile: {dna?.strategyLabel ?? "Worldkeeper"}\n" +
                $"Water: {(int)((dna?.waterSecurity ?? 0f) * 100)}%   Energy: {(int)((dna?.energyResilience ?? 0f) * 100)}%   Ecology: {(int)((dna?.biodiversity ?? 0f) * 100)}%\n" +
                $"AP Used: {session?.UsedAP ?? 0} / {session?.ActivePuzzle?.maxAP ?? 0}\n\n" +
                (result.Victory ? "Verified deterministically! Click SUBMIT RANKED to post your score." : session?.BuildFailureExplanation(result));
            if (_resultsPanel != null) _resultsPanel.SetActive(true);
        }

        private void HandleStatusNotification(string message)
        {
            if (_statusBanner != null && !string.IsNullOrEmpty(message)) _statusBanner.text = message;
        }

        public void ShowTileInspection(TileState tile)
        {
            if (_inspectorText == null || tile == null) return;
            _inspectorText.text = $"({tile.Q},{tile.R}) {tile.Biome}  Elev:{tile.Elevation}\nWater:{tile.Water}  Energy:{tile.AllocatedEnergy}  Stab:{tile.Stability}";
        }

        private RectTransform CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = go.AddComponent<Image>();
            img.color = color;
            return rt;
        }

        private Text CreateText(string name, Transform parent, string text, int size, TextAnchor align, Color color, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = text;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            return txt;
        }

        private Image CreateButton(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Color bg, Action onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            CreateText("Label", go.transform, label, 12, TextAnchor.MiddleCenter, COL_CREAM, Vector2.zero, Vector2.zero);
            return img;
        }
    }
}
