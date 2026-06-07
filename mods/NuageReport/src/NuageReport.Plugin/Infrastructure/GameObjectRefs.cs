using System;
using NuageReport.Core.Model;
using Photon.Pun;
using UnityEngine;

namespace NuageReport.Plugin.Infrastructure;

internal static class GameObjectRefs
{
    public static ValuableRef? TryCreateValuableRef(PhysGrabObject? physGrabObject)
    {
        if (physGrabObject == null)
        {
            return null;
        }

        ValuableObject valuableObject = physGrabObject.GetComponent<ValuableObject>() ?? physGrabObject.GetComponentInParent<ValuableObject>();
        return TryCreateValuableRef(valuableObject);
    }

    public static ValuableRef? TryCreateValuableRef(ValuableObject? valuableObject)
    {
        if (valuableObject == null)
        {
            return null;
        }

        string name = CleanName(valuableObject.gameObject);
        return IsMapStatExcludedValuableName(name) ? null : CreateValuableRef(valuableObject, name);
    }

    public static ValuableRef? TryCreateEnemyOrbRef(ValuableObject? valuableObject)
    {
        if (valuableObject == null)
        {
            return null;
        }

        string name = CleanName(valuableObject.gameObject);
        return IsEnemyOrbValuableName(name) ? CreateValuableRef(valuableObject, name) : null;
    }

    public static ValuableRef CreateValuableRef(ValuableObject valuableObject)
    {
        return CreateValuableRef(valuableObject, CleanName(valuableObject.gameObject));
    }

    public static ValuableRef CreateValuableOriginalValueRef(ValuableObject valuableObject)
    {
        return CreateValuableRef(valuableObject, CleanName(valuableObject.gameObject), useOriginalValue: true);
    }

    private static ValuableRef CreateValuableRef(ValuableObject valuableObject, string name)
    {
        return CreateValuableRef(valuableObject, name, useOriginalValue: false);
    }

    private static ValuableRef CreateValuableRef(ValuableObject valuableObject, string name, bool useOriginalValue)
    {
        PhysGrabObject physGrabObject = ValuablePhysGrabObject(valuableObject);

        string runtimeId = RuntimeId(valuableObject.gameObject, "valuable");
        string valueFieldName = useOriginalValue ? "dollarValueOriginal" : "dollarValueCurrent";
        float rawValue = GameAccess.FloatField(valuableObject, valueFieldName);
        if (rawValue <= 0f && useOriginalValue)
        {
            rawValue = GameAccess.FloatField(valuableObject, "dollarValueCurrent");
        }

        int value = Mathf.Max(0, Mathf.RoundToInt(rawValue));
        float? weight = Weight(physGrabObject);
        return new ValuableRef(runtimeId, name, value, weight);
    }

    public static ValuableRef CreateOrbRef(CosmeticWorldObject orb)
    {
        int? value = null;
        return new ValuableRef(RuntimeId(orb.gameObject, "orb"), CleanName(orb.gameObject), value, Weight(GameAccess.Field<PhysGrabObject>(orb, "physGrabObject")));
    }

    public static ValuableRef CreateCosmeticObjectRef(CosmeticWorldObject cosmeticObject)
    {
        return new ValuableRef(
            RuntimeId(cosmeticObject.gameObject, "cosmetic"),
            CleanName(cosmeticObject.gameObject),
            null,
            Weight(GameAccess.Field<PhysGrabObject>(cosmeticObject, "physGrabObject")));
    }

    public static PlayerRef? TryCreatePlayerRef(PlayerAvatar? playerAvatar)
    {
        if (playerAvatar == null)
        {
            return null;
        }

        string? steamId = GameAccess.StringField(playerAvatar, "steamID");
        string? playerName = GameAccess.StringField(playerAvatar, "playerName");
        string id = !string.IsNullOrWhiteSpace(steamId)
            ? steamId
            : RuntimeId(playerAvatar.gameObject, "player");
        string displayName = !string.IsNullOrWhiteSpace(playerName)
            ? playerName
            : id;

        return new PlayerRef(id, displayName);
    }

