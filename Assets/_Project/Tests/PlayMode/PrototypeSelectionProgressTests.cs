using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BackpackAutoBattle.Combat;
using BackpackAutoBattle.Inventory;
using BackpackAutoBattle.Items;
using BackpackAutoBattle.Progression;
using BackpackAutoBattle.Prototype;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BackpackAutoBattle.Tests.Prototype
{
    public sealed class PrototypeSelectionProgressTests
    {
        private BackpackPrototypeController _controller;
        private string _previousPath, _directory, _savePath;
        [SetUp] public void SetupSave()
        {
            _previousPath = Environment.GetEnvironmentVariable("BACKPACK_PROFILE_PATH");
            _directory = Path.Combine(Path.GetTempPath(), "BackpackSelectionTest_" + Guid.NewGuid().ToString("N"));
            _savePath = Path.Combine(_directory, "profile.json");
            Environment.SetEnvironmentVariable("BACKPACK_PROFILE_PATH", _savePath);
        }
        [TearDown] public void CleanupSave()
        {
            Environment.SetEnvironmentVariable("BACKPACK_PROFILE_PATH", _previousPath);
            foreach (string suffix in new[] { "", ".bak", ".tmp" }) if (File.Exists(_savePath + suffix)) File.Delete(_savePath + suffix);
            if (Directory.Exists(_directory)) Directory.Delete(_directory);
        }
        private IEnumerator LoadMenu()
        {
            PrototypeCombatFixture.PrepareLobbyProfile();
            yield return SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            float deadline = Time.realtimeSinceStartup + 10;
            do { yield return null; _controller = Object.FindFirstObjectByType<BackpackPrototypeController>(); }
            while ((_controller == null || !_controller.IsMainMenu) && Time.realtimeSinceStartup < deadline);
            Assert.That(_controller, Is.Not.Null); Assert.That(_controller.IsMainMenu, Is.True);
            _controller.BattleController.AutoTick = false; yield return null;
        }

        [UnityTest]
        public IEnumerator HomePopups_ShowOwnedBlueprintCountsAndEmptyMailbox()
        {
            var initial = new PlayerProgress();
            Assert.That(initial.TryClaimReward("blueprint-test",
                new StageReward(0, 0, Enumerable.Repeat("white_night_lantern", 1234).Concat(new[] { "knight_sword" })),
                false, DateTimeOffset.UtcNow), Is.True);
            Assert.That(new PlayerProgressStore(_savePath).TrySave(initial, out _), Is.True);
            yield return LoadMenu();
            Click("Main Inventory Button");
            yield return null;
            var viewport = Find("Main Blueprint Items");
            Assert.That(viewport.childCount, Is.EqualTo(2));
            var tile = Find("Blueprint white_night_lantern");
            Assert.That(tile.Find("Blueprint Item Illustration").GetComponent<Image>().sprite,
                Is.SameAs(_controller.FindGearDefinition("white_night_lantern").Icon));
            Assert.That(tile.Find("Blueprint Quantity").GetComponent<Text>().text, Is.EqualTo(CompactNumber.Format(1234)));
            ExecuteEvents.Execute(tile.gameObject, Pointer(tile), ExecuteEvents.pointerEnterHandler);
            Assert.That(_controller.ItemTooltip.gameObject.activeSelf, Is.True);
            Assert.That(_controller.ItemTooltip.GetComponentsInChildren<Text>().Single(label => label.name == "Tooltip Name").text,
                Is.EqualTo("백야의 랜턴 설계도"));
            Assert.That(_controller.ItemTooltip.GetComponentInChildren<TextMeshProUGUI>().text, Does.Contain("1,234"));
            Assert.That(_controller.ShowStageSelection(), Is.False);
            Assert.That(Find("Main Inventory Popup Close").GetComponentInChildren<PrototypeSettingsCloseGlyph>(), Is.Not.Null);
            Capture("MainBlueprintInventory.png");
            Click("Main Inventory Popup Close");
            Assert.That(_controller.ItemTooltip.gameObject.activeSelf, Is.False);
            Assert.That(Find("Main Inventory Popup").gameObject.activeSelf, Is.False);
            Click("Main Mail Button");
            Assert.That(Find("Main Mail Popup").gameObject.activeSelf, Is.True);
            Assert.That(Text("Main Mail Empty"), Is.EqualTo("수령할 편지가 없습니다."));
            Assert.That(Find("Main Mail Popup Close").GetComponentInChildren<PrototypeSettingsCloseGlyph>(), Is.Not.Null);
            Capture("MainMailbox.png");
            Click("Main Mail Popup Close");
            Assert.That(Find("Main Mail Popup").gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator CharacterAndStagePreview_CanCancelOrConfirm_AndSelectionsDriveActualBattle()
        {
            SeedClearedStages(4);
            yield return LoadMenu();
            Assert.That(_controller.AvailableCharacters.Select(c => c.CharacterId), Is.EquivalentTo(new[] { "allen", "serena" }));
            Assert.That(_controller.AvailableStages.Count, Is.EqualTo(6));
            Click("Main Tab Characters"); yield return null;
            Carousel().Move(1); SettleCarousel();
            Assert.That(Text("Character Preview Name"), Is.EqualTo("세레나"));
            Assert.That(Find("Character Preview Illustration").GetComponent<Image>().sprite,
                Is.SameAs(_controller.AvailableCharacters.Single(c => c.CharacterId == "serena").Portrait));
            Capture("CharacterSelectionSerena.png");
            Click("Character Selection Back Button"); Assert.That(_controller.SelectedCharacter.CharacterId, Is.EqualTo("allen"));
            Click("Main Tab Characters"); yield return null; Carousel().Move(1); SettleCarousel();
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(Pointer(Find("Character Confirm Button")), hits);
            Assert.That(hits.Any(h => h.gameObject == Find("Character Confirm Button").gameObject), Is.True);
            Click("Character Confirm Button");
            Assert.That(Text("Main Character Name"), Is.EqualTo("세레나"));
            Click("Main Tab Stages"); yield return null;
            Click("Stage Choice stage_05");
            Assert.That(Text("Stage Preview Name"), Does.Contain("5스테이지"));
            Assert.That(Text("Stage Preview Details"), Is.EqualTo("총 12라운드"));
            Capture("StageSelectionFive.png");
            Click("Stage Selection Back Button"); Assert.That(_controller.CurrentStageId, Is.EqualTo("stage_01"));
            Capture("MainMenuSerena.png");
            _controller.ShowStageSelection(); yield return null; Click("Stage Choice stage_05"); Click("Stage Confirm Button");
            Assert.That(_controller.Phase, Is.EqualTo(PrototypePhase.MainMenu));
            Assert.That(_controller.CurrentStageId, Is.EqualTo("stage_01"));
            Assert.That(Text("Stage Entry Popup Title"), Is.EqualTo("5스테이지 · 얼어붙은 산맥"));
            Assert.That(Text("Stage Entry Character"), Is.EqualTo("세레나"));
            Assert.That(Text("Stage Entry Level"), Is.EqualTo("Lv. 1"));
            Assert.That(Find("Stage Entry Illustration").GetComponent<Image>().sprite, Is.SameAs(_controller.SelectedCharacter.Portrait));
            var entryWeapon = Find("Stage Entry Slot Weapon");
            Assert.That(entryWeapon.Find("Stage Entry Gear Name").GetComponent<Text>().text, Is.EqualTo("은빛 장궁"));
            Assert.That(entryWeapon.Find("Gear Badge/Gear Sprite").GetComponent<Image>().sprite,
                Is.SameAs(_controller.FindGearDefinition("silver_longbow").Icon));
            Assert.That(Find("Stage Entry Slot Armor").Find("Stage Entry Gear Name").GetComponent<Text>().text, Is.EqualTo("비어 있음"));
            Assert.That(_controller.ShowCharacterSelection(), Is.False);
            Capture("StageEntrySerena.png");
            Click("Stage Entry Back Button");
            Assert.That(Find("Stage Entry Popup").gameObject.activeSelf, Is.False);
            Assert.That(Text("Stage Preview Name"), Does.Contain("5스테이지"));
            Click("Stage Confirm Button");
            Click("Stage Entry Start Button");
            Assert.That(_controller.CurrentStageId, Is.EqualTo("stage_05"));
            Assert.That(_controller.Phase, Is.EqualTo(PrototypePhase.Preparation));
            Assert.That(_controller.CurrentStageId, Is.EqualTo("stage_05"));
            Assert.That(_controller.PreparedEnemy.MaximumHealth, Is.EqualTo(78));
            Assert.That(_controller.StageEntryStats.MaximumHealth, Is.EqualTo(50)); Assert.That(_controller.StageEntryStats.Attack, Is.EqualTo(10.5));
            var bow = _controller.CaptureCombatSnapshot().Items.Single();
            Assert.That(bow.ItemId, Is.EqualTo("silver_longbow"));
            Assert.That(bow.InventorySprite, Is.Not.Null);
            var bagView = _controller.GetComponentsInChildren<BackpackItemView>().Single();
            Assert.That(bagView.transform.Find("Item Artwork").GetComponent<Image>().sprite, Is.SameAs(bow.InventorySprite));
            Assert.That(bagView.transform.Find("Item Artwork").localScale.x, Is.GreaterThan(1f));
            Assert.That(bagView.transform.Find("Label"), Is.Null);
            Assert.That(_controller.TrySelectCharacter("allen"), Is.False); Assert.That(_controller.TrySelectStage("stage_01"), Is.False);
            _controller.TryStartBattle();
            Assert.That(_controller.ActiveCombat.Player.DisplayName, Is.EqualTo("세레나"));
            Assert.That(_controller.ActiveCombat.EnemyMaxHealth, Is.EqualTo(78));
            var portrait = Find("Player Character Illustration").GetComponent<Image>();
            Assert.That(portrait.sprite, Is.SameAs(_controller.SelectedCharacter.Portrait));
            Assert.That(portrait.rectTransform.localScale.x, Is.EqualTo(1));
            Assert.That(_controller.ActiveCombat.Enemy.Illustration,
                Is.SameAs(_controller.Stage.GetRound(1).Encounter.Enemy.Illustration));
            Assert.That(_controller.ActiveCombat.Enemy.Illustration,
                Is.Not.SameAs(_controller.Stage.GetRound(12).Encounter.Enemy.Illustration));
            var battleItem = _controller.GetComponentsInChildren<PrototypeBattleItemView>().Single(item => item.Snapshot.ItemId == bow.ItemId);
            Assert.That(battleItem.transform.Find("Label"), Is.Null);
            var fill = battleItem.transform.Find("Artwork Cycle Color").GetComponent<Image>();
            Assert.That(fill.sprite, Is.SameAs(bow.InventorySprite));
            Assert.That(fill.transform.localScale.x, Is.EqualTo(bagView.transform.Find("Item Artwork").localScale.x));
            _controller.TickCombat(1.2f);
            Assert.That(fill.fillAmount, Is.EqualTo(.5f).Within(.01f));
            Capture("BattleSerenaPortrait.png");
            var motion = portrait.transform.Find("Motion Frame").GetComponent<Image>();
            Assert.That(motion.enabled && !portrait.enabled, Is.True);
            Assert.That(motion.sprite.name, Is.EqualTo("serena-idle-1"));
            var inhale = motion.sprite;
            _controller.TickCombat(.20f);
            Assert.That(motion.sprite.name, Is.EqualTo("serena-idle-2"));
            Capture("SerenaIdlePeak.png");
            _controller.TickCombat(.40f);
            Assert.That(motion.sprite, Is.SameAs(inhale));
            _controller.TickCombat(.35f);
            Assert.That(portrait.enabled && !motion.enabled, Is.True);
            Assert.That(portrait.sprite, Is.SameAs(_controller.SelectedCharacter.Portrait));
            _controller.TickCombat(.30f);
            Assert.That(motion.sprite.name, Is.EqualTo("serena-attack-2"));
            Capture("SerenaRelease.png");
            _controller.TickCombat(.26f);
            Assert.That(portrait.enabled && !motion.enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator EquipmentTab_TransfersSharedGearAndPersists_WithoutRegrantingOrRequiringAWeapon()
        {
            yield return LoadMenu();
            var sword = _controller.Progress.GetEquippedGear("allen", UniqueGearSlot.Weapon);
            var bow = _controller.Progress.GetEquippedGear("serena", UniqueGearSlot.Weapon);
            Assert.That(_controller.Progress.UniqueGear, Has.Count.EqualTo(2));
            _controller.ShowCharacterSelection();
            Assert.That(Find("Character Gear Weapon").Find("Gear Badge").gameObject.activeInHierarchy, Is.True);
            Assert.That(Find("Character Gear Weapon").Find("Gear Badge/Gear Sprite").GetComponent<Image>().sprite, Is.Not.Null);
            Assert.That(Find("Character Gear Armor").Find("Gear Badge"), Is.Null);
            Click("Main Tab Equipment"); yield return null;
            Assert.That(Text("Equipped Character Stats"), Does.Contain("52.5").And.Contain("10.5"));
            Capture("EquipmentAllen.png");
            var swordTile = (RectTransform)Find("Inventory Gear " + sword.InstanceId);
            Assert.That(swordTile.rect.width, Is.EqualTo(swordTile.rect.height));
            var badge = swordTile.Find("Gear Badge");
            Assert.That(badge.Find("Gear Rank").GetComponent<Text>().text, Is.EqualTo("일반"));
            Assert.That(badge.Find("Gear Enhancement").GetComponent<Text>().text, Is.EqualTo("+0"));
            Assert.That(badge.Find("Gear Equipped").gameObject.activeInHierarchy, Is.True);
            Assert.That(badge.Find("Gear Equipped").GetComponent<Text>().fontSize, Is.EqualTo(28));
            Assert.That(badge.Find("Gear Rarity Border").GetComponentsInChildren<Image>()
                .All(edge => edge.color == ItemRarity.Common.GetDisplayColor()), Is.True);
            var bowIcon = (RectTransform)Find("Inventory Gear " + bow.InstanceId).Find("Gear Badge/Gear Sprite");
            Assert.That(bowIcon.offsetMin, Is.EqualTo(new Vector2(7, 7)));
            Assert.That(bowIcon.offsetMax, Is.EqualTo(new Vector2(-7, -7)));
            Assert.That(Find("Equipment Details Modal").gameObject.activeSelf, Is.False);
            Click("Equipment Slot Weapon"); yield return null;
            var tooltip = Find("Equipment Item Tooltip");
            Assert.That(tooltip.Find("Tooltip Name").GetComponent<Text>().text, Is.EqualTo("기사의 보검"));
            Assert.That(tooltip.GetComponentInChildren<TextMeshProUGUI>().text, Does.Contain("5%"));
            Assert.That(tooltip.GetComponentInChildren<TextMeshProUGUI>().text, Does.Contain("장착한 캐릭터의 체력 +5%\n장착한 캐릭터의 공격력 +5%")
                .And.Not.Contain("강화 비용").And.Not.Contain("승급 재료").And.Not.Contain("알렌 장착"));
            Assert.That(Find("Enhance Unique Gear").GetComponent<CanvasGroup>().alpha, Is.LessThan(.5f));
            Assert.That(Text("Enhancement Cost Amount"), Is.EqualTo("500"));
            Assert.That(Find("Equip Unique Gear").gameObject.activeSelf, Is.False);
            Assert.That(Find("Unequip Unique Gear").GetComponent<Button>().interactable, Is.True);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(Pointer(tooltip), hits);
            Assert.That(hits.First().gameObject, Is.EqualTo(tooltip.gameObject));
            hits.Clear();
            EventSystem.current.RaycastAll(Pointer(Find("Main Tab Home")), hits);
            Assert.That(hits.First().gameObject.name, Is.EqualTo("Equipment Details Backdrop"));
            Capture("EquipmentDetailsAllen.png");
            Click("Equipment Details Backdrop");
            Assert.That(Find("Equipment Details Modal").gameObject.activeSelf, Is.False);
            Assert.That(_controller.TrySelectCharacter("serena"), Is.True);
            Click("Main Tab Equipment"); yield return null;
            Click("Equipment Slot Weapon");
            Assert.That(tooltip.Find("Tooltip Name").GetComponent<Text>().text, Is.EqualTo("은빛 장궁"));
            Assert.That(tooltip.GetComponentInChildren<TextMeshProUGUI>().text, Does.Contain("0.5%"));
            Click("Equipment Details Backdrop");
            Click("Inventory Gear " + sword.InstanceId); yield return null;
            Assert.That(Find("Equip Unique Gear").GetComponent<Button>().interactable, Is.True);
            Assert.That(Find("Unequip Unique Gear").gameObject.activeSelf, Is.False);
            Click("Equip Unique Gear"); yield return null;
            Assert.That(Text("Equipment Transfer Message"), Does.Contain("알렌이 장착"));
            Capture("EquipmentTransferConfirmation.png");
            Click("Cancel Equipment Transfer");
            Assert.That(Find("Equipment Transfer Modal").gameObject.activeSelf, Is.False);
            Assert.That(Find("Equipment Details Modal").gameObject.activeSelf, Is.True);
            Assert.That(_controller.Progress.GetEquippedGear("allen", UniqueGearSlot.Weapon).InstanceId, Is.EqualTo(sword.InstanceId));
            Assert.That(_controller.Progress.GetEquippedGear("serena", UniqueGearSlot.Weapon).InstanceId, Is.EqualTo(bow.InstanceId));
            Click("Equip Unique Gear");
            Click("Confirm Equipment Transfer"); yield return null;
            Assert.That(_controller.Progress.GetEquippedGear("allen", UniqueGearSlot.Weapon), Is.Null);
            Assert.That(_controller.Progress.GetEquippedGear("serena", UniqueGearSlot.Weapon).InstanceId, Is.EqualTo(sword.InstanceId));
            Assert.That(_controller.Progress.UniqueGear.Single(item => item.InstanceId == bow.InstanceId).EquippedBy, Is.Empty);

            Click("Inventory Gear " + bow.InstanceId);
            Click("Equip Unique Gear"); yield return null;
            Assert.That(Find("Equipment Transfer Modal").gameObject.activeSelf, Is.False);
            Assert.That(_controller.Progress.GetEquippedGear("serena", UniqueGearSlot.Weapon).InstanceId, Is.EqualTo(bow.InstanceId));
            Click("Inventory Gear " + sword.InstanceId);
            Click("Equip Unique Gear"); yield return null;
            yield return LoadMenu();
            Assert.That(_controller.Progress.UniqueGear, Has.Count.EqualTo(2));
            Assert.That(_controller.Progress.GetEquippedGear("allen", UniqueGearSlot.Weapon), Is.Null);
            Assert.That(_controller.Progress.GetEquippedGear("serena", UniqueGearSlot.Weapon).InstanceId, Is.EqualTo(sword.InstanceId));

            Assert.That(_controller.TryStartRun(), Is.True);
            yield return null;
            Assert.That(_controller.CurrentShopItems.All(item => !item.IsUniqueGear), Is.True);
            var view = _controller.GetComponentsInChildren<BackpackItemView>().Single();
            Assert.That(view.Data.ItemId, Is.EqualTo("knight_sword"));
            Assert.That(_controller.TryToggleFusionLock(view.InstanceId), Is.False);
            var validDrop = Pointer(view.transform);
            view.OnBeginDrag(validDrop);
            view.OnDrag(validDrop);
            var gridCell = Find("Grid Cell 0,0").GetComponent<Image>();
            Assert.That(gridCell.color.g, Is.GreaterThan(gridCell.color.r + .2f));
            Assert.That(gridCell.rectTransform.rect.width, Is.GreaterThan(BackpackPrototypeController.ItemCellSize));
            Assert.That(view.transform.Find("Cell 0,0").GetComponent<Image>().color.a, Is.Zero);
            view.OnEndDrag(validDrop);
            _controller.RotateItem(view);
            Assert.That(view.Rotation, Is.EqualTo(ItemRotation.Clockwise90));
            Assert.That(view.transform.Find("Item Artwork").localEulerAngles.z, Is.EqualTo(270f).Within(.01f));
            var pointer = Pointer(view.transform);
            view.OnBeginDrag(pointer);
            pointer.position = Pointer(Find("Prototype Shop")).position;
            view.OnDrag(pointer);
            var invalidColor = view.transform.Find("Cell 0,0").GetComponent<Image>().color;
            Assert.That(invalidColor.r, Is.GreaterThan(invalidColor.g + .2f));
            view.OnEndDrag(pointer);
            Assert.That(_controller.Gold, Is.EqualTo(20));
            Assert.That(_controller.CaptureCombatSnapshot().Items, Has.Count.EqualTo(1));
            pointer = Pointer(view.transform);
            view.OnBeginDrag(pointer);
            pointer.position = Pointer(Find("Freeform Storage")).position;
            view.OnDrag(pointer); view.OnEndDrag(pointer);
            yield return null;
            Assert.That(_controller.StoredItemCount, Is.EqualTo(1));
            var stored = _controller.GetComponentsInChildren<PrototypeStorageItemView>().Single();
            Assert.That(stored.transform.Find("Item Artwork").GetComponent<Image>().sprite, Is.SameAs(view.Data.InventorySprite));
            Assert.That(stored.transform.Find("Label"), Is.Null);
            pointer = Pointer(stored.transform);
            stored.OnBeginDrag(pointer);
            pointer.position = Pointer(Find("Prototype Shop")).position;
            stored.OnDrag(pointer); stored.OnEndDrag(pointer);
            Assert.That(_controller.StoredItemCount, Is.EqualTo(1));
            Assert.That(_controller.Gold, Is.EqualTo(20));
            Assert.That(_controller.TryStartBattle(), Is.True);
            Assert.That(_controller.ActiveCombat.PlayerMaxHealth, Is.EqualTo(52.5));
            Assert.That(_controller.ActiveCombat.Player.Stats.Attack, Is.EqualTo(10.5));
            Assert.That(_controller.ActiveCombat.PlayerItems, Is.Empty);

            yield return LoadMenu();
            Assert.That(_controller.TrySelectCharacter("allen"), Is.True);
            Assert.That(_controller.TryStartRun(), Is.True);
            Assert.That(_controller.StageEntryStats.Attack, Is.EqualTo(10));
            Assert.That(_controller.CaptureCombatSnapshot().Items, Is.Empty);
            Assert.That(_controller.TryStartBattle(), Is.True);
        }

        [UnityTest]
        public IEnumerator AbandonStage_CancelPreservesRun_ConfirmLeavesWithoutPartialRewards()
        {
            yield return LoadMenu();
            Assert.That(_controller.TryStartRun(), Is.True);
            for (int i = 0; i < 4; i++) Assert.That(_controller.AdvanceRound(), Is.True);
            Lose();
            Assert.That(Find("Abandon Stage Button").gameObject.activeInHierarchy, Is.False);
            Assert.That(_controller.ReturnToPreparation(), Is.True);
            int gold = _controller.Gold;
            int ended = 0;
            _controller.RunEnded += _ => ended++;
            Click("Abandon Stage Button");
            Assert.That(Find("Abandon Stage Modal").gameObject.activeInHierarchy, Is.True);
            Assert.That(_controller.TryStartBattle(), Is.False);
            Assert.That(_controller.AdvanceRound(), Is.False);
            Assert.That(_controller.TryRerollShop(), Is.False);
            Assert.That(_controller.TryOpenSettings(), Is.False);
            Capture("AbandonStageConfirmation.png");
            Click("Cancel Abandon Stage");
            Assert.That(_controller.CanEditLoadout, Is.True);
            Assert.That(_controller.CurrentRound, Is.EqualTo(5));
            Assert.That(_controller.Lives, Is.EqualTo(_controller.StartingLives - 1));
            Assert.That(_controller.Gold, Is.EqualTo(gold));
            Assert.That(_controller.CaptureCombatSnapshot().Items, Has.Count.EqualTo(1));
            Click("Abandon Stage Button");
            Click("Confirm Abandon Stage");
            Assert.That(_controller.IsMainMenu, Is.True);
            Assert.That(_controller.Progress.SharedExperience, Is.Zero);
            Assert.That(_controller.Progress.GetStage("stage_01").HighestRound, Is.EqualTo(5));
            Assert.That(_controller.RunResult, Is.Null);
            Assert.That(_controller.CurrentShopItems, Is.Empty);
            Assert.That(ended, Is.Zero);
            Assert.That(_controller.TryStartRun(), Is.True);
            Assert.That(_controller.CurrentRound, Is.EqualTo(1));
            Assert.That(_controller.Lives, Is.EqualTo(_controller.StartingLives));
        }

        [UnityTest]
        public IEnumerator ExpandedGear_CraftsAndEquipsBothSlots_AndKeepsStatsWhenStoredInStage()
        {
            var initial = new PlayerProgress();
            var blueprints = Enumerable.Repeat("searing_twilight", 10).Concat(Enumerable.Repeat("stone_giant_cuirass", 10));
            Assert.That(initial.TryClaimReward("expanded-gear", new StageReward(0, 1000, blueprints),
                false, DateTimeOffset.UtcNow), Is.True);
            Assert.That(new PlayerProgressStore(_savePath).TrySave(initial, out _), Is.True);
            yield return LoadMenu();
            Click("Main Tab Equipment");
            Click("Show Equipment Crafting"); yield return null;
            var craftingIcon = Find("Crafting Choice searing_twilight").Find("Crafting Item Icon").GetComponent<Image>();
            Assert.That(craftingIcon.sprite, Is.SameAs(_controller.FindGearDefinition("searing_twilight").Icon));
            Assert.That(craftingIcon.rectTransform.localScale, Is.EqualTo(Vector3.one * 1.1f));
            Click("Crafting Choice searing_twilight"); yield return null;
            Assert.That(Find("Equipment Item Tooltip").GetComponentInChildren<TextMeshProUGUI>().text,
                Does.Contain(ItemTooltipContent.PlacementIconTag).And.Contain("치명타 확률 +5%p"));
            Capture("SearingTwilightCrafting.png");
            Click("Craft Unique Gear");
            Click("Equipment Details Backdrop"); yield return null;
            Click("Crafting Category Armor"); yield return null;
            Click("Crafting Choice stone_giant_cuirass");
            Click("Craft Unique Gear");
            Click("Equipment Details Backdrop");

            var twilight = _controller.Progress.UniqueGear.Single(gear => gear.GearId == "searing_twilight");
            var cuirass = _controller.Progress.UniqueGear.Single(gear => gear.GearId == "stone_giant_cuirass");
            Assert.That(_controller.TryEquipUniqueGear(UniqueGearSlot.Weapon, twilight.InstanceId), Is.True);
            Assert.That(_controller.TryEquipUniqueGear(UniqueGearSlot.Armor, cuirass.InstanceId), Is.True);
            var equippedIcon = Find("Equipment Slot Weapon").Find("Gear Badge/Gear Sprite");
            Assert.That(equippedIcon.localScale, Is.EqualTo(Vector3.one * 1.1f));
            Assert.That(_controller.TryStartRun(), Is.True);
            yield return null;
            Assert.That(_controller.CaptureCombatSnapshot().Items.Select(item => item.ItemId),
                Is.EquivalentTo(new[] { "searing_twilight", "stone_giant_cuirass" }));
            var bagItems = _controller.GetComponentsInChildren<BackpackItemView>();
            foreach (var item in bagItems)
            {
                Assert.That(item.transform.Find("Item Artwork").GetComponent<Image>().sprite, Is.SameAs(item.Data.InventorySprite));
                Assert.That(item.transform.Find("Label"), Is.Null);
            }
            Capture("ExpandedGearPreparation.png");
            var dagger = bagItems.Single(item => item.Data.ItemId == "searing_twilight");
            var pointer = Pointer(dagger.transform);
            dagger.OnBeginDrag(pointer);
            pointer.position = Pointer(Find("Freeform Storage")).position;
            dagger.OnDrag(pointer); dagger.OnEndDrag(pointer);
            Assert.That(_controller.StoredItemCount, Is.EqualTo(1));
            Assert.That(_controller.TryStartBattle(), Is.True);
            var combat = _controller.ActiveCombat;
            var armorView = _controller.GetComponentsInChildren<PrototypeBattleItemView>()
                .Single(item => item.Snapshot.ItemId == "stone_giant_cuirass");
            Assert.That(armorView.transform.Find("Item Artwork").GetComponent<Image>().sprite, Is.SameAs(armorView.Snapshot.InventorySprite));
            Assert.That(armorView.transform.Find("Label"), Is.Null);
            Assert.That(combat.PlayerItems.Single().Snapshot.GearEffect.Kind, Is.EqualTo(UniqueGearEffectKind.StoneGiantCuirass));
            Assert.That(combat.PlayerMaxHealth, Is.EqualTo(52.5).Within(.00001));
            Assert.That(combat.Player.Stats.Attack, Is.EqualTo(10.5));
            Assert.That(combat.Player.Stats.CriticalChanceBonusPercent, Is.EqualTo(5));
            Assert.That(combat.Player.Stats.ArmorGainBonusPercent, Is.EqualTo(5));
            Assert.That(combat.Advance(2).Single(e => e.Side == CombatSide.Player).ArmorGained, Is.EqualTo(52.5 * .05 * 1.05).Within(.00001));
        }

        [UnityTest]
        public IEnumerator SecondGearSet_UsesMenuIconsAndApprovedBackpackArtwork()
        {
            const string frost = "frost_dawn_fragment", lantern = "white_night_lantern";
            var accessories = new[] { "stone_guardian_idol", "executioners_spiked_ball", "phoenix_feather", "snowflake_rabbit", "charm_amulet" };
            var data = new PlayerProgress().Export();
            foreach (string gearId in new[] { frost, lantern }.Concat(accessories))
                data.uniqueGear.Add(new UniqueGearSaveData { instanceId = gearId, gearId = gearId, rarity = ItemRarity.Common,
                    slot = gearId is frost or lantern ? UniqueGearSlot.Weapon : UniqueGearSlot.AccessoryOrPet });
            Assert.That(new PlayerProgressStore(_savePath).TrySave(PlayerProgress.FromData(data), out _), Is.True);
            yield return LoadMenu();
            Click("Main Tab Equipment"); yield return null;
            Assert.That(Find("Equipment Inventory Viewport").GetComponent<ScrollRect>().verticalNormalizedPosition,
                Is.EqualTo(1f).Within(.001f));
            foreach (string gearId in new[] { frost, lantern }.Concat(accessories))
            {
                var icon = Find("Inventory Gear " + gearId).Find("Gear Badge/Gear Sprite").GetComponent<Image>();
                Assert.That(icon.enabled && icon.preserveAspect, Is.True, gearId);
                Assert.That(icon.sprite, Is.SameAs(_controller.FindGearDefinition(gearId).Icon), gearId);
            }
            Capture("SecondGearSetMenu.png");
            for (int i = 0; i < accessories.Length; i++)
            {
                string weapon = i % 2 == 0 ? frost : lantern;
                Assert.That(_controller.TryEquipUniqueGear(UniqueGearSlot.Weapon, weapon), Is.True);
                Assert.That(_controller.TryEquipUniqueGear(UniqueGearSlot.AccessoryOrPet, accessories[i]), Is.True);
                Assert.That(_controller.TryStartRun(), Is.True);
                yield return null;
                var items = _controller.GetComponentsInChildren<BackpackItemView>();
                Assert.That(items.Select(item => item.Data.ItemId), Is.EquivalentTo(new[] { weapon, accessories[i] }));
                foreach (var item in items)
                {
                    var sprite = item.transform.Find("Item Artwork").GetComponent<Image>();
                    Assert.That(sprite.sprite, Is.SameAs(item.Data.InventorySprite), item.Data.ItemId);
                    Assert.That(item.transform.Find("Label"), Is.Null, item.Data.ItemId);
                }
                Capture($"SecondGearSetBag-{accessories[i]}.png");
                Click("Abandon Stage Button");
                Click("Confirm Abandon Stage");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Lantern_KeepsPlagueWhenStartingTheSameRoundAgain()
        {
            var initial = new PlayerProgress();
            Assert.That(initial.TryClaimReward("lantern-retry", new StageReward(0, 500, Enumerable.Repeat("white_night_lantern", 10)),
                false, DateTimeOffset.UtcNow), Is.True);
            Assert.That(new PlayerProgressStore(_savePath).TrySave(initial, out _), Is.True);
            yield return LoadMenu();
            Click("Main Tab Equipment");
            Click("Show Equipment Crafting"); yield return null;
            Click("Crafting Choice white_night_lantern"); yield return null;
            var tooltip = Find("Equipment Item Tooltip");
            Assert.That(tooltip.Find("Tooltip Weapon Type").GetComponent<Text>().text, Is.EqualTo("마법 무기"));
            Click("Craft Unique Gear");
            Click("Equipment Details Backdrop");
            var lantern = _controller.Progress.UniqueGear.Single(item => item.GearId == "white_night_lantern");
            Assert.That(_controller.TryEquipUniqueGear(UniqueGearSlot.Weapon, lantern.InstanceId), Is.True);
            Assert.That(_controller.TryStartRun(), Is.True);
            var startingItem = _controller.CaptureCombatSnapshot().Items.Single();
            Assert.That(startingItem.Rotation, Is.EqualTo(ItemRotation.None));
            Assert.That(startingItem.OccupiedCells.Select(cell => cell - startingItem.Origin),
                Is.EquivalentTo(new[] { Vector2Int.zero, Vector2Int.right, new Vector2Int(2, 0), new Vector2Int(2, 1) }));
            Assert.That(_controller.TryStartBattle(), Is.True);
            var combat = _controller.ActiveCombat;
            var lanternView = _controller.GetComponentsInChildren<PrototypeBattleItemView>()
                .Single(item => item.Snapshot.ItemId == "white_night_lantern");
            Assert.That(lanternView.transform.Find("Item Artwork").GetComponent<Image>().sprite, Is.SameAs(startingItem.InventorySprite));
            Capture("WhiteNightLanternBattle.png");
            combat.PlayerWeapons.Single().Stats.CooldownSeconds = 40;
            var enemyWeapon = combat.EnemyWeapons.First();
            enemyWeapon.Stats.AttackDamage = 0;
            enemyWeapon.Stats.AccuracyPercent = 100;
            _controller.TickCombat(9.5f);
            combat.ApplyStatus(CombatSide.Enemy, StatusEffectKind.Poison, 5, CombatSide.Player);
            _controller.TickCombat(.5f);
            Assert.That(combat.GetStatusStacks(CombatSide.Player, StatusEffectKind.Plague), Is.EqualTo(2));
            enemyWeapon.Stats.AttackDamage = 10000;
            _controller.TickCombat(2);
            Assert.That(_controller.Phase, Is.EqualTo(PrototypePhase.Defeat));
            Assert.That(_controller.ReturnToPreparation(), Is.True);
            Assert.That(_controller.TryStartBattle(), Is.True);
            Assert.That(_controller.ActiveCombat.GetStatusStacks(CombatSide.Player, StatusEffectKind.Plague), Is.EqualTo(2));
            Assert.That(_controller.ActiveCombat.GetStatusStacks(CombatSide.Enemy, StatusEffectKind.Poison), Is.Zero);
        }

        [UnityTest]
        public IEnumerator OriginGear_CraftsEnhancesAndPromotesThroughEquipmentUi_WithPersistentCosts()
        {
            var initial = new PlayerProgress();
            Assert.That(initial.TryClaimReward("seed", new StageReward(0, 100000, Enumerable.Repeat("knight_sword", 20)),
                false, DateTimeOffset.UtcNow), Is.True);
            Assert.That(new PlayerProgressStore(_savePath).TrySave(initial, out _), Is.True);
            yield return LoadMenu();
            Click("Main Tab Equipment");
            Click("Show Equipment Crafting"); yield return null;
            Click("Crafting Choice knight_sword"); yield return null;
            Assert.That(Find("Craft Unique Gear").GetComponent<Button>().interactable, Is.True);
            Assert.That(Text("Crafting Shard Cost"), Is.EqualTo("500"));
            Assert.That(Text("Crafting Blueprint Cost"), Is.EqualTo("10"));
            Assert.That(Find("Equipment Item Tooltip").GetComponentInChildren<TextMeshProUGUI>().text,
                Does.Not.Contain("제작 비용").And.Not.Contain("설계도"));
            Assert.That(((RectTransform)Find("Craft Unique Gear")).anchoredPosition.x, Is.GreaterThan(250));
            Capture("OriginGearCrafting.png");
            Click("Craft Unique Gear"); yield return null;
            var center = _controller.Progress.UniqueGear.Single(gear => gear.GearId == "knight_sword" && gear.EquippedBy == "");
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(99500));
            Assert.That(_controller.Progress.GetBlueprints("knight_sword"), Is.EqualTo(10));
            Assert.That(Find("Craft Unique Gear").gameObject.activeInHierarchy, Is.True);
            Assert.That(Find("Enhance Unique Gear").gameObject.activeSelf, Is.False);
            Click("Equipment Details Backdrop");
            Click("Show Owned Equipment"); yield return null;
            Click("Inventory Gear " + center.InstanceId);
            for (int i = 0; i < 3; i++) { Click("Enhance Unique Gear"); yield return null; }
            Assert.That(_controller.Progress.UniqueGear.Single(gear => gear.InstanceId == center.InstanceId).Enhancement, Is.EqualTo(3));
            Assert.That(Find("Enhance Unique Gear").GetComponent<Button>().interactable, Is.False);
            Assert.That(Text("Enhancement Cost Amount"), Is.EqualTo("최대 강화"));
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(97300));
            Capture("OriginGearCommonMax.png");
            Assert.That(Find("Promote Unique Gear").GetComponent<Button>().interactable, Is.True);
            Click("Promote Unique Gear"); yield return null;
            Assert.That(Text("Promotion Material Count"), Is.EqualTo("재료 0 / 2"));
            Assert.That(Find("Confirm Promotion Materials").GetComponent<Button>().interactable, Is.False);
            Assert.That(Find("Promotion Inventory").GetComponentsInChildren<Button>().All(button => !button.interactable), Is.True);
            Capture("OriginGearPromotionNoMaterials.png");
            Click("Cancel Promotion Materials");
            Click("Equipment Details Backdrop");
            Click("Show Equipment Crafting"); yield return null;
            Click("Crafting Choice knight_sword");
            Click("Craft Unique Gear"); yield return null;
            Assert.That(_controller.Progress.GetBlueprints("knight_sword"), Is.Zero);
            Click("Equipment Details Backdrop");
            Click("Crafting Choice knight_sword");
            Assert.That(Find("Craft Unique Gear").GetComponent<Button>().interactable, Is.False);
            Assert.That(Find("Craft Unique Gear").GetComponent<CanvasGroup>().alpha, Is.LessThan(.5f));
            Capture("OriginGearCraftingInsufficient.png");
            Click("Equipment Details Backdrop");
            Assert.That(_controller.TryUnequipUniqueGear(UniqueGearSlot.Weapon), Is.True);
            Click("Show Owned Equipment"); yield return null;
            Click("Inventory Gear " + center.InstanceId);
            Assert.That(Find("Promote Unique Gear").GetComponent<Button>().interactable, Is.True);
            var materials = _controller.Progress.PromotionMaterials(center.InstanceId).Take(2).Select(gear => gear.InstanceId).ToArray();
            File.Delete(_savePath); Directory.CreateDirectory(_savePath);
            try
            {
                Assert.That(_controller.TryPromoteUniqueGear(center.InstanceId, materials), Is.False);
                Assert.That(_controller.Progress.UniqueGear.Count, Is.EqualTo(4));
                Assert.That(_controller.Progress.UniqueGear.Single(gear => gear.InstanceId == center.InstanceId).Rarity, Is.EqualTo(ItemRarity.Common));
            }
            finally { Directory.Delete(_savePath); }
            Click("Promote Unique Gear");
            yield return null;
            Assert.That(Find("Confirm Promotion Materials").GetComponent<Button>().interactable, Is.False);
            var candidates = Find("Promotion Inventory").GetComponentsInChildren<Button>().ToArray();
            Assert.That(candidates.Take(2).All(button => button.interactable), Is.True);
            Assert.That(candidates.Skip(2).All(button => !button.interactable), Is.True);
            foreach (string id in materials) Click("Promotion Candidate " + id);
            Assert.That(Text("Promotion Material Count"), Is.EqualTo("재료 2 / 2"));
            Click("Promotion Selected Material 0");
            Assert.That(Find("Confirm Promotion Materials").GetComponent<Button>().interactable, Is.False);
            Click("Cancel Promotion Materials");
            Assert.That(_controller.Progress.UniqueGear.Count, Is.EqualTo(4));
            Click("Promote Unique Gear");
            yield return null;
            foreach (string id in materials) Click("Promotion Candidate " + id);
            Capture("OriginGearPromotionConfirmation.png");
            Click("Confirm Promotion Materials"); yield return null;
            Assert.That(_controller.Progress.UniqueGear.Count, Is.EqualTo(2));
            var promoted = _controller.Progress.UniqueGear.Single(gear => gear.InstanceId == center.InstanceId);
            Assert.That(promoted.Rarity, Is.EqualTo(ItemRarity.Uncommon));
            Assert.That(promoted.Enhancement, Is.Zero);
            Assert.That(Find("Equipment Slot Weapon").Find("Gear Badge").gameObject.activeSelf, Is.False);
            Capture("OriginGearUncommon.png");
            Assert.That(Text("Enhancement Cost Amount"), Is.EqualTo("2K"));
            Click("Enhance Unique Gear"); yield return null;
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(94800));
            Click("Equip Unique Gear"); yield return null;
            Assert.That(_controller.GetCharacterStats(_controller.SelectedCharacter).Attack, Is.EqualTo(10.7).Within(.0001));
            yield return LoadMenu();
            Assert.That(_controller.Progress.UniqueGear.Single(gear => gear.InstanceId == center.InstanceId).Enhancement, Is.EqualTo(1));
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(94800));
        }

        [UnityTest]
        public IEnumerator CraftingCategories_FilterSlotsAndRetainCraftPopup_ForConsecutiveCrafts()
        {
            var initial = new PlayerProgress();
            initial.TryClaimReward("repeat-craft", new StageReward(0, 1600, Enumerable.Repeat("knight_sword", 20)), false, DateTimeOffset.UtcNow);
            Assert.That(new PlayerProgressStore(_savePath).TrySave(initial, out _), Is.True);
            yield return LoadMenu();
            Assert.That(Text("Main Experience Amount"), Is.EqualTo("0"));
            Assert.That(Text("Main Origin Shard Amount"), Is.EqualTo("1.6K"));
            var experience = (RectTransform)Find("Main Experience Wallet");
            var shards = (RectTransform)Find("Main Origin Shard Wallet");
            Assert.That(experience.rect.width, Is.EqualTo(144));
            Assert.That(shards.rect.size, Is.EqualTo(experience.rect.size));
            Click("Main Tab Equipment"); Click("Show Equipment Crafting"); yield return null;
            var viewport = (RectTransform)Find("Equipment Inventory Viewport");
            var categories = (RectTransform)Find("Crafting Categories");
            Assert.That(categories.rect.width, Is.EqualTo(viewport.rect.width));
            var left = (RectTransform)Find("Crafting Category Weapon");
            var right = (RectTransform)Find("Crafting Category AccessoryOrPet");
            Assert.That(left.anchoredPosition.x - left.rect.width / 2, Is.EqualTo(-categories.rect.width / 2).Within(.001f));
            Assert.That(right.anchoredPosition.x + right.rect.width / 2, Is.EqualTo(categories.rect.width / 2).Within(.001f));
            Assert.That(viewport.anchoredPosition.y + viewport.rect.height / 2,
                Is.LessThan(categories.anchoredPosition.y - categories.rect.height / 2));
            var choices = Find("Equipment Inventory Items");
            Assert.That(choices.GetComponentsInChildren<Button>().Length, Is.EqualTo(5));
            Assert.That(choices.GetComponentsInChildren<Transform>().Any(t => t.name == "Gear Rarity Border"), Is.False);
            Capture("CraftingWeaponCategory.png");
            Click("Crafting Category Armor"); yield return null;
            Assert.That(choices.GetComponentsInChildren<Button>().Length, Is.EqualTo(4));
            Assert.That(Find("Empty Equipment Inventory").gameObject.activeInHierarchy, Is.False);
            Click("Crafting Category AccessoryOrPet"); yield return null;
            Assert.That(choices.GetComponentsInChildren<Button>().Length, Is.EqualTo(5));
            Assert.That(Find("Empty Equipment Inventory").gameObject.activeInHierarchy, Is.False);
            Capture("CraftingAccessoryCategory.png");
            Click("Crafting Category Weapon"); yield return null;
            Click("Crafting Choice knight_sword");
            var popup = Find("Equipment Item Tooltip");
            for (int i = 0; i < 2; i++)
            {
                Click("Craft Unique Gear"); yield return null;
                Assert.That(popup.gameObject.activeInHierarchy, Is.True);
                Assert.That(Find("Craft Unique Gear").gameObject.activeInHierarchy, Is.True);
                Assert.That(Find("Enhance Unique Gear").gameObject.activeSelf, Is.False);
                Assert.That(popup.Find("Tooltip Name").GetComponent<Text>().text, Is.EqualTo("기사의 보검"));
                Assert.That(((RectTransform)Find("Main Experience Wallet")).rect.size,
                    Is.EqualTo(((RectTransform)Find("Main Origin Shard Wallet")).rect.size));
            }
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(600));
            Assert.That(_controller.Progress.GetBlueprints("knight_sword"), Is.Zero);
            Assert.That(_controller.Progress.UniqueGear.Count(gear => gear.GearId == "knight_sword" && gear.EquippedBy == ""), Is.EqualTo(2));
            Assert.That(Find("Craft Unique Gear").GetComponent<Button>().interactable, Is.False);
            Assert.That(_controller.TryCraftUniqueGear("knight_sword"), Is.False);
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(600));
            Capture("CraftingPopupAfterRepeatedCrafts.png");
            Click("Equipment Details Backdrop");
            Assert.That(Find("Crafting Categories").gameObject.activeInHierarchy, Is.True);
            Click("Show Owned Equipment"); yield return null;
            Assert.That(Find("Crafting Categories").gameObject.activeSelf, Is.False);
            Assert.That(choices.GetComponentsInChildren<Button>().Length, Is.EqualTo(4));
            var ownedTabs = (RectTransform)Find("Owned Equipment Categories");
            Assert.That(ownedTabs.gameObject.activeInHierarchy, Is.True);
            Assert.That(ownedTabs.GetComponentsInChildren<Button>().Select(button => button.GetComponentInChildren<Text>().text),
                Is.EqualTo(new[] { "전체", "무기", "방어구", "장신구 / 펫" }));
            Assert.That(ownedTabs.rect.width, Is.EqualTo(viewport.rect.width));
            Assert.That(viewport.anchoredPosition.y + viewport.rect.height / 2,
                Is.LessThan(ownedTabs.anchoredPosition.y - ownedTabs.rect.height / 2));
            Capture("OwnedEquipmentAllCategory.png");
            Click("Gear Lock Mode");
            foreach (var category in new[] { "Armor", "AccessoryOrPet" })
            {
                Click("Owned Category " + category); yield return null;
                Assert.That(choices.GetComponentsInChildren<Button>(), Is.Empty);
                Assert.That(Text("Empty Equipment Inventory"), Is.EqualTo("해당 종류의 보유 장비가 없습니다."));
            }
            Capture("OwnedEquipmentEmptyCategory.png");
            Click("Owned Category Weapon"); yield return null;
            Assert.That(choices.GetComponentsInChildren<Button>().Length, Is.EqualTo(4));
            var owned = _controller.Progress.UniqueGear.First(item => item.EquippedBy == "");
            Click("Inventory Gear " + owned.InstanceId);
            Assert.That(_controller.Progress.UniqueGear.Single(item => item.InstanceId == owned.InstanceId).IsLocked, Is.True);
            Assert.That(Find("Equipment Details Modal").gameObject.activeSelf, Is.False);
            Assert.That(Find("Inventory Gear " + owned.InstanceId).Find("Gear Badge/Gear Locked").gameObject.activeSelf, Is.True);
            Click("Gear Lock Mode");
            Capture("OwnedEquipmentWeaponCategory.png");
            Click("Owned Category All"); yield return null;
            Assert.That(choices.GetComponentsInChildren<Button>().Length, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator CurrencyWallets_ShowCompactAmountsAndExactHoverDetails_AndCostsAndRewardsUseTheSameUnits()
        {
            var initial = new PlayerProgress();
            initial.TryClaimReward("compact-seed", new StageReward(1234567, 9876543210), false, DateTimeOffset.UtcNow);
            initial.RecordRound("origin_mine_03", 12, 12, cleared: true);
            Assert.That(new PlayerProgressStore(_savePath).TrySave(initial, out _), Is.True);
            yield return LoadMenu();
            Assert.That(Text("Main Experience Amount"), Is.EqualTo("1.2M"));
            Assert.That(Text("Main Origin Shard Amount"), Is.EqualTo("9.9B"));
            var experience = (RectTransform)Find("Main Experience Wallet");
            var shards = (RectTransform)Find("Main Origin Shard Wallet");
            Assert.That(experience.sizeDelta, Is.EqualTo(shards.sizeDelta));
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(Pointer(experience), hits);
            Assert.That(hits.First().gameObject, Is.EqualTo(experience.gameObject));
            var hover = experience.GetComponent<PrototypeCurrencyHover>();
            hover.OnPointerEnter(Pointer(experience));
            var experienceTooltip = Find("경험치 Currency Tooltip");
            Assert.That(experienceTooltip.Find("Currency Tooltip Name").GetComponent<Text>().text, Is.EqualTo("경험치"));
            Assert.That(experienceTooltip.Find("Currency Tooltip Amount").GetComponent<Text>().text, Is.EqualTo("1,234,567"));
            Capture("ExperienceExactBalanceTooltip.png");
            hover.OnPointerExit(Pointer(experience));
            shards.GetComponent<PrototypeCurrencyHover>().OnPointerEnter(Pointer(shards));
            var shardTooltip = Find("기원의 파편 Currency Tooltip");
            Assert.That(shardTooltip.Find("Currency Tooltip Name").GetComponent<Text>().text, Is.EqualTo("기원의 파편"));
            Assert.That(shardTooltip.Find("Currency Tooltip Amount").GetComponent<Text>().text, Is.EqualTo("9,876,543,210"));
            Capture("ShardExactBalanceTooltip.png");
            shards.GetComponent<PrototypeCurrencyHover>().OnPointerExit(Pointer(shards));
            Assert.That(_controller.Progress.SharedExperience, Is.EqualTo(1234567));
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(9876543210));
            Click("Main Tab Characters"); yield return null;
            for (int i = 0; i < 11; i++) Click("Character Level Up Button");
            Assert.That(Text("Character Level Up Cost"), Is.EqualTo("1.2K"));
            Capture("CompactCharacterLevelCost.png");
            Click("Main Tab Stages"); yield return null;
            Click("Mine Stage Category"); yield return null;
            Click("Stage Choice origin_mine_04");
            Assert.That(Find("Stage Reward Origin Shards").GetComponentInChildren<Text>().text, Is.EqualTo("1K"));
            Assert.That(((RectTransform)Find("Stage Confirm Button")).sizeDelta.y,
                Is.EqualTo(((RectTransform)Find("Sweep Mine Stage")).sizeDelta.y));
            Assert.That(((RectTransform)Find("Stage Confirm Button")).anchoredPosition.y,
                Is.EqualTo(((RectTransform)Find("Sweep Mine Stage")).anchoredPosition.y));
            Capture("CompactStageRewards.png");
        }

        [UnityTest]
        public IEnumerator GearLockAndDismantle_ProtectOwnedItems_PreviewExactRewards_AndCommitOnlyAfterSaving()
        {
            var data = new PlayerProgress().Export();
            data.uniqueGear.Add(new UniqueGearSaveData { instanceId = "salvage_sword_2", gearId = "knight_sword", rarity = ItemRarity.Common,
                enhancement = 2, slot = UniqueGearSlot.Weapon, equippedBy = "" });
            data.uniqueGear.Add(new UniqueGearSaveData { instanceId = "salvage_sword_0", gearId = "knight_sword", rarity = ItemRarity.Common,
                slot = UniqueGearSlot.Weapon, equippedBy = "" });
            data.uniqueGear.Add(new UniqueGearSaveData { instanceId = "salvage_bow_0", gearId = "silver_longbow", rarity = ItemRarity.Uncommon,
                slot = UniqueGearSlot.Weapon, equippedBy = "" });
            for (int i = 0; i < 18; i++)
                data.uniqueGear.Add(new UniqueGearSaveData { instanceId = "protected_bow_" + i, gearId = "silver_longbow", rarity = ItemRarity.Uncommon,
                    slot = UniqueGearSlot.Weapon, equippedBy = "", isLocked = true });
            Assert.That(new PlayerProgressStore(_savePath).TrySave(PlayerProgress.FromData(data), out _), Is.True);
            yield return LoadMenu();
            Click("Main Tab Equipment"); yield return null;
            Assert.That(((RectTransform)Find("Gear Lock Mode")).anchoredPosition.x,
                Is.GreaterThan(((RectTransform)Find("Open Gear Dismantle")).anchoredPosition.x));
            var tile = Find("Inventory Gear salvage_sword_2");
            Click("Gear Lock Mode"); Click("Inventory Gear salvage_sword_2");
            Assert.That(Find("Equipment Details Modal").gameObject.activeSelf, Is.False);
            Assert.That(Find("Inventory Gear salvage_sword_2"), Is.SameAs(tile), "Lock mode must keep the visible list in place.");
            Assert.That(tile.Find("Gear Badge/Gear Locked").gameObject.activeSelf, Is.True);
            Assert.That(tile.Find("Gear Badge/Gear Locked").GetComponent<PrototypeShopLockIcon>().color.g, Is.GreaterThan(.7));
            Assert.That(_controller.Progress.UniqueGear.Single(item => item.InstanceId == "salvage_sword_2").IsLocked, Is.True);
            Capture("EquipmentLockMode.png");
            Click("Gear Lock Mode"); Click("Inventory Gear salvage_sword_2");
            var detailLock = (RectTransform)Find("Equipment Detail Lock");
            Assert.That(detailLock.gameObject.activeInHierarchy, Is.True);
            Assert.That(detailLock.rect.width, Is.EqualTo(25));
            Assert.That(detailLock.anchoredPosition.x, Is.GreaterThan(100));
            Capture("LockedGearDetail.png");
            Click("Equipment Details Backdrop");
            yield return LoadMenu();
            Assert.That(_controller.Progress.UniqueGear.Single(item => item.InstanceId == "salvage_sword_2").IsLocked, Is.True);
            Click("Main Tab Equipment"); yield return null;
            Click("Gear Lock Mode"); Click("Inventory Gear salvage_sword_2");
            Click("Inventory Gear salvage_sword_0"); Click("Inventory Gear salvage_sword_0");
            Assert.That(_controller.Progress.UniqueGear.Single(item => item.InstanceId == "salvage_sword_0").IsLocked, Is.False);
            Click("Gear Lock Mode");
            Click("Open Gear Dismantle"); yield return null;
            Assert.That(_controller.TryOpenSettings(), Is.False);
            var candidates = Find("Dismantle Inventory").GetComponentsInChildren<Button>();
            Assert.That(candidates.Take(3).All(button => button.interactable), Is.True);
            Assert.That(candidates.Skip(3).All(button => !button.interactable), Is.True);
            Assert.That(candidates.Skip(3).All(button => button.GetComponent<CanvasGroup>().alpha < .5f), Is.True);
            var scroll = Find("Dismantle Inventory Viewport").GetComponent<ScrollRect>();
            Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));
            Assert.That(Find("Confirm Gear Dismantle").GetComponent<Button>().interactable, Is.False);
            Click("Dismantle Candidate salvage_sword_2");
            Assert.That(Text("Dismantle Shard Reward Amount"), Is.EqualTo("기원의 파편 850"));
            Assert.That(Text("Dismantle Blueprint knight_sword Amount"), Is.EqualTo("기사의 보검 설계도 8"));
            Click("Dismantle Candidate salvage_sword_0");
            Assert.That(Text("Dismantle Shard Reward Amount"), Is.EqualTo("기원의 파편 1,100"));
            Assert.That(Text("Dismantle Blueprint knight_sword Amount"), Is.EqualTo("기사의 보검 설계도 16"));
            Click("Dismantle Candidate salvage_sword_0");
            Assert.That(Text("Dismantle Shard Reward Amount"), Is.EqualTo("기원의 파편 850"));
            Click("Dismantle Candidate salvage_sword_0");
            Click("Dismantle Candidate salvage_bow_0");
            Assert.That(Text("Dismantle Shard Reward Amount"), Is.EqualTo("기원의 파편 2,950"));
            Assert.That(Text("Dismantle Blueprint silver_longbow Amount"), Is.EqualTo("은빛 장궁 설계도 24"));
            Assert.That(Find("Dismantle Rewards").GetComponentsInChildren<Text>().Length, Is.EqualTo(3));
            Capture("DismantleMixedBlueprintRewards.png");
            Click("Dismantle Candidate salvage_bow_0");
            Capture("DismantleSelectedRewards.png");
            scroll.verticalNormalizedPosition = 0; yield return null;
            Capture("DismantleProtectedItems.png");
            File.Delete(_savePath); Directory.CreateDirectory(_savePath);
            try
            {
                Click("Confirm Gear Dismantle");
                Assert.That(Text("Dismantle Error"), Is.Not.Empty);
                Assert.That(Find("Gear Dismantle Screen").gameObject.activeSelf, Is.True);
                Assert.That(_controller.Progress.OriginShards, Is.Zero);
                Assert.That(_controller.Progress.UniqueGear.Any(item => item.InstanceId == "salvage_sword_2"), Is.True);
            }
            finally { Directory.Delete(_savePath); }
            Click("Confirm Gear Dismantle"); yield return null;
            Assert.That(Find("Gear Dismantle Screen").gameObject.activeSelf, Is.False);
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(1100));
            Assert.That(_controller.Progress.GetBlueprints("knight_sword"), Is.EqualTo(16));
            Assert.That(_controller.Progress.UniqueGear.Any(item => item.InstanceId.StartsWith("salvage_sword")), Is.False);
            Assert.That(_controller.Progress.UniqueGear.Count(item => item.IsLocked), Is.EqualTo(18));
            Assert.That(_controller.TryDismantleUniqueGear(new[] { "salvage_sword_2", "salvage_sword_0" }), Is.False);
            yield return LoadMenu();
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(1100));
            Assert.That(_controller.Progress.GetBlueprints("knight_sword"), Is.EqualTo(16));
            Assert.That(_controller.Progress.UniqueGear.Count(item => item.IsLocked), Is.EqualTo(18));
            Assert.That(_controller.Progress.GetEquippedGear("allen", UniqueGearSlot.Weapon), Is.Not.Null);
            Assert.That(_controller.Progress.GetEquippedGear("serena", UniqueGearSlot.Weapon), Is.Not.Null);
            _controller.TryStartRun();
            Assert.That(_controller.TrySetUniqueGearLocked("protected_bow_0", false), Is.False);
            Assert.That(_controller.TryDismantleUniqueGear(new[] { "protected_bow_0" }), Is.False);
        }

        [UnityTest]
        public IEnumerator OriginMine_FailureAndAbandonKeepTickets_ClearAndSweepPayExactlyOnce_AndProgressIsIndependent()
        {
            yield return LoadMenu();
            Assert.That(Text("Main Mine Tickets"), Is.EqualTo("5 / 5"));
            Assert.That(_controller.IsStageUnlocked("origin_mine_01"), Is.True);
            Assert.That(_controller.IsStageUnlocked("origin_mine_02"), Is.False);
            _controller.ShowStageSelection();
            Assert.That(Find("Stage Background Illustration").GetComponent<Image>().sprite.name, Is.EqualTo("DungeonSelection"));
            Click("Mine Stage Category"); yield return null;
            Assert.That(Find("Stage Background Illustration").GetComponent<Image>().sprite.name, Is.EqualTo("OriginMineSelection"));
            Click("Normal Stage Category"); yield return null;
            Assert.That(Find("Stage Background Illustration").GetComponent<Image>().sprite.name, Is.EqualTo("DungeonSelection"));
            Click("Mine Stage Category"); yield return null;
            var categoryHits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(Pointer(Find("Main Tab Home")), categoryHits);
            Assert.That(categoryHits.First().gameObject.name, Is.EqualTo("Main Tab Home"));
            Assert.That(Text("Stage Preview Name"), Does.Contain("기원의 광산 1"));
            Assert.That(Find("Stage Reward Origin Shards").GetComponentInChildren<Text>().text, Is.EqualTo("500"));
            Assert.That(Find("Stage Reward Blueprints").GetComponentInChildren<Text>().text, Is.EqualTo("5"));
            Assert.That(Find("Sweep Mine Stage").GetComponent<RectTransform>().rect.height, Is.GreaterThan(46));
            Assert.That(Text("Sweep Ticket Cost"), Is.EqualTo("1"));
            Assert.That(Find("Sweep Mine Stage").GetComponent<Button>().interactable, Is.False);
            Capture("OriginMineSelection.png");
            Click("Stage Confirm Button");
            Assert.That(_controller.Phase, Is.EqualTo(PrototypePhase.MainMenu));
            Click("Stage Entry Start Button");
            Assert.That(_controller.Phase, Is.EqualTo(PrototypePhase.Preparation));
            Assert.That(_controller.Progress.MineTickets, Is.EqualTo(5));
            Lose();
            Assert.That(Find("Battle Stage Illustration").GetComponent<Image>().sprite.name, Is.EqualTo("OriginMineSelection"));
            Assert.That(Find("Battle Stage Illustration").GetComponent<Image>().raycastTarget, Is.False);
            Capture("OriginMineBattleBackdrop.png");
            Assert.That(_controller.Progress.MineTickets, Is.EqualTo(5));
            Assert.That(_controller.Progress.OriginShards, Is.Zero);
            _controller.ReturnToPreparation();
            Click("Abandon Stage Button"); Click("Confirm Abandon Stage");
            Assert.That(_controller.Progress.MineTickets, Is.EqualTo(5));
            Assert.That(_controller.TryStartRun(), Is.True);
            for (int i = 0; i < 11; i++) _controller.AdvanceRound();
            Win();
            Assert.That(_controller.Progress.MineTickets, Is.EqualTo(4));
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(500));
            Assert.That(_controller.Progress.SharedExperience, Is.Zero);
            Assert.That(_controller.AvailableGear.Sum(gear => _controller.Progress.GetBlueprints(gear.GearId)), Is.EqualTo(5));
            Assert.That(_controller.IsStageUnlocked("origin_mine_02"), Is.True);
            Assert.That(_controller.IsStageUnlocked("stage_02"), Is.False);
            Capture("OriginMineClearedRewards.png");
            _controller.TickCombat(200);
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(500));
            Assert.That(_controller.TryReturnToMainMenu(), Is.True);
            _controller.ShowStageSelection(); yield return null;
            Assert.That(Find("Sweep Mine Stage").GetComponent<Button>().interactable, Is.True);
            Click("Sweep Mine Stage"); yield return null;
            Assert.That(Text("Reward Popup Contents"), Does.Contain("500").And.Contain("설계도"));
            Assert.That(_controller.Progress.MineTickets, Is.EqualTo(3));
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(1000));
            Capture("OriginMineSweepRewards.png");
            Assert.That(_controller.TrySweepStage("origin_mine_01"), Is.False, "A second click while the reward popup is open cannot spend another ticket.");
            Click("Reward Popup Close");
            for (int i = 0; i < 3; i++)
            {
                Assert.That(_controller.TrySweepStage("origin_mine_01"), Is.True);
                Click("Reward Popup Close");
            }
            Assert.That(_controller.Progress.MineTickets, Is.Zero);
            Assert.That(_controller.TrySweepStage("origin_mine_01"), Is.False);
            _controller.ShowMainMenuTab(MainMenuTab.Home);
            Assert.That(_controller.TryStartRun(), Is.False);
            Assert.That(Text("Main Mine Tickets"), Is.EqualTo("0 / 5"));
            Assert.That(Text("Main Mine Ticket Timer"), Does.StartWith("다음 충전"));
            Capture("OriginMineTicketsDepleted.png");
            yield return LoadMenu();
            Assert.That(_controller.Progress.MineTickets, Is.Zero);
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(2500));
#if UNITY_EDITOR
            Assert.That(_controller.RefillMineTicketsForTesting(out _), Is.True);
            Assert.That(_controller.Progress.MineTickets, Is.EqualTo(5));
            Assert.That(Text("Main Mine Tickets"), Is.EqualTo("5 / 5"));
