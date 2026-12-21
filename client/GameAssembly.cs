using System;
using System.Reflection;

namespace MiniMotorwaysAP
{
    public static class GameAssembly
    {
        private static Assembly appAssembly;

        public static Type GetTypeByName(string name)
        {
            if (appAssembly == null)
            {
                foreach (Assembly assembly in
                    AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (assembly.GetName().Name == "App")
                    {
                        appAssembly = assembly;
                        break;
                    }
                }
            }

            return appAssembly?.GetType(name);
        }
    }
}