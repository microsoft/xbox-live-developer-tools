// Copyright (c) Microsoft Corporation
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Microsoft.Xbox.Services.DevTools.Authentication
{
    using System;
    using System.IO;
    using System.Runtime.InteropServices;
    using Microsoft.Web.WebView2.Core;
    using Microsoft.Xbox.Services.DevTools.Common;

    /// <summary>
    /// Points WebView2 at a copy of the native WebView2Loader.dll embedded in this assembly,
    /// so tools that ship as a single executable can still show sign in.
    /// </summary>
    internal static class EmbeddedWebView2Loader
    {
        private const ushort ProcessorArchitectureIntel = 0;
        private const ushort ProcessorArchitectureAmd64 = 9;
        private const ushort ProcessorArchitectureArm64 = 12;

        private static readonly object Lock = new object();
        private static bool initialized;

        /// <summary>
        /// Must be called before any other CoreWebView2Environment method.
        /// </summary>
        public static void Use()
        {
            lock (Lock)
            {
                if (initialized)
                {
                    return;
                }

                initialized = true;

                string architecture = GetProcessArchitecture();
                if (architecture == null)
                {
                    return;
                }

                using (Stream resource = typeof(EmbeddedWebView2Loader).Assembly.GetManifestResourceStream($"WebView2Loader.{architecture}.dll"))
                {
                    if (resource == null)
                    {
                        return;
                    }

                    string version = typeof(CoreWebView2Environment).Assembly.GetName().Version.ToString();
                    string folder = Path.Combine(ClientSettings.Singleton.CacheFolder, "WebView2Loader", version, architecture);
                    string path = Path.Combine(folder, "WebView2Loader.dll");

                    if (!File.Exists(path) || new FileInfo(path).Length != resource.Length)
                    {
                        Extract(resource, folder, path);
                    }

                    CoreWebView2Environment.SetLoaderDllFolderPath(folder);
                }
            }
        }

        private static void Extract(Stream resource, string folder, string path)
        {
            Directory.CreateDirectory(folder);

            // Write to a unique file first, so a concurrent tool never loads a partial copy.
            string tempPath = $"{path}.{Guid.NewGuid():N}.tmp";
            try
            {
                using (FileStream file = File.Create(tempPath))
                {
                    resource.CopyTo(file);
                }

                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                File.Move(tempPath, path);
            }
            catch (Exception ex) when ((ex is IOException || ex is UnauthorizedAccessException) && File.Exists(path))
            {
                // Another tool extracted it first or has it loaded.
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
        }

        // Matches how WebView2 picks its runtimes\win-<arch> loader folder.
        private static string GetProcessArchitecture()
        {
            GetSystemInfo(out SystemInfo info);
            switch (info.ProcessorArchitecture)
            {
                case ProcessorArchitectureIntel: return "x86";
                case ProcessorArchitectureAmd64: return "x64";
                case ProcessorArchitectureArm64: return "arm64";
                default: return null;
            }
        }

        [DllImport("kernel32.dll")]
        private static extern void GetSystemInfo(out SystemInfo systemInfo);

        [StructLayout(LayoutKind.Sequential)]
        private struct SystemInfo
        {
            public ushort ProcessorArchitecture;
            public ushort Reserved;
            public uint PageSize;
            public IntPtr MinimumApplicationAddress;
            public IntPtr MaximumApplicationAddress;
            public UIntPtr ActiveProcessorMask;
            public uint NumberOfProcessors;
            public uint ProcessorType;
            public uint AllocationGranularity;
            public ushort ProcessorLevel;
            public ushort ProcessorRevision;
        }
    }
}
