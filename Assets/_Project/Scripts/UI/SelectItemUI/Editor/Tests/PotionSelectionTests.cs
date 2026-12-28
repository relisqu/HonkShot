using NUnit.Framework;
using Scripts.Player.InputHandling;
using Scripts.UI;
using UnityEditor;
using UnityEngine;

namespace Scripts.Editor
{
    public class PotionSelectionTests
    {
        private static void SetStyleValue(Object asset, string field, object value)
        {
            var serialized = new SerializedObject(asset);
            serialized.FindProperty(field).boxedValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void ItemSelectionPrefabOwnsItsVisualLayers()
        {
            const string menuGuid = "e9374eb065eb6a04ea05ac0cfd33edd2";
            var path = AssetDatabase.GUIDToAssetPath(menuGuid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab);
            var menu = prefab.GetComponent<ItemSelectionUI>();
            var portal = prefab.GetComponentInChildren<PotionPortal>(true);
            var effects = prefab.GetComponentInChildren<PortalEffects>(true);
            Assert.IsNotNull(menu);
            Assert.IsNotNull(portal);
            Assert.IsNotNull(effects);

            var slots = new SerializedObject(menu).FindProperty("_slots");
            Assert.AreEqual(prefab.GetComponentsInChildren<PotionBottleView>(true).Length, slots.arraySize);
            Assert.Positive(slots.arraySize);
            foreach (var component in new MonoBehaviour[] { menu, portal, effects })
            {
                var serialized = new SerializedObject(component);
                var property = serialized.GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (property.name == "_itemManager" || property.name == "_playerInventory") continue;
                    Assert.IsNotNull(property.objectReferenceValue, component.name + "." + property.propertyPath);
                }
            }
        }

