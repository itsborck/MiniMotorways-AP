using System;
using MelonLoader;

internal static class APLog
{
    private const string DebugKey = "MiniMotorwaysAP.DebugEnabled";

    public static bool Enabled
    {
        get
        {
            object value = AppDomain.CurrentDomain.GetData(DebugKey);
            return value is bool && (bool)value;
        }
        set
        {
            AppDomain.CurrentDomain.SetData(DebugKey, value);
        }
    }

    public static void Debug(string message)
    {
        if (Enabled)
            MelonLogger.Msg(message);
    }

    public static void Enable()
    {
        Enabled = true;
        MelonLogger.Msg("[AP DEBUG] Debug logging enabled.");
    }

    public static void Disable()
    {
        Enabled = false;
        MelonLogger.Msg("[AP DEBUG] Debug logging disabled.");
    }
}