using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using MenuLib;
using MenuLib.MonoBehaviors;
using NuageRoles.Roles.Patches;
using UnityEngine;
using static MenuLib.MenuAPI;
using static MenuLib.MonoBehaviors.REPOSlider;

namespace NuageRoles
{
    public sealed class NuageRolesConfig
    {
        private const string RandomRoleName = "Random";
        private const string DefaultRoleName = "Strongman";

        private static readonly string[] AllRoleChoices =
        {
            RandomRoleName,
            "Runner",
            "Tank",
            "Gambler",
            "Strongman",
            "Ranged Looter",
            "Athletic",
            "Mage",
            "Reaper",
            "Scout",
            "Regular",
            "Engineer"
        };

        private readonly ConfigFile configFile;

        private REPOSlider? roleSlider;
        private REPOPopupPage? configPage;
        private REPOButton? buttonOpen;
        private REPOButton? buttonOpenLobby;
        private REPOButton? buttonClose;
        private REPOToggle? afterDeathRoleToggle;
        private REPOToggle? mageTopMana;
        private Action? updateManaDisplay;

        public NuageRolesConfig(ConfigFile configFile)
        {
            this.configFile = configFile;
        }

        public ConfigEntry<KeyCode> ToggleKey { get; private set; } = null!;

        public ConfigEntry<KeyCode> ShowSpellsKey { get; private set; } = null!;

        public ConfigEntry<KeyCode> HealKey { get; private set; } = null!;

        public ConfigEntry<KeyCode> SpeedKey { get; private set; } = null!;

        public ConfigEntry<KeyCode> OverchargeKey { get; private set; } = null!;

        public ConfigEntry<KeyCode> JumpKey { get; private set; } = null!;

        public ConfigEntry<KeyCode> StaminaKey { get; private set; } = null!;

        public ConfigEntry<KeyCode> ScoutKey { get; private set; } = null!;

        public ConfigEntry<KeyCode> ChargeItemKey { get; private set; } = null!;

        public ConfigEntry<float> RunnerSpeedMultiplier { get; private set; } = null!;

        public ConfigEntry<float> RunnerStaminaMultiplier { get; private set; } = null!;

        public ConfigEntry<float> TankHealthMultiplier { get; private set; } = null!;

        public ConfigEntry<float> TankSpeedMultiplier { get; private set; } = null!;

        public ConfigEntry<int> TankPassiveRegenAmount { get; private set; } = null!;

        public ConfigEntry<int> TankPassiveRegenIntervalSeconds { get; private set; } = null!;

        public ConfigEntry<float> GamblerPositiveSpeedMultiplier { get; private set; } = null!;

        public ConfigEntry<float> GamblerPositiveStaminaMultiplier { get; private set; } = null!;

        public ConfigEntry<float> GamblerPositiveHealthMultiplier { get; private set; } = null!;

        public ConfigEntry<float> GamblerPositiveStrengthMultiplier { get; private set; } = null!;

        public ConfigEntry<float> GamblerPositiveJumpMultiplier { get; private set; } = null!;

        public ConfigEntry<float> GamblerNegativeSpeedMultiplier { get; private set; } = null!;

        public ConfigEntry<float> GamblerNegativeStaminaMultiplier { get; private set; } = null!;

        public ConfigEntry<float> GamblerNegativeHealthMultiplier { get; private set; } = null!;

        public ConfigEntry<float> GamblerNegativeStrengthMultiplier { get; private set; } = null!;

        public ConfigEntry<float> GamblerNegativeJumpMultiplier { get; private set; } = null!;

        public ConfigEntry<float> StrongmanStrengthMultiplier { get; private set; } = null!;

        public ConfigEntry<float> StrongmanStrengthBonus { get; private set; } = null!;

        public ConfigEntry<float> RangedLooterGrabRangeMultiplier { get; private set; } = null!;

        public ConfigEntry<float> RangedLooterStrengthMultiplier { get; private set; } = null!;

        public ConfigEntry<float> AthleticStrengthMultiplier { get; private set; } = null!;

        public ConfigEntry<int> AthleticStaminaBonus { get; private set; } = null!;

        public ConfigEntry<float> AthleticJumpForceBonus { get; private set; } = null!;

        public ConfigEntry<float> ReaperHealthMultiplier { get; private set; } = null!;

        public ConfigEntry<int> ReaperMaxHealthBonusPerKill { get; private set; } = null!;

        public ConfigEntry<int> ReaperHealAmountPerKill { get; private set; } = null!;

        public ConfigEntry<int> ReaperBuffCooldownFrames { get; private set; } = null!;

        public ConfigEntry<float> ScoutStaminaMultiplier { get; private set; } = null!;

