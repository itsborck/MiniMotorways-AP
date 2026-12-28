using System;
using System.Reflection;
using System.Collections.Generic;
using HarmonyLib;
using MelonLoader;
using Process = System.Diagnostics.Process;

namespace APMenu
{
    internal static class CityLocks
    {
        // Read the button's current map at click time, including recycled cards.
        static FieldInfo buttonMap;

        static bool BeforeSelect(object __0)
        {
            lock (gate)
            {
                if (owner == null)
                    return true;
                // A null selection can be used to clear focus.
                if (__0 == null)
                    return true;
                try
                {
                    return Check(buttonMap.GetValue(__0), "SelectMap");
                }
                catch (Exception e)
                {
                    MelonLogger.Error("[AP GUARD] Button read failed: " + e.Message);
                    return false;
                }
            }
        }

        static bool BeforeTransition(object __0)
        {
            lock (gate)
            {
                if (owner == null)
                    return true;
                return Check(__0, "BeginTransitionIntoGame");
            }
        }

        static bool Check(object map, string source)
        {
            if (map == null)
            {
                MelonLogger.Warning("[AP GUARD] BLOCK missing map via " + source);
                return false;
            }
            try
            {
                string key = city.GetValue(map, null).ToString();
                bool ok = key != "None" && allowed != null && allowed.Contains(key);
                MelonLogger.Msg("[AP GUARD] " + (ok ? "ALLOW " : "BLOCK ") + key + " via " + source);
                return ok;
            }
            catch (Exception e)
            {
                MelonLogger.Error("[AP GUARD] BLOCK " + source + ": " + e.Message);
                return false;
            }
        }

        static PropertyInfo city;
        static readonly object gate = new();
        static Process owner;
        static HashSet<string> allowed;
        internal static bool Installed;
        internal static volatile string summary = "";
        internal static volatile string Progress;

        private static bool BeforeHackSetUnlocked(object __instance)
        {
            lock (gate)
            {
                // Preserve vanilla behavior outside of Archipelago.
                if (owner == null)
                    return true;
                
                try
                {
                    object map = buttonMap.GetValue(__instance);

                    if (map == null)
                        return true;
                    
                    string name = city.GetValue(map, null).ToString();

                    if (name == "None")
                        return true;

                    bool unlocked = allowed != null && allowed.Contains(name);

                    if (!unlocked)
                    {
                        MelonLogger.Msg($"[AP CITY] Prevented forced unlock: {name}");
                        return false;
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    MelonLogger.Error($"[AP CITY] Forced unlock check failed: " + ex.Message);
                    return true;
                }
            }
        }
        internal static void Install(HarmonyLib.Harmony harmony, Assembly app)
        {
            try
            {
                var map = app.GetType("Motorways.MapDefinition", true);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                city = map.GetProperty("CityNameEnum", flags);
                MethodInfo target = null;
                foreach (var m in map.GetMethods(flags))
                {
                    var p = m.GetParameters();
                    if (m.Name == "IsLocked" && m.ReturnType == typeof(bool) && p.Length == 1 &&
                        p[0].ParameterType.Name == "IScope")
                    {
                        if (target != null)
                            throw new AmbiguousMatchException();
                        target = m;
                    }
                }
                if (city == null || target == null)
                    throw new MissingMemberException("MapDefinition lock members missing");
                harmony.Patch(target, postfix: new HarmonyMethod(typeof(CityLocks), nameof(After)));
                var screen = app.GetType("Motorways.Views.MapSelectScreen", true);
                var button = app.GetType("Motorways.UI.MapButton", true);
                buttonMap = AccessTools.Field(button, "_mapDefinition");
                var select = screen.GetMethod("SelectMap", flags, null, [button], null);
                var transition = screen.GetMethod("BeginTransitionIntoGame", flags, null, [map], null);
                if (buttonMap == null || buttonMap.FieldType != map || select == null ||
                    transition == null || select.ReturnType != typeof(void) ||
                    transition.ReturnType != typeof(void))
                    throw new MissingMemberException("MapSelectScreen or MapButton signature changed");
                harmony.Patch(transition, prefix: new HarmonyMethod(typeof(CityLocks), nameof(BeforeTransition)));
                harmony.Patch(select, prefix: new HarmonyMethod(typeof(CityLocks), nameof(BeforeSelect)));
                Installed = true;
                MelonLogger.Msg("[AP CITY] MapDefinition.IsLocked patched");

                // Prevent the game from visually unlocking AP-locked cities.
                var hackUnlock = button.GetMethod("HackSetUnlocked", flags, null, Type.EmptyTypes, null);
                if (hackUnlock != null)
                {
                    harmony.Patch(hackUnlock, prefix: new HarmonyMethod(typeof(CityLocks), nameof(BeforeHackSetUnlocked)));
                    MelonLogger.Msg("[AP CITY] HackSetUnlocked patched");
                }
                else
                {
                    MelonLogger.Warning("[AP CITY] HackSetUnlocked method not found");
                }
            }
            catch (Exception e)
            {
                MelonLogger.Error("[AP CITY] " + e);
            }
        }

        internal static void Begin(Process p)
        {
            lock (gate)
            {
                ItemNotifications.Clear();
                Progress = null;
                owner = p;
                summary = "Syncing cities...";
                allowed = [];
            }
        }

        internal static void End(Process p)
        {
            lock (gate)
            {
                if (owner == p)
                {
                    ItemNotifications.Clear();
                    Progress = null;
                    owner = null;
                    summary = "";
                    allowed = null;
                }
            }
        }

        internal static void Receive(Process p, string line)
        {
            lock (gate)
            {
                if (owner != p || line == null)
                    return;
                if (line.StartsWith("NOTIFY ", StringComparison.Ordinal))
                {
                    string notification = line.Substring(7);
                    ItemNotifications.Enqueue(notification);
                    return;
                }
                if (line.StartsWith("PROGRESS ", StringComparison.Ordinal))
                {
                    Progress = line.Substring(9);
                    return;
                }
                if (line.StartsWith("Retrying:", StringComparison.Ordinal))
                {
                    ItemNotifications.Clear();
                    Progress = null;
                    summary = "";
                    Bridge.message = line;
                    return;
                }
                if (line.StartsWith("CITIES ", StringComparison.Ordinal))
                {
                    var cities = line.Substring(7).Split(',');
                    allowed = [with(cities)];
                    summary = $"Start: {cities[0]}  |  {allowed.Count} open";
                    Bridge.message = "Connected";
                }
                else
                    Bridge.message = line;
            }
        }

        static void After(object __instance, ref bool __result)
        {
            lock (gate)
            {
                if (owner == null)
                    return;
                try
                {
                    string name = city.GetValue(__instance, null).ToString();
                    if (name == "None")
                        return;
                    __result = !allowed.Contains(name);
                }
                catch (Exception)
                {
                    __result = true;
                }
            }
        }
    }
}