    public static PlayerRef? TryCreatePlayerRef(PlayerHealth? playerHealth)
    {
        if (playerHealth == null)
        {
            return null;
        }

        PlayerAvatar playerAvatar = playerHealth.GetComponent<PlayerAvatar>() ?? playerHealth.GetComponentInParent<PlayerAvatar>();
        return TryCreatePlayerRef(playerAvatar);
    }

    public static string MonsterRuntimeId(EnemyHealth enemyHealth)
    {
        Enemy? enemy = GameAccess.Field<Enemy>(enemyHealth, "enemy");
        EnemyParent? enemyParent = enemy == null ? null : GameAccess.Field<EnemyParent>(enemy, "EnemyParent");
        if (enemyParent != null)
        {
            return RuntimeId(enemyParent.gameObject, "monster");
        }

        if (enemy != null)
        {
            return RuntimeId(enemy.gameObject, "monster");
        }

        return RuntimeId(enemyHealth, "monster");
    }

    public static string MonsterName(EnemyHealth enemyHealth)
    {
        Enemy? enemy = GameAccess.Field<Enemy>(enemyHealth, "enemy");
        EnemyParent? enemyParent = enemy == null ? null : GameAccess.Field<EnemyParent>(enemy, "EnemyParent");
        if (enemyParent != null)
        {
            string? enemyName = GameAccess.StringField(enemyParent, "enemyName");
            if (!string.IsNullOrWhiteSpace(enemyName))
            {
                return enemyName;
            }

            return CleanName(enemyParent.gameObject);
        }

        return enemy != null ? CleanName(enemy.gameObject) : CleanName(enemyHealth.gameObject);
    }

    public static PlayerRef? TryCreatePlayerRef(PhysGrabObject? physGrabObject)
    {
        return physGrabObject == null ? null : TryCreatePlayerRef(GameAccess.Field<PlayerAvatar>(physGrabObject, "lastPlayerGrabbing"));
    }

    public static PhysGrabObject ValuablePhysGrabObject(ValuableObject valuableObject)
    {
        return GameAccess.Field<PhysGrabObject>(valuableObject, "physGrabObject") ??
               valuableObject.GetComponent<PhysGrabObject>();
    }

    public static string RuntimeId(Component component, string prefix)
    {
        return RuntimeId(component.gameObject, prefix);
    }

    public static string RuntimeId(GameObject gameObject, string prefix)
    {
        PhotonView photonView = gameObject.GetComponent<PhotonView>() ?? gameObject.GetComponentInParent<PhotonView>();
        if (photonView != null && photonView.ViewID > 0)
        {
            return $"{prefix}:photon:{photonView.ViewID}";
        }

        return $"{prefix}:unity:{gameObject.GetInstanceID()}";
    }

    public static string CleanName(UnityEngine.Object unityObject)
    {
        return unityObject == null ? "unknown" : unityObject.name.Replace("(Clone)", string.Empty).Trim();
    }

    public static bool IsEnemyOrbValuable(ValuableObject valuableObject)
    {
        return valuableObject != null && IsEnemyOrbValuableName(CleanName(valuableObject.gameObject));
    }

    public static bool IsCashoutSurplusValuable(ValuableObject valuableObject)
    {
        return valuableObject != null && IsCashoutSurplusValuableName(CleanName(valuableObject.gameObject));
    }

    private static bool IsMapStatExcludedValuableName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        return IsEnemyOrbValuableName(name) || IsCashoutSurplusValuableName(name);
    }

    private static bool IsEnemyOrbValuableName(string name)
    {
        return name.StartsWith("Enemy Valuable", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsCashoutSurplusValuableName(string name)
    {
        return name.StartsWith("Surplus Valuable", StringComparison.OrdinalIgnoreCase);
    }

    private static float? Weight(PhysGrabObject? physGrabObject)
    {
        if (physGrabObject == null)
        {
            return null;
        }

        float massOriginal = GameAccess.FloatField(physGrabObject, "massOriginal");
        if (massOriginal > 0)
        {
            return massOriginal;
        }

        Rigidbody? rb = GameAccess.Field<Rigidbody>(physGrabObject, "rb");
        return rb != null && rb.mass > 0 ? rb.mass : null;
    }
}
