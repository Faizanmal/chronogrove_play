using System;
using System.IO;
using Chronogrove.Application;
using Chronogrove.Bridge;
using Chronogrove.Presentation;
using Chronogrove.Shared;
using Chronogrove.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Chronogrove.UI
{
    /// <summary>
    /// Live interactive gameplay input & bootstrapper for ChronogroveWorld.unity.
    /// Uses Unity Input System (Mouse/Keyboard) for tile hover, click-to-select, click-to-place,
    /// R / right-click rotation, scroll zoom, and middle-drag pan.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChronogrovePlayableBootstrap : MonoBehaviour
    {
        public GameSessionController session;
        public ChronogroveHudController hud;
        public ChronogroveDevvitBridge bridge;

        private static readonly string[] PUZZLE_RESOURCES =
        {
            "Puzzles/01-the-parched-terrace",
            "Puzzles/02-emberwind-ridge",
            "Puzzles/03-the-split-meridian"
        };

        private int _puzzleIdx;
        private Vector2 _lastPanPos;
        private bool _isPanning;

        private void Start()
        {
            LoadPuzzleByIndex(0);
            if (bridge != null && bridge.IsWebGlProduction)
            {
                bridge.SendRequest("getDaily", "{}", resp =>
                {
                    if (resp != null && resp.ok && !string.IsNullOrEmpty(resp.payloadJson))
                    {
                        Debug.Log($"[Chronogrove] Hydrated live daily context from Devvit backend.");
                    }
                });
            }
        }

        public void LoadNextPuzzle()
        {
            _puzzleIdx = (_puzzleIdx + 1) % PUZZLE_RESOURCES.Length;
            LoadPuzzleByIndex(_puzzleIdx);
        }

        public void LoadPuzzleByIndex(int index)
        {
            _puzzleIdx = ((index % PUZZLE_RESOURCES.Length) + PUZZLE_RESOURCES.Length) % PUZZLE_RESOURCES.Length;
            string resPath = PUZZLE_RESOURCES[_puzzleIdx];
            TextAsset asset = Resources.Load<TextAsset>(resPath);
            if (asset == null)
            {
                Debug.LogWarning($"[ChronogrovePlayableBootstrap] Missing Resources/{resPath}.json");
                return;
            }

            var puzzle = JsonUtility.FromJson<PuzzleDefinition>(asset.text);
            var crowns = _puzzleIdx == 0
                ? new CrownThresholdsConfig { mode = "calibrated_v1", crown1 = 4500, crown2 = 5858, crown3 = 6607 }
                : _puzzleIdx == 1
                    ? new CrownThresholdsConfig { mode = "calibrated_v1", crown1 = 4500, crown2 = 6572, crown3 = 7418 }
                    : new CrownThresholdsConfig { mode = "calibrated_v1", crown1 = 3835, crown2 = 4687, crown3 = 5276 };

            session?.StartMission(puzzle, crowns, isRankedDaily: true, showIntro: false);
            hud?.RebuildToolDock();
        }

        public void SubmitCurrentSolutionToDevvit()
        {
            if (session == null || bridge == null || session.ActivePuzzle == null || session.LastPreviewResult == null)
                return;

            var actions = new PlayerAction[session.CommittedActions.Count];
            for (int i = 0; i < actions.Length; i++) actions[i] = session.CommittedActions[i];

            var seq = new ActionSequence
            {
                schemaVersion = 1,
                rulesVersion = session.ActivePuzzle.rulesVersion,
                puzzleId = session.ActivePuzzle.puzzleId,
                actions = actions
            };

            bridge.SendRequest("submitSolution", JsonUtility.ToJson(seq), resp =>
            {
                if (resp != null && resp.ok)
                {
                    Debug.Log($"[Chronogrove] Submission acknowledged by host: {resp.payloadJson}");
                }
            });
        }

        private void Update()
        {
            if (session == null || session.interactionController == null || session.strategyCamera == null) return;
            Mouse mouse = Mouse.current;
            Keyboard kb = Keyboard.current;

            // Keyboard shortcuts: R = Rotate, Z = Undo, Y = Redo, Space = Simulate, Esc = Clear tool
            if (kb != null)
            {
                if (kb.rKey.wasPressedThisFrame)
                {
                    session.interactionController.RotateToolClockwise();
                    session.audioController?.PlayClip("SFX_Rotate");
                }
                if (kb.zKey.wasPressedThisFrame) session.Undo();
                if (kb.yKey.wasPressedThisFrame) session.Redo();
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    session.interactionController.SelectTool(StructureType.None);
                    hud?.RefreshToolHighlights();
                }
            }

            if (mouse == null) return;

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Vector2 pos = mouse.position.ReadValue();
            Camera cam = session.strategyCamera.GetComponent<Camera>();

            // Scroll wheel zoom
            float scrollY = mouse.scroll.ReadValue().y;
            if (!overUi && Mathf.Abs(scrollY) > 0.01f)
            {
                session.strategyCamera.ZoomBy(Mathf.Sign(scrollY) * 0.45f);
            }

            // Middle or right drag pan
            if (!overUi && mouse.middleButton.wasPressedThisFrame)
            {
                _isPanning = true;
                _lastPanPos = pos;
            }
            if (mouse.middleButton.wasReleasedThisFrame) _isPanning = false;
            if (_isPanning)
            {
                Vector2 delta = pos - _lastPanPos;
                _lastPanPos = pos;
                session.strategyCamera.PanByScreenDelta(delta);
            }

            // Right-click rotates active construction tool
            if (!overUi && mouse.rightButton.wasPressedThisFrame && session.interactionController.selectedTool != StructureType.None)
            {
                session.interactionController.RotateToolClockwise();
                session.audioController?.PlayClip("SFX_Rotate");
            }

            if (cam == null || overUi) return;

            // Live hover raycast
            Ray ray = cam.ScreenPointToRay(pos);
            if (Physics.Raycast(ray, out RaycastHit hit, 250f))
            {
                var handle = hit.collider.GetComponentInParent<TileViewHandle>();
                if (handle != null && (!handle.isVoid || session.interactionController.selectedTool == StructureType.SkyBridge))
                {
                    session.interactionController.HoverTile(handle.tileIndex);

                    if (mouse.leftButton.wasPressedThisFrame)
                    {
                        session.audioController?.NotifyUserInteraction();
                        session.interactionController.SelectTile(handle.tileIndex);

                        if (session.CurrentPlanning != null && handle.tileIndex < session.CurrentPlanning.Tiles.Length)
                        {
                            hud?.ShowTileInspection(session.CurrentPlanning.Tiles[handle.tileIndex]);
                        }

                        // If a construction tool is active, attempt authoritative placement!
                        if (session.interactionController.selectedTool != StructureType.None &&
                            session.CurrentPhase == GameSessionPhase.Planning)
                        {
                            session.TryPlaceStructure(
                                handle.tileIndex,
                                session.interactionController.selectedTool,
                                session.interactionController.selectedRotation,
                                out _
                            );
                            hud?.RebuildToolDock();
                        }
                    }
                }
            }
        }
    }
}
