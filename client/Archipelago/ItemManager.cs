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

        private static FieldInfo totalUpgradesField;
        private static FieldInfo availableUpgradesField;

        private static MethodInfo notifyUpgradesChanged;

        private static readonly Random trapRandom = new Random();

        private static readonly string[] budgetCutItems =
        {
            "Motorway",
            "Bridge",
            "Roundabout",
            "TrafficLight",
            "Tunnel"
        };

        private static MethodInfo applyPackage;
        private static MethodInfo getAvailable;
        private static MethodInfo getTotal;
        private static MethodInfo getUsed;

        private static Type upgradeType;
        private static Type packageType;

        private static bool initialized = false;

        public static void Initialize()
        {
            Type scoreType = GameAssembly.GetTypeByName("Motorways.Models.ScoreModel");
            Type databaseType = GameAssembly.GetTypeByName("Motorways.UpgradeDatabase");
            Type modelType = GameAssembly.GetTypeByName("Motorways.Models.UpgradeDatabaseModel");
            upgradeType = GameAssembly.GetTypeByName("Motorways.UpgradeType");
            packageType = GameAssembly.GetTypeByName("Motorways.UpgradePackageDefinition");

            if (scoreType == null || databaseType == null || modelType == null || upgradeType == null ||
                packageType == null)
            {
                MelonLogger.Error("[AP] Inventory classes not found.");
                return;
            }
            upgradesField = AccessTools.Field(scoreType, "_upgrades");
            packageTypeField = AccessTools.Field(packageType, "type");
            packageAmountField = AccessTools.Field(packageType, "amount");
            packageConcreteField = AccessTools.Field(packageType, "additionalConcrete");
            applyPackage = AccessTools.Method(modelType, "ApplyUpgradePackage", [packageType, typeof(bool)]);

            getAvailable = AccessTools.Method(databaseType, "GetAvailableUpgradeCount", [upgradeType]);
            getTotal = AccessTools.Method(databaseType, "GetTotalUpgradeCount", [upgradeType]);
            getUsed = AccessTools.Method(databaseType, "GetUsedUpgradeCount", [upgradeType]);
            totalUpgradesField = AccessTools.Field(
                databaseType,
                "_totalUpgrades"
            );

            availableUpgradesField = AccessTools.Field(
                databaseType,
                "_availableUpgrades"
            );

            notifyUpgradesChanged = AccessTools.Method(
                databaseType,
                "NotifyUpgradesChanged",
                Type.EmptyTypes
            );

            if (totalUpgradesField == null ||
                availableUpgradesField == null ||
                notifyUpgradesChanged == null)
            {
                MelonLogger.Warning(
                    "[AP TRAP] Inventory removal unavailable."
                );
            }
            initialized = upgradesField != null && packageTypeField != null && packageAmountField != null && packageConcreteField != null && applyPackage != null && getAvailable != null && getTotal != null && getUsed != null;

            if (initialized)
            {
                APLog.Debug("[AP] Upgrade package system initialized!");
            }
            else
            {
                MelonLogger.Error("[AP] Failed to initialize upgrade system.");
            }
        }

        public static bool GiveItem(string itemName, int quantity)
        {
            if (!initialized || !GameplayPatch.IsPlaying || GameplayPatch.ActiveScoreModel == null || GameState.CurrentMode != "Normal" || quantity <= 0)
            {
                return false;
            }

            try
            {
                object database = upgradesField.GetValue(GameplayPatch.ActiveScoreModel);

                if (database == null)
                {
                    MelonLogger.Warning("[AP] Upgrade database unavailable.");
                    return false;
                }
                object item = Enum.Parse(upgradeType, itemName);

                object[] arguments = [item];
                int availableBefore = (int)getAvailable.Invoke(database, arguments);
                int totalBefore = (int)getTotal.Invoke(database, arguments);
                int usedBefore = (int)getUsed.Invoke(database, arguments);

                // Create an upgrade package
                object package = Activator.CreateInstance(packageType);

                packageTypeField.SetValue(package, item);
                packageAmountField.SetValue(package, quantity);
                packageConcreteField.SetValue(package, 0);

                // Apply as a free upgrade
                applyPackage.Invoke(database, [package, true]);
                int availableAfter = (int)getAvailable.Invoke(database, arguments);
                int totalAfter = (int)getTotal.Invoke(database, arguments);
                int usedAfter = (int)getUsed.Invoke(database, arguments);
                APLog.Debug("[AP ITEM] ========================");
                APLog.Debug($"[AP ITEM] {itemName} x{quantity}");
                APLog.Debug($"[AP ITEM] Available: " + $"{availableBefore} -> {availableAfter}");
                APLog.Debug($"[AP ITEM] Total: " + $"{totalBefore} -> {totalAfter}");
                APLog.Debug($"[AP ITEM] Used: " + $"{usedBefore} -> {usedAfter}");

                bool success = availableAfter - availableBefore == quantity && totalAfter - totalBefore == quantity;

                if (success)
                {
                    APLog.Debug("[AP ITEM] Inventory increase verified!");
                }
                else
                {
                    MelonLogger.Warning("[AP ITEM] Unexpected inventory change | " + $"{itemName} x{quantity} | " + $"Available: {availableBefore} -> {availableAfter} | " + $"Total: {totalBefore} -> {totalAfter} | " + $"Used: {usedBefore} -> {usedAfter}");
                }
                return success;
            }
            catch (Exception ex)
            {
                MelonLogger.Error("[AP] Item error: " + ex.ToString());
                return false;
            }
        }

        public static bool ApplyTrap(string trapName)
        {
            if (!initialized ||
                !GameplayPatch.IsPlaying ||
                GameplayPatch.ActiveScoreModel == null ||
                GameState.GetAPMode() != "normal")
            {
                return false;
            }

            if (totalUpgradesField == null ||
                availableUpgradesField == null ||
                notifyUpgradesChanged == null)
            {
                return false;
            }

            try
            {
                object database = upgradesField.GetValue(
                    GameplayPatch.ActiveScoreModel
                );

                if (database == null)
                    return false;

                switch (trapName)
                {
                    case "RoadShortage":
                        return RemoveInventory(database, "Concrete", 5);

                    case "BudgetCuts":
                        return ApplyBudgetCuts(database);

                    default:
                        MelonLogger.Warning(
                            $"[AP TRAP] Unknown trap: {trapName}"
                        );
                        return false;
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP TRAP] Failed to apply trap: " + ex
                );

                return false;
            }
        }

        private static bool ApplyBudgetCuts(object database)
        {
            var eligible =
                new System.Collections.Generic.List<string>();

            foreach (string name in budgetCutItems)
            {
                object item = Enum.Parse(upgradeType, name);

                int available = (int)getAvailable.Invoke(
                    database,
                    new object[] { item }
                );

                if (available > 0)
                    eligible.Add(name);
            }

            // Consume the trap even if nothing can be removed.
            if (eligible.Count == 0)
            {
                MelonLogger.Msg(
                    "[AP TRAP] Budget Cuts | No unused upgrades."
                );

                return true;
            }

            string selected = eligible[
                trapRandom.Next(eligible.Count)
            ];

            return RemoveInventory(database, selected, 1);
        }

        private static bool RemoveInventory(
            object database,
            string itemName,
            int quantity)
        {
            object item = Enum.Parse(upgradeType, itemName);

            int index = Convert.ToInt32(item);

            int[] available =
                availableUpgradesField.GetValue(database) as int[];

            int[] total =
                totalUpgradesField.GetValue(database) as int[];

            if (available == null ||
                total == null ||
                index < 0 ||
                index >= available.Length ||
                index >= total.Length)
            {
                MelonLogger.Warning(
                    "[AP TRAP] Invalid inventory structure."
                );

                return false;
            }

            object[] args = { item };

            int availableBefore =
                (int)getAvailable.Invoke(database, args);

            int totalBefore =
                (int)getTotal.Invoke(database, args);

            int usedBefore =
                (int)getUsed.Invoke(database, args);

            // Verify the reflected fields match the game.
            if (available[index] != availableBefore ||
                total[index] != totalBefore ||
                availableBefore < 0 ||
                totalBefore < availableBefore)
            {
                MelonLogger.Warning(
                    "[AP TRAP] Inventory mismatch. Removal cancelled."
                );

                return false;
            }

            int amount = Math.Min(quantity, availableBefore);

            if (amount <= 0)
            {
                MelonLogger.Msg(
                    $"[AP TRAP] No available {itemName} to remove."
                );

                return true;
            }

            try
            {
                available[index] -= amount;
                total[index] -= amount;

                int availableAfter =
                    (int)getAvailable.Invoke(database, args);

                int totalAfter =
                    (int)getTotal.Invoke(database, args);

                int usedAfter =
                    (int)getUsed.Invoke(database, args);

                if (availableAfter != availableBefore - amount ||
                    totalAfter != totalBefore - amount ||
                    usedAfter != usedBefore)
                {
                    throw new InvalidOperationException(
                        "Inventory verification failed."
                    );
                }

                notifyUpgradesChanged.Invoke(database, null);

                MelonLogger.Msg(
                    $"[AP TRAP] Removed {itemName} x{amount} | " +
                    $"Available: {availableBefore} -> {availableAfter}"
                );

                return true;
            }
            catch (Exception ex)
            {
                // Restore the original inventory counts.
                available[index] = availableBefore;
                total[index] = totalBefore;

                try
                {
                    notifyUpgradesChanged.Invoke(database, null);
                }
                catch (Exception refreshError)
                {
                    MelonLogger.Error(
                        "[AP TRAP] Refresh failed: " + refreshError
                    );
                }

                MelonLogger.Error(
                    "[AP TRAP] Removal rolled back: " + ex
                );

                return false;
            }
        }
    }
}