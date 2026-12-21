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
        // v0.2.2. Read the button's current map at click time, including recycled cards.
        static FieldInfo buttonMap;
        static bool BeforeSelect(object __0)
        {
            lock (gate)
            {
                if (owner == null) return true;
                // A null selection can be used to clear focus.
                if (__0 == null) return true;
                try { return Check(buttonMap.GetValue(__0), "SelectMap"); }
                catch (Exception e) { MelonLogger.Error("[AP GUARD] Button read failed: " + e.Message); return false; }
            }
        }
        static bool BeforeTransition(object __0)
        {
            lock (gate)
            {
                if (owner == null) return true;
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
        static void TraceStart(object __instance, object __0)
        {
            lock (gate)
            {
                if (owner == null || Convert.ToString(__0) == "Background") return;
                try
                {
                    var f = AccessTools.Field(__instance.GetType(), "cityName");
                    if (f == null) return;
                    string key = Convert.ToString(f.GetValue(__instance));
                    MelonLogger.Msg("[AP START] " + key + " mode=" + __0 + " allowed=" + allowed.Contains(key));
                }
                catch (Exception e) { MelonLogger.Warning("[AP START] " + e.Message); }
            }
        }
        static PropertyInfo city;
        static readonly object gate = new object();
        static Process owner;
        static HashSet<string> allowed;
        static HashSet<string> logged = new HashSet<string>();
        internal static bool Installed;
        internal static volatile string summary = "";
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
                    if (m.Name == "IsLocked" && m.ReturnType == typeof(bool) && p.Length == 1 && p[0].ParameterType.Name == "IScope")
                    {
                        if (target != null) throw new AmbiguousMatchException();
                        target = m;
                    }
                }
                if (city == null || target == null) throw new MissingMemberException("MapDefinition lock members missing");
                harmony.Patch(target, postfix: new HarmonyMethod(typeof(CityLocks), nameof(After)));
                var screen = app.GetType("Motorways.Views.MapSelectScreen", true);
                var button = app.GetType("Motorways.UI.MapButton", true);
                buttonMap = AccessTools.Field(button, "_mapDefinition");
                var select = screen.GetMethod("SelectMap", flags, null, new Type[] { button }, null);
                var transition = screen.GetMethod("BeginTransitionIntoGame", flags, null, new Type[] { map }, null);
                if (buttonMap == null || buttonMap.FieldType != map || select == null || transition == null ||
                   select.ReturnType != typeof(void) || transition.ReturnType != typeof(void))
                    throw new MissingMemberException("MapSelectScreen or MapButton signature changed");
                harmony.Patch(transition, prefix: new HarmonyMethod(typeof(CityLocks), nameof(BeforeTransition)));
                harmony.Patch(select, prefix: new HarmonyMethod(typeof(CityLocks), nameof(BeforeSelect)));
                Installed = true;
                MelonLogger.Msg("[AP GUARD] 0.2.2 Selection hooks: 2");
                var model = app.GetType("Motorways.Models.CityModel");
                if (model != null) foreach (var m in model.GetMethods(flags))
                    if (m.Name == "StartGameInMode" && m.GetParameters().Length == 2)
                        harmony.Patch(m, prefix: new HarmonyMethod(typeof(CityLocks), nameof(TraceStart)));
                MelonLogger.Msg("[AP CITY] MapDefinition.IsLocked patched");
            }
            catch (Exception e) { MelonLogger.Error("[AP CITY] " + e); }
        }
        internal static void Begin(Process p)
        {
            lock (gate) { owner = p; summary = "Syncing cities..."; allowed = new HashSet<string>(); logged.Clear(); }
        }
        internal static void End(Process p)
        {
            lock (gate) { if (owner == p) { owner = null; summary = ""; allowed = null; logged.Clear(); } }
        }
        internal static void Receive(Process p, string line)
        {
            lock (gate)
            {
                if (owner != p || line == null) return;
                if (line.StartsWith("CITIES ", StringComparison.Ordinal))
                {
                    var next = new HashSet<string>(line.Substring(7).Split(','));
                    if (!next.SetEquals(allowed)) logged.Clear();
                    allowed = next;
                    summary = "Start: " + line.Substring(7).Split(',')[0] + "  |  " + next.Count + "/28 open";
                    Bridge.message = "Connected";
                }
                else Bridge.message = line;
            }
        }
        static void After(object __instance, ref bool __result)
        {
            VanillaUnlockInspector.Inspect(__instance);
            lock (gate)
            {
                if (owner == null) return;
                try
                {
                    string name = city.GetValue(__instance, null).ToString();
                    if (name == "None") return;
                    __result = !allowed.Contains(name);
                    if (logged.Add(name)) MelonLogger.Msg("[AP CITY] " + name + " locked=" + __result);
                }
                catch (Exception) { __result = true; }
            }
        }
    }
}
