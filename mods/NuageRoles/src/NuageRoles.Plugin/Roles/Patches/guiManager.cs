using System.Collections;
using System.IO;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using NuageRoles;
using Photon.Pun;
using UnityEngine;

namespace NuageRoles.Roles.Patches
{
    public class guiManager : MonoBehaviour
    {
        private bool lastManaPosition = true;

        public static bool showGUI = true;

        public static bool isMage = false;

        private static bool showSpells = false;

        private bool isDead = false;

        public string text = string.Empty;

        public Color color = Color.white;

        public string descText = string.Empty;

        public Color descColor = Color.white;

        private Texture2D? _backgroundTexture;

        public static Texture2D? manaTexture;

        public static Font? customFont;

        private static AssetBundle? fontBundle;

        private static AssetBundle? assetBundle;

        private static bool missingAssetBundleLogged;

        public static int aviableMana = 0;

        public static int manaRegenRate = 0;

        public static int manaTicks = 0;

        public bool speedActive;

        private float crouchSpeedBefore;

        private float moveSpeedBefore;

        private float sprintSpeedBefore;

        private float speedRemainingSeconds;

        private bool isOvercharged = false;

        private float overchargeRemainingSeconds;

        private bool jumpActive = false;

        private float jumpOriginal;

        private float jumpRemainingSeconds;

        private int manaUsageTicker = 0;

        private bool showManaUsage = false;

        private string manaUsageText = "Used x (- y Mana)";

        private bool fontLoaded = false;

        private int passiveTankRegenTicker = 0;

        private GUIStyle? roleStyle;
        private GUIStyle? roleOutlineStyle;
        private GUIStyle? descriptionStyle;
        private GUIStyle? descriptionOutlineStyle;
        private GUIStyle? manaFullStyle;
        private GUIStyle? manaEmptyStyle;
        private GUIStyle? manaUsageStyle;
        private GUIStyle? manaUsageOutlineStyle;
        private GUIStyle? spellHeaderStyle;
        private GUIStyle? spellBodyStyle;
        private GUIStyle? spellHeaderOutlineStyle;
        private GUIStyle? spellBodyOutlineStyle;
        private GUIStyle? spellHeaderColorStyle;
        private GUIStyle? spellBodyColorStyle;
        private readonly GUIContent roleContent = new GUIContent();
        private readonly GUIContent descriptionContent = new GUIContent();
        private readonly GUIContent manaUsageContent = new GUIContent();
        private readonly GUIContent spellHeaderContent = new GUIContent("SPELLS");
        private readonly GUIContent spellBodyContent = new GUIContent();
        private int spellBodySignature = int.MinValue;

        public static int GetMageMaxMana()
        {
            return Mathf.Clamp(NuageRolesPlugin.Settings.MageMaxMana.Value, 3, 12);
        }

        private static int GetMageHealAmount()
        {
            return Mathf.Max(1, NuageRolesPlugin.Settings.MageHealAmount.Value);
        }

        private static float GetMageSpeedMultiplier()
        {
            return Mathf.Max(0.1f, NuageRolesPlugin.Settings.MageSpeedMultiplier.Value);
        }

        private static float GetMageJumpForceBonus()
        {
            return Mathf.Max(0f, NuageRolesPlugin.Settings.MageJumpForceBonus.Value);
        }

        private static float GetMageOverchargeMultiplier()
        {
            return Mathf.Max(1f, NuageRolesPlugin.Settings.MageOverchargeMultiplier.Value);
        }

        private static float GetMageSpeedBoostDurationSeconds()
        {
            return Mathf.Max(1f, NuageRolesPlugin.Settings.MageSpeedBoostDurationSeconds.Value);
        }

        private static float GetMageJumpBoostDurationSeconds()
        {
            return Mathf.Max(1f, NuageRolesPlugin.Settings.MageJumpBoostDurationSeconds.Value);
        }

        private static float GetMageOverchargeDurationSeconds()
        {
            return Mathf.Max(1f, NuageRolesPlugin.Settings.MageOverchargeDurationSeconds.Value);
        }

