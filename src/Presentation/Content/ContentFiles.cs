using System.Collections.Generic;
using Godot;
using IronHex.VS.Core.Content;
using FileAccess = Godot.FileAccess;

namespace IronHex.Presentation.Content
{
    /// <summary>Where a content file came from, and therefore whether it can be written to.</summary>
    public enum ContentOrigin
    {
        /// <summary>Shipped with the game under <c>res://</c>. Read-only — an exported build packs these
        /// into the PCK, so a save would silently fail on every platform but the editor.</summary>
        BuiltIn = 0,

        /// <summary>Authored by the player under <c>user://</c>. Read/write/delete.</summary>
        User = 1,
    }

    /// <summary>One discovered content file: enough to populate a browser row without parsing the body.</summary>
    public sealed record ContentEntry(string Id, string Name, string Path, ContentOrigin Origin)
    {
        public bool IsWritable => Origin == ContentOrigin.User;
        public override string ToString() => Origin == ContentOrigin.User ? Name : $"{Name}  (built-in)";
    }

    /// <summary>
    /// File-level half of the content pipeline: discovery, reading and writing of map and scenario
    /// documents. The parsing itself lives in <see cref="ContentJson"/>, which is Godot-free and headlessly
    /// testable; everything here is the byte-pushing that ADR-0005 requires to go through Godot
    /// <see cref="FileAccess"/> rather than <c>System.IO</c>.
    ///
    /// Built-in content is read-only. "Editing" a built-in map means saving a copy into <c>user://</c>,
    /// which then shadows it by id — the same override rule the campaign will need for modded content.
    /// </summary>
    public static class ContentFiles
    {
        public const string BuiltInMaps      = "res://assets/data/maps";
        public const string BuiltInScenarios = "res://assets/data/scenarios";
        public const string UserMaps         = "user://maps";
        public const string UserScenarios    = "user://scenarios";

        /// <summary>Autosaved editor draft — survives a crash without touching the user's saved files.</summary>
        public const string DraftMap      = "user://editor-draft-map.json";
        public const string DraftScenario = "user://editor-draft-scenario.json";

        // ── Discovery ─────────────────────────────────────────────────────────

        /// <summary>All maps, user files shadowing built-ins of the same id.</summary>
        public static List<ContentEntry> ListMaps() => List(BuiltInMaps, UserMaps, isMap: true);

        /// <summary>All scenarios, user files shadowing built-ins of the same id.</summary>
        public static List<ContentEntry> ListScenarios() => List(BuiltInScenarios, UserScenarios, isMap: false);

        private static List<ContentEntry> List(string builtInDir, string userDir, bool isMap)
        {
            var byId = new Dictionary<string, ContentEntry>();

            // Built-ins first, then user files overwrite them by id.
            foreach (var origin in new[] { ContentOrigin.BuiltIn, ContentOrigin.User })
            {
                string dir = origin == ContentOrigin.BuiltIn ? builtInDir : userDir;
                foreach (string path in FilesIn(dir))
                {
                    string? json = ReadText(path, quiet: true);
                    if (json == null) continue;

                    string id, name;
                    if (isMap)
                    {
                        var m = ContentJson.TryParseMap(json, out _);
                        if (m == null) continue; // a broken file must not break the browser
                        id = m.Id; name = string.IsNullOrWhiteSpace(m.Name) ? m.Id : m.Name;
                    }
                    else
                    {
                        var s = ContentJson.TryParseScenario(json, out _);
                        if (s == null) continue;
                        id = s.Id; name = string.IsNullOrWhiteSpace(s.Name) ? s.Id : s.Name;
                    }

                    byId[id] = new ContentEntry(id, name, path, origin);
                }
            }

            var list = new List<ContentEntry>(byId.Values);
            list.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            return list;
        }

        private static IEnumerable<string> FilesIn(string dir)
        {
            using var d = DirAccess.Open(dir);
            if (d == null) yield break;

            foreach (string file in d.GetFiles())
            {
                // Godot renames imported resources to *.import in exported builds; .json is not imported,
                // but be defensive about the remap suffix all the same.
                string name = file.EndsWith(".remap") ? file[..^6] : file;
                if (!name.EndsWith(".json")) continue;
                yield return $"{dir}/{name}";
            }
        }

        // ── Reading ───────────────────────────────────────────────────────────

