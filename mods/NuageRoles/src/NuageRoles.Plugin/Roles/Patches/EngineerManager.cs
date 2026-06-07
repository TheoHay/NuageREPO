using NuageRoles;
using Photon.Pun;
using UnityEngine;

namespace NuageRoles.Roles.Patches
{
    public class EngineerManager : MonoBehaviourPun
    {
        private PlayerAvatar? playerAvatar;
        private float sacrificedEnergy = 0f;
        private float regenTimer = 0f;

        private void Awake()
        {
            playerAvatar = GetComponent<PlayerAvatar>();
        }

        private void Update()
        {
            if (!ClassManager.isEngineer) return;

            if (playerAvatar == null || PlayerAvatar.instance == null || playerAvatar != PlayerAvatar.instance)
                return;

            if (!SemiFunc.RunIsLevel() || SemiFunc.RunIsShop())
                return;

            float staminaCost = Mathf.Max(0f, NuageRolesPlugin.Settings.EngineerChargeStaminaCost.Value);
            float staminaRestoreAmount = Mathf.Max(0f, NuageRolesPlugin.Settings.EngineerStaminaRestoreAmount.Value);
            float staminaRestoreInterval = Mathf.Max(1f, NuageRolesPlugin.Settings.EngineerStaminaRestoreIntervalSeconds.Value);

            if (PlayerAvatar.instance.playerHealth.health <= 0)
            {
                if (sacrificedEnergy > 0f)
                {
                    PlayerController.instance.EnergyStart += sacrificedEnergy;
                    sacrificedEnergy = 0f;
                    regenTimer = 0f;
                }

                return;
            }

            if (sacrificedEnergy > 0f)
            {
                regenTimer += Time.deltaTime;
                while (regenTimer >= staminaRestoreInterval && sacrificedEnergy > 0f)
                {
                    regenTimer -= staminaRestoreInterval;
                    float restoredEnergy = Mathf.Min(staminaRestoreAmount, sacrificedEnergy);
                    PlayerController.instance.EnergyStart += restoredEnergy;
                    PlayerController.instance.EnergyCurrent += restoredEnergy;

                    sacrificedEnergy -= restoredEnergy;
                }

                if (sacrificedEnergy <= 0f)
                {
                    regenTimer = 0f;
                }
            }
            else
            {
                regenTimer = 0f;
            }

            if (Input.GetKeyDown(NuageRolesPlugin.Settings.ChargeItemKey.Value))
            {
                if (PlayerController.instance.EnergyStart < staminaCost) return;

                if (PhysGrabber.instance != null && PhysGrabber.instance.grabbed && PhysGrabber.instance.grabbedPhysGrabObject != null)
                {
                    ItemBattery battery = PhysGrabber.instance.grabbedPhysGrabObject.GetComponentInChildren<ItemBattery>();

                    if (battery != null && battery.batteryLife < 100f)
                    {
                        PlayerController.instance.EnergyStart -= staminaCost;
                        sacrificedEnergy += staminaCost;
                        PlayerController.instance.EnergyCurrent = Mathf.Max(0f, PlayerController.instance.EnergyCurrent - staminaCost);

                        int totalBars = Mathf.Max(1, battery.batteryBars);
                        float oneBarCharge = 100f / totalBars;

                        battery.batteryLife = Mathf.Min(battery.batteryLife + oneBarCharge, 100f);
                    }
                }
            }
        }
    }
}
