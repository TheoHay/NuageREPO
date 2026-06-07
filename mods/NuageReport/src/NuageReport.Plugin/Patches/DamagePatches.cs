using System;
using HarmonyLib;
using NuageReport.Core.Model;
using NuageReport.Plugin.Infrastructure;
using Photon.Pun;
using UnityEngine;

namespace NuageReport.Plugin.Patches;

[HarmonyPatch]
internal static class DamagePatches
{
    [HarmonyPatch(typeof(EnemyHealth), nameof(EnemyHealth.Hurt))]
    [HarmonyPrefix]
    private static void EnemyHurtPrefix(EnemyHealth __instance, out HealthState __state)
    {
        __state = PatchSafety.Try(
            "EnemyHealth.Hurt prefix",
            () => new HealthState(
                GameAccess.IntField(__instance, "healthCurrent"),
                GameAccess.BoolField(__instance, "dead")),
            default);
    }

    [HarmonyPatch(typeof(EnemyHealth), nameof(EnemyHealth.Hurt))]
    [HarmonyPostfix]
    private static void EnemyHurtPostfix(EnemyHealth __instance, HealthState __state)
    {
        PatchSafety.Run("EnemyHealth.Hurt postfix", () => RecordEnemyHurt(__instance, __state));
    }

    private static void RecordEnemyHurt(EnemyHealth __instance, HealthState __state)
    {
        if (__instance == null)
        {
            return;
        }

        PatchSafety.LogHookHit("EnemyHealth.Hurt", $"active={NuageReportPlugin.Recorder.IsActive}", 20);
        if (!NuageReportPlugin.EnsureRunActiveFromHook("EnemyHealth.Hurt"))
        {
            return;
        }

        int currentHealth = GameAccess.IntField(__instance, "healthCurrent");
        int damageTaken = Math.Max(0, __state.Health - Math.Max(0, currentHealth));
        string monsterId = GameObjectRefs.MonsterRuntimeId(__instance);
        string monsterName = GameObjectRefs.MonsterName(__instance);
        if (damageTaken > 0)
        {
            NuageReportPlugin.Recorder.RecordMonsterDamaged(monsterId, monsterName, damageTaken, RunLifecyclePatches.CurrentLevelName());
        }
    }

    [HarmonyPatch(typeof(EnemyHealth), "DeathImpulseRPC")]
    [HarmonyPostfix]
    private static void EnemyDeathImpulsePostfix(EnemyHealth __instance)
    {
        PatchSafety.Run("EnemyHealth.DeathImpulseRPC postfix", () => RecordEnemyDeathImpulse(__instance));
    }

    private static void RecordEnemyDeathImpulse(EnemyHealth __instance)
    {
        if (__instance == null || !GameAccess.BoolField(__instance, "dead"))
        {
            return;
        }

        PatchSafety.LogHookHit("EnemyHealth.DeathImpulseRPC", $"active={NuageReportPlugin.Recorder.IsActive}", 20);
        if (!NuageReportPlugin.EnsureRunActiveFromHook("EnemyHealth.DeathImpulseRPC"))
        {
            return;
        }

        NuageReportPlugin.Recorder.TryRecordMonsterKilled(
            GameObjectRefs.MonsterRuntimeId(__instance),
            GameObjectRefs.MonsterName(__instance),
            RunLifecyclePatches.CurrentLevelName());
    }

    [HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.Hurt))]
    [HarmonyPrefix]
    private static void PlayerHurtPrefix(PlayerHealth __instance, out int __state)
    {
        __state = PatchSafety.Try(
            "PlayerHealth.Hurt prefix",
            () => GameAccess.IntField(__instance, "health"),
            0);
    }

    [HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.Hurt))]
    [HarmonyPostfix]
    private static void PlayerHurtPostfix(PlayerHealth __instance, int __state)
    {
        PatchSafety.Run("PlayerHealth.Hurt postfix", () => RecordPlayerHealthUpdate(__instance, __state, "PlayerHealth.Hurt"));
    }

    [HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.UpdateHealthRPC))]
    [HarmonyPrefix]
    private static void PlayerHealthUpdatePrefix(PlayerHealth __instance, out int __state)
    {
        __state = PatchSafety.Try(
            "PlayerHealth.UpdateHealthRPC prefix",
            () => GameAccess.IntField(__instance, "health"),
            0);
    }

    [HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.UpdateHealthRPC))]
    [HarmonyPostfix]
    private static void PlayerHealthUpdatePostfix(PlayerHealth __instance, int __state)
    {
        PatchSafety.Run("PlayerHealth.UpdateHealthRPC postfix", () => RecordPlayerHealthUpdate(__instance, __state, "PlayerHealth.UpdateHealthRPC"));
    }

    private static void RecordPlayerHealthUpdate(PlayerHealth __instance, int __state, string sourceHook)
    {
        if (__instance == null)
        {
            return;
        }

        PatchSafety.LogHookHit(sourceHook, $"active={NuageReportPlugin.Recorder.IsActive}", 20);
        if (!NuageReportPlugin.EnsureRunActiveFromHook(sourceHook))
        {
            return;
        }

        int damageTaken = Math.Max(0, __state - GameAccess.IntField(__instance, "health"));
        if (damageTaken <= 0)
        {
            return;
        }

        PlayerRef? player = GameObjectRefs.TryCreatePlayerRef(__instance);
        if (player != null)
        {
            NuageReportPlugin.Recorder.RecordPlayerDamaged(player, damageTaken, RunLifecyclePatches.CurrentLevelName());
        }
    }

    private static bool CanRecordActive()
    {
        return NuageReportPlugin.CanRecord && NuageReportPlugin.Recorder.IsActive;
    }

    private readonly struct HealthState
    {
        public HealthState(int health, bool dead)
        {
            Health = health;
            Dead = dead;
        }

        public int Health { get; }

        public bool Dead { get; }
    }
}
