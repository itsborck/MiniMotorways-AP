using System;
using System.IO;
using System.Reflection;
using System.Text;
using MelonLoader;

namespace MiniMotorwaysAP
{
    public static class GameInspector
    {
        private static readonly string[] TargetClasses =
        {
            "Motorways.Models.ScoreModel",
            "Motorways.Models.CityModel",
            "Motorways.Models.CityPlanModel",
            "Motorways.Models.UpgradeDatabaseModel",
            "Motorways.UpgradeDatabase",
            "Motorways.ClientUpgradeDatabase",
            "Motorways.UpgradeType",
            "Motorways.MapDefinition",
            "Motorways.MapDefinition+CityNames",
            "Motorways.Processes.UpgradeAwardingProcess",
            "Motorways.Commands.SelectUpgradeCommand",
            "Motorways.Models.DemandModel",
            "Motorways.Models.DestinationModel",
            "Motorways.Models.MotorwayModel",
            "Motorways.Views.ScoreView",
            "Motorways.Views.GameUIScreen",
            "Motorways.WeeklyUpgradeDefinition",
            "Motorways.UpgradePackageDefinition",
            "StartOfWeek"
        };

        public static bool Inspect()
        {
            Assembly gameAssembly = null;

            foreach (Assembly assembly in
                AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name == "App")
                {
                    gameAssembly = assembly;
                    break;
                }
            }

            if (gameAssembly == null)
            {
                MelonLogger.Warning("App.dll not loaded yet.");
                return false;
            }

            StringBuilder output = new StringBuilder();

            BindingFlags flags =
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly;

            foreach (string className in TargetClasses)
            {
                try
                {
                    Type type = gameAssembly.GetType(className);

                    output.AppendLine(
                        "========================================"
                    );

                    output.AppendLine("CLASS: " + className);

                    output.AppendLine(
                        "========================================"
                    );

                    if (type == null)
                    {
                        output.AppendLine("CLASS NOT FOUND");
                        continue;
                    }

                    output.AppendLine(
                        "Base Type: " + type.BaseType
                    );

                    if (type.IsEnum)
                    {
                        output.AppendLine("\n--- ENUM VALUES ---");

                        foreach (string name in Enum.GetNames(type))
                        {
                            object value = Enum.Parse(type, name);

                            output.AppendLine(
                                name + " = " + Enum.Format(type, value, "D")
                            );
                        }
                    }

                    output.AppendLine("\n--- FIELDS ---");

                    foreach (FieldInfo field in type.GetFields(flags))
                    {
                        output.AppendLine(
                            (field.IsStatic ? "static " : "") +
                            field.FieldType.Name + " " +
                            field.Name
                        );
                    }

                    output.AppendLine("\n--- PROPERTIES ---");

                    foreach (PropertyInfo property in
                        type.GetProperties(flags))
                    {
                        output.AppendLine(
                            property.PropertyType.Name + " " +
                            property.Name +
                            " { " +
                            (property.CanRead ? "get; " : "") +
                            (property.CanWrite ? "set; " : "") +
                            "}"
                        );
                    }

                    output.AppendLine("\n--- METHODS ---");

                    foreach (MethodInfo method in
                        type.GetMethods(flags))
                    {
                        if (method.IsSpecialName)
                            continue;

                        StringBuilder parameters =
                            new StringBuilder();

                        foreach (ParameterInfo parameter in
                            method.GetParameters())
                        {
                            if (parameters.Length > 0)
                                parameters.Append(", ");

                            parameters.Append(
                                parameter.ParameterType.Name +
                                " " +
                                parameter.Name
                            );
                        }

                        output.AppendLine(
                            (method.IsStatic ? "static " : "") +
                            method.ReturnType.Name + " " +
                            method.Name + "(" +
                            parameters.ToString() + ")"
                        );
                    }

                    output.AppendLine("\n--- EVENTS ---");

                    foreach (EventInfo eventInfo in
                        type.GetEvents(flags))
                    {
                        output.AppendLine(
                            eventInfo.EventHandlerType.Name +
                            " " + eventInfo.Name
                        );
                    }

                    output.AppendLine();
                }
                catch (Exception ex)
                {
                    output.AppendLine("ERROR: " + ex.Message);
                }
            }

            string directory = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "UserData"
            );

            Directory.CreateDirectory(directory);

            string path = Path.Combine(
                directory,
                "MiniMotorwaysAP_Inspection.txt"
            );

            File.WriteAllText(path, output.ToString());

            MelonLogger.Msg("Inspection complete!");
            MelonLogger.Msg("Saved to: " + path);

            return true;
        }
    }
}