        [Test]
        public void ClosingPauseMenuKeepsOfferPausedAndRestoresRoomSpeedAfterwards()
        {
            var scale = Time.timeScale;
            var step = Time.fixedDeltaTime;
            var muted = AudioListener.pause;
            var previous = TimeManager.Instance;
            var go = new GameObject();
            try
            {
                var time = go.AddComponent<TimeManager>();
                time.SetItemSelectionPaused(true);
                time.SetMenuPaused(true);
                time.ResumeGame();
                time.SetMenuPaused(false);
                Assert.AreEqual(0f, Time.timeScale);
                time.SlowGame(.4f);
                Assert.AreEqual(0f, Time.timeScale);
                time.SetItemSelectionPaused(false);
                Assert.AreEqual(.4f, Time.timeScale, .0001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
                TimeManager.Instance = previous;
                Time.timeScale = scale;
                Time.fixedDeltaTime = step;
                AudioListener.pause = muted;
            }
        }

        [Test]
        public void MenuPressCannotLaunchPlayerAfterRoomUnlocks()
        {
            var go = new GameObject();
            go.SetActive(false);
            try
            {
                var input = go.AddComponent<InputHandler>();
                int launches = 0;
                input.OnDragFinished += _ => launches++;
                input.SetInputEnabled(InputLayer.LevelChange, false);
                input.SetInputEnabled(InputLayer.ItemSelection, false);
                input.InputHandler_DragStarted();
                input.SetInputEnabled(InputLayer.ItemSelection, true);
                Assert.IsFalse(input.IsInputEnabled);
                input.SetInputEnabled(InputLayer.LevelChange, true);
                input.InputHandler_DragFinished(Vector2.right);
                Assert.AreEqual(0, launches);
                input.InputHandler_DragStarted();
                input.InputHandler_DragFinished(Vector2.right);
                Assert.AreEqual(1, launches);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase(1, 480)]
        [TestCase(2, 358)]
        [TestCase(3, 236)]
        public void AvailableOffersAreCentered(int count, int first)
        {
            var layout = new BottleLayout(count, 244, 188, 287, new Vector2(730, 287));
            Assert.AreEqual(1, layout.Scale);
            Assert.AreEqual(first, layout.Center(0));
            Assert.AreEqual(960 - first, layout.Center(count - 1));
        }

        [Test]
        public void ExtraSlotsFitBetweenRerollMargins()
        {
            var layout = new BottleLayout(5, 244, 188, 287, new Vector2(730, 287));
            float half = 94 * layout.Scale;
            Assert.GreaterOrEqual(layout.Center(0) - half, 114.99f);
            Assert.LessOrEqual(layout.Center(4) + half, 845.01f);
            Assert.Greater(layout.Spacing, half * 2);
        }

        [TestCase(1.22f, .2f, .66f)]
        [TestCase(.6f, .5f, 1.5f)]
        public void OnlyReleaseRoomUnderFullCover(float dive, float hold, float reveal)
        {
            var style = ScriptableObject.CreateInstance<PortalStyleSO>();
            try
            {
                SetStyleValue(style, "_diveDuration", dive);
                SetStyleValue(style, "_coveredDuration", hold);
                SetStyleValue(style, "_revealDuration", reveal);
                var idle = new PortalTransition(style, -1, 650);
                Assert.IsTrue(idle.Idle);
                Assert.AreEqual(0, idle.BottleProgress(true));
                var covered = new PortalTransition(style, dive, 650);
                Assert.IsTrue(covered.Covered);
                Assert.AreEqual(1, covered.BottleProgress(true));
                Assert.AreEqual(1, covered.BottleProgress(false));
                Assert.IsTrue(new PortalTransition(style, dive + hold / 2, 650).Covered);
                var opening = new PortalTransition(style, style.RevealAt, 650);
                Assert.IsTrue(opening.Revealing);
                Assert.AreEqual(650, opening.Hole);
                Assert.AreEqual(0, new PortalTransition(style, style.EndAt, 650).Hole);
            }
            finally { Object.DestroyImmediate(style); }
        }

        [Test]
        public void PrefabHasAUsableDefaultStyle()
        {
            const string bottlePrefabGuid = "37c1be7f728ea9c47b3b0cabce94c426";
            var path = AssetDatabase.GUIDToAssetPath(bottlePrefabGuid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, "Could not load the PotionBottleView prefab.");
            var view = prefab.GetComponent<PotionBottleView>();
            Assert.IsNotNull(view);
            Assert.IsNotNull(view.Style);
            Assert.IsNotNull(view.Style.Glass);
            var art = new PotionArtwork(view.Style.Width, view.Style.Height);
            art.Prepare(view.Style, null);
            var inside = art.Interior;
            Assert.Less(inside.Bottom, inside.Top);
            Assert.AreEqual(125, view.Style.FillLevel(inside.Bottom, inside.Top));
        }

        [Test]
        public void PortalUsesThreePointFilteredTextureLayers()
        {
            const string prefabGuid = "676c01f0de0e4bcda5b7e39b3432fb06";
            var path = AssetDatabase.GUIDToAssetPath(prefabGuid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab.GetComponent<PortalBackground>());
            var layers = prefab.GetComponentsInChildren<UnityEngine.UI.RawImage>();
            Assert.AreEqual(3, layers.Length);
            foreach (var layer in layers)
            {
                Assert.IsNotNull(layer.texture);
                Assert.AreEqual(FilterMode.Point, layer.texture.filterMode);
                Assert.AreEqual("HonkShot/UI/PortalLayer", layer.material.shader.name);
                Assert.IsFalse(ShaderUtil.ShaderHasError(layer.material.shader));
            }
        }

        [TestCase(1920, 1080)]
        [TestCase(1920, 1200)]
        [TestCase(3440, 1440)]
        [TestCase(1024, 768)]
        public void PixelGridCoversViewport(int width, int height)
        {
            var bounds = new Vector2(width, height);
            var unit = PotionCanvas.PixelSize(bounds);
            var grid = PotionCanvas.GridSize(bounds, unit);
            Assert.GreaterOrEqual(grid.x * unit + .001f, width);
            Assert.GreaterOrEqual(grid.y * unit + .001f, height);
            Assert.AreEqual(0, grid.x % 2);
            Assert.AreEqual(0, grid.y % 2);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LiquidAndBubblesFollowOffCenterGlass(bool round)
        {
            const int width = 112, height = 92, radius = 40;
            var pixels = new Color32[width * height];
            var interior = new bool[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                int x = i % width - 45, y = i / width - 48;
                float distance = round ? Mathf.Sqrt(x * x + y * y) : Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                interior[i] = distance < radius;
                if (!interior[i] && distance < radius + 1) pixels[i] = Color.white;
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            var glass = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f);
            var style = ScriptableObject.CreateInstance<PotionStyleSO>();
            try
            {
                SetStyleValue(style, "_glass", glass);
                SetStyleValue(style, "_iconBounds", Vector2Int.one);
                SetStyleValue(style, "_fillFraction", .6f);
                var bottle = new PotionBottle(style);
                int bubbles = 0, rear = 0;
                for (int frame = 0; frame < 6; frame++)
                {
                    float t = frame * .6f;
                    float tilt = frame % 2 == 0 ? .4f : -.4f;
                    SetStyleValue(style, "_bubbleCount", 0);
                    bottle.Paint(0, t, style, null, tilt);
                    var still = (Color32[])bottle.Pixels.Clone();
                    SetStyleValue(style, "_bubbleCount", 12);
                    bottle.Paint(0, t, style, null, tilt);
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        var pixel = bottle.Pixels[i];
                        if (!interior[i] && pixel.a != pixels[i].a)
                            Assert.Fail($"Liquid escaped at {i % width}, {i / width}");
                        if (!pixel.Equals(still[i])) bubbles++;
                        if (pixel.Equals(style.RearWave)) rear++;
                    }
                    Assert.AreEqual(style.Body, bottle.Pixels[width * 14 + 45]);
                    Assert.Zero(bottle.Pixels[width * 78 + 45].a);
                }
                Assert.Positive(bubbles);
                Assert.Positive(rear);
            }
            finally
            {
                Object.DestroyImmediate(glass);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(style);
            }
        }

        [Test]
        public void ExteriorNotchAndSmallDecorativeHoleStayDry()
        {
            string[] rows = { "####.######", "#..#.#..#.#", "#..#.#..###",
                              "#..###..###", "#.......###", "###########" };
            var pixels = new Color32[rows.Length * rows[0].Length];
            for (int i = 0; i < pixels.Length; i++)
                if (rows[i / 11][i % 11] == '#') pixels[i] = Color.white;
            var inside = new GlassInterior(pixels, 11, rows.Length);
            Assert.IsTrue(inside.Contains(12));
            Assert.IsFalse(inside.Contains(20));
            Assert.IsFalse(inside.Contains(26));
        }

        [Test]
        public void SmallGlassClipsOversizedLabelsAndBubbles()
        {
            var style = ScriptableObject.CreateInstance<PotionStyleSO>();
            var texture = new Texture2D(20, 24);
            var glass = Sprite.Create(texture, new Rect(0, 0, 20, 24), Vector2.one * .5f);
            try
            {
                SetStyleValue(style, "_glass", glass);
                SetStyleValue(style, "_paper", glass);
                SetStyleValue(style, "_labelBottom", 35);
                SetStyleValue(style, "_fillHeight", 200);
                SetStyleValue(style, "_bubbleRadius", 12);
                Assert.AreEqual(23, style.FillLevel(0, 23));
                var bottle = new PotionBottle(style);
                for (int i = 0; i < 10; i++) bottle.Paint(0, i * .1f, style, null);
                Assert.AreEqual(20 * 24, bottle.Pixels.Length);
            }
            finally
            {
                Object.DestroyImmediate(glass);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(style);
            }
        }
    }
}