        private static int SecondsToFixedTicks(float seconds)
        {
            return Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(0.1f, seconds) / Time.fixedDeltaTime));
        }

        public static AssetBundle? LoadAssetBundle(string name)
        {
            if ((Object)(object)assetBundle! != null)
            {
                return assetBundle;
            }

            string directory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty;
            string path = Path.Combine(directory, name);
            string fileName = Path.GetFileName(name);
            foreach (AssetBundle loadedBundle in AssetBundle.GetAllLoadedAssetBundles())
            {
                if ((Object)(object)loadedBundle == null)
                {
                    continue;
                }

                if (string.Equals(loadedBundle.name, name, System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(loadedBundle.name, fileName, System.StringComparison.OrdinalIgnoreCase) ||
                    loadedBundle.Contains("emptyBottle.png") ||
                    loadedBundle.Contains("filledBottle.png") ||
                    loadedBundle.Contains("font.ttf"))
                {
                    assetBundle = loadedBundle;
                    return assetBundle;
                }
            }

            if (!File.Exists(path))
            {
                if (!missingAssetBundleLogged)
                {
                    NuageRolesPlugin.Logger.LogError($"Missing asset bundle: expected '{path}'. Put {NuageRolesPlugin.AssetBundleName} next to NuageRoles.Plugin.dll.");
                    missingAssetBundleLogged = true;
                }
                return null;
            }

            assetBundle = AssetBundle.LoadFromFile(path);
            if ((Object)(object)assetBundle == null && !missingAssetBundleLogged)
            {
                NuageRolesPlugin.Logger.LogError($"Failed to load asset bundle '{path}'.");
                missingAssetBundleLogged = true;
            }

            return assetBundle;
        }

        public static Texture2D? LoadBottleTextureFromFile()
        {
            AssetBundle? val = LoadAssetBundle(NuageRolesPlugin.AssetBundleName);
            if ((Object)(object)val! == null)
            {
                return null;
            }
            Texture2D? result = val!.LoadAsset<Texture2D>("emptyBottle.png");
            if ((Object)(object)result! == null)
            {
                NuageRolesPlugin.Logger.LogError($"Missing texture asset 'emptyBottle.png' in {NuageRolesPlugin.AssetBundleName}.");
            }
            return result;
        }

        public static Texture2D? LoadFullBottleTextureFromFile()
        {
            AssetBundle? val = LoadAssetBundle(NuageRolesPlugin.AssetBundleName);
            if ((Object)(object)val! == null)
            {
                return null;
            }
            Texture2D? result = val!.LoadAsset<Texture2D>("filledBottle.png");
            if ((Object)(object)result! == null)
            {
                NuageRolesPlugin.Logger.LogError($"Missing texture asset 'filledBottle.png' in {NuageRolesPlugin.AssetBundleName}.");
            }
            return result;
        }

        public static Texture2D? LoadTextureByName(string bundleName, string assetName)
        {
            AssetBundle? val = LoadAssetBundle(bundleName);
            if ((Object)(object)val! == null)
            {
                return null;
            }
            Texture2D? result = val!.LoadAsset<Texture2D>(assetName);
            if ((Object)(object)result! == null)
            {
                NuageRolesPlugin.Logger.LogError($"Missing texture asset '{assetName}' in {bundleName}.");
            }
            return result;
        }

        public static void loadFont()
        {
            if ((Object)(object)fontBundle! == null)
            {
                fontBundle = LoadAssetBundle(NuageRolesPlugin.AssetBundleName);
                if ((Object)(object)fontBundle! == null)
                {
                    return;
                }
                customFont = fontBundle!.LoadAsset<Font>("font.ttf");
                if ((Object)(object)customFont! == null)
                {
                    NuageRolesPlugin.Logger.LogError($"Missing font asset 'font.ttf' in {NuageRolesPlugin.AssetBundleName}.");
                }
            }
            if ((Object)(object)fontBundle! == null)
            {
                NuageRolesPlugin.Logger.LogError((object)"Missing Assets: Put the assets file next to the dll in your plugins folder. If this does not fix it contact us on our discord (see thunderstore description or README)");
            }
        }

        private void Start()
        {
            _backgroundTexture = LoadBottleTextureFromFile();
            if ((Object)(object)_backgroundTexture! != null)
            {
                _backgroundTexture.Apply();
            }
            manaTexture = LoadFullBottleTextureFromFile();
            if ((Object)(object)manaTexture! != null)
            {
                manaTexture.Apply();
            }
        }

        private void EnsureCachedGuiStyles()
        {
            if (roleStyle == null)
            {
                roleStyle = new GUIStyle
                {
                    fontSize = 60,
                    fontStyle = FontStyle.Bold,
                    richText = true,
                    alignment = TextAnchor.MiddleCenter
                };
                roleOutlineStyle = new GUIStyle(roleStyle);
                roleOutlineStyle.normal.textColor = Color.black;

                descriptionStyle = new GUIStyle
                {
                    fontSize = 40,
                    fontStyle = FontStyle.Bold,
                    richText = true,
                    alignment = TextAnchor.MiddleCenter
                };
                descriptionOutlineStyle = new GUIStyle(descriptionStyle);
                descriptionOutlineStyle.normal.textColor = Color.black;

                manaFullStyle = new GUIStyle { alignment = TextAnchor.UpperCenter };
                manaEmptyStyle = new GUIStyle { alignment = TextAnchor.UpperCenter };

                manaUsageStyle = new GUIStyle
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    richText = true,
                    alignment = TextAnchor.MiddleCenter
                };
                manaUsageStyle.normal.textColor = new Color(0f, 0.384f, 1f);
                manaUsageOutlineStyle = new GUIStyle(manaUsageStyle);
                manaUsageOutlineStyle.normal.textColor = Color.black;

                spellHeaderStyle = new GUIStyle
                {
                    richText = true,
                    wordWrap = true,
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold
                };
                spellBodyStyle = new GUIStyle(spellHeaderStyle) { wordWrap = true };
                spellHeaderOutlineStyle = new GUIStyle(spellHeaderStyle);
                spellHeaderOutlineStyle.normal.textColor = Color.black;
                spellBodyOutlineStyle = new GUIStyle(spellBodyStyle);
                spellBodyOutlineStyle.normal.textColor = Color.black;
                spellHeaderColorStyle = new GUIStyle(spellHeaderStyle);
                spellHeaderColorStyle.normal.textColor = new Color(0f, 0.384f, 1f);
                spellBodyColorStyle = new GUIStyle(spellBodyStyle);
                spellBodyColorStyle.normal.textColor = new Color(0f, 0.384f, 1f);
            }

            roleStyle!.font = customFont;
            roleOutlineStyle!.font = customFont;
            descriptionStyle!.font = customFont;
            descriptionOutlineStyle!.font = customFont;
            manaFullStyle!.font = customFont;
            manaFullStyle.normal.background = manaTexture;
            manaEmptyStyle!.font = customFont;
            manaEmptyStyle.normal.background = _backgroundTexture;
            manaUsageStyle!.font = customFont;
            manaUsageOutlineStyle!.font = customFont;
            spellHeaderStyle!.font = customFont;
            spellBodyStyle!.font = customFont;
            spellHeaderOutlineStyle!.font = customFont;
            spellBodyOutlineStyle!.font = customFont;
            spellHeaderColorStyle!.font = customFont;
            spellBodyColorStyle!.font = customFont;
        }

        private GUIContent GetSpellBodyContent()
        {
            int signature = 17;
            signature = signature * 31 + (int)NuageRolesPlugin.Settings.HealKey.Value;
            signature = signature * 31 + (int)NuageRolesPlugin.Settings.StaminaKey.Value;
            signature = signature * 31 + (int)NuageRolesPlugin.Settings.SpeedKey.Value;
            signature = signature * 31 + (int)NuageRolesPlugin.Settings.OverchargeKey.Value;
            signature = signature * 31 + (int)NuageRolesPlugin.Settings.JumpKey.Value;
            signature = signature * 31 + NuageRolesPlugin.Settings.MageHealAmount.Value;
            signature = signature * 31 + NuageRolesPlugin.Settings.MageSpeedMultiplier.Value.GetHashCode();
            signature = signature * 31 + NuageRolesPlugin.Settings.MageOverchargeMultiplier.Value.GetHashCode();
            signature = signature * 31 + NuageRolesPlugin.Settings.MageSpeedBoostDurationSeconds.Value;
            signature = signature * 31 + NuageRolesPlugin.Settings.MageJumpBoostDurationSeconds.Value;
            signature = signature * 31 + NuageRolesPlugin.Settings.MageOverchargeDurationSeconds.Value;
            if (signature == spellBodySignature)
            {
                return spellBodyContent;
            }

            spellBodySignature = signature;
            spellBodyContent.text =
                "[" + NuageRolesPlugin.Settings.HealKey.Value + "] Heal yourself for " + GetMageHealAmount() + " health (1 Mana)\n"
                + "[" + NuageRolesPlugin.Settings.StaminaKey.Value + "] Regenerate your stamina to full (3 Mana)\n"
                + "[" + NuageRolesPlugin.Settings.SpeedKey.Value + "] Become faster for " + GetMageSpeedBoostDurationSeconds().ToString("0.#") + " seconds (2 Mana)\n"
                + "[" + NuageRolesPlugin.Settings.OverchargeKey.Value + "] Boost spells by x" + GetMageOverchargeMultiplier().ToString("0.#") + " for " + GetMageOverchargeDurationSeconds().ToString("0.#") + " seconds (3 Mana)\n"
                + "[" + NuageRolesPlugin.Settings.JumpKey.Value + "] Jump higher for " + GetMageJumpBoostDurationSeconds().ToString("0.#") + " seconds (2 Mana)";
            return spellBodyContent;
        }

        private static int GetFittingFontSize(GUIContent content, GUIStyle style, float width, int maxSize, int minSize, float maxAllowedHeight)
        {
            for (int size = maxSize; size >= minSize; size--)
            {
                style.fontSize = size;
                if (style.CalcHeight(content, width) <= maxAllowedHeight)
                {
                    return size;
                }
            }

            return minSize;
        }

        private static void DrawOutlinedLabel(Rect rect, GUIContent content, GUIStyle style, float offset, bool includeDiagonals)
        {
            GUI.Label(new Rect(rect.x - offset, rect.y, rect.width, rect.height), content, style);
            GUI.Label(new Rect(rect.x + offset, rect.y, rect.width, rect.height), content, style);
            GUI.Label(new Rect(rect.x, rect.y - offset, rect.width, rect.height), content, style);
            GUI.Label(new Rect(rect.x, rect.y + offset, rect.width, rect.height), content, style);
            if (!includeDiagonals)
            {
                return;
            }

            GUI.Label(new Rect(rect.x - offset, rect.y - offset, rect.width, rect.height), content, style);
            GUI.Label(new Rect(rect.x - offset, rect.y + offset, rect.width, rect.height), content, style);
            GUI.Label(new Rect(rect.x + offset, rect.y - offset, rect.width, rect.height), content, style);
            GUI.Label(new Rect(rect.x + offset, rect.y + offset, rect.width, rect.height), content, style);
        }

        private void OnGUI()
        {
            float num = Screen.width / 2 - 100;
            float num2 = Screen.height / 2 - 60;
            if (!fontLoaded)
            {
                loadFont();
                fontLoaded = true;
            }
            EnsureCachedGuiStyles();
            if (SemiFunc.RunIsLevel() && !SemiFunc.RunIsShop() && showGUI)
            {
                roleStyle!.normal.textColor = color;
                roleContent.text = text;
                float num3 = 2f;
                Rect roleRect = new Rect(num, num2, 200f, 50f);
                DrawOutlinedLabel(roleRect, roleContent, roleOutlineStyle!, num3, includeDiagonals: true);
                GUI.Label(roleRect, roleContent, roleStyle);

                float num4 = Screen.width / 2 - 100;
                float num5 = Screen.height / 2 + 40;
                descriptionStyle!.normal.textColor = color;
                descriptionContent.text = descText;
                float num6 = 2f;
                Rect descriptionRect = new Rect(num4, num5, 200f, 50f);
                DrawOutlinedLabel(descriptionRect, descriptionContent, descriptionOutlineStyle!, num6, includeDiagonals: true);
                GUI.Label(descriptionRect, descriptionContent, descriptionStyle);
            }
            PlayerHealth? localPlayerHealth = GetLocalPlayerHealth();
            if (!isMage || !SemiFunc.RunIsLevel() || SemiFunc.RunIsShop() || IsUnityNull(localPlayerHealth) || localPlayerHealth!.health <= 0)
            {
                return;
            }
            if (showManaUsage && SemiFunc.RunIsLevel() && !SemiFunc.RunIsShop() && isMage)
            {
                int num7 = Screen.width / 2 - 100;
                int num8 = Screen.height - 125;
                manaUsageContent.text = manaUsageText;
                float num9 = 1.5f;
                Rect manaUsageRect = new Rect(num7, num8, 200f, 50f);
                DrawOutlinedLabel(manaUsageRect, manaUsageContent, manaUsageOutlineStyle!, num9, includeDiagonals: true);
                GUI.Label(manaUsageRect, manaUsageContent, manaUsageStyle!);
            }
            if (SemiFunc.RunIsLevel() && !SemiFunc.RunIsShop() && isMage && NuageRolesPlugin.Settings.MageTopManaTop)
            {
                if ((Object)(object)ManaHelper.val! == null)
                {
                    ManaHelper.val = GameObject.Find("Energy");
                }
                int maxMana = GetMageMaxMana();
                float boxSize = 50f;
                float startX = Screen.width * 0.5f - maxMana * boxSize * 0.5f;
                for (int i = 0; i < maxMana; i++)
                {
                    Rect manaRect = new Rect(startX + i * boxSize, 50f, boxSize, boxSize);
                    GUI.Box(manaRect, GUIContent.none, manaEmptyStyle!);
                    if (aviableMana >= i + 1)
                    {
                        GUI.Box(manaRect, GUIContent.none, manaFullStyle!);
                    }
                }
            }
            if (showSpells && SemiFunc.RunIsLevel() && !SemiFunc.RunIsShop())
            {
                GUIContent bodyContent = GetSpellBodyContent();

                // center anchors
                float centerX = Screen.width * 0.5f;
                float centerY = Screen.height * 0.5f;

                // width available to wrap the body
                float areaWidth = Mathf.Clamp(Screen.width * 0.6f, 260f, 1200f);

                // dynamic max font based on screen size (keeps scaling on very large screens)
                int maxHeader = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.09f), 24, 120); // ~9% of height
                int maxBody = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.045f), 14, 72);  // ~4.5% of height
                int minHeader = 16;
                int minBody = 12;

                // limit: don't allow a single label to be taller than screen minus margin
                float maxAllowedLabelHeight = Screen.height - 60f;

                // find header size then body size. We allow header to be big; body must fit in remaining space
                // First pick header size that fits (but header can be up to maxHeader)
                int headerSize = GetFittingFontSize(spellHeaderContent, spellHeaderStyle!, areaWidth, maxHeader, minHeader, maxAllowedLabelHeight);
                headerSize = Mathf.Max(minHeader, headerSize + 4); // keep your +4 bump
                spellHeaderStyle!.fontSize = headerSize;
                spellHeaderOutlineStyle!.fontSize = headerSize;
                spellHeaderColorStyle!.fontSize = headerSize;

                // compute header rendered height
                float headerHeight = spellHeaderStyle.CalcHeight(spellHeaderContent, areaWidth);

                // Remaining vertical space for body (allow some margin)
                float remainingForBody = Mathf.Max(60f, Screen.height - headerHeight - 80f);

                // pick body size to fit inside remaining space
                int bodySize = GetFittingFontSize(bodyContent, spellBodyStyle!, areaWidth, maxBody, minBody, remainingForBody);
                bodySize = Mathf.Max(minBody, bodySize + 4); // same +4 bump
                spellBodyStyle!.fontSize = bodySize;
                spellBodyOutlineStyle!.fontSize = bodySize;
                spellBodyColorStyle!.fontSize = bodySize;

                // compute body rendered height
                float bodyHeight = spellBodyStyle.CalcHeight(bodyContent, areaWidth);

                // small gap between header and body. keep it proportional and small so spacing isn't huge
                float gap = Mathf.Clamp(Mathf.RoundToInt(headerSize * 0.25f), 4, 14);

                // total block height and rect centered on screen
                float totalHeight = headerHeight + gap + bodyHeight;
                Rect blockRect = new Rect(centerX - areaWidth * 0.5f, centerY - totalHeight * 0.5f, areaWidth, totalHeight);

                // positions for header and body inside the block
                Rect headerRect = new Rect(blockRect.x, blockRect.y, blockRect.width, headerHeight);
                Rect bodyRect = new Rect(blockRect.x, blockRect.y + headerHeight + gap, blockRect.width, bodyHeight);

                float offset = Mathf.Clamp(Screen.height * 0.0025f, 1f, 3f); // scale shadow a bit with resolution
                DrawOutlinedLabel(headerRect, spellHeaderContent, spellHeaderOutlineStyle, offset, includeDiagonals: false);
                DrawOutlinedLabel(bodyRect, bodyContent, spellBodyOutlineStyle, offset, includeDiagonals: false);
                GUI.Label(headerRect, spellHeaderContent, spellHeaderColorStyle);
                GUI.Label(bodyRect, bodyContent, spellBodyColorStyle);
            }
        }

        public void InitializeMageDisplay()
        {
            if (!isMage) return;

            // Clean up any existing UI
            if (ManaHelper.val2 != null)
            {
                GameObject.Destroy(ManaHelper.val2);
                ManaHelper.val2 = null;
                ManaHelper.manaUI = null;
            }

            // Reset last position to force update
            lastManaPosition = !NuageRolesPlugin.Settings.MageTopManaTop;

            // Update display based on config
            UpdateManaDisplay();

            // Set initial mana value
            if (!NuageRolesPlugin.Settings.MageTopManaTop && ManaHelper.manaUI != null)
            {
                ManaHelper.manaUI.SetMana(aviableMana, GetMageMaxMana());
            }
        }

        public static void ResetManaUI()
        {
            if (ManaHelper.val2 != null)
            {
                Object.Destroy(ManaHelper.val2);
                ManaHelper.val2 = null;
            }
            ManaHelper.manaUI = null;
        }

        public void UpdateManaDisplay()
        {
            if (!isMage) return;

            // Ensure UI exists
            if (ManaHelper.val2 == null)
            {
                ManaHelper.CreateUI();
            }

            // Show/hide based on config
            if (NuageRolesPlugin.Settings.MageTopManaTop)
            {
                // TOP display: Hide custom UI (OnGUI will draw)
                ManaHelper.ShowUI(false);
            }
            else
            {
                // LEFT display: Show custom UI
                ManaHelper.ShowUI(true);
                ManaHelper.UpdateManaValue();
            }
        }

        private void updateMana()
        {
            if (!isMage) return;

            // Update mana value in the appropriate display
            if (NuageRolesPlugin.Settings.MageTopManaTop)
            {
                // TOP display updates automatically in OnGUI
            }
            else
            {
                // LEFT display: Update the custom UI
                ManaHelper.UpdateManaValue();
            }
        }

        private float CurrentOverchargeMultiplier()
        {
            return isOvercharged ? GetMageOverchargeMultiplier() : 1f;
        }

        private static bool IsUnityNull(Object? value)
        {
            return value == null;
        }

        private static PlayerHealth? GetLocalPlayerHealth()
        {
            PlayerAvatar? localAvatar = PlayerAvatar.instance;
            if (IsUnityNull(localAvatar))
            {
                return null;
            }

            return localAvatar!.playerHealth;
        }

        private PlayerAvatar? GetGrabbedMageHealTarget()
        {
            PlayerAvatar? localAvatar = PlayerAvatar.instance;
            if (IsUnityNull(localAvatar))
            {
                return null;
            }

            PhysGrabber? grabber = localAvatar?.physGrabber;
            if (IsUnityNull(grabber) || !grabber!.grabbed)
            {
                return null;
            }

            StaticGrabObject? grabbedStaticGrabObject = grabber.grabbedStaticGrabObject;
            if (IsUnityNull(grabbedStaticGrabObject))
            {
                return null;
            }

            foreach (PlayerAvatar avatar in SemiFunc.PlayerGetAll())
            {
                if (IsUnityNull(avatar) || avatar == localAvatar)
                {
                    continue;
                }

                PlayerHealthGrab? healthGrab = avatar.healthGrab;
                if (IsUnityNull(healthGrab))
                {
                    continue;
                }

                StaticGrabObject? healthGrabObject = healthGrab!.staticGrabObject;
                if (IsUnityNull(healthGrabObject))
                {
                    continue;
                }

                if (healthGrabObject == grabbedStaticGrabObject)
                {
                    return avatar;
                }
            }

            return null;
        }

        private bool CanReceiveMageHeal(PlayerHealth? playerHealth)
        {
            return !IsUnityNull(playerHealth) &&
                playerHealth!.health > 0 &&
                playerHealth.health < playerHealth.maxHealth;
        }

        private bool TryCastMageHeal(PlayerHealth? playerHealth, bool healingAlly)
        {
            if (aviableMana < 1 || !CanReceiveMageHeal(playerHealth))
            {
                return false;
            }

            int missingHealth = Mathf.Max(0, playerHealth!.maxHealth - playerHealth.health);
            int healAmount = Mathf.Min(missingHealth, Mathf.CeilToInt(GetMageHealAmount() * CurrentOverchargeMultiplier()));
            if (healAmount <= 0)
            {
                return false;
            }

            if (healingAlly)
            {
                playerHealth.HealOther(healAmount, true);
                PlayerAvatar? localAvatar = PlayerAvatar.instance;
                if (!IsUnityNull(localAvatar))
                {
                    localAvatar!.HealedOther();
                }
                SpendMageMana(1, "Healed Ally (-1 Mana)");
                return true;
            }

            playerHealth.Heal(healAmount, true);
            SpendMageMana(1, "Used Heal (-1 Mana)");
            return true;
        }

        private void SpendMageMana(int amount, string usageText)
        {
            aviableMana = Mathf.Max(0, aviableMana - amount);
            showManaUsage = true;
            manaUsageTicker = 0;
            manaUsageText = usageText;
            UpdateManaDisplay();
        }

        private void RestoreMageSpeedBoost()
        {
            if (!speedActive)
            {
                return;
            }

            if (PlayerController.instance != null)
            {
                PlayerController.instance.CrouchSpeed = crouchSpeedBefore;
                PlayerController.instance.MoveSpeed = moveSpeedBefore;
                PlayerController.instance.SprintSpeed = sprintSpeedBefore;
            }

            speedActive = false;
            speedRemainingSeconds = 0f;
        }

        private void RestoreMageJumpBoost()
        {
            if (!jumpActive)
            {
                return;
            }

            if (PlayerController.instance != null)
            {
                PlayerController.instance.JumpForce = jumpOriginal;
            }

            jumpActive = false;
            jumpRemainingSeconds = 0f;
        }

        public void ClearMageTemporaryEffects()
        {
            RestoreMageSpeedBoost();
            RestoreMageJumpBoost();
            isOvercharged = false;
            overchargeRemainingSeconds = 0f;
            showSpells = false;
        }

        private void Update()
        {
            PlayerHealth? localPlayerHealth = GetLocalPlayerHealth();
            int localHealth = IsUnityNull(localPlayerHealth) ? 0 : localPlayerHealth!.health;

            // Check if mana position config has changed and update display
            if (isMage && lastManaPosition != NuageRolesPlugin.Settings.MageTopManaTop)
            {
                UpdateManaDisplay();
                lastManaPosition = NuageRolesPlugin.Settings.MageTopManaTop;
            }
            if (SemiFunc.RunIsLevel() && localHealth <= 0)
            {
                isDead = true;
            }
            if (!SemiFunc.RunIsLevel())
            {
                isMage = false;
                if (Sender.manager != null && (Object)(object)PlayerAvatar.instance != null)
                {
                    Sender.manager.setReaperStatus(PlayerController.instance.playerSteamID, isReaper: false);
                }
                ClassManager.isTank = false;
                isDead = false;
            }
            if (!NuageRolesPlugin.Settings.AfterDeathNewRole)
            {
                isDead = false;
            }
            if (isDead && localHealth > 0 && NuageRolesPlugin.Settings.AfterDeathNewRole)
            {
                if (Sender.manager != null)
                {
                    Sender.manager.assignRoleFromConfig(PlayerController.instance);
                    NuageRolesPlugin.Logger.LogInfo((object)"Assigning new role on respawn!");
                }
                isDead = false;
            }
            if (Input.GetKeyDown(NuageRolesPlugin.Settings.ToggleKey.Value) && !ChatManager.instance.chatActive)
            {
                showGUI = !showGUI;
            }
            if (localHealth > 0 && isMage && !ChatManager.instance.chatActive)
            {
                if (Input.GetKeyDown(NuageRolesPlugin.Settings.ShowSpellsKey.Value))
                {
                    showSpells = !showSpells;
                }
                if (Input.GetKeyDown(NuageRolesPlugin.Settings.HealKey.Value))
                {
                    PlayerAvatar? healTarget = GetGrabbedMageHealTarget();
                    if (IsUnityNull(healTarget) || !TryCastMageHeal(healTarget!.playerHealth, healingAlly: true))
                    {
                        TryCastMageHeal(localPlayerHealth, healingAlly: false);
                    }
                }
                if (Input.GetKeyDown(NuageRolesPlugin.Settings.SpeedKey.Value) && !speedActive)
                {
                    crouchSpeedBefore = PlayerController.instance.CrouchSpeed;
                    moveSpeedBefore = PlayerController.instance.MoveSpeed;
                    sprintSpeedBefore = PlayerController.instance.SprintSpeed;
                    if (aviableMana >= 2)
                    {
                        speedActive = true;
                        float speedMultiplier = GetMageSpeedMultiplier();
                        PlayerController.instance.CrouchSpeed = crouchSpeedBefore * speedMultiplier;
                        PlayerController.instance.MoveSpeed = moveSpeedBefore * speedMultiplier;
                        PlayerController.instance.SprintSpeed = sprintSpeedBefore * speedMultiplier;
                        speedRemainingSeconds = GetMageSpeedBoostDurationSeconds() * CurrentOverchargeMultiplier();
                        SpendMageMana(2, "Used Speed (-2 Mana)");
                    }
                }
                if (Input.GetKeyDown(NuageRolesPlugin.Settings.OverchargeKey.Value) && !isOvercharged && aviableMana >= 3)
                {
                    isOvercharged = true;
                    overchargeRemainingSeconds = GetMageOverchargeDurationSeconds();
                    SpendMageMana(3, "Used Overcharge (-3 Mana)");
                }
                if (Input.GetKeyDown(NuageRolesPlugin.Settings.JumpKey.Value) && !jumpActive)
                {
                    jumpOriginal = PlayerController.instance.JumpForce;
                    if (aviableMana >= 2)
                    {
                        jumpActive = true;
                        PlayerController.instance.JumpForce = jumpOriginal + GetMageJumpForceBonus();
                        jumpRemainingSeconds = GetMageJumpBoostDurationSeconds() * CurrentOverchargeMultiplier();
                        SpendMageMana(2, "Used Jump Boost (-2 Mana)");
                    }
                }
                if (Input.GetKeyDown(NuageRolesPlugin.Settings.StaminaKey.Value) && PlayerController.instance.EnergyCurrent < PlayerController.instance.EnergyStart && aviableMana >= 3)
                {
                    PlayerController.instance.EnergyCurrent = PlayerController.instance.EnergyStart;
                    SpendMageMana(3, "Used Stamina Refill (-3 Mana)");
                }
            }
            if (speedActive)
            {
                speedRemainingSeconds -= Time.deltaTime;
                if (speedRemainingSeconds <= 0f)
                {
                    RestoreMageSpeedBoost();
                }
            }
            if (jumpActive)
            {
                jumpRemainingSeconds -= Time.deltaTime;
                if (jumpRemainingSeconds <= 0f)
                {
                    RestoreMageJumpBoost();
                }
            }
            if (isOvercharged)
            {
                overchargeRemainingSeconds -= Time.deltaTime;
                if (overchargeRemainingSeconds <= 0f)
                {
                    isOvercharged = false;
                }
            }
            if (!isMage)
            {
                // Clean up UI when no longer a mage
                if (ManaHelper.val2 != null)
                {
                    GameObject.Destroy(ManaHelper.val2);
                    ManaHelper.val2 = null;
                    ManaHelper.manaUI = null;
                }
            }
        }

        private void setHealth(string steamID, int maxHealth, int health)
        {
            if (!SemiFunc.IsMultiplayer())
            {
                PlayerAvatar.instance.playerHealth.health = health;
                PlayerAvatar.instance.playerHealth.maxHealth = maxHealth;
                return;
            }
            PunManager.instance.photonView.RPC("setHealthRPC", (RpcTarget)0, new object[3] { steamID, maxHealth, health });
        }

        private void FixedUpdate()
        {
            int tankRegenIntervalTicks = SecondsToFixedTicks(NuageRolesPlugin.Settings.TankPassiveRegenIntervalSeconds.Value);
            if (passiveTankRegenTicker < tankRegenIntervalTicks && ClassManager.isTank && SemiFunc.RunIsLevel() && !SemiFunc.RunIsShop() && !isDead)
            {
                passiveTankRegenTicker++;
            }
            if (passiveTankRegenTicker >= tankRegenIntervalTicks && SemiFunc.RunIsLevel() && !SemiFunc.RunIsShop() && ClassManager.isTank)
            {
                passiveTankRegenTicker = 0;
                int num = (int)AccessTools.Field(typeof(PlayerHealth), "maxHealth").GetValue(PlayerAvatar.instance.playerHealth);
                int num2 = (int)AccessTools.Field(typeof(PlayerHealth), "health").GetValue(PlayerAvatar.instance.playerHealth);
                int regenAmount = Mathf.Max(0, NuageRolesPlugin.Settings.TankPassiveRegenAmount.Value);
                if (num2 < num && regenAmount > 0)
                {
                    setHealth(PlayerController.instance.playerSteamID, num, Mathf.Min(num, num2 + regenAmount));
                }
            }
            manaUsageTicker++;
            if (manaUsageTicker >= 420)
            {
                showManaUsage = false;
            }
            int maxMana = GetMageMaxMana();
            if (isMage && aviableMana > maxMana)
            {
                aviableMana = maxMana;
                UpdateManaDisplay();
            }
            if (aviableMana < maxMana)
            {
                manaTicks++;
            }
            if (manaTicks >= 1300 - manaRegenRate * 120 && isMage && aviableMana < maxMana)
            {
                aviableMana++;
                manaTicks = 0;
                UpdateManaDisplay();
            }
        }
    }
}
