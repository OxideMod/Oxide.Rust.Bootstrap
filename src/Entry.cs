using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using Ferrite;

namespace Oxide.Bootstrap
{
    /// <summary>
    /// Loads the Oxide assemblies from oxide/.oxide when the Ferrite server starts.
    /// </summary>
    public static class Entry
    {
        private const string Prefix = "[Oxide.Bootstrap] ";
        private static readonly StringComparison PathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        private static string folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Start()
        {
            try
            {
                string bin = Path.GetDirectoryName(typeof(Entry).Assembly.Location);
                folder = Path.Combine(Path.GetDirectoryName(bin), "oxide", ".oxide");
                if (!Directory.Exists(folder))
                {
                    Debug.LogWarning($"{Prefix}{folder} not found, Oxide will not load");
                    return;
                }

                AppDomain.CurrentDomain.AssemblyResolve += Resolve;
                string[] files = Directory.GetFiles(folder, "Oxide.*.dll");
                Array.Sort(files, StringComparer.Ordinal);
                int count = 0;
                foreach (string file in files)
                {
                    if (TryLoad(file))
                    {
                        count++;
                    }
                }

                Debug.Log($"{Prefix}Loaded {count} Oxide assemblies from {folder}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"{Prefix}Failed to start: {ex.Message}");
            }
        }

        private static bool TryLoad(string file)
        {
            string fileName = Path.GetFileName(file);
            if (string.Equals(fileName, "Oxide.Unity.dll", StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning($"{Prefix}{fileName} was not loaded: it is for the Unity server; delete {file}");
                return false;
            }

            try
            {
                Assembly assembly = FindLoaded(AssemblyLoadContext.Default.Assemblies, Path.GetFileNameWithoutExtension(file)) ?? Assembly.LoadFrom(file);
                string actual = assembly.Location;
                if (!string.IsNullOrEmpty(actual) && !string.Equals(Path.GetFullPath(actual), Path.GetFullPath(file), PathComparison))
                {
                    Debug.LogWarning($"{Prefix}{fileName} was already loaded from {actual}, not from {folder}; remove the stray copy");
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"{Prefix}Failed to load {fileName}: {ex.Message}");
                return false;
            }
        }

        private static Assembly FindLoaded(IEnumerable<Assembly> assemblies, string name)
        {
            foreach (Assembly loaded in assemblies)
            {
                if (string.Equals(loaded.GetName().Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return loaded;
                }
            }

            return null;
        }

        private static Assembly Resolve(object sender, ResolveEventArgs args)
        {
            try
            {
                string name = new AssemblyName(args.Name).Name;
                string path = Path.Combine(folder, name + ".dll");
                return FindLoaded(AppDomain.CurrentDomain.GetAssemblies(), name) ?? (File.Exists(path) ? Assembly.LoadFrom(path) : null);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"{Prefix}Failed to resolve {args.Name}: {ex.Message}");
                return null;
            }
        }
    }
}
