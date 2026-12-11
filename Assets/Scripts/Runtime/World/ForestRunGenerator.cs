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
    /// Generatore semi-casuale seedato per i 5 stage della Foresta Antica con scelte di percorso.
    /// </summary>
    public static class ForestRunGenerator
    {
        public static RoomBlueprint BuildStage(int stageIndex, RoomType chosenType, int runSeed)
        {
            int combinedSeed = runSeed ^ (stageIndex * 7919) ^ ((int)chosenType * 313);
            var rng = new System.Random(combinedSeed);

            return stageIndex switch
            {
                1 => BuildEntranceStage(rng),
                2 => chosenType == RoomType.EliteCombat ? BuildEliteDenStage(rng) : BuildParkourStage(rng),
                3 => chosenType == RoomType.SecretRoots ? BuildSecretRootsStage(rng) : BuildMerchantStage(rng),
                4 => BuildPreBossStage(rng),
                _ => BuildBossArenaStage()
            };
        }

        private static RoomBlueprint BuildEntranceStage(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 1,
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

            bp.Exits.Add(new RoomExitSpec("Sentiero delle Chiome (Parkour)", RoomType.Parkour, false));
            bp.Exits.Add(new RoomExitSpec("Tana Corrotta (Reliquia Extra)", RoomType.EliteCombat, true));
            return bp;
        }

        private static RoomBlueprint BuildParkourStage(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 2,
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

            bp.Exits.Add(new RoomExitSpec("Radura del Mercante", RoomType.Merchant, false));
            bp.Exits.Add(new RoomExitSpec("Fossa delle Spine (Segreto)", RoomType.SecretRoots, true));
            return bp;
        }

        private static RoomBlueprint BuildEliteDenStage(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 2,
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

            bp.Exits.Add(new RoomExitSpec("Radura del Mercante", RoomType.Merchant, false));
            bp.Exits.Add(new RoomExitSpec("Fossa delle Spine (Segreto)", RoomType.SecretRoots, true));
            return bp;
        }

        private static RoomBlueprint BuildMerchantStage(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 3,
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

        private static RoomBlueprint BuildSecretRootsStage(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 3,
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

        private static RoomBlueprint BuildPreBossStage(System.Random rng)
        {
            var bp = new RoomBlueprint
            {
                StageIndex = 4,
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
