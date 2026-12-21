using System;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using MiniMotorwaysAP.Patches;

namespace MiniMotorwaysAP.Archipelago
{
    public static class ItemManager
    {
        private static FieldInfo upgradesField;

        private static FieldInfo packageTypeField;
        private static FieldInfo packageAmountField;
        private static FieldInfo packageConcreteField;

        private static MethodInfo applyPackage;
        private static MethodInfo getAvailable;
        private static MethodInfo getTotal;
        private static MethodInfo getUsed;

        private static Type upgradeType;
        private static Type packageType;

        private static bool initialized = false;

        public static void Initialize()
        {
            Type scoreType = GameAssembly.GetTypeByName(
                "Motorways.Models.ScoreModel"
            );

            Type databaseType = GameAssembly.GetTypeByName(
                "Motorways.UpgradeDatabase"
            );

            Type modelType = GameAssembly.GetTypeByName(
                "Motorways.Models.UpgradeDatabaseModel"
            );

            upgradeType = GameAssembly.GetTypeByName(
                "Motorways.UpgradeType"
            );

            packageType = GameAssembly.GetTypeByName(
                "Motorways.UpgradePackageDefinition"
            );

            if (scoreType == null ||
                databaseType == null ||
                modelType == null ||
                upgradeType == null ||
                packageType == null)
            {
                MelonLogger.Error(
                    "[AP] Inventory classes not found."
                );

                return;
            }

            upgradesField = AccessTools.Field(
                scoreType,
                "_upgrades"
            );

            packageTypeField = AccessTools.Field(
                packageType,
                "type"
            );

            packageAmountField = AccessTools.Field(
                packageType,
                "amount"
            );

            packageConcreteField = AccessTools.Field(
                packageType,
                "additionalConcrete"
            );

            applyPackage = AccessTools.Method(
                modelType,
                "ApplyUpgradePackage",
                new Type[] { packageType, typeof(bool) }
            );

            getAvailable = AccessTools.Method(
                databaseType,
                "GetAvailableUpgradeCount",
                new Type[] { upgradeType }
            );

            getTotal = AccessTools.Method(
                databaseType,
                "GetTotalUpgradeCount",
                new Type[] { upgradeType }
            );

            getUsed = AccessTools.Method(
                databaseType,
                "GetUsedUpgradeCount",
                new Type[] { upgradeType }
            );

            initialized =
                upgradesField != null &&
                packageTypeField != null &&
                packageAmountField != null &&
                packageConcreteField != null &&
                applyPackage != null &&
                getAvailable != null &&
                getTotal != null &&
                getUsed != null;

            if (initialized)
            {
                MelonLogger.Msg(
                    "[AP] Upgrade package system initialized!"
                );
            }
            else
            {
                MelonLogger.Error(
                    "[AP] Failed to initialize upgrade system."
                );
            }
        }

        public static bool GiveItem(
            string itemName,
            int quantity)
        {
            if (!initialized ||
                !GameplayPatch.IsPlaying ||
                GameplayPatch.ActiveScoreModel == null ||
                GameState.CurrentMode != "Normal" ||
                quantity <= 0)
            {
                return false;
            }

            try
            {
                object database = upgradesField.GetValue(
                    GameplayPatch.ActiveScoreModel
                );

                if (database == null)
                {
                    MelonLogger.Warning(
                        "[AP] Upgrade database unavailable."
                    );

                    return false;
                }

                object item = Enum.Parse(
                    upgradeType,
                    itemName
                );

                object[] arguments = new object[] { item };

                int availableBefore = (int)getAvailable.Invoke(
                    database,
                    arguments
                );

                int totalBefore = (int)getTotal.Invoke(
                    database,
                    arguments
                );

                int usedBefore = (int)getUsed.Invoke(
                    database,
                    arguments
                );

                // Create an upgrade package
                object package = Activator.CreateInstance(
                    packageType
                );

                packageTypeField.SetValue(
                    package,
                    item
                );

                packageAmountField.SetValue(
                    package,
                    quantity
                );

                packageConcreteField.SetValue(
                    package,
                    0
                );

                // Apply as a free upgrade
                applyPackage.Invoke(
                    database,
                    new object[] { package, true }
                );

                int availableAfter = (int)getAvailable.Invoke(
                    database,
                    arguments
                );

                int totalAfter = (int)getTotal.Invoke(
                    database,
                    arguments
                );

                int usedAfter = (int)getUsed.Invoke(
                    database,
                    arguments
                );

                MelonLogger.Msg(
                    "[AP ITEM] ========================"
                );

                MelonLogger.Msg(
                    $"[AP ITEM] {itemName} x{quantity}"
                );

                MelonLogger.Msg(
                    $"[AP ITEM] Available: " +
                    $"{availableBefore} -> {availableAfter}"
                );

                MelonLogger.Msg(
                    $"[AP ITEM] Total: " +
                    $"{totalBefore} -> {totalAfter}"
                );

                MelonLogger.Msg(
                    $"[AP ITEM] Used: " +
                    $"{usedBefore} -> {usedAfter}"
                );

                bool success =
                    availableAfter - availableBefore == quantity &&
                    totalAfter - totalBefore == quantity;

                if (success)
                {
                    MelonLogger.Msg(
                        "[AP ITEM] Inventory increase verified!"
                    );
                }
                else
                {
                    MelonLogger.Warning(
                        "[AP ITEM] Unexpected inventory change."
                    );
                }

                return success;
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP] Item error: " + ex.ToString()
                );

                return false;
            }
        }
    }
}