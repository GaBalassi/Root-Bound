using System;
using System.Collections.Generic;
using Rootbound.Core;
using UnityEngine;

namespace Rootbound.World
{
    public enum EnemyKind
    {
        MossSlime,
        CorruptWolf,
        CarnivorousPlant
    }

    public sealed class RoomExitSpec
    {
        public string Label { get; }
        public RoomType TargetType { get; }
        public bool IsHardRoute { get; }

        public RoomExitSpec(string label, RoomType targetType, bool isHardRoute)
        {
            Label = label;
            TargetType = targetType;
            IsHardRoute = isHardRoute;
        }
    }

    public sealed class PlatformSpec
    {
        public Rect Bounds { get; }
        public bool IsOneWay { get; }

        public PlatformSpec(float x, float y, float w, float h, bool oneWay)
        {
            Bounds = new Rect(x, y, w, h);
            IsOneWay = oneWay;
        }
    }

    public sealed class EnemySpawnSpec
    {
        public EnemyKind Kind { get; }
        public Vector2 Position { get; }
        public int Hp { get; }

        public EnemySpawnSpec(EnemyKind kind, Vector2 position, int hp)
        {
            Kind = kind;
            Position = position;
            Hp = hp;
        }
    }

    public sealed class RoomBlueprint
    {
        public int StageIndex { get; set; }
        public int VariantIndex { get; set; }
        public string Title { get; set; }
        public RoomType Type { get; set; }
        public float Width { get; set; } = 36f;
        public float Height { get; set; } = 16f;
        public Vector2 PlayerSpawn { get; set; } = new Vector2(3f, 2f);
        public List<PlatformSpec> SolidGrounds { get; } = new List<PlatformSpec>();
        public List<PlatformSpec> OneWayPlatforms { get; } = new List<PlatformSpec>();
        public List<Rect> HazardZones { get; } = new List<Rect>();
        public List<Vector2> RootAnchors { get; } = new List<Vector2>();
        public Vector2? NaturalSwitchPos { get; set; }
        public PlatformSpec SecretBridge { get; set; }
        public Vector2? ChestPos { get; set; }
        public bool ChestGrantsRelic { get; set; }
        public Vector2? MerchantPos { get; set; }
        public bool SpawnBoss { get; set; }
        public List<EnemySpawnSpec> Enemies { get; } = new List<EnemySpawnSpec>();
        public List<RoomExitSpec> Exits { get; } = new List<RoomExitSpec>();
    }

    /// <summary>
    /// Generatore seedato della Foresta Antica con tre varianti per ogni tipo di stanza e scelte di percorso.
    /// </summary>
    public static class ForestRunGenerator
    {
        public static RoomBlueprint BuildStage(int stageIndex, RoomType chosenType, int runSeed)
        {
            int combinedSeed;
            unchecked
            {
                uint hash = (uint)runSeed * 2654435761u;
                hash ^= (uint)(stageIndex * 7919 + (int)chosenType * 313);
                hash ^= hash >> 16;
                hash *= 2246822519u;
                hash ^= hash >> 13;
                combinedSeed = (int)hash;
            }
            var rng = new System.Random(combinedSeed);
            int variant = rng.Next(0, 3);

            return stageIndex switch
            {
                1 => BuildEntranceStage(rng, variant),
                2 => chosenType == RoomType.EliteCombat ? BuildEliteDenStage(rng, variant) : BuildParkourStage(rng, variant),
                3 => chosenType == RoomType.SecretRoots ? BuildSecretRootsStage(rng, variant) : BuildMerchantStage(rng, variant),
                4 => BuildPreBossStage(rng, variant),
                _ => BuildBossArenaStage()
            };
        }

        private static RoomBlueprint BuildEntranceStage(System.Random rng, int variant)
        {
            return variant switch
            {
                1 => BuildEntranceVariantGap(rng),
                2 => BuildEntranceVariantTerraces(rng),
                _ => BuildEntranceVariantClassic(rng)
            };
        }

