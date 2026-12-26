using System;
using System.IO;
using AccSaber.Consts;
using IPA.Loader;
using Newtonsoft.Json.Linq;

namespace AccSaber.ScoreTracking
{
    internal static class HitScoreVisualizerConfig
    {
        private const int MaxBytes = 256 * 1024;

        public static byte[] ReadSelected()
        {
            try
            {
                string folder = ResourcePaths.HIT_SCORE_VISUALIZER_FOLDER;

                if (PluginManager.GetPluginFromId("HitScoreVisualizer") is null || !File.Exists(folder + ".json"))
                    return [];

                string? selected = (string?)JObject.Parse(File.ReadAllText(folder + ".json"))["ConfigFilePath"];
                FileInfo config = new(Path.Combine(folder, selected ?? string.Empty));

                if (!config.Exists || config.Length > MaxBytes
                    || !config.FullName.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    return [];

                return File.ReadAllBytes(config.FullName);
            }
            catch (Exception e)
            {
                Plugin.Log.Warn("Failed to read the HitScoreVisualizer config.\n" + e);
                return [];
            }
        }
    }
}
