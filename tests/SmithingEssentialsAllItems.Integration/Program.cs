using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace SmithingEssentialsAllItems.Integration
{
    /// <summary>
    /// Loads the game assemblies from the Bannerlord installation before any type
    /// from TaleWorlds.Core is touched, then hands control to Runner.
    /// </summary>
    internal static class Program
    {
        private const string DefaultGameDir = @"G:\Games\Mount & Blade II Bannerlord";

        private static readonly Dictionary<string, string> AssemblyPaths =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> Resolving =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        internal static string GameDir { get; private set; }

        private static int Main(string[] args)
        {
            GameDir = args.Length > 0 ? args[0] : DefaultGameDir;
            AppDomain.CurrentDomain.AssemblyResolve += Resolve;
            BuildAssemblyMap();

            Type runner = typeof(Program).Assembly.GetType(
                "SmithingEssentialsAllItems.Integration.Runner",
                true);

            MethodInfo run = runner.GetMethod(
                "Run",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

            try
            {
                return (int)run.Invoke(null, new object[] { args });
            }
            catch (TargetInvocationException ex)
            {
                Console.WriteLine(ex.InnerException);
                return 3;
            }
        }

        private static void BuildAssemblyMap()
        {
            AddDirectory(Path.Combine(GameDir, @"bin\Win64_Shipping_Client"));

            string modules = Path.Combine(GameDir, "Modules");
            if (Directory.Exists(modules))
            {
                foreach (string module in Directory.GetDirectories(modules))
                {
                    AddDirectory(Path.Combine(module, @"bin\Win64_Shipping_Client"));
                }
            }
        }

        private static void AddDirectory(string directory)
        {
            if (!Directory.Exists(directory))
            {
                return;
            }

            foreach (string file in Directory.GetFiles(directory, "*.dll"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                if (!AssemblyPaths.ContainsKey(name))
                {
                    AssemblyPaths.Add(name, file);
                }
            }
        }

        private static Assembly Resolve(object sender, ResolveEventArgs args)
        {
            string name = new AssemblyName(args.Name).Name;
            if (string.IsNullOrEmpty(name) || !Resolving.Add(name))
            {
                return null;
            }

            try
            {
                string path;
                if (AssemblyPaths.TryGetValue(name, out path) && File.Exists(path))
                {
                    return Assembly.LoadFrom(path);
                }

                return null;
            }
            finally
            {
                Resolving.Remove(name);
            }
        }
    }
}