        /// <summary>Loads and validates a map. Returns null with reasons on any failure.</summary>
        public static MapDefinition? LoadMap(string path, out List<string> errors)
        {
            string? json = ReadText(path, quiet: false);
            if (json == null) { errors = new List<string> { $"cannot open '{path}'." }; return null; }
            return ContentJson.TryParseMap(json, out errors);
        }

        /// <summary>Loads and validates a scenario. Returns null with reasons on any failure.</summary>
        public static ScenarioDefinition? LoadScenario(string path, out List<string> errors)
        {
            string? json = ReadText(path, quiet: false);
            if (json == null) { errors = new List<string> { $"cannot open '{path}'." }; return null; }
            return ContentJson.TryParseScenario(json, out errors);
        }

        /// <summary>Resolves a map by the id a scenario references, honouring the user-shadows-built-in rule.</summary>
        public static MapDefinition? LoadMapById(string id, out List<string> errors)
        {
            foreach (var entry in ListMaps())
                if (entry.Id == id) return LoadMap(entry.Path, out errors);

            errors = new List<string> { $"no map with id '{id}' exists." };
            return null;
        }

        private static string? ReadText(string path, bool quiet)
        {
            using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
            if (file == null)
            {
                if (!quiet) GD.PushError($"ContentFiles: cannot open '{path}' ({FileAccess.GetOpenError()})");
                return null;
            }
            return file.GetAsText();
        }

        // ── Writing ───────────────────────────────────────────────────────────

        /// <summary>Writes a map to <c>user://maps/{id}.json</c> and returns the path, or null on failure.</summary>
        public static string? SaveMap(MapDefinition map) => WriteText(UserPathFor(UserMaps, map.Id), ContentJson.ToJson(map));

        /// <summary>Writes a scenario to <c>user://scenarios/{id}.json</c> and returns the path, or null on failure.</summary>
        public static string? SaveScenario(ScenarioDefinition scenario)
            => WriteText(UserPathFor(UserScenarios, scenario.Id), ContentJson.ToJson(scenario));

        /// <summary>Writes the editor's working copies to the draft slots. Best-effort: a failed autosave
        /// must never interrupt editing, so it reports and returns rather than throwing.</summary>
        public static void SaveDraft(MapDefinition map, ScenarioDefinition scenario)
        {
            WriteText(DraftMap, ContentJson.ToJson(map));
            WriteText(DraftScenario, ContentJson.ToJson(scenario));
        }

        /// <summary>True if a crashed or closed session left a draft behind.</summary>
        public static bool HasDraft() => FileAccess.FileExists(DraftMap) && FileAccess.FileExists(DraftScenario);

        /// <summary>Removes both draft slots (called once a draft has been recovered or discarded).</summary>
        public static void ClearDraft()
        {
            Delete(DraftMap);
            Delete(DraftScenario);
        }

        /// <summary>Deletes a user file. Refuses <c>res://</c> outright rather than failing obscurely.</summary>
        public static bool Delete(string path)
        {
            if (path.StartsWith("res://"))
            {
                GD.PushError($"ContentFiles: refusing to delete built-in content '{path}'.");
                return false;
            }
            if (!FileAccess.FileExists(path)) return false;
            return DirAccess.RemoveAbsolute(path) == Error.Ok;
        }

        private static string UserPathFor(string dir, string id)
        {
            EnsureDir(dir);
            return $"{dir}/{Sanitize(id)}.json";
        }

        /// <summary>Ids become filenames, so anything that could escape the directory or upset a filesystem
        /// is folded to '-'. Empty input yields "untitled" rather than a dotfile.</summary>
        public static string Sanitize(string id)
        {
            var sb = new System.Text.StringBuilder(id.Length);
            foreach (char c in id)
                sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? char.ToLowerInvariant(c) : '-');
            string s = sb.ToString().Trim('-');
            return s.Length == 0 ? "untitled" : s;
        }

        private static void EnsureDir(string dir)
        {
            if (DirAccess.DirExistsAbsolute(dir)) return;
            var err = DirAccess.MakeDirRecursiveAbsolute(dir);
            if (err != Error.Ok) GD.PushError($"ContentFiles: cannot create '{dir}' ({err})");
        }

        private static string? WriteText(string path, string text)
        {
            using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
            if (file == null)
            {
                GD.PushError($"ContentFiles: cannot write '{path}' ({FileAccess.GetOpenError()})");
                return null;
            }
            file.StoreString(text);
            return path;
        }
    }
}
