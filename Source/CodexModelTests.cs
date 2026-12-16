using System;
using System.IO;
using System.Linq;

namespace Education2k
{
    public static partial class Tests
    {
        static void CodexModelChecks(string temp)
        {
            var catalog = CodexModels.Parse(@"{""models"": [
                {""slug"":""gpt-6.3-astra"",""display_name"":""GPT-6.3 Astra"",""visibility"":""list"",""priority"":1,""input_modalities"":[""text"",""image""],""default_reasoning_level"":""low"",""supported_reasoning_levels"":[{""effort"":""high""},{""effort"":""low""},{""effort"":""persistent""}]},
                {""slug"":""gpt-6.2-sol"",""visibility"":""list"",""priority"":2,""input_modalities"":[""text"",""image""],""supported_reasoning_levels"":[{""effort"":""medium""}]},
                {""slug"":""hidden"",""visibility"":""hide"",""input_modalities"":[""text"",""image""],""supported_reasoning_levels"":[{""effort"":""low""}]},
                {""slug"":""text-only"",""visibility"":""list"",""input_modalities"":[""text""],""supported_reasoning_levels"":[{""effort"":""low""}]},
                {""slug"":""bad --flag"",""visibility"":""list"",""input_modalities"":[""text"",""image""],""supported_reasoning_levels"":[{""effort"":""low""}]}
            ]}");
            Assert(catalog.FromCodex && catalog.Options.Select(option => option.Model).SequenceEqual(new[] { "gpt-6.3-astra", "gpt-6.2-sol" }) &&
                catalog.Options[0].Efforts.SequenceEqual(new[] { "low", "high" }), "Model settings show compatible Codex models and the reasoning levels supported by each model");
            Assert(catalog.Recommendation.Model == "gpt-6.2-sol" && catalog.Recommendation.Effort == "medium" && !CodexModels.Parse("{\"models\":[]}").FromCodex,
                "The model recommendation prefers Sol Medium and missing model metadata falls back to built-in options");

            var root = Path.Combine(temp, "model-settings");
            var client = new CodexClient(root, true);
            Assert(client.ModelSelection.Model == "gpt-6.2-sol" && client.ModelSelection.Effort == "medium", "A fresh installation starts with the recommended model and effort");
            client.SaveModelSelection(new CodexModelChoice("gpt-6.3-astra", "high"));
            var reopened = new CodexClient(root, true).ModelSelection;
            Assert(reopened.Model == "gpt-6.3-astra" && reopened.Effort == "high", "A saved model and reasoning effort survive restarting the application");
            var recommendation = catalog.Recommendation;
            Assert(reopened.RecommendationNote(recommendation).Contains("gpt-6.2-sol") &&
                new CodexModelChoice("gpt-6.2-sol", "high").RecommendationNote(recommendation) == " (מומלצת חשיבה בינונית)" &&
                recommendation.RecommendationNote(recommendation) == "", "The connection footer suggests a different model or effort only when the saved choice differs");
            foreach (var images in new[] { null, new[] { "sample image.png" } })
            {
                string args = CodexClient.RequestArguments(reopened, "example.json", images == null, images);
                Assert(args.Contains("--model gpt-6.3-astra -c model_reasoning_effort=high") && args.Contains("--sandbox read-only") &&
                    (images == null ? args.Contains("--search") : args.Contains("--image \"sample image.png\"")),
                    "The saved model and effort are passed to Codex for " + (images == null ? "text requests with search" : "requests with images"));
            }
            File.WriteAllText(Path.Combine(root, CodexModels.SettingsFile), "{\"Model\":\"x --bad-flag\",\"Effort\":\"high\"}");
            Assert(CodexModels.Load(root) == null, "Invalid local model settings cannot inject command-line flags");
        }
    }
}
