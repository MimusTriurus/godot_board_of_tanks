using System.Text.Json;
using Godot;
using FileAccess = Godot.FileAccess;

namespace IronHex.Presentation.Data
{
    /// <summary>
    /// Loads and caches <see cref="UnitVisualsConfig"/> from a <c>res://</c> path.
    /// </summary>
    /// <remarks>
    /// ADR-0005: <c>res://</c> reads go through Godot <see cref="FileAccess"/>, never
    /// <c>System.IO</c> — exported builds pack resources into the PCK.
    /// </remarks>
    public static class UnitVisualsLoader
    {
        /// <summary>Default config path.</summary>
        public const string DefaultPath = "res://assets/data/unit-visuals.json";

        private static UnitVisualsConfig _cached;
        private static string _cachedPath;

        /// <summary>
        /// Returns the parsed config, reading from disk on first call per path.
        /// </summary>
        /// <param name="resPath">Config path; defaults to <see cref="DefaultPath"/>.</param>
        /// <returns>The parsed config, or <c>null</c> when the file is missing or invalid.</returns>
        public static UnitVisualsConfig Get(string resPath = DefaultPath)
        {
            if (_cached != null && _cachedPath == resPath)
                return _cached;

            var config = Load(resPath);
            if (config == null)
                return null;

            _cached = config;
            _cachedPath = resPath;
            return _cached;
        }

        /// <summary>Drops the cache so the next <see cref="Get"/> re-reads from disk.</summary>
        public static void Invalidate()
        {
            _cached = null;
            _cachedPath = null;
        }

        private static UnitVisualsConfig Load(string resPath)
        {
            using var file = FileAccess.Open(resPath, FileAccess.ModeFlags.Read);
            if (file == null)
            {
                GD.PushError($"UnitVisualsLoader: cannot open '{resPath}' ({FileAccess.GetOpenError()})");
                return null;
            }

            var json = file.GetAsText();
            try
            {
                var config = JsonSerializer.Deserialize(json, UnitVisualsJsonContext.Default.UnitVisualsConfig);
                if (config == null)
                    GD.PushError($"UnitVisualsLoader: '{resPath}' parsed to null");
                return config;
            }
            catch (JsonException e)
            {
                GD.PushError($"UnitVisualsLoader: invalid JSON in '{resPath}': {e.Message}");
                return null;
            }
        }
    }
}
