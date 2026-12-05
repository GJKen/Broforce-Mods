using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using World.Generation.MapGenV4;

namespace TestMod
{
    // Read prefab artwork directly. Never instantiate gameplay objects for a preview.
    internal static class LevelEditorPreview
    {
        private const string TooltipPrefix = "TestMod.Doodad:";
        private const string TerrainTooltipPrefix = "TestMod.Terrain:";
        private static ThemeHolder _theme;
        private static string _tooltip;
        private static UnityEngine.Object _prefab;
        private static readonly List<Part> Parts = new List<Part>();
        private static Rect _bounds;
        private static EditorClipboardData _clipboardData;
        private static ThemeHolder _clipboardTheme;
        private static readonly List<Part> ClipboardParts = new List<Part>();
        private static readonly Dictionary<EditorClipboardData, List<Part>> ClipboardCache = new Dictionary<EditorClipboardData, List<Part>>();

        private struct Part
        {
            internal Texture Texture;
            internal Color Color;
            internal Rect Uv;
            internal Rect Rect;
            internal float Depth;
            internal Vector2 TopLeft;
            internal Vector2 Right;
            internal Vector2 Down;
        }

        internal static GUIContent TerrainContent(object value)
        {
            var tooltip = value is TerrainType ? TerrainTooltipPrefix + (int)(TerrainType)value : null;
            return new GUIContent(LevelEditorLocalization.DisplayName(value), tooltip);
        }

        internal static GUIContent DoodadContent(object value, DoodadType type)
        {
            var variation = value is int ? (int)value : 0;
            if (value is DoodadType) type = (DoodadType)value;
            return new GUIContent(LevelEditorLocalization.DisplayName(value), TooltipPrefix + (int)type + ":" + variation);
        }

        internal static void Draw()
        {
            if (!Plugin.Settings.EnableEditorPreview || Event.current.type != EventType.Repaint ||
                !Map.isEditing || Map.Instance == null) return;
            var tooltip = GUI.tooltip;
            if (string.IsNullOrEmpty(tooltip)) return;
            var terrain = tooltip.StartsWith(TerrainTooltipPrefix, StringComparison.Ordinal);
            if (!terrain && !tooltip.StartsWith(TooltipPrefix, StringComparison.Ordinal)) return;
            var values = tooltip.Substring(terrain ? TerrainTooltipPrefix.Length : TooltipPrefix.Length).Split(':');
            var index = int.Parse(values[0]);
            var type = (DoodadType)index;
            var terrainType = (TerrainType)index;
            var variation = terrain ? 0 : int.Parse(values[1]);
            var prefab = terrain ? GetTerrainPrefab(terrainType) : GetPrefab(type, variation);
            if (_theme != Map.Instance.activeTheme || _tooltip != tooltip || _prefab != prefab)
            {
                _theme = Map.Instance.activeTheme;
                _tooltip = tooltip;
                _prefab = prefab;
                if (terrain) BuildTerrain(prefab as Block);
                else Build(prefab, type);
            }
            var chinese = LevelEditorLocalization.Enabled;
            var panel = new Rect(12, 12, Mathf.Min(270, Screen.width * 0.32f), 240);
            GUI.Box(panel, GUIContent.none);
            var name = terrain ? terrainType.ToString() : type.ToString();
            var title = chinese ? LevelEditorChinese.Text(name) : name;
            GUI.Label(new Rect(panel.x + 10, panel.y + 8, panel.width - 20, 25), title);
            GUI.Label(new Rect(panel.x + 10, panel.y + 32, panel.width - 20, 25),
                terrain ? (terrainType == TerrainType.HutScaffolding ?
                    (chinese ? "地形预览（2×2 拼接示例）" : "Terrain preview (2x2 example)") :
                    (chinese ? "地形预览（单块）" : "Terrain preview (single tile)")) :
                    variation < 0 ? (chinese ? "随机（示例：变体 0）" : "Random (example: variation 0)") :
                    (chinese ? "变体 " : "Variation ") + variation + (chinese ? "（静态示例）" : " (static example)"));
            if (Parts.Count == 0)
            {
                GUI.Label(new Rect(panel.x + 12, panel.y + 85, panel.width - 24, 100),
                    chinese ? "此项没有可直接预览的静态图像。" : "No static artwork is available for this item.");
                return;
            }
            var area = new Rect(panel.x + 12, panel.y + 62, panel.width - 24, panel.height - 76);
            var scale = Mathf.Min(area.width / _bounds.width, area.height / _bounds.height, 4f);
            foreach (var part in Parts)
            {
                var matrix = GUI.matrix;
                var color = GUI.color;
                var transform = Matrix4x4.identity;
                transform.SetColumn(0, new Vector4(part.Right.x * scale, -part.Right.y * scale, 0, 0));
                transform.SetColumn(1, new Vector4(part.Down.x * scale, -part.Down.y * scale, 0, 0));
                transform.SetColumn(3, new Vector4(area.center.x + (part.TopLeft.x - _bounds.center.x) * scale,
                    area.center.y - (part.TopLeft.y - _bounds.center.y) * scale, 0, 1));
                GUI.matrix = matrix * transform;
                GUI.color = color * part.Color;
                GUI.DrawTextureWithTexCoords(new Rect(0, 0, 1, 1), part.Texture, part.Uv, true);
                GUI.color = color;
                GUI.matrix = matrix;
            }
        }

