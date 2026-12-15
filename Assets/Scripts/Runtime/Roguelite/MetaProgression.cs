using System;
using System.Collections.Generic;
using System.IO;
using Rootbound.Combat;
using Rootbound.Core;
using UnityEngine;

namespace Rootbound.Roguelite
{
    public enum MetaUpgradeType
    {
        Vitality,
        Strength,
        Agility,
        Harvest
    }

    [Serializable]
    public sealed class MetaSaveData
    {
        public int seeds;
        public int totalRuns;
        public int bestStage;
        public int bossDefeatedCount;
        public int selectedWeapon = (int)WeaponType.LamaDiRovo;
        public List<int> unlockedWeapons = new List<int> { (int)WeaponType.LamaDiRovo };
        public int vitalityLevel;
        public int strengthLevel;
        public int agilityLevel;
        public int harvestLevel;
    }

    /// <summary>
    /// Persistenza JSON della progressione permanente nel Villaggio.
    /// </summary>
    public static class MetaProgressionService
    {
        public const int BaseMaxHp = 10;

        private static MetaSaveData _cached;
        private static string _savePathOverride;

        public static string SaveFilePath =>
            !string.IsNullOrEmpty(_savePathOverride)
                ? _savePathOverride
                : Path.Combine(Application.persistentDataPath, "rootbound_progress.json");

        public static void SetSavePathOverride(string path)
        {
            _savePathOverride = path;
            _cached = null;
        }

        public static void ResetCache()
        {
            _cached = null;
        }

        public static MetaSaveData GetOrLoad()
        {
            if (_cached != null) return _cached;

            string path = SaveFilePath;
            if (File.Exists(path))
            {
                try
                {
                    string json = File.ReadAllText(path);
                    _cached = JsonUtility.FromJson<MetaSaveData>(json);
                }
                catch
                {
                    _cached = null;
                }
            }

            if (_cached == null)
            {
                _cached = new MetaSaveData();
            }

            _cached.seeds = Math.Max(0, _cached.seeds);
            _cached.totalRuns = Math.Max(0, _cached.totalRuns);
            _cached.bestStage = Math.Max(0, Math.Min(5, _cached.bestStage));
            _cached.bossDefeatedCount = Math.Max(0, _cached.bossDefeatedCount);
            _cached.vitalityLevel = Math.Max(0, Math.Min(3, _cached.vitalityLevel));
            _cached.strengthLevel = Math.Max(0, Math.Min(3, _cached.strengthLevel));
            _cached.agilityLevel = Math.Max(0, Math.Min(2, _cached.agilityLevel));
            _cached.harvestLevel = Math.Max(0, Math.Min(2, _cached.harvestLevel));
            var weapons = new List<int> { (int)WeaponType.LamaDiRovo };
            if (_cached.unlockedWeapons != null)
                foreach (int weapon in _cached.unlockedWeapons)
                    if (Enum.IsDefined(typeof(WeaponType), weapon) && !weapons.Contains(weapon)) weapons.Add(weapon);
            _cached.unlockedWeapons = weapons;
            if (!weapons.Contains(_cached.selectedWeapon)) _cached.selectedWeapon = (int)WeaponType.LamaDiRovo;
            return _cached;
        }

        public static void Save()
        {
            if (_cached == null) return;
            string path = SaveFilePath;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(_cached, true));
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }

        public static int GetBaseMaxHp()
        {
            MetaSaveData data = GetOrLoad();
            return BaseMaxHp + data.vitalityLevel * 2;
        }

        public static WeaponType GetSelectedWeapon() => (WeaponType)GetOrLoad().selectedWeapon;

        public static bool IsWeaponUnlocked(WeaponType weapon) =>
            Enum.IsDefined(typeof(WeaponType), weapon) && GetOrLoad().unlockedWeapons.Contains((int)weapon);

        public static bool TryUnlockOrEquipWeapon(WeaponType weapon)
        {
            if (!Enum.IsDefined(typeof(WeaponType), weapon)) return false;
            var data = GetOrLoad();
            if (!IsWeaponUnlocked(weapon))
            {
                int cost = WeaponCatalog.Get(weapon).UnlockCostSeeds;
                if (data.seeds < cost) return false;
                data.seeds -= cost;
                data.unlockedWeapons.Add((int)weapon);
            }
            data.selectedWeapon = (int)weapon;
            Save();
            return true;
        }

        public static int GetUpgradeLevel(MetaUpgradeType type)
        {
            MetaSaveData d = GetOrLoad();
            return type switch
            {
                MetaUpgradeType.Vitality => d.vitalityLevel,
                MetaUpgradeType.Strength => d.strengthLevel,
                MetaUpgradeType.Agility => d.agilityLevel,
                MetaUpgradeType.Harvest => d.harvestLevel,
                _ => 0
            };
        }

        public static int GetUpgradeMaxLevel(MetaUpgradeType type)
        {
            return type switch
            {
                MetaUpgradeType.Vitality => 3,
                MetaUpgradeType.Strength => 3,
                MetaUpgradeType.Agility => 2,
                MetaUpgradeType.Harvest => 2,
                _ => 1
            };
        }

        public static int GetUpgradeCost(MetaUpgradeType type)
        {
            int level = GetUpgradeLevel(type);
            if (level >= GetUpgradeMaxLevel(type)) return 0;
            return type switch
            {
                MetaUpgradeType.Vitality => 8 + level * 7,
                MetaUpgradeType.Strength => 10 + level * 8,
                MetaUpgradeType.Agility => 12 + level * 10,
                MetaUpgradeType.Harvest => 9 + level * 8,
                _ => 10
            };
        }

        public static bool TryBuyUpgrade(MetaUpgradeType type)
        {
            if (!Enum.IsDefined(typeof(MetaUpgradeType), type)) return false;
            MetaSaveData d = GetOrLoad();
            int level = GetUpgradeLevel(type);
            if (level >= GetUpgradeMaxLevel(type)) return false;

            int cost = GetUpgradeCost(type);
            if (d.seeds < cost) return false;

            d.seeds -= cost;
            switch (type)
            {
                case MetaUpgradeType.Vitality: d.vitalityLevel++; break;
                case MetaUpgradeType.Strength: d.strengthLevel++; break;
                case MetaUpgradeType.Agility: d.agilityLevel++; break;
                case MetaUpgradeType.Harvest: d.harvestLevel++; break;
            }
            Save();
            return true;
        }

        public static void RecordRunCompleted(int seedsEarned, int stageReached, bool bossDefeated)
        {
            MetaSaveData d = GetOrLoad();
            d.totalRuns++;
            d.seeds += Math.Max(0, seedsEarned);
            if (stageReached > d.bestStage) d.bestStage = Math.Min(5, stageReached);
            if (bossDefeated) d.bossDefeatedCount++;
            Save();
        }
    }

}
