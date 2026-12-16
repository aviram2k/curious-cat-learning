using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Education2k
{
    sealed class CodexModelChoice
    {
        public readonly string Model;
        public readonly string Effort;

        public CodexModelChoice(string model, string effort)
        {
            if (!CodexModels.ValidModel(model) || !CodexModels.Efforts.Contains(effort))
                throw new ArgumentException("בחירת המודל או רמת החשיבה אינה תקינה.");
            Model = model;
            Effort = effort;
        }

        public string Label
        {
            get { return "מודל ‎" + Model + "‎ · חשיבה " + CodexModels.EffortLabel(Effort); }
        }

        public string Arguments
        {
            get { return " --model " + Model + " -c model_reasoning_effort=" + Effort; }
        }

        public string RecommendationNote(CodexModelChoice recommendation)
        {
            if (Model != recommendation.Model) return " (מומלץ ‎" + recommendation.Model + "‎ · חשיבה " + CodexModels.EffortLabel(recommendation.Effort) + ")";
            if (Effort != recommendation.Effort) return " (מומלצת חשיבה " + CodexModels.EffortLabel(recommendation.Effort) + ")";
            return "";
        }
    }

    sealed class CodexModelOption
    {
        public readonly string Model;
        public readonly string Name;
        public readonly string[] Efforts;
        public readonly string DefaultEffort;

        public CodexModelOption(string model, string name, string[] efforts, string defaultEffort)
        {
            Model = model;
            Name = name;
            Efforts = efforts;
            DefaultEffort = efforts.Contains(defaultEffort) ? defaultEffort : efforts[0];
        }
    }

    sealed class CodexModels
    {
        public static readonly string[] Efforts = { "none", "minimal", "low", "medium", "high", "xhigh", "max" };
        static readonly string[] EffortLabels = { "ללא", "מינימלית", "נמוכה", "בינונית", "גבוהה", "גבוהה מאוד", "מרבית" };
        public const string SettingsFile = "codex-model.json";
        const string PreferredModel = "gpt-6.2-sol";
        public static readonly CodexModels Fallback = new CodexModels(new[] {
            new CodexModelOption(PreferredModel, "GPT-6.2 Sol", new[] { "low", "medium", "high" }, "medium"),
            new CodexModelOption("gpt-6.3-astra", "GPT-6.3 Astra", new[] { "low", "medium", "high" }, "low")
        }, false);

        public readonly CodexModelOption[] Options;
        public readonly CodexModelChoice Recommendation;
        public readonly bool FromCodex;

        CodexModels(CodexModelOption[] options, bool fromCodex)
        {
            Options = options;
            FromCodex = fromCodex;
            var preferred = options.FirstOrDefault(option => option.Model == PreferredModel) ?? options[0];
            Recommendation = new CodexModelChoice(preferred.Model, preferred.Efforts.Contains("medium") ? "medium" : preferred.DefaultEffort);
        }

        public static string EffortLabel(string effort) { return EffortLabels[Array.IndexOf(Efforts, effort)]; }

        public static bool ValidModel(string model)
        {
            return model != null && Regex.IsMatch(model, @"\A[a-zA-Z0-9][a-zA-Z0-9._-]{0,79}\z");
        }

        public sealed class CatalogEntry
        {
            public string slug { get; set; }
            public string display_name { get; set; }
            public string visibility { get; set; }
            public string default_reasoning_level { get; set; }
            public string[] input_modalities { get; set; }
            public EffortEntry[] supported_reasoning_levels { get; set; }
            public int priority { get; set; }
        }
        public sealed class EffortEntry { public string effort { get; set; } }
        public sealed class CatalogResponse { public CatalogEntry[] models { get; set; } }
        public sealed class SavedChoice { public string Model, Effort; }

        public static CodexModels Parse(string json)
        {
            var response = Store.Json.Deserialize<CatalogResponse>(json);
            var options = new List<CodexModelOption>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in (response == null || response.models == null ? new CatalogEntry[0] : response.models).Where(model => model != null).OrderBy(model => model.priority))
            {
                if (entry.visibility != "list" || !ValidModel(entry.slug) || entry.input_modalities == null ||
                    !entry.input_modalities.Contains("text") || !entry.input_modalities.Contains("image") || entry.supported_reasoning_levels == null) continue;
                var advertised = entry.supported_reasoning_levels.Where(level => level != null).Select(level => level.effort);
                var supported = Efforts.Where(advertised.Contains).ToArray();
                if (supported.Length == 0 || !seen.Add(entry.slug)) continue;
                var label = String.IsNullOrWhiteSpace(entry.display_name) ? entry.slug : WorkFlow.SafeLabel(entry.display_name);
                options.Add(new CodexModelOption(entry.slug, label, supported, entry.default_reasoning_level));
            }
            return options.Count == 0 ? Fallback : new CodexModels(options.ToArray(), true);
        }

        public static CodexModelChoice Load(string root)
        {
            var path = Path.Combine(root, SettingsFile);
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length > 4096) return null;
                var saved = Store.Read<SavedChoice>(path);
                if (saved != null && ValidModel(saved.Model) && Efforts.Contains(saved.Effort)) return new CodexModelChoice(saved.Model, saved.Effort);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            return null;
        }

        public static void Save(string root, CodexModelChoice selection)
        {
            Store.Write(Path.Combine(root, SettingsFile), new SavedChoice { Model = selection.Model, Effort = selection.Effort });
        }
    }
}