        private static void BuildClipboard(EditorClipboardData data)
        {
            if (_clipboardData == data && _clipboardTheme == Map.Instance.activeTheme) return;
            if (_clipboardTheme != Map.Instance.activeTheme) ClipboardCache.Clear();
            _clipboardData = data;
            _clipboardTheme = Map.Instance.activeTheme;
            ClipboardParts.Clear();
            List<Part> cached;
            if (ClipboardCache.TryGetValue(data, out cached)) { ClipboardParts.AddRange(cached); return; }
            var tiles = new Dictionary<int, Part[]>();
            for (var layer = 0; layer < 2; layer++)
                for (var y = 0; y < data.Height; y++)
                    for (var x = 0; x < data.Width; x++)
                    {
                        var index = y * data.Width + x;
                        if (data.SelectedCells != null && !data.SelectedCells[index]) continue;
                        var type = layer == 0 ? data.Background[index] : data.Foreground[index];
                        if (type == (int)TerrainType.Empty || type == (int)TerrainType.Air) continue;
                        Part[] parts;
                        if (!tiles.TryGetValue(type, out parts))
                        {
                            BuildTerrain(GetTerrainPrefab((TerrainType)type) as Block);
                            parts = Parts.ToArray();
                            tiles.Add(type, parts);
                        }
                        foreach (var original in parts)
                        {
                            var part = original;
                            part.TopLeft += new Vector2(x * 16f, y * 16f);
                            ClipboardParts.Add(part);
                        }
                    }
            foreach (var item in data.Objects)
            {
                var type = (DoodadType)item.Type;
                Build(GetPrefab(type, item.Variation), type);
                foreach (var original in Parts)
                {
                    var part = original;
                    part.TopLeft += new Vector2(item.Column * 16f, item.Row * 16f);
                    ClipboardParts.Add(part);
                }
            }
            // The normal hover preview shares the native sprite-reading helpers.
            _tooltip = null;
            ClipboardCache[data] = new List<Part>(ClipboardParts);
        }

        internal static void ClearClipboardCache()
        {
            ClipboardCache.Clear();
            ClipboardParts.Clear();
            _clipboardData = null;
            _clipboardTheme = null;
        }

        internal static void DrawClipboard(EditorClipboardData data, Rect area)
        {
            BuildClipboard(data);
            var scale = Mathf.Min(area.width / (data.Width * 16f), area.height / (data.Height * 16f));
            DrawClipboardParts(new Vector2(area.center.x - (data.Width - 1) * 8f * scale,
                area.center.y + (data.Height - 1) * 8f * scale), scale);
        }

        internal static void DrawClipboardAtMouse(EditorClipboardData data, int column, int row)
        {
            BuildClipboard(data);
            var origin = Camera.main.WorldToScreenPoint(new Vector3(Map.GetBlockCenterX(column), Map.GetBlockCenterY(row), 0));
            var next = Camera.main.WorldToScreenPoint(new Vector3(Map.GetBlockCenterX(column) + 16f, Map.GetBlockCenterY(row), 0));
            DrawClipboardParts(new Vector2(origin.x, Screen.height - origin.y), (next.x - origin.x) / 16f);
        }

        private static void DrawClipboardParts(Vector2 origin, float scale)
        {
            var matrix = GUI.matrix;
            var color = GUI.color;
            foreach (var part in ClipboardParts)
            {
                var transform = Matrix4x4.identity;
                transform.SetColumn(0, new Vector4(part.Right.x * scale, -part.Right.y * scale, 0, 0));
                transform.SetColumn(1, new Vector4(part.Down.x * scale, -part.Down.y * scale, 0, 0));
                transform.SetColumn(3, new Vector4(origin.x + part.TopLeft.x * scale, origin.y - part.TopLeft.y * scale, 0, 1));
                GUI.matrix = matrix * transform;
                GUI.color = color * part.Color;
                GUI.DrawTextureWithTexCoords(new Rect(0, 0, 1, 1), part.Texture, part.Uv, true);
            }
            GUI.matrix = matrix;
            GUI.color = color;
        }

        private static void Build(UnityEngine.Object prefab, DoodadType type)
        {
            Parts.Clear();
            var component = prefab as Component;
            var root = component != null ? component.gameObject : prefab as GameObject;
            if (root == null) return;
            var doodad = root.GetComponent<Doodad>();
            var rotation = doodad != null && doodad.rotate90 ? Quaternion.Euler(0, 0, -90) :
                type == DoodadType.Parallax1 || type == DoodadType.ParallaxDecoration ? root.transform.rotation : Quaternion.identity;
            AddSprites(root, null, 0, null, null, rotation);
            if (type == DoodadType.SpawnPoint && prefab == Map.Instance.spawnPointPrefabReference.Asset)
            {
                // The normal spawn point has no sprite: native placement adds its temporary cage.
                var start = Parts.Count;
                AddSprites(Map.Instance.activeTheme.blockPrefabCageEmpty.gameObject, null, 0, null, null, Quaternion.identity);
                OffsetParts(start, new Vector2(-16, 16));
            }
            SortParts();
        }

