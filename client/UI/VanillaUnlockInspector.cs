using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MelonLoader;

namespace APMenu
{
    internal static class VanillaUnlockInspector
    {
        private static readonly HashSet<string> inspected =
            new HashSet<string>();

        internal static void Inspect(object map)
        {
            if (map == null)
                return;

            try
            {
                Type mapType = map.GetType();

                PropertyInfo cityProperty =
                    AccessTools.Property(
                        mapType,
                        "CityNameEnum"
                    );

                if (cityProperty == null)
                    return;

                string city = cityProperty
                    .GetValue(map, null)
                    .ToString();

                if (city == "None" ||
                    inspected.Contains(city))
                {
                    return;
                }

                FieldInfo achievementsField =
                    AccessTools.Field(
                        mapType,
                        "_achievementsThatUnlockMap"
                    );

                FieldInfo challengesField =
                    AccessTools.Field(
                        mapType,
                        "cityChallenges"
                    );

                if (achievementsField == null)
                    return;

                IEnumerable achievements =
                    achievementsField.GetValue(map)
                    as IEnumerable;

                Array challenges =
                    challengesField?.GetValue(map)
                    as Array;

                inspected.Add(city);

                MelonLogger.Msg(
                    $"[AP UNLOCK] CITY: {city}"
                );

                MelonLogger.Msg(
                    $"[AP UNLOCK] Challenge count: " +
                    $"{challenges?.Length ?? 0}"
                );

                int count = 0;

                if (achievements != null)
                {
                    foreach (object achievement
                        in achievements)
                    {
                        if (achievement == null)
                            continue;

                        count++;

                        Type type = achievement.GetType();

                        MelonLogger.Msg(
                            $"[AP UNLOCK] Requirement #{count}"
                        );

                        string[] fields =
                        {
                            "cityName",
                            "intValue",
                            "type",
                            "scale",
                            "gameMode",
                            "challengeIndex",
                            "upgradeType"
                        };

                        foreach (string fieldName in fields)
                        {
                            FieldInfo field =
                                AccessTools.Field(
                                    type,
                                    fieldName
                                );

                            if (field == null)
                                continue;

                            object value = field.GetValue(
                                achievement
                            );

                            MelonLogger.Msg(
                                $"[AP UNLOCK] " +
                                $"{fieldName}: {value}"
                            );
                        }
                    }
                }

                MelonLogger.Msg(
                    $"[AP UNLOCK] Total requirements: {count}"
                );

                MelonLogger.Msg(
                    "[AP UNLOCK] ------------------------"
                );
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP UNLOCK] " + ex.Message
                );
            }
        }
    }
}