#endif
        }

        [UnityTest]
        public IEnumerator OriginMine_SaveFailureKeepsTicketAndRewardTogether_AndReturnRetriesSettlement()
        {
            yield return LoadMenu();
            _controller.TrySelectStage("origin_mine_01"); _controller.TryStartRun();
            for (int i = 0; i < 11; i++) _controller.AdvanceRound();
            File.Delete(_savePath); Directory.CreateDirectory(_savePath);
            try
            {
                Win();
                Assert.That(_controller.Progress.MineTickets, Is.EqualTo(5));
                Assert.That(_controller.Progress.OriginShards, Is.Zero);
                Assert.That(_controller.TryReturnToMainMenu(), Is.False);
            }
            finally { Directory.Delete(_savePath); }
            Assert.That(_controller.TryReturnToMainMenu(), Is.True);
            Assert.That(_controller.Progress.MineTickets, Is.EqualTo(4));
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(500));
            yield return LoadMenu();
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(500));
        }

        [UnityTest]
        public IEnumerator SelectionsAndHighestRound_SurviveReloadAfterGameOver()
        {
            SeedClearedStages(4);
            yield return LoadMenu(); _controller.TrySelectCharacter("serena"); _controller.TrySelectStage("stage_05");
            _controller.TryStartRun(); _controller.AdvanceRound(); _controller.AdvanceRound();
            Assert.That(_controller.Progress.GetStage("stage_05").HighestRound, Is.EqualTo(3));
            for (int i = 0; i < _controller.StartingLives; i++) { Lose(); if (i < _controller.StartingLives - 1) _controller.ReturnToPreparation(); }
            Assert.That(_controller.Phase, Is.EqualTo(PrototypePhase.GameOver));
            _controller.TryReturnToMainMenu();
            Assert.That(File.Exists(_savePath), Is.True);
            yield return LoadMenu();
            Assert.That(_controller.SelectedCharacter.CharacterId, Is.EqualTo("serena"));
            Assert.That(_controller.CurrentStageId, Is.EqualTo("stage_05"));
            Assert.That(_controller.Progress.GetStage("stage_05").HighestRound, Is.EqualTo(3));
            Assert.That(_controller.Progress.GetStage("stage_05").Cleared, Is.False);
            _controller.ShowStageSelection();
            Assert.That(Text("Stage Preview Progress"), Does.Contain("최고 도달 3"));
            Assert.That(_controller.CurrentShopItems, Is.Empty);
            _controller.TryStartRun();
            Assert.That(_controller.CurrentRound, Is.EqualTo(1)); Assert.That(_controller.Gold, Is.EqualTo(20)); Assert.That(_controller.Lives, Is.EqualTo(_controller.StartingLives));
        }

        [UnityTest]
        public IEnumerator ClearRecord_IsStageSpecificPersistentAndNeverLostOnAWeakerRetry()
        {
            yield return LoadMenu(); _controller.TrySelectCharacter("serena"); _controller.TryStartRun();
            for (int i = 0; i < 11; i++) _controller.AdvanceRound();
            _controller.TryStartBattle();
            var sword = _controller.ActiveCombat.PlayerWeapons.First(); sword.Stats.AttackDamage = 10000; sword.Stats.AccuracyPercent = 100;
            _controller.TickCombat(2.5f); Assert.That(_controller.Phase, Is.EqualTo(PrototypePhase.Completed));
            Assert.That(_controller.Progress.GetStage("stage_01").Cleared, Is.True);
            _controller.TickCombat(200); _controller.TryReturnToMainMenu();
            _controller.ShowStageSelection(); yield return null;
            Assert.That(Text("Stage Preview Progress"), Does.Contain("클리어").And.Contain("12 / 12"));
            Capture("StageSelectionCleared.png");
            Assert.That(Find("Stage Choice stage_02").GetComponent<Button>().interactable, Is.True);
            Assert.That(Find("Stage Choice stage_03").GetComponent<Button>().interactable, Is.False);
            Assert.That(_controller.IsStageUnlocked("stage_02"), Is.True);
            _controller.CloseSelectionScreens();
            Assert.That(_controller.TrySelectStage("stage_05"), Is.False); Assert.That(_controller.Progress.GetStage("stage_05").Cleared, Is.False);
            _controller.TrySelectStage("stage_01"); _controller.TryStartRun();
            for (int i = 0; i < _controller.StartingLives; i++) { Lose(); if (i < _controller.StartingLives - 1) _controller.ReturnToPreparation(); }
            _controller.TryReturnToMainMenu(); yield return LoadMenu();
            Assert.That(_controller.Progress.GetStage("stage_01").Cleared, Is.True);
            Assert.That(_controller.Progress.GetStage("stage_01").HighestRound, Is.EqualTo(12));
            Assert.That(_controller.Progress.GetStage("stage_05").HighestRound, Is.Zero);
            Assert.That(_controller.IsStageUnlocked("stage_02"), Is.True);
            Assert.That(_controller.TrySelectStage("stage_02"), Is.True);
            Assert.That(_controller.TrySelectStage("stage_03"), Is.False);
        }

        [UnityTest]
        public IEnumerator RemovedContentSelections_FallBackToAvailableDefaultsWithoutDeletingOldRecords()
        {
            var progress = new PlayerProgress(); progress.SelectCharacter("removed_character"); progress.SelectStage("stage_08_example");
            progress.RecordRound("stage_08_example", 8, 12);
            Assert.That(new PlayerProgressStore(_savePath).TrySave(progress, out _), Is.True);
            yield return LoadMenu();
            Assert.That(_controller.SelectedCharacter.CharacterId, Is.EqualTo("allen")); Assert.That(_controller.CurrentStageId, Is.EqualTo("stage_01"));
            Assert.That(_controller.Progress.GetStage("stage_08_example").HighestRound, Is.EqualTo(8));
            Assert.That(_controller.TrySelectCharacter("missing"), Is.False); Assert.That(_controller.TrySelectStage("missing"), Is.False);
            _controller.TryStartRun();
            var loaded = new PlayerProgressStore(_savePath).Load(out _);
            Assert.That(loaded.SelectedCharacterId, Is.EqualTo("allen")); Assert.That(loaded.GetStage("stage_08_example").HighestRound, Is.EqualTo(8));
        }

        private void Lose()
        {
            Assert.That(_controller.TryStartBattle(), Is.True);
            foreach (var weapon in _controller.ActiveCombat.PlayerWeapons) weapon.Stats.AttackDamage = 0;
            var enemy = _controller.ActiveCombat.EnemyWeapons.First(); enemy.Stats.AttackDamage = 10000; enemy.Stats.AccuracyPercent = 100;
            _controller.TickCombat(2);
        }
        [UnityTest]
        public IEnumerator MainTabs_AreExclusive_CancelUnconfirmedPreview_AndHideDuringRun()
        {
            yield return LoadMenu();
            Assert.That(((RectTransform)Find("Main Tab Characters")).anchoredPosition.x, Is.LessThan(0));
            Assert.That(((RectTransform)Find("Main Tab Home")).anchoredPosition.x, Is.Zero);
            Assert.That(((RectTransform)Find("Main Tab Stages")).anchoredPosition.x, Is.GreaterThan(0));
            Assert.That(((RectTransform)Find("Main Tabs")).anchoredPosition.y, Is.LessThan(-300));
            var wallet = Find("Main Experience Wallet");
            Assert.That(((RectTransform)wallet).anchoredPosition.y, Is.GreaterThan(300));
            Assert.That(((RectTransform)wallet).anchoredPosition.x, Is.LessThan(0));
            Assert.That(wallet.GetComponent<Image>().sprite.name, Is.EqualTo("Guild Iron"));
            Assert.That(wallet.gameObject.activeInHierarchy, Is.True);
            Assert.That(Find("Main Experience Icon").GetComponent<PrototypeExperienceIcon>(), Is.Not.Null);
            Assert.That(_controller.ActiveMainTab, Is.EqualTo(MainMenuTab.Home));
            Assert.That(Find("Main Navigation").gameObject.activeInHierarchy, Is.True);
            Click("Main Tab Characters"); yield return null;
            Assert.That(_controller.ActiveMainTab, Is.EqualTo(MainMenuTab.Characters));
            Assert.That(Find("Main Menu Screen").gameObject.activeSelf, Is.False);
            Assert.That(Find("Character Selection Screen").gameObject.activeSelf, Is.True);
            Assert.That(wallet.gameObject.activeInHierarchy, Is.True);
            Carousel().Move(1); SettleCarousel();
            Click("Main Tab Stages"); yield return null;
            Assert.That(_controller.ActiveMainTab, Is.EqualTo(MainMenuTab.Stages));
            Assert.That(Find("Character Selection Screen").gameObject.activeSelf, Is.False);
            Assert.That(_controller.SelectedCharacter.CharacterId, Is.EqualTo("allen"));
            Assert.That(Find("Stage Selection Screen").gameObject.activeSelf, Is.True);
            Assert.That(wallet.gameObject.activeInHierarchy, Is.True);
            var fifth = Find("Stage Choice stage_05");
            Assert.That(RectTransformUtility.RectangleContainsScreenPoint((RectTransform)Find("Stage Choices Viewport"), Pointer(fifth).position), Is.True);
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(Pointer(fifth), hits);
            Assert.That(hits.Any(h => h.gameObject == fifth.gameObject), Is.True);
            Capture("MainTabsFiveStages.png");
            Click("Main Tab Home");
            Assert.That(Find("Stage Selection Screen").gameObject.activeSelf, Is.False);
            Assert.That(Find("Main Menu Screen").gameObject.activeSelf, Is.True);
            Click("Main Tab Characters"); Assert.That(Carousel().PreviewedCharacter.CharacterId, Is.EqualTo("allen"));
            Click("Character Selection Back Button");
            _controller.TryStartRun();
            Assert.That(Find("Main Navigation").gameObject.activeSelf, Is.False);
            Assert.That(wallet.gameObject.activeInHierarchy, Is.False);
            Assert.That(_controller.ShowMainMenuTab(MainMenuTab.Characters), Is.False);
        }

        [UnityTest]
        public IEnumerator StageBossPortraits_OpenTheSameEnemyPopupWithTheSelectedRoundLoadout()
        {
            yield return LoadMenu();
            Assert.That(_controller.ShowStageSelection(), Is.True);
            yield return null;
            var stage = _controller.AvailableStages.First();
            foreach (int round in new[] { 4, 8, 12 })
            {
                var card = (RectTransform)Find($"Stage Boss Round {round}");
                var icon = card.Find("Boss Portrait").GetComponent<RawImage>();
                var boss = stage.GetRound(round).CreateEnemySnapshot();
                Assert.That(card.GetComponentsInChildren<Text>(), Is.Empty);
                Assert.That(icon.rectTransform.anchoredPosition, Is.EqualTo(Vector2.zero));
                Assert.That(card.rect.height - icon.rectTransform.rect.height, Is.GreaterThanOrEqualTo(24f));
                Assert.That(icon.texture, Is.SameAs(boss.Illustration.texture));
                Assert.That(icon.uvRect.width, Is.LessThan(1));
                Click($"Stage Boss Round {round}");
                Assert.That(_controller.IsEnemyPreviewOpen, Is.True);
                Assert.That(_controller.TryOpenSettings(), Is.False);
                Assert.That(Text("Enemy Preview Name"), Is.EqualTo(boss.DisplayName));
                Assert.That(Text("Enemy Preview Health"), Is.EqualTo($"체력 {boss.MaximumHealth:0.#} / {boss.MaximumHealth:0.#}"));
                var popup = Find("Enemy Preview Popup");
                Assert.That(popup.GetComponentsInChildren<PrototypeBattleItemView>().Select(view => view.Snapshot.InstanceId),
                    Is.EquivalentTo(boss.Loadout.Items.Select(item => item.InstanceId)));
                Assert.That(Find("Enemy Preview Popup Close").GetComponentInChildren<PrototypeSettingsCloseGlyph>(), Is.Not.Null);
                Click("Enemy Preview Popup Close");
                Assert.That(_controller.IsEnemyPreviewOpen, Is.False);
            }
            Capture("StageBossPortraits.png");

            Click("Mine Stage Category");
            yield return null;
            var mine = _controller.AvailableMineStages.First();
            var mineBoss = mine.GetRound(12).CreateEnemySnapshot();
            Assert.That(Find("Stage Boss Round 12").Find("Boss Portrait").GetComponent<RawImage>().texture,
                Is.SameAs(mineBoss.Illustration.texture));
            Capture("MineBossPortraits.png");
            Click("Stage Boss Round 12");
            Assert.That(Text("Enemy Preview Name"), Is.EqualTo(mineBoss.DisplayName));
            Capture("MineBossPreview.png");
            Click("Enemy Preview Popup Close");
            Click("Stage Confirm Button");
            Click("Stage Entry Start Button");
            Assert.That(_controller.PreparedEnemy.DisplayName, Is.EqualTo("스켈레톤 광부"));
            Assert.That(_controller.TryOpenEnemyPreview(), Is.True);
            Assert.That(Find("Enemy Preview Popup Close").GetComponentInChildren<PrototypeSettingsCloseGlyph>(), Is.Not.Null);
            Assert.That(Text("Enemy Preview Name"), Is.EqualTo("스켈레톤 광부"));
        }

        [UnityTest]
        public IEnumerator SixthStage_AppearsAfterTheFifthClearAndUsesTheDemonPortraitInPreviewAndBattle()
        {
            SeedClearedStages(5);
            yield return LoadMenu();
            Assert.That(_controller.IsStageUnlocked("stage_06"), Is.True);
            _controller.ShowStageSelection();
            yield return null;
            var viewport = Find("Stage Choices Viewport").GetComponent<ScrollRect>();
            viewport.verticalNormalizedPosition = 0;
            Canvas.ForceUpdateCanvases();
            yield return null;
            var sixth = Find("Stage Choice stage_06");
            Assert.That(RectTransformUtility.RectangleContainsScreenPoint((RectTransform)viewport.transform, Pointer(sixth).position), Is.True);
            Assert.That(sixth.GetComponent<Button>().interactable, Is.True);
            Click("Stage Choice stage_06");
            Assert.That(Text("Stage Preview Name"), Is.EqualTo("6스테이지 · 죽음의 성채"));
            Capture("StageSixSelection.png");

            Click("Stage Confirm Button");
            Click("Stage Entry Start Button");
            Assert.That(_controller.PreparedEnemy.DisplayName, Is.EqualTo("마족 병사"));
            Assert.That(_controller.TryOpenEnemyPreview(), Is.True);
            var portrait = _controller.PreparedEnemy.Illustration;
            Assert.That(portrait, Is.Not.Null);
            Assert.That(Find("Enemy Preview Illustration").GetComponent<Image>().sprite, Is.SameAs(portrait));
            Capture("StageSixEnemyPreview.png");
            _controller.CloseEnemyPreview();
            Assert.That(_controller.TryStartBattle(), Is.True);
            Assert.That(Find("Enemy Character Illustration").GetComponent<Image>().sprite, Is.SameAs(portrait));
            Assert.That(_controller.ActiveCombat.EnemyWeapons.Single().DisplayName, Is.EqualTo("마족군 제식 검"));
            Capture("StageSixBattle.png");
        }

        [UnityTest]
        public IEnumerator FreshProgress_LocksStagesAndRejectsClicksAndDirectSelection_WhileLegacyLockedSelectionFallsBack()
        {
            var legacy = new PlayerProgress(); legacy.SelectStage("stage_05"); legacy.RecordRound("stage_05", 6, 12);
            Assert.That(new PlayerProgressStore(_savePath).TrySave(legacy, out _), Is.True);
            yield return LoadMenu();
            Assert.That(_controller.CurrentStageId, Is.EqualTo("stage_01"));
            Assert.That(_controller.Progress.GetStage("stage_05").HighestRound, Is.EqualTo(6));
            _controller.ShowStageSelection(); yield return null;
            Assert.That(Find("Stage Choice stage_01").GetComponent<Button>().interactable, Is.True);
            for (int i = 2; i <= 6; i++)
            {
                string id = $"stage_{i:00}"; var choice = Find("Stage Choice " + id);
                Assert.That(choice.GetComponent<Button>().interactable, Is.False);
                Assert.That(choice.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f), "Locked panels must remain opaque over the illustration.");
                Assert.That(choice.GetComponent<Image>().sprite.name, Is.EqualTo("Guild Iron"));
                var color = choice.GetComponent<Image>().color;
                Assert.That(color.r, Is.EqualTo(color.g)); Assert.That(color.g, Is.EqualTo(color.b));
                var pointer = Pointer(choice); pointer.button = PointerEventData.InputButton.Left;
                ExecuteEvents.Execute(choice.gameObject, pointer, ExecuteEvents.pointerClickHandler);
                Assert.That(Text("Stage Preview Name"), Does.Contain("1스테이지"));
                Assert.That(_controller.TrySelectStage(id), Is.False);
            }
            Capture("StagesLocked.png");
            Click("Stage Confirm Button");
            Click("Stage Entry Start Button");
            Assert.That(_controller.CurrentStageId, Is.EqualTo("stage_01"));
            Assert.That(_controller.Phase, Is.EqualTo(PrototypePhase.Preparation));
            Assert.That(_controller.CurrentStageId, Is.EqualTo("stage_01"));
        }

        [UnityTest]
        public IEnumerator Carousel_WheelSideClicksAndKeyboard_AnimateAndUseGreyClippedNeighbours()
        {
            yield return LoadMenu(); Click("Main Tab Characters"); yield return null;
            var carousel = Carousel();
            Assert.That(_controller.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Character Carousel Counter"), Is.False);
            var confirm = (RectTransform)Find("Character Confirm Button");
            var cancel = (RectTransform)Find("Character Selection Back Button");
            var details = (RectTransform)Find("Character Details Panel");
            Assert.That(confirm.sizeDelta, Is.EqualTo(cancel.sizeDelta));
            Assert.That(confirm.anchoredPosition.y, Is.EqualTo(cancel.anchoredPosition.y));
            Assert.That(details.anchoredPosition.y + details.rect.yMin, Is.LessThan(confirm.anchoredPosition.y - confirm.rect.height / 2));
            Assert.That(confirm.GetComponent<Image>().sprite.name, Is.EqualTo("Guild Selected"));
            var viewport = (RectTransform)Find("Character Carousel Viewport");
            Assert.That(viewport.GetComponent<RectMask2D>(), Is.Not.Null);
            Image center = Find("Character Preview Illustration").GetComponent<Image>();
            Image previous = Find("Character Carousel Previous").GetComponent<Image>();
            Image next = Find("Character Carousel Next").GetComponent<Image>();
            Assert.That(center.color.a, Is.EqualTo(1)); Assert.That(center.material.GetFloat("_Saturation"), Is.EqualTo(1));
            Assert.That(previous.color.a, Is.LessThan(.3)); Assert.That(previous.material.GetFloat("_Saturation"), Is.Zero);
            Assert.That(next.sprite, Is.SameAs(previous.sprite)); Assert.That(next.sprite, Is.Not.SameAs(center.sprite));
            Capture("CharacterCarouselAllen.png");
            var pointer = Pointer(viewport); pointer.scrollDelta = Vector2.down;
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
            Assert.That(hits, Is.Not.Empty);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.scrollHandler);
            Assert.That(carousel.IsAnimating, Is.True); Assert.That(Find("Character Confirm Button").GetComponent<Button>().interactable, Is.False);
            Assert.That(carousel.Position, Is.EqualTo(0));
            carousel.TickAnimation(.025f);
            Assert.That(carousel.Position, Is.GreaterThan(0).And.LessThan(1));
            Assert.That(center.rectTransform.anchoredPosition.x, Is.LessThan(0).And.GreaterThan(-PrototypeCharacterCarousel.Spacing));
            Capture("CharacterCarouselTransition.png");
            SettleCarousel(); Assert.That(carousel.PreviewedCharacter.CharacterId, Is.EqualTo("serena"));
            Assert.That(center.sprite, Is.Not.Null); Assert.That(center.sprite.texture.name, Is.EqualTo("serena-standing-approved"));
            Assert.That(Find("Character Confirm Button").GetComponent<Button>().interactable, Is.True);
            Click("Character Carousel Previous"); SettleCarousel(); Assert.That(carousel.PreviewedCharacter.CharacterId, Is.EqualTo("allen"));
            Click("Character Carousel Next"); SettleCarousel(); Assert.That(carousel.PreviewedCharacter.CharacterId, Is.EqualTo("serena"));
            carousel.Move(-1); carousel.TickAnimation(.02f); float position = carousel.Position;
            carousel.Move(1); Assert.That(carousel.Position, Is.EqualTo(position), "Retargeting must not snap an in-flight portrait.");
            SettleCarousel();
            var keyboard = InputSystem.AddDevice<Keyboard>(); float originalScale = Time.timeScale;
            bool originalRunInBackground = Application.runInBackground;
            var settings = InputSystem.settings;
            var backgroundBehavior = settings.backgroundBehavior;
#if UNITY_EDITOR
            var editorInputBehavior = settings.editorInputBehaviorInPlayMode;
#endif
            try
            {
                // Hidden batch-mode editors route keyboard state to the Editor unless the test explicitly opts into game input.
                Application.runInBackground = true;
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                Time.timeScale = 0;
                Assert.That(carousel.PreviewedCharacter.CharacterId, Is.EqualTo("serena"));
                InputSystem.Update();
                // Drive the Input System's real state-change monitors; OS keyboard events are discarded by hidden native editors.
                InputState.Change(keyboard, new KeyboardState(Key.LeftArrow), InputUpdateType.Dynamic);
                yield return null;
                Assert.That(carousel.PreviewedCharacter.CharacterId, Is.EqualTo("allen"));
                InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic); yield return null;
                SettleCarousel();
                InputState.Change(keyboard, new KeyboardState(Key.RightArrow), InputUpdateType.Dynamic); yield return null;
                Assert.That(carousel.PreviewedCharacter.CharacterId, Is.EqualTo("serena"));
                InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic); yield return null;
                SettleCarousel();
            }
            finally
            {
                Time.timeScale = originalScale; InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = backgroundBehavior;
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = editorInputBehavior;
#endif
                Application.runInBackground = originalRunInBackground;
            }
            Capture("CharacterCarouselSerena.png");
            Assert.That(_controller.SelectedCharacter.CharacterId, Is.EqualTo("allen"), "Browsing is not a saved selection.");
            Click("Character Confirm Button"); Assert.That(_controller.SelectedCharacter.CharacterId, Is.EqualTo("serena"));
            Assert.That(_controller.ActiveMainTab, Is.EqualTo(MainMenuTab.Home));
        }

        [UnityTest]
        public IEnumerator CharacterPassives_ShowHoverTooltips_AndApplyLifeAndMissingLifeArmorAtStageEntry()
        {
            yield return LoadMenu(); Click("Main Tab Characters"); yield return null;
            var icon = Find("Character Passive Skill").GetComponent<PrototypePassiveIcon>();
            Assert.That(((RectTransform)icon.transform).rect.size, Is.EqualTo(((RectTransform)Find("Character Gear Weapon")).rect.size));
            Assert.That(icon.transform.Find("Character Passive Artwork").GetComponent<Image>().sprite, Is.Not.Null);
            icon.OnPointerEnter(Pointer(icon.transform));
            var tooltip = Find("Character Passive Tooltip");
            Assert.That(tooltip.gameObject.activeInHierarchy, Is.True);
            Assert.That(tooltip.Find("Tooltip Name").GetComponent<Text>().text, Is.EqualTo("굴하지 않는 자"));
            Assert.That(tooltip.GetComponentInChildren<TextMeshProUGUI>().text, Does.Contain("라이프가 1 증가").And.Contain("10%"));
            Capture("AllenPassiveTooltip.png");
            Carousel().Move(1); SettleCarousel();
            Assert.That(tooltip.gameObject.activeSelf, Is.False);
            icon.OnPointerEnter(Pointer(icon.transform));
            Assert.That(tooltip.Find("Tooltip Name").GetComponent<Text>().text, Is.EqualTo("궁수의 집중"));
            Assert.That(tooltip.GetComponentInChildren<TextMeshProUGUI>().text, Does.Contain("30%").And.Contain("집중 1중첩"));
            Capture("SerenaPassiveTooltip.png");
            icon.OnPointerExit(Pointer(icon.transform)); Click("Character Confirm Button");
            Assert.That(_controller.TryStartRun(), Is.True); Assert.That(_controller.StartingLives, Is.EqualTo(3));
            Assert.That(_controller.TryStartBattle(), Is.True);
            Assert.That(_controller.ActiveCombat.Player.Passive.Kind, Is.EqualTo(CharacterPassiveKind.RangedAttackFocus));
            yield return LoadMenu(); _controller.TrySelectCharacter("allen");
            Assert.That(_controller.TryStartRun(), Is.True);
            Assert.That(_controller.StartingLives, Is.EqualTo(4)); Assert.That(_controller.Lives, Is.EqualTo(4));
            Assert.That(Find("Run Lives").GetComponent<PrototypeLifeHearts>().Capacity, Is.EqualTo(4));
            Assert.That(_controller.TryStartBattle(), Is.True); Assert.That(_controller.ActiveCombat.PlayerArmor, Is.Zero);
            foreach (var weapon in _controller.ActiveCombat.PlayerWeapons) weapon.Stats.AttackDamage = 0;
            foreach (var weapon in _controller.ActiveCombat.EnemyWeapons) { weapon.Stats.AttackDamage = 10000; weapon.Stats.AccuracyPercent = 100; }
            _controller.TickCombat(2.1f);
            Assert.That(_controller.Lives, Is.EqualTo(3));
            Assert.That(_controller.ReturnToPreparation(), Is.True);
            Assert.That(_controller.TryStartBattle(), Is.True);
            Assert.That(_controller.ActiveCombat.Player.LostLives, Is.EqualTo(1));
            Assert.That(_controller.ActiveCombat.PlayerArmor, Is.EqualTo(_controller.StageEntryStats.MaximumHealth * .1).Within(.0001));
            Capture("AllenPassiveBattleArmor.png");
            _controller.ActiveCombat.ApplyNonAttackDamage(CombatSide.Enemy, CombatSide.Player, 2, CombatDamageKind.Other);
            Assert.That(_controller.ActiveCombat.CaptureStatistics().Items.Single(item => item.InstanceId == CombatSimulation.CharacterPassiveSourceId)
                .DamageBlocked, Is.EqualTo(2));
        }

        private PrototypeCharacterCarousel Carousel() => _controller.GetComponentInChildren<PrototypeCharacterCarousel>(true);

        [UnityTest]
        public IEnumerator ExperienceRewards_PayOnlyAtTerminalResult_ExactlyOnce_EvenForPreviouslyClearedLowStages()
        {
            SeedClearedStages(4); yield return LoadMenu();
            Assert.That(_controller.TrySelectStage("stage_01"), Is.True); _controller.TryStartRun();
            for (int i = 0; i < _controller.StartingLives - 1; i++)
            {
                Lose(); Assert.That(_controller.Progress.SharedExperience, Is.Zero);
                Assert.That(_controller.ReturnToPreparation(), Is.True);
            }
            Lose(); Assert.That(_controller.Progress.SharedExperience, Is.EqualTo(10));
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(10));
            Assert.That(_controller.RunResult.ExperienceReward, Is.EqualTo(10));
            Assert.That(Text("Run Result Experience"), Does.Contain("+10"));
            _controller.TickCombat(200); Assert.That(_controller.Progress.SharedExperience, Is.EqualTo(10));
            Capture("ExperienceGameOver.png");
            _controller.TryReturnToMainMenu(); _controller.TryStartRun();
            for (int i = 0; i < 11; i++) _controller.AdvanceRound();
            Win(); Assert.That(_controller.Progress.SharedExperience, Is.EqualTo(110));
            Assert.That(_controller.Progress.OriginShards, Is.EqualTo(110));
            Assert.That(_controller.RunResult.ExperienceReward, Is.EqualTo(100));
            _controller.TickCombat(200); Assert.That(_controller.Progress.SharedExperience, Is.EqualTo(110));
            Capture("ExperienceClear.png");
            _controller.TryReturnToMainMenu(); yield return LoadMenu();
            Assert.That(_controller.Progress.SharedExperience, Is.EqualTo(110));
            Assert.That(_controller.Progress.GetStage("stage_04").Cleared, Is.True);
        }

        [UnityTest]
        public IEnumerator ExperienceGameOver_UsesCurrentRoundRatherThanHistoricalHighestRound()
        {
            foreach (var scenario in new[] { (round: 4, expected: 10L), (round: 5, expected: 25L), (round: 8, expected: 25L),
                (round: 9, expected: 50L), (round: 12, expected: 50L) })
            {
                var progress = new PlayerProgress(); progress.RecordRound("stage_01", 12, 12, true);
                Assert.That(new PlayerProgressStore(_savePath).TrySave(progress, out _), Is.True);
                yield return LoadMenu(); _controller.TryStartRun();
                for (int i = 1; i < scenario.round; i++) _controller.AdvanceRound();
                for (int i = 0; i < _controller.StartingLives; i++) { Lose(); if (i < _controller.StartingLives - 1) _controller.ReturnToPreparation(); }
                Assert.That(_controller.Progress.SharedExperience, Is.EqualTo(scenario.expected), $"Round {scenario.round}");
                Assert.That(_controller.Progress.OriginShards, Is.EqualTo(scenario.expected), $"Round {scenario.round} shards");
                Assert.That(new PlayerProgressStore(_savePath).Load(out _).SharedExperience, Is.EqualTo(scenario.expected));
            }
        }

        [UnityTest]
        public IEnumerator LevelUp_InvestsSharedExperienceInPreviewedCharacter_PersistsAndDrivesStageItemStats()
        {
            var initial = new PlayerProgress(); initial.TryAddExperience(1000); initial.RecordRound("stage_01", 4, 12);
            Assert.That(new PlayerProgressStore(_savePath).TrySave(initial, out _), Is.True);
            yield return LoadMenu(); _controller.ShowCharacterSelection(); yield return null;
            Carousel().Move(1); SettleCarousel();
            Click("Character Level Up Button");
            Assert.That(_controller.Progress.GetCharacterLevel("serena"), Is.EqualTo(2));
            Assert.That(_controller.Progress.GetCharacterLevel("allen"), Is.EqualTo(1));
            Assert.That(_controller.SelectedCharacter.CharacterId, Is.EqualTo("allen"), "Investing in a preview must not silently select it.");
            Assert.That(_controller.Progress.SharedExperience, Is.EqualTo(900));
            Assert.That(Text("Main Experience Amount"), Is.EqualTo("900"));
            Assert.That(Text("Character Preview Level"), Is.EqualTo("Lv. 2"));
            Assert.That(Text("Character Preview Stats"), Does.Contain("55").And.Contain("11"));
            Assert.That(_controller.GetComponentsInChildren<Transform>(true).Any(t => t.name is "Character Next Level Stats"
                or "Character Shared Experience" or "Main Shared Experience"), Is.False);
            Assert.That(Text("Character Level Up Button Label"), Is.EqualTo("레벨 업"));
            Assert.That(Text("Character Level Up Cost"), Is.EqualTo("125"));
            Assert.That(Find("Character Level Up Experience Icon").GetComponent<PrototypeExperienceIcon>(), Is.Not.Null);
            Click("Character Level Up Button");
            Assert.That(_controller.Progress.SharedExperience, Is.EqualTo(775));
            Carousel().Move(-1); SettleCarousel(); Click("Character Level Up Button");
            Assert.That(_controller.Progress.SharedExperience, Is.EqualTo(675));
            Assert.That(Text("Main Experience Amount"), Is.EqualTo("675"));
            Capture("CharacterExperienceGrowth.png");
            Click("Character Confirm Button");
            Assert.That(Text("Main Character Health"), Is.EqualTo("체력  57.75")); Assert.That(Text("Main Character Attack"), Is.EqualTo("공격력  11.55"));
            Assert.That(Text("Main Character Level"), Is.EqualTo("Lv. 2"));
            yield return LoadMenu();
            Assert.That(_controller.Progress.SharedExperience, Is.EqualTo(675));
            Assert.That(_controller.Progress.GetCharacterLevel("serena"), Is.EqualTo(3));
            Assert.That(_controller.Progress.GetCharacterLevel("allen"), Is.EqualTo(2));
            Assert.That(_controller.Progress.GetStage("stage_01").HighestRound, Is.EqualTo(4));
            Capture("MainExperienceGrowth.png");
            _controller.TryStartRun();
            Assert.That(_controller.StageEntryStats.MaximumHealth, Is.EqualTo(57.75)); Assert.That(_controller.StageEntryStats.Attack, Is.EqualTo(11.55));
            Assert.That(_controller.TryLevelUpCharacter("allen"), Is.False);
            _controller.TryStartBattle();
            Assert.That(_controller.ActiveCombat.PlayerMaxHealth, Is.EqualTo(57.75));
            Assert.That(_controller.ActiveCombat.PlayerWeapons.Single().Stats.AttackDamage, Is.EqualTo(6.3525).Within(.001));
            Assert.That(_controller.Progress.SharedExperience, Is.EqualTo(675));
        }

        [UnityTest]
        public IEnumerator LevelUp_WhenSaveFails_DoesNotSpendExperienceOrChangeLevel()
        {
            var initial = new PlayerProgress(); initial.TryAddExperience(100);
            Assert.That(new PlayerProgressStore(_savePath).TrySave(initial, out _), Is.True);
            yield return LoadMenu(); _controller.ShowCharacterSelection(); yield return null;
            File.Delete(_savePath); Directory.CreateDirectory(_savePath); // Block the file destination inside this test's unique directory.
            try
            {
                Assert.That(_controller.TryLevelUpCharacter("allen"), Is.False);
                Assert.That(_controller.Progress.SharedExperience, Is.EqualTo(100));
                Assert.That(_controller.Progress.GetCharacterLevel("allen"), Is.EqualTo(1));
                Assert.That(Text("Character Growth Error"), Is.Not.Empty);
            }
            finally { Directory.Delete(_savePath); }
        }

        private void Win()
        {
            Assert.That(_controller.TryStartBattle(), Is.True);
            var weapon = _controller.ActiveCombat.PlayerWeapons.First(); weapon.Stats.AttackDamage = 10000; weapon.Stats.AccuracyPercent = 100;
            // Extra time allows the same guaranteed weapon to finish bosses that revive or gain brief immunity.
            _controller.TickCombat(8);
            Assert.That(_controller.Phase, Is.EqualTo(PrototypePhase.Completed));
        }

        private void SeedClearedStages(int count)
        {
            var progress = new PlayerProgress();
            for (int i = 1; i <= count; i++) progress.RecordRound($"stage_{i:00}", 12, 12, true);
            Assert.That(new PlayerProgressStore(_savePath).TrySave(progress, out _), Is.True);
        }
        private void SettleCarousel()
        { for (int i = 0; i < 40; i++) Carousel().TickAnimation(.05f); Canvas.ForceUpdateCanvases(); }
        private Transform Find(string name) => _controller.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
        private string Text(string name) => Find(name).GetComponent<Text>().text;
        private void Click(string name) => Find(name).GetComponent<Button>().onClick.Invoke();
        private void Capture(string name) => PrototypeScreenCapture.CaptureIfRequested(_controller.GetComponentInChildren<Canvas>(), name);
        private static PointerEventData Pointer(Transform target) => new(EventSystem.current)
        { position = RectTransformUtility.WorldToScreenPoint(null, target.GetComponent<RectTransform>().TransformPoint(target.GetComponent<RectTransform>().rect.center)) };
    }
}