        // Match the native isolated-tile artwork. Dirt/brick roots often contain placeholder sprites;
        // FirstFrame replaces them with these BlockPiece resources when the terrain is placed.
        private static void BuildTerrain(Block block)
        {
            Parts.Clear();
            if (block == null) return;
            var dirt = block as DirtBlock;
            var hut = block as HutScaffoldingBlock;
            var roof = block as ThatchRoofBlock;
            var wood = block as WoodenBackgroundBlock;
            var centreDepth = 0.01f + block.foregroundCentreZOffset;
            if (dirt != null)
            {
                if (block.health < 0)
                    AddPiece(dirt.backgroundPrefabs.allAloneEdges, block.forceCenterTileBackgroundMaterial, 12);
                else
                {
                    var brick = dirt as BrickBlock;
                    var statue = dirt as StatueBlock;
                    if (statue != null)
                        AddPiece(statue.blockPiecePrefabs, block.forceCenterTileForegroundMaterial, centreDepth,
                            new Vector2(48, 32));
                    else if (brick != null)
                        AddPiece(brick is BrickBlockBig ? brick.foregroundBrickPrefabs.topLeftCorner :
                            brick.foregroundBrickPrefabs.allAloneEdges, block.forceCenterTileForegroundMaterial, centreDepth);
                    else
                        AddPiece(dirt.foregroundPrefabs.solidShallows, block.forceCenterTileForegroundMaterial, centreDepth);
                    // Pipes and alien earth override the normal edge methods.
                    if (!(dirt is PipeBlock) && !(dirt is AlienEarthBlock))
                    {
                        var edges = dirt.foregroundPrefabs;
                        var material = block.forceEdgeForegroundMaterial;
                        var depth = brick != null ? 6 : 2;
                        AddPiece(brick != null ? edges.topEdges : edges.topEdgesOpen, material,
                            brick != null ? depth : Map.MapData.theme == LevelTheme.City ||
                                Map.MapData.theme == LevelTheme.America ? 0.4f : -3);
                        if (brick == null && dirt.addDecorations)
                        {
                            AddPiece(edges.leftEdgesOpen, material, -3);
                            AddPiece(edges.rightEdgesOpen, material, -3);
                        }
                        AddPiece(edges.leftEdges, material, depth);
                        AddPiece(edges.rightEdges, material, depth);
                        AddPiece(edges.bottomEdges, material, depth);
                    }
                }
            }
            else if (hut != null)
            {
                // Its isolated foreground tile is a magenta placeholder. Show native connected corners.
                if (block.health < 0)
                    AddPiece(hut.backgroundPrefabs.allAloneEdges, block.forceCenterTileBackgroundMaterial, 12);
                else
                {
                    var tiles = hut.foregroundBrickPrefabs;
                    var corners = new[] { tiles.topLeftCorner, tiles.topRightCorner,
                        tiles.bottomLeftCorner, tiles.bottomRightCorner };
                    for (var i = 0; i < corners.Length; i++)
                    {
                        var start = Parts.Count;
                        AddPiece(corners[i], block.forceCenterTileForegroundMaterial, centreDepth);
                        OffsetParts(start, new Vector2(i % 2 * 16, -(i / 2) * 16));
                    }
                }
            }
            else if (roof != null || wood != null)
            {
                AddSprites(block.gameObject, null, 0, null, block, Quaternion.identity);
                AddPiece(roof != null ? roof.blockPiecePrefabs : wood.blockPiecePrefabs,
                    block.forceCenterTileForegroundMaterial, centreDepth, roof != null ? new Vector2(16, 24) : new Vector2(16, 16));
            }
            else AddSprites(block.gameObject, null, 0, null, block, Quaternion.identity);
            SortParts();
        }

        private static void AddSprites(GameObject root, Material material, float depth,
            Vector2? lowerLeft, Block terrain, Quaternion rotation)
        {
            var bridge = terrain as BridgeWithGirders;
            var alienBridge = terrain as BridgeBlockAlien;
            var oilTank = terrain as World.OilTankBlock;
            var roof = terrain as RoofBlock;
            var placement = Matrix4x4.TRS(Vector3.zero, rotation, root.transform.localScale) * root.transform.worldToLocalMatrix;
            if (bridge != null)
                lowerLeft = bridge.GetComponent<SpriteSM>().lowerLeftPixel + new Vector2(0, 32);
            foreach (var sprite in root.GetComponentsInChildren<SpriteSM>(true))
            {
                if (terrain != null)
                {
                    if ((terrain is ThatchRoofBlock || terrain is WoodenBackgroundBlock) && sprite.gameObject == root) continue;
                }
                var renderer = sprite.GetComponent<Renderer>();
                if (renderer == null || !renderer.enabled || renderer.sharedMaterial == null) continue;
                var visible = true;
                for (var node = sprite.transform; node != null; node = node.parent)
                {
                    if (node.GetComponent<DoodadPiece>() != null || node.GetComponent<ReactionBubble>() != null ||
                        (node != sprite.transform && node.GetComponent<GibHolder>() != null) ||
                        node.GetComponent<Parachute>() != null ||
                        (terrain != null && (node.GetComponent<RealisticFlySimulatorClass>() != null ||
                        (bridge != null && node.GetComponent<BridgeUnderPiece>() != null) ||
                        (oilTank != null && (node == oilTank.oilAnim.transform || node == oilTank.oilAnimStart.transform))))) visible = false;
                    if (node == root.transform) break;
                    var randomChildren = node.parent.GetComponent<EnableRandomChildObject>();
                    var choice = randomChildren != null ? Array.IndexOf(randomChildren.childObects, node.gameObject) : -1;
                    if (choice > 0) visible = false;
                    if (!node.gameObject.activeSelf && choice != 0 && !(bridge != null &&
                        (node.gameObject == bridge.railingOnTheLeftHandSide || node.gameObject == bridge.railingOnTheRightHandSide))) visible = false;
                }
                if (!visible) continue;
                var texture = (material != null && sprite.gameObject == root ? material : renderer.sharedMaterial).mainTexture;
                if (texture == null || sprite.pixelDimensions.x <= 0 || sprite.pixelDimensions.y <= 0) continue;
                // Negative dimensions are native sprite mirroring, independent of Transform scale.
                var width = sprite.width != 0 ? sprite.width : sprite.pixelDimensions.x;
                var height = sprite.height != 0 ? sprite.height : sprite.pixelDimensions.y;
                var anchor = (int)sprite.anchor;
                var left = -(anchor % 3) * width * 0.5f;
                var bottom = -(2 - anchor / 3) * height * 0.5f;
                var transform = placement * sprite.transform.localToWorldMatrix;
                var a = transform.MultiplyPoint3x4(sprite.offset + new Vector3(left, bottom, 0));
                var b = transform.MultiplyPoint3x4(sprite.offset + new Vector3(left + width, bottom, 0));
                var c = transform.MultiplyPoint3x4(sprite.offset + new Vector3(left, bottom + height, 0));
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < 0.000001f) continue;
                var part = new Part();
                part.Texture = texture;
                part.Color = sprite.color;
                var pixel = lowerLeft.HasValue && sprite.gameObject == root ? lowerLeft.Value : sprite.lowerLeftPixel;
                if (alienBridge != null)
                {
                    if (sprite.gameObject == root) pixel.x = 0;
                    if (sprite == alienBridge.hangingSprite) pixel = new Vector2(0, 16);
                }
                if (roof != null && sprite == roof.roofTileDecoration) pixel.x = 0;
                var bleed = sprite.bleedCompensation;
                part.Uv = new Rect((pixel.x + bleed.x) / texture.width,
                    1f - (pixel.y - bleed.y) / texture.height,
                    (sprite.pixelDimensions.x - bleed.x * 2) / texture.width,
                    (sprite.pixelDimensions.y - bleed.y * 2) / texture.height);
                part.TopLeft = c;
                part.Right = b - a;
                part.Down = a - c;
                part.Depth = a.z + depth;
                AddPart(part);
            }
        }

