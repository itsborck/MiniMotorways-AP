using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[assembly: MelonInfo(typeof(APMenu.Entry), "Archipelago Menu", "0.1.2", "itsborck")]
[assembly: MelonGame("Dinosaur Polo Club", "Mini Motorways")]

namespace APMenu
{
    public class Entry : MelonMod
    {
        internal static string Dir = Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), "UserData/APMenu");
        private static object current;
        private static GameObject root;
        private static string exact;
        private static bool failed;

        public override void OnInitializeMelon()
        {
            string config = Path.Combine(Dir, "screen.txt");
            if (File.Exists(config))
                exact = File.ReadAllText(config).Trim();


            var seen = new HashSet<MethodInfo>();

            var enterPatch = new HarmonyMethod(((Action<object>)Enter).Method);
            var leavePatch = new HarmonyMethod(((Action<object>)Leave).Method);

            int installed = 0;

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name != "App")
                    continue;


                CityLocks.Install(HarmonyInstance, assembly);
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException e)
                {
                    types = e.Types;
                }
                foreach (var t in types)
                {
                    if (t == null || !t.IsClass || t.ContainsGenericParameters || t.Name.IndexOf("Screen", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }


                    foreach (string name in new[] { "OnTransitionedIn", "OnTransitionedOut" })
                    {
                        try
                        {
                            var method = t.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                            if (method == null || method.IsAbstract || method.ContainsGenericParameters || !seen.Add(method))
                            {
                                continue;
                            }


                            HarmonyMethod patch = name == "OnTransitionedIn" ? enterPatch : leavePatch;
                            HarmonyInstance.Patch(method, prefix: patch);
                            installed++;
                        }
                        catch (Exception ex)
                        {
                            MelonLogger.Warning("[AP MENU] Failed to patch " + $"{t.Name}.{name}: {ex.Message}");
                        }
                    }
                }
            }
            APLog.Debug($"[AP MENU] Transition hooks installed: {installed}");
            if (installed == 0)
            {
                MelonLogger.Error("[AP MENU] No transition hooks installed!");
            }
        }

        public static void Enter(object __instance)
        {
            if (__instance == null)
                return;
            if (ReferenceEquals(current, __instance))
                return;

            Type type = __instance.GetType();

            APLog.Debug($"[AP MENU] Screen: {type.FullName}");

            current = __instance;
            string name = type.Name.ToLowerInvariant();

            bool isMenu = string.IsNullOrEmpty(exact) ? name.Contains("mainmenu") || name == "mainscreen" || name == "motorwaysmainscreen" || name == "menuscreen" || name == "titlescreen" || name == "homescreen" || name == "startscreen" || name == "motorwaystitlescreen" || name == "motorwaysmenuscreen" : type.FullName == exact;

            if (!isMenu || failed)
            {
                Hide();
                return;
            }
            try
            {
                if (root == null)
                {
                    root = Menu.Build();
                    ItemNotifications.Initialize();
                    MelonLogger.Msg("[AP MENU] Interface initialized.");
                }
                root.SetActive(true);
            }
            catch (Exception ex)
            {
                failed = true;
                MelonLogger.Error("[AP MENU] Interface error: " + ex);
            }
        }

        public static void Leave(object __instance)
        {
            if (ReferenceEquals(current, __instance))
            {
                current = null;
                Hide();
            }
        }

        static void Hide()
        {
            root?.SetActive(false);

        }

        public override void OnDeinitializeMelon()
        {
            Bridge.Stop();
        }
    }

    public partial class Menu : MonoBehaviour
    {
        Font font;
        GameObject panel, launcher;
        Text status, action;
        InputField[] inputs = new InputField[4];
        static Color ink = new(.09f, .2f, .24f), paper = new(.98f, .97f, .92f), green = new(.48f, .9f, .72f);

        static RectTransform Box(Transform parent, string id, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(id, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        static Image Fill(RectTransform r, Color color)
        {
            var img = r.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        Text Label(Transform parent, string text, int size, float x, float y, float width, float height, Color color)
        {
            var t = Box(parent, "Label", x, y, width, height).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.supportRichText = false;
            t.alignment = TextAnchor.MiddleLeft;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        Text ButtonAt(Transform parent, string text, float x, float y, float width, Color bg, Color fg, UnityEngine.Events.UnityAction fn)
        {
            var r = Box(parent, text, x, y, width, 48);
            var img = Fill(r, bg);
            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(fn);
            var t = Label(r, text, 21, 0, 0, width - 10, 46, fg);
            t.alignment = TextAnchor.MiddleCenter;
            return t;
        }

        public static GameObject Build()
        {
            var go = new GameObject("Archipelago menu", typeof(RectTransform), typeof(Canvas));
            try
            {
                DontDestroyOnLoad(go);
                var canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32000;
                var scale = go.AddComponent<CanvasScaler>();
                scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scale.referenceResolution = new Vector2(1280, 720);
                scale.matchWidthOrHeight = .5f;
                go.AddComponent<GraphicRaycaster>();
                go.AddComponent<Menu>().Setup();
                return go;
            }
            catch
            {
                Destroy(go);
                throw;
            }
        }

        void Setup()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? throw new Exception("LegacyRuntime.ttf unavailable");
            if (EventSystem.current == null)
            {
                var events = new GameObject("AP input");
                events.transform.SetParent(transform, false);
                events.AddComponent<EventSystem>();
                events.AddComponent<StandaloneInputModule>();
            }
            var launch = Box(transform, "AP launcher", 122, -52, 196, 48);
            launch.anchorMin = launch.anchorMax = new Vector2(0, 1);
            launcher = launch.gameObject;
            ButtonAt(launch, "Archipelago", 0, 0, 196, ink, Color.white, () => Show(true));
            var curtain = Box(transform, "AP dialog", 0, 0, 0, 0);
            curtain.anchorMin = Vector2.zero;
            curtain.anchorMax = Vector2.one;
            Fill(curtain, new Color(0, .07f, .12f, .54f));
            panel = curtain.gameObject;
            var card = Box(curtain, "Connection", 0, 0, 500, 540);
            Fill(card, paper);
            Label(card, "Archipelago", 32, 0, 220, 420, 50, ink);
            var form = Box(card, "Login", 0, 0, 460, 400);
            login = form.gameObject;
            BuildProgress(card);
            var names =
                new[] { "Server IP or hostname", "Room port", "Slot name", "Password (optional)" };
            for (int i = 0; i < 4; i++)
            {
                float y = 138 - i * 78;
                Label(form, names[i], 17, 0, y + 32, 420, 24, ink);
                var r = Box(form, names[i], 0, y, 420, 42);
                var img = Fill(r, Color.white);
                var txt = Label(r, "", 20, 0, 0, 396, 38, ink);
                var f = r.gameObject.AddComponent<InputField>();
                f.targetGraphic = img;
                f.textComponent = txt;
                f.characterLimit = 128;
                if (i == 1)
                {
                    f.contentType = InputField.ContentType.IntegerNumber;
                }


                if (i == 3)
                {
                    f.contentType = InputField.ContentType.Password;
                }
                else
                {
                    f.text = PlayerPrefs.GetString("MiniMotorwaysAP." + i, i == 0 ? "archipelago.gg" : "");
                }
                inputs[i] = f;
            }
            status = Label(form, "Ready", 16, 0, -150, 420, 56, ink);
            action = ButtonAt(card, "Connect", -166, -216, 154, green, ink, Connect);
            action.fontSize = 18;
            BuildDebugMenu(card);
            ButtonAt(card, "Close", 166, -216, 154, ink, Color.white, () => Show(false));
            Show(false);
        }

        void Show(bool open)
        {
            if (!open)
            {
                inputs[3].text = "";
            }


            launcher.SetActive(!open);
            panel.SetActive(open);
        }

        void Connect()
        {
            if (Bridge.child != null)
            {
                Bridge.Stop();
                return;
            }
            string[] data = [inputs[0].text.Trim(), inputs[1].text.Trim(), inputs[2].text.Trim(), inputs[3].text];
            if (data[0] == "" || data[2] == "" || !int.TryParse(data[1], out int port) || port < 1 ||
                port > 65535)
            {
                Bridge.message = "Enter server, port (1-65535) and slot name.";
                return;
            }
            if (!CityLocks.Installed)
            {
                Bridge.message = "City lock hook unavailable";
                return;
            }
            try
            {
                Bridge.Start(data);
                for (int i = 0; i < 3; i++)
                {
                    PlayerPrefs.SetString("MiniMotorwaysAP." + i, data[i]);
                }

            }
            catch (Exception e)
            {
                Bridge.message = e.Message;
                MelonLogger.Error("[AP MENU] " + e);
            }
            finally
            {
                inputs[3].text = "";
            }
        }

        private void OnDisable()
        {
            if (panel != null && inputs[3] != null)
                Show(false);
        }

        void Update()
        {
            if (Bridge.child != null && Bridge.child.HasExited)
            {
                CityLocks.End(Bridge.child);
                Bridge.child.Dispose();
                Bridge.child = null;
            }
            if (panel != null && panel.activeSelf)
            {
                action.text = Bridge.child == null ? "Connect" : "Disconnect";
                if (!RefreshProgress(CityLocks.Progress))
                {
                    status.text = CityLocks.summary + "\n" + Bridge.message;
                }
            }
        }
    }
}
