using System;
using System.Collections.Generic;
using System.Linq;
using BackpackAutoBattle.Enemies;
using BackpackAutoBattle.Inventory;
using BackpackAutoBattle.Items;
using UnityEngine;

namespace BackpackAutoBattle.Combat
{
    public sealed class CombatItemSnapshot
    {
        public CombatItemSnapshot(string instanceId, ItemData data, Vector2Int origin,
            ItemRotation rotation, IEnumerable<Vector2Int> occupiedCells, WeaponStats baseStats = null,
            ItemActivationData activation = null, CharacterStatsSnapshot ownerStats = null,
            ItemRarity? rarity = null, UniqueGearEffect gearEffect = default)
        {
            ownerStats ??= CharacterStatsSnapshot.Default;
            InstanceId = instanceId;
            ItemId = data.ItemId;
            DisplayName = data.DisplayName;
            Description = data.Description;
            EffectDescription = data.EffectDescription;
            OwnerStats = ownerStats;
            Rarity = rarity ?? data.Rarity;
            GearEffect = gearEffect;
            StageEffect = data.StageEffect;
            Category = data.Category;
            Tags = data.Tags;
            Shape = data.CreateShape();
            PlacementEffects = Array.AsReadOnly(data.PlacementEffects.Where(effect => effect != null).Select(effect => effect.Resolve(ownerStats)).ToArray());
            Activation = activation?.Copy() ?? data.Activation?.Resolve(ownerStats) ?? new ItemActivationData();
            if (gearEffect.Kind == UniqueGearEffectKind.CharmAmulet && gearEffect.Amount > 0)
                Activation = Activation.CopyWithCooldown(gearEffect.Amount);
            BattleStartStatuses = Array.AsReadOnly(data.BattleStartStatuses.Where(status => status != null)
                .Select(status => status.Copy()).ToArray());
            DisplayColor = data.DisplayColor;
            InventorySprite = data.InventorySprite;
            InventoryArtworkWidthScale = data.InventoryArtworkWidthScale;
            Origin = origin;
            Rotation = rotation;
            OccupiedCells = Array.AsReadOnly(occupiedCells.ToArray());
            BaseWeaponStats = baseStats?.Copy() ?? data.ResolveWeaponStats(ownerStats);
        }

        public string InstanceId { get; }
        public string ItemId { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public string EffectDescription { get; }
        public ItemRarity Rarity { get; }
        public UniqueGearEffect GearEffect { get; }
        public StageItemEffect StageEffect { get; }
        public CharacterStatsSnapshot OwnerStats { get; }
        public ItemCategory Category { get; }
        public ItemTags Tags { get; }
        public ItemShape Shape { get; }
        public IReadOnlyList<ItemPlacementEffect> PlacementEffects { get; }
        public ItemActivationData Activation { get; }
        public IReadOnlyList<StatusApplication> BattleStartStatuses { get; }
        public Color DisplayColor { get; }
        public Sprite InventorySprite { get; }
        public float InventoryArtworkWidthScale { get; }
        public Vector2Int Origin { get; }
        public ItemRotation Rotation { get; }
        public IReadOnlyList<Vector2Int> OccupiedCells { get; }
        public WeaponStats BaseWeaponStats { get; }
    }

    public sealed class CombatLoadoutSnapshot
    {
        public CombatLoadoutSnapshot(IEnumerable<CombatItemSnapshot> items, int width = 6, int height = 6)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            Items = Array.AsReadOnly(items.OrderBy(item => item.InstanceId, StringComparer.Ordinal).ToArray());
            Width = width;
            Height = height;
        }

        public IReadOnlyList<CombatItemSnapshot> Items { get; }
        public int Width { get; }
        public int Height { get; }
    }

    public sealed class CombatantSnapshot
    {
        public CombatantSnapshot(string displayName, double maximumHealth, CombatLoadoutSnapshot loadout, double attack = 10,
            Sprite illustration = null, bool illustrationFacesLeft = false, double criticalDamageBonusPercent = 0,
            CharacterPassiveSnapshot passive = null, int lostLives = 0, double criticalChanceBonusPercent = 0,
            double armorGainBonusPercent = 0, double healingBonusPercent = 0, long plagueStacks = 0,
            EnemyTrait enemyTrait = EnemyTrait.None, PortraitData portraitArt = null)
        {
            if (maximumHealth <= 0d || double.IsNaN(maximumHealth) || double.IsInfinity(maximumHealth))
                throw new ArgumentOutOfRangeException(nameof(maximumHealth));
            DisplayName = displayName;
            MaximumHealth = maximumHealth;
            Stats = new CharacterStatsSnapshot(maximumHealth, attack, criticalDamageBonusPercent, criticalChanceBonusPercent,
                armorGainBonusPercent, healingBonusPercent);
            if (plagueStacks < 0) throw new ArgumentOutOfRangeException(nameof(plagueStacks));
            PlagueStacks = plagueStacks;
            Loadout = loadout ?? throw new ArgumentNullException(nameof(loadout));
            Illustration = illustration;
            PortraitArt = portraitArt;
            IllustrationFacesLeft = illustrationFacesLeft;
            if (lostLives < 0) throw new ArgumentOutOfRangeException(nameof(lostLives));
            Passive = passive ?? CharacterPassiveSnapshot.None;
            LostLives = lostLives;
            EnemyTrait = enemyTrait;
        }

        public string DisplayName { get; }
        public double MaximumHealth { get; }
        public CharacterStatsSnapshot Stats { get; }
        public CombatLoadoutSnapshot Loadout { get; }
        public Sprite Illustration { get; }
        public PortraitData PortraitArt { get; }
        public bool IllustrationFacesLeft { get; }
        public CharacterPassiveSnapshot Passive { get; }
        public int LostLives { get; }
        public long PlagueStacks { get; }
        public EnemyTrait EnemyTrait { get; }
    }
}