        public ConfigEntry<float> ScoutSprintRechargeMultiplier { get; private set; } = null!;

        public ConfigEntry<int> ScoutAbilityDurationSeconds { get; private set; } = null!;

        public ConfigEntry<int> ScoutAbilityCooldownSeconds { get; private set; } = null!;

        public ConfigEntry<int> MageMaxMana { get; private set; } = null!;

        public ConfigEntry<int> MageHealAmount { get; private set; } = null!;

        public ConfigEntry<float> MageSpeedMultiplier { get; private set; } = null!;

        public ConfigEntry<float> MageJumpForceBonus { get; private set; } = null!;

        public ConfigEntry<float> MageOverchargeMultiplier { get; private set; } = null!;

        public ConfigEntry<int> MageSpeedBoostDurationSeconds { get; private set; } = null!;

        public ConfigEntry<int> MageJumpBoostDurationSeconds { get; private set; } = null!;

        public ConfigEntry<int> MageOverchargeDurationSeconds { get; private set; } = null!;

        public ConfigEntry<int> EngineerChargeStaminaCost { get; private set; } = null!;

        public ConfigEntry<int> EngineerStaminaRestoreAmount { get; private set; } = null!;

        public ConfigEntry<int> EngineerStaminaRestoreIntervalSeconds { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleNameRunner { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleNameTank { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleNameGambler { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleNameStrongman { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleNameRL { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleNameAthletic { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleNameMage { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleNameReaper { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleNameScout { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleNameRegular { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleNameEngineer { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleDecRunner { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleDecTank { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleDecGambler { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleDecStrongman { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleDecRL { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleDecAthletic { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleDecMage { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleDecReaper { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleDecScout { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleDecRegular { get; private set; } = null!;

        public ConfigEntry<string> CustomRoleDecEngineer { get; private set; } = null!;

        public ConfigEntry<string> SavedRole { get; private set; } = null!;

        public ConfigEntry<bool> EnableRoleUpgrades { get; private set; } = null!;

        public ConfigEntry<bool> AssignRoleAfterRevive { get; private set; } = null!;

        public ConfigEntry<bool> MageTopManaConf { get; private set; } = null!;

        public ConfigEntry<bool> ShowGUIAtStart { get; private set; } = null!;

        public ConfigEntry<bool> EnableRunner { get; private set; } = null!;

        public ConfigEntry<bool> EnableTank { get; private set; } = null!;

        public ConfigEntry<bool> EnableGambler { get; private set; } = null!;

        public ConfigEntry<bool> EnableStrongman { get; private set; } = null!;

        public ConfigEntry<bool> EnableRL { get; private set; } = null!;

        public ConfigEntry<bool> EnableAthletic { get; private set; } = null!;

        public ConfigEntry<bool> EnableMage { get; private set; } = null!;

        public ConfigEntry<bool> EnableReaper { get; private set; } = null!;

        public ConfigEntry<bool> EnableScout { get; private set; } = null!;

        public ConfigEntry<bool> EnableRegular { get; private set; } = null!;

        public ConfigEntry<bool> EnableEngineer { get; private set; } = null!;

        public bool AfterDeathNewRole => AssignRoleAfterRevive.Value;

        public bool MageTopManaTop => MageTopManaConf.Value;

        public string ChosenRoleName => GetSelectableRoleName(SavedRole.Value);

        public void Bind()
        {
            SavedRole = configFile.Bind(
                new ConfigDefinition("Role", "Your selected role"),
                DefaultRoleName,
                new ConfigDescription("Preferred role for this player. Disabled preferred roles temporarily act as Random until enabled again.", new AcceptableValueList<string>(AllRoleChoices)));
            AssignRoleAfterRevive = configFile.Bind(
                new ConfigDefinition("Role", "Reaasign roles after being revived"),
                false,
                new ConfigDescription("When enabled, a player receives a new role after dying and being revived."));
            MageTopManaConf = configFile.Bind(
                new ConfigDefinition("Role", "Place where mana is shown"),
                true,
                new ConfigDescription("Controls Mage mana display placement. True shows mana at the top; false shows it beside the stamina UI."));
            ShowGUIAtStart = configFile.Bind(
                new ConfigDefinition("GUI", "Show GUI when being assigned a role"),
                true,
                new ConfigDescription("Shows the role information overlay when a role is assigned."));
            EnableRoleUpgrades = configFile.Bind(
                new ConfigDefinition("Upgrades", "Enable Role Upgrades in Shop"),
                true,
                new ConfigDescription("Enables NuageRoles upgrade items in the shop."));

            EnableRunner = configFile.Bind(new ConfigDefinition("Role", "Enable Runner"), true, new ConfigDescription("Allows Runner to be selected or randomly assigned."));
            EnableTank = configFile.Bind(new ConfigDefinition("Role", "Enable Tank"), true, new ConfigDescription("Allows Tank to be selected or randomly assigned."));
            EnableGambler = configFile.Bind(new ConfigDefinition("Role", "Enable Gambler"), true, new ConfigDescription("Allows Gambler to be selected or randomly assigned."));
            EnableStrongman = configFile.Bind(new ConfigDefinition("Role", "Enable Strongman"), true, new ConfigDescription("Allows Strongman to be selected or randomly assigned."));
            EnableRL = configFile.Bind(new ConfigDefinition("Role", "Enable Ranged Looter"), true, new ConfigDescription("Allows Ranged Looter to be selected or randomly assigned."));
            EnableAthletic = configFile.Bind(new ConfigDefinition("Role", "Enable Athletic"), true, new ConfigDescription("Allows Athletic to be selected or randomly assigned."));
            EnableMage = configFile.Bind(new ConfigDefinition("Role", "Enable Mage"), true, new ConfigDescription("Allows Mage to be selected or randomly assigned."));
            EnableReaper = configFile.Bind(new ConfigDefinition("Role", "Enable Reaper"), true, new ConfigDescription("Allows Reaper to be selected or randomly assigned."));
            EnableScout = configFile.Bind(new ConfigDefinition("Role", "Enable Scout"), true, new ConfigDescription("Allows Scout to be selected or randomly assigned."));
            EnableRegular = configFile.Bind(new ConfigDefinition("Role", "Enable Regular"), true, new ConfigDescription("Allows Regular to be selected or randomly assigned."));
            EnableEngineer = configFile.Bind(new ConfigDefinition("Role", "Enable Engineer"), true, new ConfigDescription("Allows Engineer to be selected or randomly assigned."));

            ToggleKey = configFile.Bind(new ConfigDefinition("GUI", "GUI Toggle Key"), (KeyCode)114, new ConfigDescription("Key used to toggle the role information overlay."));
            ScoutKey = configFile.Bind(new ConfigDefinition("GUI", "Activate Scout Ability"), (KeyCode)103, new ConfigDescription("Key used to activate the Scout enemy marker ability."));
            ShowSpellsKey = configFile.Bind(new ConfigDefinition("Mage", "Show Spells"), (KeyCode)109, new ConfigDescription("Key used to show or hide the Mage spell list."));
            HealKey = configFile.Bind(new ConfigDefinition("Mage", "Healing Spell"), (KeyCode)104, new ConfigDescription("Key used to cast Mage heal."));
            SpeedKey = configFile.Bind(new ConfigDefinition("Mage", "Speed Spell"), (KeyCode)106, new ConfigDescription("Key used to cast Mage speed boost."));
            OverchargeKey = configFile.Bind(new ConfigDefinition("Mage", "Overcharge Spell"), (KeyCode)111, new ConfigDescription("Key used to cast Mage overcharge."));
            JumpKey = configFile.Bind(new ConfigDefinition("Mage", "Jump Boost Spell"), (KeyCode)107, new ConfigDescription("Key used to cast Mage jump boost."));
            StaminaKey = configFile.Bind(new ConfigDefinition("Mage", "Stamina Refill Spell"), (KeyCode)110, new ConfigDescription("Key used to cast Mage stamina refill."));
            ChargeItemKey = configFile.Bind(new ConfigDefinition("Engineer", "Charge Held Item"), (KeyCode)99, new ConfigDescription("Key used by Engineer to charge the held item."));

            RunnerSpeedMultiplier = configFile.Bind(
                new ConfigDefinition("Runner", "Speed Multiplier"),
                1.5f,
                new ConfigDescription("Multiplier applied to Runner crouch, walk, and sprint speed.", new AcceptableValueRange<float>(0.1f, 5f)));
            RunnerStaminaMultiplier = configFile.Bind(
                new ConfigDefinition("Runner", "Stamina Multiplier"),
                1.5f,
                new ConfigDescription("Multiplier applied to Runner max and current stamina.", new AcceptableValueRange<float>(0.1f, 5f)));

            TankHealthMultiplier = configFile.Bind(
                new ConfigDefinition("Tank", "Health Multiplier"),
                2f,
                new ConfigDescription("Multiplier applied to Tank max and current health.", new AcceptableValueRange<float>(0.1f, 10f)));
            TankSpeedMultiplier = configFile.Bind(
                new ConfigDefinition("Tank", "Speed Multiplier"),
                0.9f,
                new ConfigDescription("Multiplier applied to Tank crouch, walk, and sprint speed.", new AcceptableValueRange<float>(0.1f, 5f)));
            TankPassiveRegenAmount = configFile.Bind(
                new ConfigDefinition("Tank", "Passive Regen Amount"),
                1,
                new ConfigDescription("Health restored each Tank passive regeneration tick.", new AcceptableValueRange<int>(0, 100)));
            TankPassiveRegenIntervalSeconds = configFile.Bind(
                new ConfigDefinition("Tank", "Passive Regen Interval Seconds"),
                5,
                new ConfigDescription("Seconds between Tank passive regeneration ticks.", new AcceptableValueRange<int>(1, 300)));

            GamblerPositiveSpeedMultiplier = configFile.Bind(
                new ConfigDefinition("Gambler", "Positive Speed Multiplier"),
                1.3f,
                new ConfigDescription("Positive Gambler speed effect multiplier.", new AcceptableValueRange<float>(0.1f, 5f)));
            GamblerPositiveStaminaMultiplier = configFile.Bind(
                new ConfigDefinition("Gambler", "Positive Stamina Multiplier"),
                1.8f,
                new ConfigDescription("Positive Gambler stamina effect multiplier.", new AcceptableValueRange<float>(0.1f, 10f)));
            GamblerPositiveHealthMultiplier = configFile.Bind(
                new ConfigDefinition("Gambler", "Positive Health Multiplier"),
                1.8f,
                new ConfigDescription("Positive Gambler health effect multiplier.", new AcceptableValueRange<float>(0.1f, 10f)));
            GamblerPositiveStrengthMultiplier = configFile.Bind(
                new ConfigDefinition("Gambler", "Positive Strength Multiplier"),
                1.3f,
                new ConfigDescription("Positive Gambler grab strength effect multiplier.", new AcceptableValueRange<float>(0.1f, 10f)));
            GamblerPositiveJumpMultiplier = configFile.Bind(
                new ConfigDefinition("Gambler", "Positive Jump Multiplier"),
                1.5f,
                new ConfigDescription("Positive Gambler jump force effect multiplier.", new AcceptableValueRange<float>(0.1f, 10f)));
            GamblerNegativeSpeedMultiplier = configFile.Bind(
                new ConfigDefinition("Gambler", "Negative Speed Multiplier"),
                0.8f,
                new ConfigDescription("Negative Gambler speed effect multiplier.", new AcceptableValueRange<float>(0.1f, 5f)));
            GamblerNegativeStaminaMultiplier = configFile.Bind(
                new ConfigDefinition("Gambler", "Negative Stamina Multiplier"),
                0.8f,
                new ConfigDescription("Negative Gambler stamina effect multiplier.", new AcceptableValueRange<float>(0.1f, 10f)));
            GamblerNegativeHealthMultiplier = configFile.Bind(
                new ConfigDefinition("Gambler", "Negative Health Multiplier"),
                0.8f,
                new ConfigDescription("Negative Gambler health effect multiplier.", new AcceptableValueRange<float>(0.1f, 10f)));
            GamblerNegativeStrengthMultiplier = configFile.Bind(
                new ConfigDefinition("Gambler", "Negative Strength Multiplier"),
                0.8f,
                new ConfigDescription("Negative Gambler grab strength effect multiplier.", new AcceptableValueRange<float>(0.1f, 10f)));
            GamblerNegativeJumpMultiplier = configFile.Bind(
                new ConfigDefinition("Gambler", "Negative Jump Multiplier"),
                0.7f,
                new ConfigDescription("Negative Gambler jump force effect multiplier.", new AcceptableValueRange<float>(0.1f, 10f)));

            StrongmanStrengthMultiplier = configFile.Bind(
                new ConfigDefinition("Strongman", "Strength Multiplier"),
                1.5f,
                new ConfigDescription("Multiplier applied to Strongman grab strength before the flat bonus.", new AcceptableValueRange<float>(0.1f, 10f)));
            StrongmanStrengthBonus = configFile.Bind(
                new ConfigDefinition("Strongman", "Strength Bonus"),
                0.5f,
                new ConfigDescription("Flat grab strength bonus added after the Strongman multiplier.", new AcceptableValueRange<float>(0f, 10f)));

            RangedLooterGrabRangeMultiplier = configFile.Bind(
                new ConfigDefinition("Ranged Looter", "Grab Range Multiplier"),
                2.5f,
                new ConfigDescription("Multiplier applied to Ranged Looter grab range.", new AcceptableValueRange<float>(0.1f, 10f)));
            RangedLooterStrengthMultiplier = configFile.Bind(
                new ConfigDefinition("Ranged Looter", "Strength Multiplier"),
                1.2f,
                new ConfigDescription("Multiplier applied to Ranged Looter grab strength.", new AcceptableValueRange<float>(0.1f, 10f)));

            AthleticStrengthMultiplier = configFile.Bind(
                new ConfigDefinition("Athletic", "Strength Multiplier"),
                1.4f,
                new ConfigDescription("Multiplier applied to Athletic grab strength.", new AcceptableValueRange<float>(0.1f, 10f)));
            AthleticStaminaBonus = configFile.Bind(
                new ConfigDefinition("Athletic", "Stamina Bonus"),
                20,
                new ConfigDescription("Flat max and current stamina bonus applied to Athletic.", new AcceptableValueRange<int>(0, 300)));
            AthleticJumpForceBonus = configFile.Bind(
                new ConfigDefinition("Athletic", "Jump Force Bonus"),
                3f,
                new ConfigDescription("Flat jump force bonus applied to Athletic.", new AcceptableValueRange<float>(0f, 50f)));

            ReaperHealthMultiplier = configFile.Bind(
                new ConfigDefinition("Reaper", "Health Multiplier"),
                1.5f,
                new ConfigDescription("Multiplier applied to Reaper max and current health when the role is assigned.", new AcceptableValueRange<float>(0.1f, 10f)));
            ReaperMaxHealthBonusPerKill = configFile.Bind(
                new ConfigDefinition("Reaper", "Max Health Bonus Per Enemy"),
                5,
                new ConfigDescription("Max health gained by each living Reaper when an enemy dies.", new AcceptableValueRange<int>(0, 1000)));
            ReaperHealAmountPerKill = configFile.Bind(
                new ConfigDefinition("Reaper", "Heal Amount Per Enemy"),
                30,
                new ConfigDescription("Health restored by each living Reaper when an enemy dies.", new AcceptableValueRange<int>(0, 1000)));
            ReaperBuffCooldownFrames = configFile.Bind(
                new ConfigDefinition("Reaper", "Buff Cooldown Frames"),
                50,
                new ConfigDescription("Update frames a Reaper must wait before receiving another enemy-death buff.", new AcceptableValueRange<int>(0, 10000)));

            ScoutStaminaMultiplier = configFile.Bind(
                new ConfigDefinition("Scout", "Stamina Multiplier"),
                2f,
                new ConfigDescription("Multiplier applied to Scout max and current stamina.", new AcceptableValueRange<float>(0.1f, 10f)));
            ScoutSprintRechargeMultiplier = configFile.Bind(
                new ConfigDefinition("Scout", "Sprint Recharge Multiplier"),
                2f,
                new ConfigDescription("Multiplier applied to Scout stamina recharge amount.", new AcceptableValueRange<float>(0.1f, 10f)));
            ScoutAbilityDurationSeconds = configFile.Bind(
                new ConfigDefinition("Scout", "Ability Duration Seconds"),
                5,
                new ConfigDescription("Duration of the Scout enemy marker ability.", new AcceptableValueRange<int>(1, 300)));
            ScoutAbilityCooldownSeconds = configFile.Bind(
                new ConfigDefinition("Scout", "Ability Cooldown Seconds"),
                40,
                new ConfigDescription("Base cooldown of the Scout enemy marker ability before upgrade reductions.", new AcceptableValueRange<int>(0, 600)));

            MageMaxMana = configFile.Bind(
                new ConfigDefinition("Mage", "Max Mana"),
                8,
                new ConfigDescription("Maximum mana available to the Mage.", new AcceptableValueRange<int>(3, 12)));
            MageHealAmount = configFile.Bind(
                new ConfigDefinition("Mage", "Heal Amount"),
                5,
                new ConfigDescription("Health restored by the Mage heal spell before overcharge is applied.", new AcceptableValueRange<int>(1, 100)));
            MageSpeedMultiplier = configFile.Bind(
                new ConfigDefinition("Mage", "Speed Multiplier"),
                1.4f,
                new ConfigDescription("Movement speed multiplier applied by the Mage speed spell.", new AcceptableValueRange<float>(0.1f, 5f)));
            MageJumpForceBonus = configFile.Bind(
                new ConfigDefinition("Mage", "Jump Force Bonus"),
                3f,
                new ConfigDescription("Flat JumpForce bonus applied by the Mage jump spell.", new AcceptableValueRange<float>(0f, 50f)));
            MageOverchargeMultiplier = configFile.Bind(
                new ConfigDefinition("Mage", "Overcharge Multiplier"),
                2f,
                new ConfigDescription("Multiplier applied by overcharge to heal amount and boost durations.", new AcceptableValueRange<float>(1f, 10f)));
            MageSpeedBoostDurationSeconds = configFile.Bind(
                new ConfigDefinition("Mage", "Speed Boost Duration Seconds"),
                30,
                new ConfigDescription("Base duration of the Mage speed spell in seconds.", new AcceptableValueRange<int>(1, 300)));
            MageJumpBoostDurationSeconds = configFile.Bind(
                new ConfigDefinition("Mage", "Jump Boost Duration Seconds"),
                30,
                new ConfigDescription("Base duration of the Mage jump spell in seconds.", new AcceptableValueRange<int>(1, 300)));
            MageOverchargeDurationSeconds = configFile.Bind(
                new ConfigDefinition("Mage", "Overcharge Duration Seconds"),
                20,
                new ConfigDescription("Duration of the Mage overcharge spell in seconds.", new AcceptableValueRange<int>(1, 300)));

            EngineerChargeStaminaCost = configFile.Bind(
                new ConfigDefinition("Engineer", "Charge Stamina Cost"),
                10,
                new ConfigDescription("Max stamina sacrificed when charging an item. The sacrificed stamina is restored over time.", new AcceptableValueRange<int>(0, 100)));
            EngineerStaminaRestoreAmount = configFile.Bind(
                new ConfigDefinition("Engineer", "Stamina Restore Amount"),
                5,
                new ConfigDescription("Amount of sacrificed max stamina restored each restore tick.", new AcceptableValueRange<int>(0, 100)));
            EngineerStaminaRestoreIntervalSeconds = configFile.Bind(
                new ConfigDefinition("Engineer", "Stamina Restore Interval Seconds"),
                15,
                new ConfigDescription("Seconds between Engineer stamina restore ticks.", new AcceptableValueRange<int>(1, 300)));

            CustomRoleNameRunner = configFile.Bind(new ConfigDefinition("Role Names", "Runner Name"), "Runner", new ConfigDescription("Display name for the Runner role."));
            CustomRoleNameTank = configFile.Bind(new ConfigDefinition("Role Names", "Tank Name"), "Tank", new ConfigDescription("Display name for the Tank role."));
            CustomRoleNameGambler = configFile.Bind(new ConfigDefinition("Role Names", "Gambler Name"), "Gambler", new ConfigDescription("Display name for the Gambler role."));
            CustomRoleNameStrongman = configFile.Bind(new ConfigDefinition("Role Names", "Strongman Name"), "Strongman", new ConfigDescription("Display name for the Strongman role."));
            CustomRoleNameRL = configFile.Bind(new ConfigDefinition("Role Names", "Ranged Looter Name"), "Ranged Looter", new ConfigDescription("Display name for the Ranged Looter role."));
            CustomRoleNameAthletic = configFile.Bind(new ConfigDefinition("Role Names", "Athletic Name"), "Athletic", new ConfigDescription("Display name for the Athletic role."));
            CustomRoleNameMage = configFile.Bind(new ConfigDefinition("Role Names", "Mage Name"), "Mage", new ConfigDescription("Display name for the Mage role."));
            CustomRoleNameReaper = configFile.Bind(new ConfigDefinition("Role Names", "Reaper Name"), "Reaper", new ConfigDescription("Display name for the Reaper role."));
            CustomRoleNameScout = configFile.Bind(new ConfigDefinition("Role Names", "Scout Name"), "Scout", new ConfigDescription("Display name for the Scout role."));
            CustomRoleNameRegular = configFile.Bind(new ConfigDefinition("Role Names", "Regular Name"), "Regular", new ConfigDescription("Display name for the Regular role."));
            CustomRoleNameEngineer = configFile.Bind(new ConfigDefinition("Role Names", "Engineer Name"), "Engineer", new ConfigDescription("Display name for the Engineer role."));

            CustomRoleDecRunner = configFile.Bind(new ConfigDefinition("Role Descriptions", "Runner Description"), "You have more stamina and run much faster than everyone else!", new ConfigDescription("Role assignment text shown for Runner."));
            CustomRoleDecTank = configFile.Bind(new ConfigDefinition("Role Descriptions", "Tank Description"), "You walk slower but your hp is doubled!", new ConfigDescription("Role assignment text shown for Tank."));
            CustomRoleDecGambler = configFile.Bind(new ConfigDefinition("Role Descriptions", "Gambler Description"), "You rolled random effects:", new ConfigDescription("Role assignment text shown for Gambler before the rolled effects."));
            CustomRoleDecStrongman = configFile.Bind(new ConfigDefinition("Role Descriptions", "Strongman Description"), "You're incredibly strong!", new ConfigDescription("Role assignment text shown for Strongman."));
            CustomRoleDecRL = configFile.Bind(new ConfigDefinition("Role Descriptions", "Ranged Looter Description"), "You can reach objects from far away!", new ConfigDescription("Role assignment text shown for Ranged Looter."));
            CustomRoleDecAthletic = configFile.Bind(new ConfigDefinition("Role Descriptions", "Athletic Description"), "You have more stamina, strength and can jump higher", new ConfigDescription("Role assignment text shown for Athletic."));
            CustomRoleDecMage = configFile.Bind(new ConfigDefinition("Role Descriptions", "Mage Description"), "You are able to use your mana to become incredibly strong!", new ConfigDescription("Role assignment text shown for Mage."));
            CustomRoleDecReaper = configFile.Bind(new ConfigDefinition("Role Descriptions", "Reaper Description"), "For each enemy you and your friends kill, you become stronger!", new ConfigDescription("Role assignment text shown for Reaper."));
            CustomRoleDecScout = configFile.Bind(new ConfigDefinition("Role Descriptions", "Scout Description"), "Your stamina is more efficient and by pressing [G] you can see all enemies around you.", new ConfigDescription("Role assignment text shown for Scout. [G] is replaced with the configured Scout key."));
            CustomRoleDecRegular = configFile.Bind(new ConfigDefinition("Role Descriptions", "Regular Description"), "You are just a regular Semibot. Nothing special.", new ConfigDescription("Role assignment text shown for Regular."));
            CustomRoleDecEngineer = configFile.Bind(new ConfigDefinition("Role Descriptions", "Engineer Description"), "You can recharge Items with on charge but you lose Stamina", new ConfigDescription("Role assignment text shown for Engineer."));

            ValidateSavedRole();
        }

        public void RegisterMenu(Action updateManaDisplay)
        {
            this.updateManaDisplay = updateManaDisplay;

            MenuAPI.AddElementToSettingsMenu((BuilderDelegate)delegate (Transform parent)
            {
                EnsureConfigPage();
                buttonOpen = MenuAPI.CreateREPOButton("NuageRoles Config", (Action)delegate
                {
                    RefreshRoleSlider();
                    EnsureConfigPage().OpenPage(false);
                }, parent, new Vector2(500f, 10f));
            });

            MenuAPI.AddElementToLobbyMenu((BuilderDelegate)delegate (Transform parent)
            {
                buttonOpenLobby = MenuAPI.CreateREPOButton("NuageRoles Config", (Action)delegate
                {
                    RefreshRoleSlider();
                    EnsureConfigPage().OpenPage(false);
                }, parent, new Vector2(500f, 500f));
            });
        }

        public int GetSelectedRoleId(System.Random random)
        {
            string roleName = GetSelectableRoleName(SavedRole.Value);
            if (roleName == RandomRoleName)
            {
                return GetRandomEnabledRoleId(random);
            }

            return GetRoleId(roleName);
        }

        public int ResolveEnabledRoleIdOrRandom(int roleId, System.Random random)
        {
            if (IsRoleEnabled(roleId))
            {
                return roleId;
            }

            return GetRandomEnabledRoleId(random);
        }

        private REPOPopupPage EnsureConfigPage()
        {
            if (configPage != null)
            {
                return configPage;
            }

            configPage = MenuAPI.CreateREPOPopupPage("NuageRoles", 0, true, true, 1.5f);

            configPage.AddElementToScrollView(delegate (Transform scrollView)
            {
                if (roleSlider == null)
                {
                    roleSlider = MenuAPI.CreateREPOSlider("Role", "Choose your role", (Action<string>)SetSelectedRole, scrollView, GetAvailableRoleChoices(), GetSelectableRoleName(SavedRole.Value), new Vector2(0f, 0f), "", "", (BarBehavior)0);
                }

                return ((REPOElement)roleSlider).rectTransform;
            }, 0f, 0f);

            configPage.AddElementToScrollView(delegate (Transform scrollView)
            {
                if (afterDeathRoleToggle == null)
                {
                    afterDeathRoleToggle = MenuAPI.CreateREPOToggle("Reassign role on respawn", (Action<bool>)SetReassignRoleAfterRevive, scrollView, new Vector2(0f, 0f), "ON", "OFF", AssignRoleAfterRevive.Value);
                }

                return ((REPOElement)afterDeathRoleToggle).rectTransform;
            }, 0f, 0f);

            configPage.AddElementToScrollView(delegate (Transform scrollView)
            {
                if (mageTopMana == null)
                {
                    mageTopMana = MenuAPI.CreateREPOToggle("Mage Mana Position", (Action<bool>)SetMageManaTop, scrollView, new Vector2(0f, 0f), "TOP", "LEFT", MageTopManaConf.Value);
                }

                return ((REPOElement)mageTopMana).rectTransform;
            }, 0f, 0f);

            configPage.AddElement((BuilderDelegate)delegate (Transform parent)
            {
                if (buttonClose == null)
                {
                    buttonClose = MenuAPI.CreateREPOButton("Back", (Action)delegate
                    {
                        configPage.ClosePage(false);
                    }, parent, Vector2.zero);
                }
            });

            return configPage;
        }

        private void SetSelectedRole(string roleName)
        {
            string normalizedRole = NormalizeRoleName(roleName);
            SavedRole.Value = normalizedRole;
            configFile.Save();
            RefreshRoleSlider();
        }

        private void SetReassignRoleAfterRevive(bool enabled)
        {
            AssignRoleAfterRevive.Value = enabled;
            configFile.Save();
        }

        private void SetMageManaTop(bool enabled)
        {
            MageTopManaConf.Value = enabled;
            configFile.Save();

            if (guiManager.isMage)
            {
                updateManaDisplay?.Invoke();
            }
        }

        private void RefreshRoleSlider()
        {
            if (roleSlider == null)
            {
                return;
            }

            string[] availableChoices = GetAvailableRoleChoices();
            string selectedRole = GetSelectableRoleName(SavedRole.Value);
            int selectedIndex = Array.IndexOf(availableChoices, selectedRole);
            if (selectedIndex < 0)
            {
                selectedIndex = 0;
            }

            roleSlider.stringOptions = availableChoices;
            roleSlider.SetValue(selectedIndex, invokeCallback: false);
        }

        private void ValidateSavedRole()
        {
            string selectedRole = SavedRole.Value;
            string normalizedRole = NormalizeRoleName(selectedRole);
            if (!string.Equals(selectedRole, normalizedRole, StringComparison.Ordinal))
            {
                NuageRolesPlugin.Logger.LogWarning("Saved NuageRoles role '" + selectedRole + "' is invalid. Falling back to " + normalizedRole + ".");
                SavedRole.Value = normalizedRole;
                configFile.Save();
            }
        }

        private string[] GetAvailableRoleChoices()
        {
            List<string> roleChoices = new List<string> { RandomRoleName };
            for (int roleId = 1; roleId < AllRoleChoices.Length; roleId++)
            {
                if (IsRoleEnabled(roleId))
                {
                    roleChoices.Add(AllRoleChoices[roleId]);
                }
            }

            return roleChoices.ToArray();
        }

        private string GetSelectableRoleName(string? roleName)
        {
            string normalizedRole = NormalizeRoleName(roleName);
            if (normalizedRole == RandomRoleName || IsRoleEnabled(normalizedRole))
            {
                return normalizedRole;
            }

            return RandomRoleName;
        }

        private string NormalizeRoleName(string? roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName))
            {
                return DefaultRoleName;
            }

            foreach (string choice in AllRoleChoices)
            {
                if (string.Equals(choice, roleName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return choice;
                }
            }

            return DefaultRoleName;
        }

        private int GetRandomEnabledRoleId(System.Random random)
        {
            List<int> enabledRoleIds = GetEnabledRoleIds();
            if (enabledRoleIds.Count == 0)
            {
                return -1;
            }

            return enabledRoleIds[random.Next(enabledRoleIds.Count)];
        }

        private List<int> GetEnabledRoleIds()
        {
            List<int> enabledRoleIds = new List<int>();
            for (int roleId = 1; roleId < AllRoleChoices.Length; roleId++)
            {
                if (IsRoleEnabled(roleId))
                {
                    enabledRoleIds.Add(roleId);
                }
            }

            return enabledRoleIds;
        }

        private int GetRoleId(string roleName)
        {
            for (int i = 0; i < AllRoleChoices.Length; i++)
            {
                if (AllRoleChoices[i] == roleName)
                {
                    return i;
                }
            }

            return -1;
        }

        private bool IsRoleEnabled(string roleName)
        {
            return IsRoleEnabled(GetRoleId(roleName));
        }

        private bool IsRoleEnabled(int roleId)
        {
            switch (roleId)
            {
                case 1:
                    return EnableRunner.Value;
                case 2:
                    return EnableTank.Value;
                case 3:
                    return EnableGambler.Value;
                case 4:
                    return EnableStrongman.Value;
                case 5:
                    return EnableRL.Value;
                case 6:
                    return EnableAthletic.Value;
                case 7:
                    return EnableMage.Value;
                case 8:
                    return EnableReaper.Value;
                case 9:
                    return EnableScout.Value;
                case 10:
                    return EnableRegular.Value;
                case 11:
                    return EnableEngineer.Value;
                default:
                    return false;
            }
        }
    }
}