        private static void AddPiece(BlockPiece[] prefabs, Material material, float depth)
        {
            AddPiece(prefabs, material, depth, null);
        }

        private static void AddPiece(BlockPiece[] prefabs, Material material, float depth, Vector2? lowerLeft)
        {
            var piece = Pick(prefabs, 0) as BlockPiece;
            if (piece == null) return;
            var root = piece.gameObject;
            AddSprites(root, material, depth, lowerLeft, null, Quaternion.identity);
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.GetComponent<SpriteSM>() != null || filter.sharedMesh == null) continue;
                var renderer = filter.GetComponent<Renderer>();
                if (renderer == null || !renderer.enabled) continue;
                var mat = material != null && filter.gameObject == root ? material : renderer.sharedMaterial;
                if (mat == null || mat.mainTexture == null) continue;
                var vertices = filter.sharedMesh.vertices;
                var uv = filter.sharedMesh.uv;
                // Native terrain pieces are rectangular quads, including rotated atlas UVs on side edges.
                if (vertices.Length != 4 || uv.Length != 4) continue;
                var rect = new Rect();
                for (var i = 0; i < vertices.Length; i++)
                {
                    vertices[i] = Vector3.Scale(root.transform.InverseTransformPoint(
                        filter.transform.TransformPoint(vertices[i])), root.transform.localScale);
                    uv[i] = Vector2.Scale(uv[i], mat.mainTextureScale) + mat.mainTextureOffset;
                    var v = vertices[i];
                    rect = i == 0 ? new Rect(v.x, v.y, 0, 0) : Rect.MinMaxRect(
                        Mathf.Min(rect.xMin, v.x), Mathf.Min(rect.yMin, v.y),
                        Mathf.Max(rect.xMax, v.x), Mathf.Max(rect.yMax, v.y));
                }
                var topLeft = Vector2.zero;
                var topRight = Vector2.zero;
                var bottomLeft = Vector2.zero;
                for (var i = 0; i < vertices.Length; i++)
                {
                    var v = vertices[i];
                    if (Mathf.Abs(v.x - rect.xMin) < 0.001f && Mathf.Abs(v.y - rect.yMax) < 0.001f) topLeft = uv[i];
                    if (Mathf.Abs(v.x - rect.xMax) < 0.001f && Mathf.Abs(v.y - rect.yMax) < 0.001f) topRight = uv[i];
                    if (Mathf.Abs(v.x - rect.xMin) < 0.001f && Mathf.Abs(v.y - rect.yMin) < 0.001f) bottomLeft = uv[i];
                }
                var part = new Part();
                part.Texture = mat.mainTexture;
                part.Color = Color.white;
                part.Depth = vertices[0].z + depth;
                var turned = Mathf.Abs(topRight.x - topLeft.x) < 0.001f;
                part.TopLeft = new Vector2(turned ? rect.xMax : rect.xMin, rect.yMax);
                part.Right = turned ? new Vector2(0, -rect.height) : new Vector2(rect.width, 0);
                part.Down = turned ? new Vector2(-rect.width, 0) : new Vector2(0, -rect.height);
                part.Uv = turned ? new Rect(topLeft.x, topLeft.y, bottomLeft.x - topLeft.x, topRight.y - topLeft.y) :
                    new Rect(bottomLeft.x, bottomLeft.y, topRight.x - topLeft.x, topLeft.y - bottomLeft.y);
                AddPart(part);
            }
        }

        private static void AddPart(Part part)
        {
            var a = part.TopLeft;
            var b = a + part.Right;
            var c = a + part.Down;
            var d = b + part.Down;
            var rect = Rect.MinMaxRect(Mathf.Min(a.x, b.x, c.x, d.x), Mathf.Min(a.y, b.y, c.y, d.y),
                Mathf.Max(a.x, b.x, c.x, d.x), Mathf.Max(a.y, b.y, c.y, d.y));
            if (rect.width <= 0 || rect.height <= 0) return;
            part.Rect = rect;
            Parts.Add(part);
        }

        private static void OffsetParts(int start, Vector2 offset)
        {
            for (var i = start; i < Parts.Count; i++)
            {
                var part = Parts[i];
                part.TopLeft += offset;
                part.Rect.position += offset;
                Parts[i] = part;
            }
        }

        private static void SortParts()
        {
            if (Parts.Count > 0) _bounds = Parts[0].Rect;
            foreach (var part in Parts)
                _bounds = Rect.MinMaxRect(Mathf.Min(_bounds.xMin, part.Rect.xMin), Mathf.Min(_bounds.yMin, part.Rect.yMin),
                    Mathf.Max(_bounds.xMax, part.Rect.xMax), Mathf.Max(_bounds.yMax, part.Rect.yMax));
            Parts.Sort(delegate(Part a, Part b) { return b.Depth.CompareTo(a.Depth); });
        }

        internal static void Release()
        {
            ClearClipboardCache();
            Parts.Clear();
            _theme = null;
            _tooltip = null;
            _prefab = null;
        }

        private static UnityEngine.Object Pick(UnityEngine.Object[] values, int variation)
        {
            return values == null || values.Length == 0 ? null : values[Mathf.Clamp(variation, 0, values.Length - 1)];
        }

        internal static UnityEngine.Object GetTerrainPrefab(TerrainType type)
        {
            var theme = Map.Instance.activeTheme;
            var shared = Map.Instance.sharedObjectsReference.Asset;
            switch (type)
            {
                case TerrainType.Earth: return theme.blockPrefabEarthTop;
                case TerrainType.Stone: return theme.blockPrefabBrickTop;
                case TerrainType.Bunker: return theme.blockPrefabBunker;
                case TerrainType.Bridge: return theme.blockPrefabBridge;
                case TerrainType.Bridge2: return theme.blockPrefabBridge2;
                case TerrainType.Ladder: return theme.ladderPrefabTopAlone;
                case TerrainType.BackgroundEarth: return theme.blockPrefabEarthBehind;
                case TerrainType.BigBlock: return theme.blockPrefabBigBlock;
                case TerrainType.BackgroundStone: return theme.blockPrefabBrickBehind;
                case TerrainType.BackgroundFactory: return theme.blockPrefabFactoryBehind;
                case TerrainType.BackgroundBunker: return theme.blockPrefabBunkerBehind;
                case TerrainType.FallingBlock: return theme.blockPrefabFalling;
                case TerrainType.Steel: return theme.blockPrefabSteel;
                case TerrainType.AlienEarth: return theme.blockPrefabAlienEarth;
                case TerrainType.AssMouth: return theme.blockPrefabAssMouth;
                case TerrainType.Barrel: return Pick(theme.blockPrefabBarrels, 0);
                case TerrainType.PropaneBarrel: return Pick(theme.blockPrefabBarrels, 2);
                case TerrainType.Wood: return Pick(theme.blockPrefabWood, 0);
                case TerrainType.Tyre: return theme.blockTyre;
                case TerrainType.Roof: return theme.blockRoof;
                case TerrainType.CaveRock: return theme.blockPrefabCaveRock;
                case TerrainType.WatchTower: return theme.blockWatchTower;
                case TerrainType.Beehive: return theme.blockBeeHive;
                case TerrainType.BackgroundBathroom: return theme.blockPrefabBathroomBehind;
                case TerrainType.BackgroundShaft: return theme.blockPrefabShaftBehind;
                case TerrainType.AlienEgg: return theme.blockAlienEgg;
                case TerrainType.Sand: return theme.blockPrefabSand;
                case TerrainType.Pipe: return theme.blockPrefabPipe;
                case TerrainType.BackgroundStoneDoodads: return theme.blockPrefabBrickBehind;
                case TerrainType.HutScaffolding: return theme.blockPrefabHutScaffolding;
                case TerrainType.FactoryRoof: return theme.blockPrefabFactoryRoof;
                case TerrainType.ThatchRoof: return theme.blockPrefabThatchRoof;
                case TerrainType.WoodBackground: return theme.blockPrefabWoodenBackground;
                case TerrainType.Statue: return theme.blockPrefabStatueBlock;
                case TerrainType.BuriedRocket: return theme.blockBuriedRocket;
                case TerrainType.AlienFlesh: return theme.blockPrefabAlienFlesh;
                case TerrainType.AlienExplodingFlesh: return theme.blockPrefabAlienExplodingFlesh;
                case TerrainType.AlienBarbShooter: return theme.blockPrefabAlienBarbShooter;
                case TerrainType.AlienLadder: return Pick(theme.alienLadderPrefabs, 0);
                case TerrainType.AlienBridge: return theme.blockPrefabBridgeAlien;
                case TerrainType.AlienEarthBehind: return theme.blockPrefabAlienEarthBehind;
                case TerrainType.AlienEggExplosive: return theme.explosiveAlienEgg;
                case TerrainType.CaveEarth: return theme.blockPrefabCaveEarth;
                case TerrainType.Skulls: return shared.skullsBlock;
                case TerrainType.Bones: return shared.bonesBlock;
                case TerrainType.Corpses: return shared.corpsesBlock;
                case TerrainType.HellEarth: return shared.hellDirt;
                case TerrainType.HellRock: return shared.hellRock;
                case TerrainType.BackgroundVent: return shared.ventBehindBlock;
                case TerrainType.Vault: return shared.vaultBlock;
                case TerrainType.BackgroundVault: return shared.vaultBehindBlock;
                case TerrainType.AlienDirt: return theme.blockPrefabAlienDirt;
                case TerrainType.SmallCage: return theme.smallCage;
                case TerrainType.DesertEarth: return theme.DesertEarth;
                case TerrainType.CityEarth: return theme.CityEarth;
                case TerrainType.SacredTemple: return theme.SacredTemple;
                case TerrainType.CityBrick: return theme.CityBrick;
                case TerrainType.DesertBrick: return theme.DesertBrick;
                case TerrainType.MetalBridge: return theme.MetalBridge;
                case TerrainType.SacredBridge: return theme.SacredBridge;
                case TerrainType.MetalLadder: return theme.MetalLadderPrefabTopAlone;
                case TerrainType.CityLadder: return theme.CityLadderPrefabTopAlone;
                case TerrainType.DesertLadder: return theme.DesertLadderPrefabTopAlone;
                case TerrainType.DesertBackgroundEarth: return theme.DesertBackgroundEarth;
                case TerrainType.SacredBigBlock: return theme.SacredBigBlock;
                case TerrainType.DesertBackgroundBrick: return theme.DesertBackgroundBrick;
                case TerrainType.CityBackgroundBrick: return theme.CityBackgroundBrick;
                case TerrainType.CityAssMouth: return theme.CityAssMouth;
                case TerrainType.DesertRoof: return theme.DesertRoof;
                case TerrainType.DesertCaveRock: return theme.DesertCaveRock;
                case TerrainType.DesertCaveEarth: return theme.DesertCaveEarth;
                case TerrainType.MetalBridge2: return theme.MetalBridge2;
                case TerrainType.DesertSand: return theme.DesertSand;
                case TerrainType.Quicksand: return theme.Quicksand;
                case TerrainType.OilPipe: return theme.OilPipe;
                case TerrainType.CityRoad: return theme.CityRoad;
                case TerrainType.DesertOilBarrel: return theme.DesertOilBarrel;
                case TerrainType.OilTank: return theme.OilTank;
                case TerrainType.DesertRoofRed: return theme.DesertRoofRed;
                case TerrainType.TentRoof: return theme.DesertTent;
                case TerrainType.Sandbag: return theme.SandbagBlockTop;
                case TerrainType.SacredTempleGold: return shared.SacredTempleGold;
                case TerrainType.Metal: return shared.metalBlock;
                default: return null;
            }
        }

        internal static UnityEngine.Object GetPrefab(DoodadType type, int variation)
        {
            variation = Mathf.Max(0, variation);
            var map = Map.Instance;
            var theme = map.activeTheme;
            var shared = map.sharedObjectsReference.Asset;
            switch (type)
            {
                case DoodadType.Cage: return theme.blockPrefabCage;
                case DoodadType.CageEmpty: return theme.blockPrefabCageEmpty;
                case DoodadType.CheckPoint: return theme.checkPointPrefab;
                case DoodadType.PureEvil: return Pick(new UnityEngine.Object[] { theme.satan, theme.conradBroneBanks, theme.mookGeneral }, variation);
                case DoodadType.Mook: return Pick(new UnityEngine.Object[] {
                    theme.mook, theme.mookSuicide, theme.mookRiotShield, theme.mookBigGuy, theme.mookScout,
                    theme.mookDog, theme.mookArmoured, theme.mookGrenadier, theme.mookBazooka, theme.mookNinja,
                    theme.mookJetpack, theme.mookXenomorphBrainbox, theme.skinnedMook, theme.sandbag,
                    theme.mookJetpackBazooka, theme.snake, theme.mookAlarmist, theme.mookStrong, shared.treasureMook,
                    shared.mookBigGuyStrong, theme.mookBigGuyElite, theme.mookScientist, shared.mechBrown, theme.mookSuicideBigGuy }, variation);
                case DoodadType.Alien: return Pick(new UnityEngine.Object[] { theme.alienFaceHugger, theme.alienXenomorph,
                    theme.alienBrute, theme.alienBaneling, theme.alienMosquito }, variation);
                case DoodadType.Vehicle: return Pick(new UnityEngine.Object[] { theme.mookTankRockets, theme.mookTankMookLauncher,
                    theme.mookTruck, theme.mookKopter != null ? theme.mookKopter : theme.mookTruck,
                    theme.mookDrillCarrier, theme.mookArtilleryTruck, theme.mookClonePod,
                    theme.mookBlimp, theme.mookTankCannon, shared.mookMotorBike, shared.mookMotorBikeNuclear,
                    shared.mookDumpTruck, !GameModeController.IsInHardMode() ? theme.mookTruck :
                        Map.woodBlockCount % 3 == 1 ? (UnityEngine.Object)shared.mookDumpTruck : theme.mookTankCannon }, variation);
                case DoodadType.Animal: return Pick(theme.animals, variation);
                case DoodadType.Miniboss: return Pick(new UnityEngine.Object[] { theme.mookMammothTank, theme.mookKopterMiniBoss,
                    theme.mookDolfLundgren, theme.mookKopterMammoth, theme.goliathMech }, variation);
                case DoodadType.MookDoor: return Pick(theme.mookDoorPrefabs, variation);
                case DoodadType.OutdoorDoodad: return Pick(theme.outdoorDoodads, variation);
                case DoodadType.IndoorDoodad: return Pick(theme.indoorDoodads, variation);
                case DoodadType.TreeBushes: return Pick(theme.treeBushes, variation);
                case DoodadType.Tree: return Pick(theme.trees, variation);
                case DoodadType.Parallax3: return Pick(theme.parallax3, variation);
                case DoodadType.Parallax2: return Pick(theme.parallax2, variation);
                case DoodadType.Parallax1: return Pick(theme.parallax1, variation);
                case DoodadType.Cloud: return Pick(theme.parallaxCloudDoodads, variation);
                case DoodadType.TreeBackground: return Pick(theme.treesBackground, variation);
                case DoodadType.TreeBushBackground: return Pick(theme.treeBushesBackground, variation);
                case DoodadType.Trap: return Pick(theme.trapDoodads, variation);
                case DoodadType.Fence: return Pick(theme.fenceDoodads, variation);
                case DoodadType.Pole: return Pick(theme.poleDoodads, variation);
                case DoodadType.Switch: return Pick(theme.switchPrefab, variation);
                case DoodadType.Alarm: return Pick(theme.alarmDoodads, variation);
                case DoodadType.Door: return Pick(theme.doorDoodads, variation);
                case DoodadType.Scaffolding: return Pick(theme.scaffoldingForegroundDoodads, variation);
                case DoodadType.ScaffoldingBackground: return Pick(theme.scaffoldingBackgroundDoodads, variation);
                case DoodadType.HangingDoodads: return Pick(theme.hangingDoodads, variation);
                case DoodadType.TerrainRotators: return Pick(theme.terrainHelpers, variation);
                case DoodadType.WaterSource: return Pick(theme.waterSourceDoodads, variation);
                case DoodadType.VerticalCheckPoint: return theme.verticalCheckpointPrefab;
                case DoodadType.HorizontalCheckPoint: return theme.horizontalCheckpointPrefab;
                case DoodadType.SpawnPoint: return variation == 1 ? map.spawnPointInvisiblePrefabReference.Asset : map.spawnPointPrefabReference.Asset;
                case DoodadType.CheckPointRunHorizontal: return variation == 0 ? theme.checkPointRunHorizontalPrefab : theme.checkPointRunHorizontalFastPrefab;
                case DoodadType.CheckPointRunVertical: return variation == 0 ? theme.checkPointRunVerticalPrefab : theme.checkPointRunVerticalFastPrefab;
                case DoodadType.CheckPointRunDescent: return variation == 0 ? theme.checkPointRunDescentPrefab : theme.checkPointRunDescentFastPrefab;
                case DoodadType.Signpost: return theme.signPostDoodad;
                case DoodadType.PureEvilDecor: return Pick(theme.pureEvilDecor, variation);
                case DoodadType.TreeFoliageBackground: return Pick(theme.foliageBackground, variation);
                case DoodadType.Villager: return Pick(theme.villager1, variation);
                case DoodadType.Zipline: return Pick(theme.ziplineDoodads, variation);
                case DoodadType.AlienGiantSandWorm: return Pick(new UnityEngine.Object[] { shared.alienMinibossSandWorm,
                    shared.alienSandWormFacehuggerSpitter, shared.alienSandWormFacehuggerSpitterBehind,
                    shared.alienGiantSandWorm, shared.alienGiantSandWorm, shared.alienGiantSandWormBoss }, variation);
                case DoodadType.AlienSpawner: return Pick(shared.alienSpawnerPrefabs, variation);
                case DoodadType.Crate: return Pick(theme.crateDoodads, variation);
                case DoodadType.WallOfGuns: return Pick(theme.wallOfGuns, variation);
                case DoodadType.Elevator: return Pick(theme.elevators, variation);
                case DoodadType.ExpendabrosBoss: return Pick(new UnityEngine.Object[] { theme.expendabrosBoss, theme.expendabrosBossStation,
                    theme.expendabrosBossRailHorizontal, theme.expendabrosExplosionChase, theme.expendabrosBossRailVertical }, variation);
                case DoodadType.BackgroundWindowFactory: return Pick(theme.backgroundwindowsFactory, variation);
                case DoodadType.BackgroundWindowStone: return Pick(theme.backgroundwindowsStone, variation);
                case DoodadType.PetrolTanker: return theme.petrolTanker;
                case DoodadType.TreeBushForeground: return Pick(theme.treeBushesForeground, variation);
                case DoodadType.ExperimentalTerrainBoss: return theme.verticalBossMachine;
                case DoodadType.QuickTrigger: return Pick(shared.triggerObjects, variation);
                case DoodadType.TutorialObject: return Pick(shared.tutorialObjects, variation);
                case DoodadType.VillagerCaptured: return Pick(theme.capturedVillagers, variation);
                case DoodadType.TrapAlien: return Pick(theme.alienTrapDoodads, variation);
                case DoodadType.AmmoCrate: return Pick(new UnityEngine.Object[] { theme.crateAmmo, shared.crateTimeCop,
                    shared.crateRCCar, shared.crateAirstrike, shared.crateMechDrop, shared.crateAlienPheromonesDrop,
                    shared.crateSteroids, shared.cratePiggy, shared.cratePerk, shared.crateDollars, shared.crateRevive, shared.crateDamage }, variation);
                case DoodadType.CaveParallax1: return Pick(theme.caveParallax1, variation);
                case DoodadType.CaveParallax2: return Pick(theme.caveParallax2, variation);
                case DoodadType.CaveParallax3: return Pick(theme.caveParallax3, variation);
                case DoodadType.Boulder: return Pick(theme.boulders, variation);
                case DoodadType.AlienFronds: return Pick(theme.alienFronds, variation);
                case DoodadType.AlienTurrets: return Pick(theme.alienTurrets, variation);
                case DoodadType.AlienBackgroundDecoration: return Pick(theme.alienBackgroundDecorations, variation);
                case DoodadType.AlienBoss: return variation == 0 ? shared.alienSlugBoss : shared.alienHeartBoss;
                case DoodadType.AlienDoor: return Pick(theme.alienDoorPrefabs, variation);
                case DoodadType.AlienCage: return theme.blockPrefabAlienCage;
                case DoodadType.AlienTerrainDecoration: return Pick(theme.decorationAlienTerrain, variation);
                case DoodadType.Effects: return Pick(shared.effects, variation);
                case DoodadType.QuickTriggerAliens: return Pick(shared.triggerAlienObjects, variation);
                case DoodadType.HellBoss: return variation == 0 ? (UnityEngine.Object)shared.satanMiniboss : shared.satanMegaBoss;
                case DoodadType.HellEnemy: return Pick(shared.hellEnemies, variation);
                case DoodadType.CheckPointAirdrop: return variation == 0 ? shared.checkPointAirdropHighPrefab : shared.checkPointAirdropLowPrefab;
                case DoodadType.BackgroundWindowVault: return Pick(shared.backgroundwindowsVault, variation);
                case DoodadType.VentDoodad: return Pick(shared.ventDoodads, variation);
                case DoodadType.BackgroundPiecesAlien: return Pick(shared.backgroundPiecesAlien, variation);
                case DoodadType.Fog: return Pick(shared.caveFog, variation);
                case DoodadType.HellDecoration: return Pick(theme.hellDecorations, variation);
                case DoodadType.ParallaxDecoration: return Pick(theme.parallaxDecorations, variation);
                case DoodadType.QuickTriggerHell: return Pick(shared.triggerHellObjects, variation);
                case DoodadType.HellFog: return Pick(shared.hellFog, variation);
                case DoodadType.HellTurrets: return Pick(shared.hellTurrets, variation);
                case DoodadType.BackgroundWindowCity: return Pick(shared.backgroundwindowsCity, variation);
                case DoodadType.LightFog: return Pick(shared.lightFog, variation);
                case DoodadType.ForceFieldHell: return shared.forceFieldWorldDestroyer;
                case DoodadType.SetpieceBackground: return shared.finalBossBackgroundPortal;
                case DoodadType.SafeArea: return shared.safeAreaDoodad;
                case DoodadType.SandstormDebris: return Pick(shared.sandstormDebris, variation);
                case DoodadType.CityBackgroundProp: return Pick(shared.cityBackgroundProps, variation);
                case DoodadType.RefugeeProps: return Pick(shared.refugeeProps, variation);
                case DoodadType.ShopProps: return Pick(shared.shopProps, variation);
                case DoodadType.ExtraExplosives: return Pick(shared.extraExplosives, variation);
                case DoodadType.DesertParallax: return Pick(shared.desertParallax, variation);
                case DoodadType.DesertParallaxFiller: return Pick(shared.desertParallaxFiller, variation);
                case DoodadType.BackgroundTrench: return Pick(shared.backgroundTrench, variation);
                case DoodadType.RoguelikeBonusSpawnPoint:
                    if (!ProcGenGameMode.isEnabled && !ProcGenGameMode.ProcGenTestBuild) return null;
                    switch (ProcGenGameMode.chosenAdvantageType)
                    {
                        case SelectStartingAdvantage.AdvantageType.None: return shared.roguelikeBonusSpawnPoint;
                        case SelectStartingAdvantage.AdvantageType.Dollars: return Pick(shared.shopProps, 2);
                        case SelectStartingAdvantage.AdvantageType.FreeLife: return theme.blockPrefabCage;
                        case SelectStartingAdvantage.AdvantageType.Perk: return shared.cratePerk;
                        default: return null;
                    }
                case DoodadType.Agents: return Pick(shared.agents, variation);
                case DoodadType.ZoomAreas: return Pick(shared.shopZoomAreas, variation);
                case DoodadType.BackgroundTemple: return Pick(shared.backgroundTemple, variation);
                case DoodadType.DesertFog: return Pick(shared.desertFog, variation);
                default: return null;
            }
        }
    }

    [HarmonyPatch(typeof(LevelEditorGUI), "ShowDoodadMenu")]
    internal static class EditorDoodadSelectionPatch
    {
        private static void Prefix(DoodadInfo ___hoverDoodadInfo, DoodadType ___curDoodadType,
            ref int ___curDoodadVariation)
        {
            // The native type button creates its placement template before changing the selected type.
            // Sync that temporary template so the variant row reads the newly selected type's count.
            if (___hoverDoodadInfo == null || ___hoverDoodadInfo.type == ___curDoodadType) return;
            var count = Map.Instance.GetDoodadVariationAmount(___curDoodadType);
            if (___curDoodadVariation >= count) ___curDoodadVariation = -1;
            ___hoverDoodadInfo.type = ___curDoodadType;
            ___hoverDoodadInfo.variation = ___curDoodadVariation;
        }
    }
}