        private static RoomBlueprint BuildEntranceVariantClassic(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 1,
                VariantIndex = 0,
                Title = "Radura d'Ingresso",
                Type = RoomType.Entrance,
                Width = 36f,
                Height = 16f,
                PlayerSpawn = new Vector2(3f, 2f),
                ChestPos = new Vector2(18f, 6.2f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 36f, 2f, false));
            bp.OneWayPlatforms.Add(new PlatformSpec(8f, 4.2f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(15.5f, 5.5f, 5.5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(24f, 4.2f, 5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(12.5f, 7.6f));
            bp.RootAnchors.Add(new Vector2(22.5f, 7.5f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(13f + rng.Next(0, 3), 2f), 28));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(20f + rng.Next(0, 3), 2f), 28));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(27f, 2f), 38));

            AddStageOneExits(bp);
            return bp;
        }

        private static RoomBlueprint BuildEntranceVariantGap(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 1,
                VariantIndex = 1,
                Title = "Radura del Fosso",
                Type = RoomType.Entrance,
                Width = 38f,
                Height = 17f,
                PlayerSpawn = new Vector2(3f, 2f),
                ChestPos = new Vector2(17.5f, 5.7f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 13f, 2f, false));
            bp.SolidGrounds.Add(new PlatformSpec(13f, 0f, 9f, 1f, false));
            bp.HazardZones.Add(new Rect(13.5f, 1f, 8f, 0.75f));
            bp.SolidGrounds.Add(new PlatformSpec(22f, 0f, 16f, 2f, false));

            bp.OneWayPlatforms.Add(new PlatformSpec(6f, 4.1f, 4.5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(15f, 5.0f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(25f, 4.4f, 5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(12.2f, 7.6f));
            bp.RootAnchors.Add(new Vector2(17.5f, 8.6f));
            bp.RootAnchors.Add(new Vector2(23f, 7.6f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(9f, 2f), 28));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(16.2f, 5.8f), 28));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(26f + rng.Next(0, 2), 2f), 38));

            AddStageOneExits(bp);
            return bp;
        }

        private static RoomBlueprint BuildEntranceVariantTerraces(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 1,
                VariantIndex = 2,
                Title = "Terrazze della Radura",
                Type = RoomType.Entrance,
                Width = 38f,
                Height = 17f,
                PlayerSpawn = new Vector2(3f, 2f),
                ChestPos = new Vector2(18f, 7.5f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 12f, 2f, false));
            bp.SolidGrounds.Add(new PlatformSpec(12f, 0f, 12f, 3.2f, false));
            bp.SolidGrounds.Add(new PlatformSpec(24f, 0f, 14f, 2f, false));

            bp.OneWayPlatforms.Add(new PlatformSpec(7f, 4.8f, 4.5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(15.5f, 6.8f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(26.5f, 5.0f, 5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(11.5f, 8.2f));
            bp.RootAnchors.Add(new Vector2(22.5f, 8.5f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(8.5f, 2f), 28));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(16f + rng.Next(0, 2), 3.2f), 38));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(29f, 5.7f), 34));

            AddStageOneExits(bp);
            return bp;
        }

        private static void AddStageOneExits(RoomBlueprint bp)
        {
            bp.Exits.Add(new RoomExitSpec("Sentiero delle Chiome (Parkour)", RoomType.Parkour, false));
            bp.Exits.Add(new RoomExitSpec("Tana Corrotta (Reliquia Extra)", RoomType.EliteCombat, true));
        }

        private static RoomBlueprint BuildParkourStage(System.Random rng, int variant)
        {
            return variant switch
            {
                1 => BuildParkourVariantTwinChasm(rng),
                2 => BuildParkourVariantZigZag(rng),
                _ => BuildParkourVariantCanopy(rng)
            };
        }

        private static RoomBlueprint BuildParkourVariantCanopy(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 2,
                VariantIndex = 0,
                Title = "Sentiero delle Chiome",
                Type = RoomType.Parkour,
                Width = 40f,
                Height = 18f,
                PlayerSpawn = new Vector2(2.5f, 3f),
                ChestPos = new Vector2(20.5f, 7.7f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 10f, 3f, false));
            bp.SolidGrounds.Add(new PlatformSpec(10f, 0f, 19f, 1f, false));
            bp.HazardZones.Add(new Rect(10.5f, 1f, 18f, 0.75f));
            bp.SolidGrounds.Add(new PlatformSpec(29f, 0f, 11f, 3f, false));

            bp.OneWayPlatforms.Add(new PlatformSpec(11f, 4.8f, 4.5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(18f, 7.0f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(25f, 5.2f, 4.5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(10f, 7.2f));
            bp.RootAnchors.Add(new Vector2(16.8f, 9.2f));
            bp.RootAnchors.Add(new Vector2(24.5f, 8.8f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(13f, 5.6f), 30));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(31f + rng.Next(0, 2), 3f), 36));

            AddStageTwoExits(bp);
            return bp;
        }

        private static RoomBlueprint BuildParkourVariantTwinChasm(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 2,
                VariantIndex = 1,
                Title = "Abisso delle Doppie Spine",
                Type = RoomType.Parkour,
                Width = 42f,
                Height = 18f,
                PlayerSpawn = new Vector2(2.5f, 3f),
                ChestPos = new Vector2(21f, 4.9f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 8f, 3f, false));
            bp.SolidGrounds.Add(new PlatformSpec(8f, 0f, 11f, 1f, false));
            bp.HazardZones.Add(new Rect(8.5f, 1f, 10f, 0.75f));
            bp.SolidGrounds.Add(new PlatformSpec(19f, 0f, 4f, 4.2f, false));
            bp.SolidGrounds.Add(new PlatformSpec(23f, 0f, 10f, 1f, false));
            bp.HazardZones.Add(new Rect(23.5f, 1f, 9f, 0.75f));
            bp.SolidGrounds.Add(new PlatformSpec(33f, 0f, 9f, 3f, false));

            bp.OneWayPlatforms.Add(new PlatformSpec(11.5f, 5.5f, 4.5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(25.5f, 5.8f, 4.5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(8.2f, 7.4f));
            bp.RootAnchors.Add(new Vector2(14.5f, 9.0f));
            bp.RootAnchors.Add(new Vector2(21.0f, 9.2f));
            bp.RootAnchors.Add(new Vector2(28.5f, 8.4f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(13f, 6.2f), 30));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(27.5f, 6.5f), 36));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(34.5f + rng.Next(0, 2), 3f), 42));

            AddStageTwoExits(bp);
            return bp;
        }

        private static RoomBlueprint BuildParkourVariantZigZag(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 2,
                VariantIndex = 2,
                Title = "Ascesa a Zig-Zag",
                Type = RoomType.Parkour,
                Width = 40f,
                Height = 18f,
                PlayerSpawn = new Vector2(2.5f, 2f),
                ChestPos = new Vector2(27f, 8.7f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 10f, 2f, false));
            bp.SolidGrounds.Add(new PlatformSpec(10f, 0f, 19f, 1f, false));
            bp.HazardZones.Add(new Rect(10.5f, 1f, 18f, 0.75f));
            bp.SolidGrounds.Add(new PlatformSpec(29f, 0f, 11f, 3f, false));

            bp.OneWayPlatforms.Add(new PlatformSpec(7.5f, 4.8f, 4.5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(13.5f, 7.5f, 4.8f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(20.5f, 5.4f, 4.5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(24.5f, 8.0f, 4.5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(10.5f, 8.0f));
            bp.RootAnchors.Add(new Vector2(18.0f, 9.8f));
            bp.RootAnchors.Add(new Vector2(23.5f, 9.6f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(15.5f, 8.2f), 30));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(31f + rng.Next(0, 2), 3f), 42));

            AddStageTwoExits(bp);
            return bp;
        }

        private static RoomBlueprint BuildEliteDenStage(System.Random rng, int variant)
        {
            return variant switch
            {
                1 => BuildEliteVariantSplitPit(rng),
                2 => BuildEliteVariantAmphitheater(rng),
                _ => BuildEliteVariantClassic(rng)
            };
        }

        private static RoomBlueprint BuildEliteVariantClassic(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 2,
                VariantIndex = 0,
                Title = "Tana Corrotta",
                Type = RoomType.EliteCombat,
                Width = 38f,
                Height = 16f,
                PlayerSpawn = new Vector2(2.8f, 2f),
                ChestPos = new Vector2(19f, 6.2f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 38f, 2f, false));
            bp.OneWayPlatforms.Add(new PlatformSpec(7f, 4.5f, 6f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(16f, 5.5f, 6f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(25f, 4.5f, 6f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(14f, 8.2f));
            bp.RootAnchors.Add(new Vector2(24f, 8.2f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(14f, 2f), 46));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(25f + rng.Next(0, 2), 2f), 46));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(10f, 5.3f), 32));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(28f, 5.3f), 40));

            AddStageTwoExits(bp);
            return bp;
        }

        private static RoomBlueprint BuildEliteVariantSplitPit(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 2,
                VariantIndex = 1,
                Title = "Fossa dei Lupi",
                Type = RoomType.EliteCombat,
                Width = 40f,
                Height = 17f,
                PlayerSpawn = new Vector2(2.8f, 2f),
                ChestPos = new Vector2(19.5f, 5.9f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 15f, 2f, false));
            bp.SolidGrounds.Add(new PlatformSpec(15f, 0f, 8f, 1f, false));
            bp.HazardZones.Add(new Rect(15.5f, 1f, 7f, 0.75f));
            bp.SolidGrounds.Add(new PlatformSpec(23f, 0f, 17f, 2f, false));

            bp.OneWayPlatforms.Add(new PlatformSpec(9f, 4.6f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(16.5f, 5.2f, 6f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(25f, 4.6f, 5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(14f, 8.2f));
            bp.RootAnchors.Add(new Vector2(24f, 8.2f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(10f, 2f), 46));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(26f + rng.Next(0, 2), 2f), 46));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(11.5f, 5.3f), 32));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(27.5f, 5.3f), 40));

            AddStageTwoExits(bp);
            return bp;
        }

        private static RoomBlueprint BuildEliteVariantAmphitheater(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 2,
                VariantIndex = 2,
                Title = "Anfiteatro Spinato",
                Type = RoomType.EliteCombat,
                Width = 40f,
                Height = 17f,
                PlayerSpawn = new Vector2(2.8f, 3.2f),
                ChestPos = new Vector2(20f, 6.1f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 11f, 3.2f, false));
            bp.SolidGrounds.Add(new PlatformSpec(11f, 0f, 18f, 2f, false));
            bp.SolidGrounds.Add(new PlatformSpec(29f, 0f, 11f, 3.2f, false));

            bp.OneWayPlatforms.Add(new PlatformSpec(4f, 6.4f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(17f, 5.4f, 6f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(30f, 6.4f, 5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(12.5f, 8.4f));
            bp.RootAnchors.Add(new Vector2(27.5f, 8.4f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(6.5f, 7.1f), 40));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(15f, 2f), 48));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(23f + rng.Next(0, 2), 2f), 48));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(32.5f, 7.1f), 40));

            AddStageTwoExits(bp);
            return bp;
        }

        private static void AddStageTwoExits(RoomBlueprint bp)
        {
            bp.Exits.Add(new RoomExitSpec("Radura del Mercante", RoomType.Merchant, false));
            bp.Exits.Add(new RoomExitSpec("Fossa delle Spine (Segreto)", RoomType.SecretRoots, true));
        }

        private static RoomBlueprint BuildMerchantStage(System.Random rng, int variant)
        {
            return variant switch
            {
                1 => BuildMerchantVariantBridge(rng),
                2 => BuildMerchantVariantSanctuary(rng),
                _ => BuildMerchantVariantClassic(rng)
            };
        }

        private static RoomBlueprint BuildMerchantVariantClassic(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 3,
                VariantIndex = 0,
                Title = "Radura del Mercante",
                Type = RoomType.Merchant,
                Width = 32f,
                Height = 16f,
                PlayerSpawn = new Vector2(3f, 2f),
                MerchantPos = new Vector2(15.5f, 2f),
                ChestPos = new Vector2(21f + rng.Next(0, 2), 6.2f),
                ChestGrantsRelic = false
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 32f, 2f, false));
            bp.OneWayPlatforms.Add(new PlatformSpec(18.5f, 5.5f, 5.5f, 0.7f, true));
            bp.RootAnchors.Add(new Vector2(16f, 8.2f));

            bp.Exits.Add(new RoomExitSpec("Bosco Profondo (Verso il Boss)", RoomType.PreBoss, false));
            return bp;
        }

        private static RoomBlueprint BuildMerchantVariantBridge(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 3,
                VariantIndex = 1,
                Title = "Ponte del Mercante",
                Type = RoomType.Merchant,
                Width = 34f,
                Height = 16f,
                PlayerSpawn = new Vector2(3f, 2.8f),
                MerchantPos = new Vector2(16.5f, 2f),
                ChestPos = new Vector2(16.5f + rng.Next(0, 2), 6.5f),
                ChestGrantsRelic = false
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 12f, 2.8f, false));
            bp.SolidGrounds.Add(new PlatformSpec(12f, 0f, 10f, 2f, false));
            bp.SolidGrounds.Add(new PlatformSpec(22f, 0f, 12f, 2.8f, false));
            bp.OneWayPlatforms.Add(new PlatformSpec(11.5f, 5.8f, 10f, 0.7f, true));
            bp.RootAnchors.Add(new Vector2(10.5f, 7.8f));
            bp.RootAnchors.Add(new Vector2(22.5f, 7.8f));

            bp.Exits.Add(new RoomExitSpec("Bosco Profondo (Verso il Boss)", RoomType.PreBoss, false));
            return bp;
        }

        private static RoomBlueprint BuildMerchantVariantSanctuary(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 3,
                VariantIndex = 2,
                Title = "Santuario del Mercante",
                Type = RoomType.Merchant,
                Width = 34f,
                Height = 17f,
                PlayerSpawn = new Vector2(3f, 2f),
                MerchantPos = new Vector2(22f, 2f),
                ChestPos = new Vector2(16.5f + rng.Next(0, 2), 7.5f),
                ChestGrantsRelic = false
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 34f, 2f, false));
            bp.OneWayPlatforms.Add(new PlatformSpec(5f, 4.6f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(13f, 6.8f, 7f, 0.7f, true));
            bp.RootAnchors.Add(new Vector2(10f, 7.8f));
            bp.RootAnchors.Add(new Vector2(21.5f, 8.4f));

            bp.Exits.Add(new RoomExitSpec("Bosco Profondo (Verso il Boss)", RoomType.PreBoss, false));
            return bp;
        }

        private static RoomBlueprint BuildSecretRootsStage(System.Random rng, int variant)
        {
            return variant switch
            {
                1 => BuildSecretVariantHighTunnel(rng),
                2 => BuildSecretVariantTwinTerrace(rng),
                _ => BuildSecretVariantClassicPit(rng)
            };
        }

        private static RoomBlueprint BuildSecretVariantClassicPit(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 3,
                VariantIndex = 0,
                Title = "Fossa delle Spine",
                Type = RoomType.SecretRoots,
                Width = 38f,
                Height = 18f,
                PlayerSpawn = new Vector2(2.8f, 3f),
                NaturalSwitchPos = new Vector2(9.5f, 7.2f),
                SecretBridge = new PlatformSpec(14f, 6.2f, 9f, 0.7f, true),
                ChestPos = new Vector2(18.5f, 6.9f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 13f, 3f, false));
            bp.SolidGrounds.Add(new PlatformSpec(13f, 0f, 11f, 1f, false));
            bp.HazardZones.Add(new Rect(13.5f, 1f, 10f, 0.75f));
            bp.SolidGrounds.Add(new PlatformSpec(24f, 0f, 14f, 3f, false));

            bp.OneWayPlatforms.Add(new PlatformSpec(7f, 6.5f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(26f, 5.8f, 5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(6f, 8.5f));
            bp.RootAnchors.Add(new Vector2(18.5f, 9.6f));
            bp.RootAnchors.Add(new Vector2(25.5f, 8.6f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(28.5f, 6.5f), 40));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(28f + rng.Next(0, 2), 3f), 46));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(9f, 3f), 32));

            bp.Exits.Add(new RoomExitSpec("Bosco Profondo (Verso il Boss)", RoomType.PreBoss, false));
            return bp;
        }

        private static RoomBlueprint BuildSecretVariantHighTunnel(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 3,
                VariantIndex = 1,
                Title = "Cunicolo delle Radici",
                Type = RoomType.SecretRoots,
                Width = 40f,
                Height = 18f,
                PlayerSpawn = new Vector2(2.8f, 2f),
                NaturalSwitchPos = new Vector2(31.5f, 7.2f),
                SecretBridge = new PlatformSpec(9.5f, 6.6f, 10f, 0.7f, true),
                ChestPos = new Vector2(6f, 7.5f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 11f, 2f, false));
            bp.SolidGrounds.Add(new PlatformSpec(11f, 0f, 17f, 1f, false));
            bp.HazardZones.Add(new Rect(11.5f, 1f, 16f, 0.75f));
            bp.SolidGrounds.Add(new PlatformSpec(28f, 0f, 12f, 2f, false));

            bp.OneWayPlatforms.Add(new PlatformSpec(3.5f, 6.8f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(16f, 4.8f, 6f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(29f, 6.5f, 5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(10.5f, 7.6f));
            bp.RootAnchors.Add(new Vector2(19f, 8.6f));
            bp.RootAnchors.Add(new Vector2(26.5f, 8.4f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(7.5f, 2f), 32));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(19f, 5.5f), 40));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(31f + rng.Next(0, 2), 2f), 46));

            bp.Exits.Add(new RoomExitSpec("Bosco Profondo (Verso il Boss)", RoomType.PreBoss, false));
            return bp;
        }

        private static RoomBlueprint BuildSecretVariantTwinTerrace(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 3,
                VariantIndex = 2,
                Title = "Doppia Terrazza Segreta",
                Type = RoomType.SecretRoots,
                Width = 40f,
                Height = 18f,
                PlayerSpawn = new Vector2(2.8f, 3f),
                NaturalSwitchPos = new Vector2(20f, 5.1f),
                SecretBridge = new PlatformSpec(16f, 7.4f, 8f, 0.7f, true),
                ChestPos = new Vector2(20f, 8.1f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 10f, 3f, false));
            bp.SolidGrounds.Add(new PlatformSpec(10f, 0f, 20f, 1f, false));
            bp.HazardZones.Add(new Rect(10.5f, 1f, 19f, 0.75f));
            bp.SolidGrounds.Add(new PlatformSpec(30f, 0f, 10f, 3f, false));

            bp.OneWayPlatforms.Add(new PlatformSpec(11f, 5.0f, 4.5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(17.5f, 4.4f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(24.5f, 5.0f, 4.5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(9.5f, 7.5f));
            bp.RootAnchors.Add(new Vector2(15.5f, 9.2f));
            bp.RootAnchors.Add(new Vector2(24.5f, 9.2f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(13f, 5.7f), 32));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(26.5f, 5.7f), 40));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(32f + rng.Next(0, 2), 3f), 46));

            bp.Exits.Add(new RoomExitSpec("Bosco Profondo (Verso il Boss)", RoomType.PreBoss, false));
            return bp;
        }

        private static RoomBlueprint BuildPreBossStage(System.Random rng, int variant)
        {
            return variant switch
            {
                1 => BuildPreBossVariantThornCorridor(rng),
                2 => BuildPreBossVariantRidgeAmbush(rng),
                _ => BuildPreBossVariantClassic(rng)
            };
        }

        private static RoomBlueprint BuildPreBossVariantClassic(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 4,
                VariantIndex = 0,
                Title = "Bosco Profondo",
                Type = RoomType.PreBoss,
                Width = 40f,
                Height = 17f,
                PlayerSpawn = new Vector2(3f, 2f),
                ChestPos = new Vector2(32f, 2.7f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 40f, 2f, false));
            bp.OneWayPlatforms.Add(new PlatformSpec(8f, 4.8f, 5.5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(17f, 6.0f, 6f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(26f, 4.8f, 5.5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(14f, 8.5f));
            bp.RootAnchors.Add(new Vector2(25f, 8.5f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(11f, 2f), 34));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(19f + rng.Next(0, 3), 2f), 48));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(20f, 6.7f), 40));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(29f, 5.5f), 40));

            bp.Exits.Add(new RoomExitSpec("Altare del Guardiano (BOSS)", RoomType.Boss, true));
            return bp;
        }

        private static RoomBlueprint BuildPreBossVariantThornCorridor(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 4,
                VariantIndex = 1,
                Title = "Sentiero Spinato",
                Type = RoomType.PreBoss,
                Width = 42f,
                Height = 17f,
                PlayerSpawn = new Vector2(3f, 2f),
                ChestPos = new Vector2(22f, 6.5f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 12f, 2f, false));
            bp.SolidGrounds.Add(new PlatformSpec(12f, 0f, 7f, 1f, false));
            bp.HazardZones.Add(new Rect(12.5f, 1f, 6f, 0.75f));
            bp.SolidGrounds.Add(new PlatformSpec(19f, 0f, 6f, 2f, false));
            bp.SolidGrounds.Add(new PlatformSpec(25f, 0f, 6f, 1f, false));
            bp.HazardZones.Add(new Rect(25.5f, 1f, 5f, 0.75f));
            bp.SolidGrounds.Add(new PlatformSpec(31f, 0f, 11f, 2f, false));

            bp.OneWayPlatforms.Add(new PlatformSpec(9f, 4.8f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(19.5f, 5.8f, 5.5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(28f, 4.8f, 5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(13.5f, 8.4f));
            bp.RootAnchors.Add(new Vector2(26.5f, 8.4f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.MossSlime, new Vector2(8f, 2f), 34));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(11.5f, 5.5f), 40));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(21f + rng.Next(0, 2), 2f), 48));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(33f, 2f), 48));

            bp.Exits.Add(new RoomExitSpec("Altare del Guardiano (BOSS)", RoomType.Boss, true));
            return bp;
        }

        private static RoomBlueprint BuildPreBossVariantRidgeAmbush(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 4,
                VariantIndex = 2,
                Title = "Cresta dell'Imboscata",
                Type = RoomType.PreBoss,
                Width = 40f,
                Height = 18f,
                PlayerSpawn = new Vector2(3f, 2f),
                ChestPos = new Vector2(20f, 7.9f),
                ChestGrantsRelic = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 14f, 2f, false));
            bp.SolidGrounds.Add(new PlatformSpec(14f, 0f, 12f, 3.4f, false));
            bp.SolidGrounds.Add(new PlatformSpec(26f, 0f, 14f, 2f, false));

            bp.OneWayPlatforms.Add(new PlatformSpec(7f, 5.2f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(17f, 7.2f, 6f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(28f, 5.2f, 5f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(12f, 8.5f));
            bp.RootAnchors.Add(new Vector2(27.5f, 8.5f));

            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(10f, 2f), 48));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(20f, 4.1f), 42));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CorruptWolf, new Vector2(29f + rng.Next(0, 2), 2f), 48));
            bp.Enemies.Add(new EnemySpawnSpec(EnemyKind.CarnivorousPlant, new Vector2(30.5f, 5.9f), 42));

            bp.Exits.Add(new RoomExitSpec("Altare del Guardiano (BOSS)", RoomType.Boss, true));
            return bp;
        }

        private static RoomBlueprint BuildBossArenaStage()
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 5,
                Title = "Altare del Guardiano",
                Type = RoomType.Boss,
                Width = 34f,
                Height = 16f,
                PlayerSpawn = new Vector2(4f, 2f),
                SpawnBoss = true
            };

            bp.SolidGrounds.Add(new PlatformSpec(0f, 0f, 34f, 2f, false));
            bp.OneWayPlatforms.Add(new PlatformSpec(6f, 5.0f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(23f, 5.0f, 5f, 0.7f, true));
            bp.OneWayPlatforms.Add(new PlatformSpec(14f, 7.2f, 6f, 0.7f, true));

            bp.RootAnchors.Add(new Vector2(11.5f, 8.8f));
            bp.RootAnchors.Add(new Vector2(22.5f, 8.8f));
            return bp;
        }
    }
}
