using System;
using System.Collections.Generic;
using Rootbound.Core;
using Rootbound.Enemies;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Rootbound.World
{
    /// <summary>
    /// Costruisce fisicamente geometria 2D, piattaforme, ancore radici, nemici e decorazioni
    /// a partire da un RoomBlueprint generato da ForestRunGenerator.
    /// </summary>
    public sealed class RoomBuilder : MonoBehaviour
    {
        private GameObject _roomRoot;

        public Bounds CurrentRoomBounds { get; private set; }
        public List<EnemyBase> SpawnedEnemies { get; } = new List<EnemyBase>();
        public List<RoomExitDoor> SpawnedDoors { get; } = new List<RoomExitDoor>();
        public List<TreasureChest> SpawnedChests { get; } = new List<TreasureChest>();
        public RootGuardianBoss SpawnedBoss { get; private set; }
        public InteractableStation MerchantStation { get; private set; }

        public void ClearRoom()
        {
            SpawnedEnemies.Clear();
            SpawnedDoors.Clear();
            SpawnedChests.Clear();
            SpawnedBoss = null;
            MerchantStation = null;
            if (_roomRoot != null)
            {
                _roomRoot.SetActive(false);
                Destroy(_roomRoot);
                _roomRoot = null;
            }
        }

        public void BuildRoom(
            RoomBlueprint bp,
            RootboundArtLibrary art,
            Transform playerTransform,
            Action<TreasureChest> onChestOpened,
            Action<RoomExitSpec> onDoorEntered,
            Action onMerchantInteract)
        {
            ClearRoom();

            _roomRoot = new GameObject($"Room_Stage{bp.StageIndex}_{bp.Type}");
            CurrentRoomBounds = new Bounds(new Vector3(bp.Width * 0.5f, bp.Height * 0.5f, 0f), new Vector3(bp.Width, bp.Height, 10f));

            // Terreno solido
            foreach (PlatformSpec g in bp.SolidGrounds)
            {
                CreateSolidGroundBlock(g.Bounds, art, _roomRoot.transform);
            }

            // Muri laterali invisibili/pietra per contenere la stanza
            CreateWallBlock(new Rect(-1f, 0f, 1f, bp.Height + 4f), art, _roomRoot.transform);
            CreateWallBlock(new Rect(bp.Width, 0f, 1f, bp.Height + 4f), art, _roomRoot.transform);

            // Piattaforme one-way in legno
            foreach (PlatformSpec p in bp.OneWayPlatforms)
            {
                CreateOneWayPlatform(p.Bounds, art, _roomRoot.transform);
            }

            // Spine (Hazard)
            foreach (Rect hz in bp.HazardZones)
            {
                CreateHazardZone(hz, art, _roomRoot.transform);
            }

            // Decorazioni ambientali (alberi sullo sfondo stanza e funghi luminosi)
            SpawnAmbientDecorations(bp, art, _roomRoot.transform);

            // Ancore Potere delle Radici
            foreach (Vector2 anchorPos in bp.RootAnchors)
            {
                SpawnRootAnchor(anchorPos, art, _roomRoot.transform);
            }

            // Interruttore naturale + ponte segreto
            if (bp.NaturalSwitchPos.HasValue && bp.SecretBridge != null)
            {
                GameObject bridge = CreateOneWayPlatform(bp.SecretBridge.Bounds, art, _roomRoot.transform, useBridgeTile: true);
                var swGo = new GameObject("NaturalSwitch");
                swGo.transform.SetParent(_roomRoot.transform, false);
                swGo.transform.position = bp.NaturalSwitchPos.Value;
                var sw = swGo.AddComponent<NaturalSwitch>();
                sw.Initialize(art, bridge);
            }

            // Forziere premio
            if (bp.ChestPos.HasValue)
            {
                var chestGo = new GameObject("TreasureChest");
                chestGo.transform.SetParent(_roomRoot.transform, false);
                chestGo.transform.position = bp.ChestPos.Value;
                var chest = chestGo.AddComponent<TreasureChest>();
                chest.Initialize(art, bp.ChestGrantsRelic, onChestOpened);
                SpawnedChests.Add(chest);
            }

            // Mercante in-run
            if (bp.MerchantPos.HasValue)
            {
                var mGo = new GameObject("ForestMerchant");
                mGo.transform.SetParent(_roomRoot.transform, false);
                mGo.transform.position = bp.MerchantPos.Value;
                var sr = mGo.AddComponent<SpriteRenderer>();
                sr.sortingLayerName = RootboundLayers.SortProps;
                sr.sortingOrder = 5;
                var anim = mGo.AddComponent<Visuals.SpriteSheetAnimator>();
                if (art != null && art.merchantNpcFrames != null) anim.PlayLoop(art.merchantNpcFrames, 3f);

                MerchantStation = mGo.AddComponent<InteractableStation>();
                MerchantStation.Initialize("Mercante Errante", "[E] Apri Negozio", onMerchantInteract);
            }

            // Nemici
            foreach (EnemySpawnSpec sp in bp.Enemies)
            {
                EnemyBase enemy = SpawnEnemy(sp, art, playerTransform, _roomRoot.transform);
                if (enemy != null) SpawnedEnemies.Add(enemy);
            }

            // Boss: Guardiano delle Radici
            if (bp.SpawnBoss)
            {
                var bossGo = new GameObject("RootGuardianBoss");
                bossGo.transform.SetParent(_roomRoot.transform, false);
                bossGo.transform.position = new Vector3(bp.Width - 7f, 2f, 0f);
                var boss = bossGo.AddComponent<RootGuardianBoss>();
                boss.InitializeEnemy(art, playerTransform, RootGuardianBoss.DefaultBossMaxHp, 15, 12);
                boss.ConfigureArenaBounds(1f, bp.Width - 1f, 2f);
                boss.OnPhaseTwoEntered += () =>
                {
                    SpawnRootAnchor(new Vector2(bp.Width * 0.5f, 10.6f), art, _roomRoot != null ? _roomRoot.transform : null);
                };
                SpawnedBoss = boss;
                SpawnedEnemies.Add(boss);
            }

            // Porte d'uscita
            int exitCount = bp.Exits.Count;
            for (int i = 0; i < exitCount; i++)
            {
                float x = exitCount == 1 ? bp.Width - 3.5f : (bp.Width - 7.2f + i * 3.8f);
                float y = bp.SolidGrounds.Count > 0 ? bp.SolidGrounds[bp.SolidGrounds.Count - 1].Bounds.yMax : 2f;
                // Usa l'altezza dell'ultimo blocco solido vicino a destra
                for (int g = 0; g < bp.SolidGrounds.Count; g++)
                {
                    Rect r = bp.SolidGrounds[g].Bounds;
                    if (x >= r.xMin && x <= r.xMax) y = r.yMax;
                }

                var doorGo = new GameObject($"ExitDoor_{i}");
                doorGo.transform.SetParent(_roomRoot.transform, false);
                doorGo.transform.position = new Vector3(x, y, 0f);
                var door = doorGo.AddComponent<RoomExitDoor>();
                door.Initialize(art, bp.Exits[i], onDoorEntered);
                SpawnedDoors.Add(door);
            }
        }

        public static GameObject CreateSolidGroundBlock(Rect bounds, RootboundArtLibrary art, Transform parent)
        {
            var block = new GameObject($"Ground_{bounds.xMin:F0}_{bounds.yMin:F0}");
            if (parent != null) block.transform.SetParent(parent, false);
            block.layer = RootboundLayers.Ground;
            block.transform.position = new Vector3(bounds.center.x, bounds.center.y, 0f);

            var col = block.AddComponent<BoxCollider2D>();
            col.size = bounds.size;

            int cols = Mathf.Max(1, Mathf.RoundToInt(bounds.width));
            int rows = Mathf.Max(1, Mathf.RoundToInt(bounds.height));
            float startX = -bounds.width * 0.5f + 0.5f;
            float startY = -bounds.height * 0.5f + 0.5f;

            for (int ry = 0; ry < rows; ry++)
            {
                bool isTop = (ry == rows - 1);
                for (int rx = 0; rx < cols; rx++)
                {
                    var tileGo = new GameObject();
                    tileGo.transform.SetParent(block.transform, false);
                    tileGo.transform.localPosition = new Vector3(startX + rx, startY + ry, 0f);
                    var sr = tileGo.AddComponent<SpriteRenderer>();
                    sr.sortingLayerName = RootboundLayers.SortTiles;
                    sr.sortingOrder = isTop ? 2 : 1;
                    if (art != null)
                    {
                        if (isTop && art.grassTopTiles != null && art.grassTopTiles.Length > 0)
                        {
                            sr.sprite = art.grassTopTiles[(rx + ry) % art.grassTopTiles.Length];
                        }
                        else if (art.dirtTiles != null && art.dirtTiles.Length > 0)
                        {
                            sr.sprite = art.dirtTiles[(rx * 3 + ry) % art.dirtTiles.Length];
                        }
                    }
                }
            }

            return block;
        }

        public static GameObject CreateWallBlock(Rect bounds, RootboundArtLibrary art, Transform parent)
        {
            var wall = new GameObject($"Wall_{bounds.xMin:F0}");
            if (parent != null) wall.transform.SetParent(parent, false);
            wall.layer = RootboundLayers.Ground;
            wall.transform.position = new Vector3(bounds.center.x, bounds.center.y, 0f);

            var col = wall.AddComponent<BoxCollider2D>();
            col.size = bounds.size;

            int rows = Mathf.Max(1, Mathf.RoundToInt(bounds.height));
            float startY = -bounds.height * 0.5f + 0.5f;
            for (int ry = 0; ry < rows; ry++)
            {
                var tileGo = new GameObject();
                tileGo.transform.SetParent(wall.transform, false);
                tileGo.transform.localPosition = new Vector3(0f, startY + ry, 0f);
                var sr = tileGo.AddComponent<SpriteRenderer>();
                sr.sprite = art != null ? art.stoneWallTile : null;
                sr.sortingLayerName = RootboundLayers.SortTiles;
                sr.sortingOrder = 2;
            }
            return wall;
        }

        public static GameObject CreateOneWayPlatform(Rect bounds, RootboundArtLibrary art, Transform parent, bool useBridgeTile = false)
        {
            var plat = new GameObject($"OneWayPlat_{bounds.xMin:F0}_{bounds.yMin:F0}");
            if (parent != null) plat.transform.SetParent(parent, false);
            plat.layer = RootboundLayers.OneWayPlatform;
            plat.transform.position = new Vector3(bounds.center.x, bounds.center.y, 0f);

            var col = plat.AddComponent<BoxCollider2D>();
            col.size = bounds.size;
            col.usedByEffector = true;

            var eff = plat.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.useColliderMask = false;
            eff.surfaceArc = 180f;

            int cols = Mathf.Max(1, Mathf.RoundToInt(bounds.width));
            float startX = -bounds.width * 0.5f + 0.5f;
            for (int rx = 0; rx < cols; rx++)
            {
                var tileGo = new GameObject();
                tileGo.transform.SetParent(plat.transform, false);
                tileGo.transform.localPosition = new Vector3(startX + rx, bounds.height * 0.5f - (art != null ? (useBridgeTile ? art.bridgeTile : art.woodPlatformTile).bounds.max.y : 0f), 0f);
                var sr = tileGo.AddComponent<SpriteRenderer>();
                sr.sprite = art != null ? (useBridgeTile ? art.bridgeTile : art.woodPlatformTile) : null;
                sr.sortingLayerName = RootboundLayers.SortTiles;
                sr.sortingOrder = 3;
            }
            return plat;
        }

        private static void CreateHazardZone(Rect bounds, RootboundArtLibrary art, Transform parent)
        {
            var hz = new GameObject($"Thorns_{bounds.xMin:F0}");
            hz.transform.SetParent(parent, false);
            hz.transform.position = new Vector3(bounds.center.x, bounds.yMin, 0f);
            var spikes = hz.AddComponent<HazardSpikes>();
            spikes.Initialize(bounds.size);

            int cols = Mathf.Max(1, Mathf.RoundToInt(bounds.width));
            float startX = -bounds.width * 0.5f + 0.5f;
            for (int rx = 0; rx < cols; rx++)
            {
                var tileGo = new GameObject();
                tileGo.transform.SetParent(hz.transform, false);
                tileGo.transform.localPosition = new Vector3(startX + rx, 0.5f, 0f);
                var sr = tileGo.AddComponent<SpriteRenderer>();
                sr.sprite = art != null ? art.thornsHazardTile : null;
                sr.sortingLayerName = RootboundLayers.SortProps;
                sr.sortingOrder = 4;
            }
        }

        private static void SpawnAmbientDecorations(RoomBlueprint bp, RootboundArtLibrary art, Transform parent)
        {
            if (art == null) return;

            for (float x = 4f; x < bp.Width - 3f; x += 7.5f)
            {
                float floorY = FindSurfaceY(bp, x);
                if (floorY < 1.5f) continue;

                var treeGo = new GameObject("BgTreeProp");
                treeGo.transform.SetParent(parent, false);
                treeGo.transform.position = new Vector3(x, floorY, 0f);
                treeGo.transform.localScale = Vector3.one * 1.35f;
                var sr = treeGo.AddComponent<SpriteRenderer>();
                sr.sprite = art.treeBgProp;
                sr.color = new Color(0.75f, 0.85f, 0.78f, 0.9f);
                sr.sortingLayerName = RootboundLayers.SortMidground;
                sr.sortingOrder = 2;

                var mushGo = new GameObject("MushroomGlow");
                mushGo.transform.SetParent(parent, false);
                mushGo.transform.position = new Vector3(x + 1.4f, floorY, 0f);
                var msr = mushGo.AddComponent<SpriteRenderer>();
                msr.sprite = art.mushroomGlow;
                msr.sortingLayerName = RootboundLayers.SortProps;
                msr.sortingOrder = 2;

                var light = mushGo.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Point;
                light.color = new Color(0.32f, 0.98f, 0.7f, 1f);
                light.intensity = 0.7f;
                light.pointLightOuterRadius = 3.0f;
            }
        }

        private static float FindSurfaceY(RoomBlueprint bp, float x)
        {
            for (int i = 0; i < bp.SolidGrounds.Count; i++)
            {
                Rect r = bp.SolidGrounds[i].Bounds;
                if (x >= r.xMin + 1f && x <= r.xMax - 1f && r.yMax >= 1.9f)
                {
                    return r.yMax;
                }
            }
            return -1f;
        }

        private static void SpawnRootAnchor(Vector2 pos, RootboundArtLibrary art, Transform parent)
        {
            var go = new GameObject("RootAnchor");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var anchor = go.AddComponent<RootAnchor>();
            anchor.Initialize(art);
        }

        private static EnemyBase SpawnEnemy(EnemySpawnSpec spec, RootboundArtLibrary art, Transform playerTransform, Transform parent)
        {
            var go = new GameObject($"Enemy_{spec.Kind}");
            go.transform.SetParent(parent, false);
            go.transform.position = spec.Position;

            EnemyBase enemy = spec.Kind switch
            {
                EnemyKind.MossSlime => go.AddComponent<MossSlimeEnemy>(),
                EnemyKind.CorruptWolf => go.AddComponent<CorruptWolfEnemy>(),
                EnemyKind.CarnivorousPlant => go.AddComponent<CarnivorousPlantEnemy>(),
                _ => go.AddComponent<MossSlimeEnemy>()
            };

            int coins = spec.Kind == EnemyKind.CorruptWolf ? 3 : 2;
            int seeds = spec.Kind == EnemyKind.MossSlime ? 1 : 2;
            enemy.InitializeEnemy(art, playerTransform, spec.Hp, coins, seeds);
            return enemy;
        }
    }
}
