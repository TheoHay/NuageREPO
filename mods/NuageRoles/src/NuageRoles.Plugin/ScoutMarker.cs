using HarmonyLib;
using NuageRoles.Roles;
using NuageRoles.Roles.Patches;
using UnityEngine;

namespace NuageRoles
{
    public class ScoutMarker : MonoBehaviour
    {
        private int cooldownTicker = 0;

        private int activeTicker = 0;

        private bool isActive = false;

        private bool onCooldown = true;

        public static int reductionUpgrades;

        private GUIStyle? statusStyle;
        private GUIStyle? enemyStyle;
        private readonly GUIContent statusContent = new GUIContent();
        private readonly GUIContent enemyContent = new GUIContent();

        private static int SecondsToFixedTicks(float seconds)
        {
            return Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(0f, seconds) / Time.fixedDeltaTime));
        }

        private static int GetActiveTicks()
        {
            return SecondsToFixedTicks(NuageRolesPlugin.Settings.ScoutAbilityDurationSeconds.Value);
        }

        private static int GetCooldownTicks()
        {
            int baseCooldownTicks = Mathf.Max(0, Mathf.RoundToInt(Mathf.Max(0f, NuageRolesPlugin.Settings.ScoutAbilityCooldownSeconds.Value) / Time.fixedDeltaTime));
            int upgradedCooldownTicks = baseCooldownTicks - reductionUpgrades * 250;
            if (reductionUpgrades > 5)
            {
                upgradedCooldownTicks = Mathf.Min(baseCooldownTicks, 750);
            }

            return Mathf.Max(0, upgradedCooldownTicks);
        }

        private void ResetState()
        {
            cooldownTicker = 0;
            activeTicker = 0;
            isActive = false;
            onCooldown = true;
        }

        private void EnsureCachedStyles()
        {
            if (statusStyle == null)
            {
                statusStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 22
                };
                enemyStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 22
                };
                enemyStyle.normal.textColor = Color.red;
            }

            if (guiManager.customFont != null)
            {
                statusStyle!.font = guiManager.customFont;
                enemyStyle!.font = guiManager.customFont;
            }
        }

        private void OnGUI()
        {
            if (!SemiFunc.RunIsLevel() || SemiFunc.RunIsShop() || PlayerAvatar.instance.playerHealth.health <= 0)
            {
                return;
            }
            EnsureCachedStyles();
            statusStyle!.normal.textColor = new Color(0.902f, 0.733f, 0.11f);
            if (EnemyDirector.instance.enemiesSpawned != null && ClassManager.isScout && isActive)
            {
                foreach (EnemyParent item in EnemyDirector.instance.enemiesSpawned)
                {
                    if ((Object)(object)item == null || !item.EnableObject.activeInHierarchy)
                    {
                        continue;
                    }
                    Enemy? enemy = AccessTools.Field(typeof(EnemyParent), "Enemy").GetValue(item) as Enemy;
                    Camera? mainCamera = Camera.main;
                    if ((Object)(object)enemy! != null && (Object)(object)mainCamera! != null)
                    {
                        Vector3 val4 = mainCamera!.WorldToViewportPoint(enemy!.CenterTransform.position);
                        if (!(val4.z < 0f))
                        {
                            string enemyName = item.enemyName;
                            string text = $"{enemyName} [{val4.z:F0}m]";
                            enemyContent.text = text;
                            Vector2 val5 = enemyStyle!.CalcSize(enemyContent);
                            float num = val4.x * (float)Screen.width - val5.x / 2f;
                            float num2 = (float)Screen.height - val4.y * (float)Screen.height - val5.y / 2f;
                            GUI.Label(new Rect(num, num2, val5.x, val5.y), enemyContent, enemyStyle);
                        }
                    }
                }
                if (isActive && !onCooldown)
                {
                    int num3 = Screen.width / 2 - 100;
                    int num4 = Screen.height - 125;
                    string text2 = Mathf.CeilToInt(activeTicker * Time.fixedDeltaTime).ToString();
                    statusContent.text = "Ability runs out in: " + text2 + "s";
                    GUI.Label(new Rect((float)num3, (float)num4, 200f, 50f), statusContent, statusStyle);
                }
            }
            if (!isActive && ClassManager.isScout && onCooldown)
            {
                int num5 = Screen.width / 2 - 100;
                int num6 = Screen.height - 125;
                string text4 = Mathf.CeilToInt(cooldownTicker * Time.fixedDeltaTime).ToString();
                statusStyle.normal.textColor = new Color(0.851f, 0.667f, 0.098f);
                statusContent.text = "Ability is ready in: " + text4 + "s";
                GUI.Label(new Rect((float)num5, (float)num6, 200f, 60f), statusContent, statusStyle);
            }
            else if (!isActive && ClassManager.isScout && cooldownTicker <= 0)
            {
                int num7 = Screen.width / 2 - 100;
                int num8 = Screen.height - 125;
                statusStyle.normal.textColor = Color.green;
                statusContent.text = "Ability is ready!\nPress [" + ((object)NuageRolesPlugin.Settings.ScoutKey.Value/*cast due to .constrained prefix*/).ToString() + "] to activate";
                GUI.Label(new Rect((float)num7, (float)num8, 200f, 60f), statusContent, statusStyle);
            }
        }

        private void FixedUpdate()
        {
            if (!ClassManager.isScout)
            {
                ResetState();
                return;
            }
            if (isActive)
            {
                activeTicker--;
            }
            if (isActive && activeTicker <= 0)
            {
                isActive = false;
                onCooldown = true;
                cooldownTicker = GetCooldownTicks();
            }
            if (cooldownTicker <= 0)
            {
                onCooldown = false;
            }
            if (cooldownTicker >= 0 && onCooldown)
            {
                cooldownTicker--;
            }
        }

        private void Update()
        {
            if (ClassManager.isScout && SemiFunc.RunIsLevel() && !SemiFunc.RunIsShop() && !ChatManager.instance.chatActive && !onCooldown && Input.GetKeyDown(NuageRolesPlugin.Settings.ScoutKey.Value))
            {
                activeTicker = GetActiveTicks();
                isActive = true;
            }
        }
    }
}
