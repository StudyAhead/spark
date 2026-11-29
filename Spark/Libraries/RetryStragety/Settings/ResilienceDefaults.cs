using Microsoft.Extensions.Configuration;
using Spark.Core.Extensions;
using Spark.Libraries.RetryStragety.Options;
using System.ComponentModel;

namespace Spark.Libraries.RetryStragety.Settings
{
    /// <summary>
    /// Default resilience pipeline configurations.
    /// </summary>
    public static class ResilienceDefaults
    {
        public enum PresetTypeDefault
        {
            [Description("default")]
            Default,
            [Description("pubsub.reliable")]
            PubSubReliable,
            [Description("http.resilient")]
            HttpResilient
        }

        /// <summary>
        /// Store default resilience pipeline presets.
        /// </summary>
        public static Dictionary<string, ResiliencePipelineOptions> Presets { get; private set; }
            = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Load default preset vào Dictionary.
        /// </summary>
        static ResilienceDefaults()
        {
            LoadBaseDefaults();
        }

        public static void UpdatePresets(Dictionary<string, ResiliencePipelineOptions> newPresets)
        {
            if (newPresets == null) throw new ArgumentNullException(nameof(newPresets));

            foreach (var kv in newPresets)
            {
                if (string.IsNullOrWhiteSpace(kv.Key)) continue; // ignore empty names
                Presets[kv.Key] = kv.Value;
            }
        }

        private static void LoadBaseDefaults()
        {
            Presets[PresetTypeDefault.PubSubReliable.GetDescription()] = new ResiliencePipelineOptions
            {
                Name = PresetTypeDefault.PubSubReliable.GetDescription(),
                RetryCount = 3,
                BaseDelayMilliseconds = 200,
                JitterMilliseconds = 100,
                TimeoutPerAttemptSeconds = 2,
                MinimumThroughput = 5,
                FailureRatio = 0.5,
                BreakDurationSeconds = 20
            };

            Presets[PresetTypeDefault.HttpResilient.GetDescription()] = new ResiliencePipelineOptions
            {
                Name = PresetTypeDefault.HttpResilient.GetDescription(),
                RetryCount = 5,
                BaseDelayMilliseconds = 300,
                JitterMilliseconds = 150,
                TimeoutPerAttemptSeconds = 5,
                MinimumThroughput = 10,
                FailureRatio = 0.25,
                BreakDurationSeconds = 30
            };

            Presets[PresetTypeDefault.Default.GetDescription()] = new ResiliencePipelineOptions
            {
                Name = PresetTypeDefault.Default.GetDescription(),
                RetryCount = 0,
                BaseDelayMilliseconds = 200,
                JitterMilliseconds = 0,
                TimeoutPerAttemptSeconds = 5,
                MinimumThroughput = 10,
                FailureRatio = 0.2,
                BreakDurationSeconds = 10
            };
        }

        /// <summary>
        /// Merge configurations from appsettings.json or other IConfiguration sources.
        /// </summary>
        public static void MergeFromConfiguration(IConfiguration config)
        {
            var section = config.GetSection("ResiliencePreset");
            if (!section.Exists()) return;

            var list = section.Get<List<ResiliencePipelineOptions>>();
            if (list == null) return;

            foreach (var cfg in list)
            {
                if (string.IsNullOrWhiteSpace(cfg.Name))
                    continue;

                // Ensure the name is unique and case-insensitive
                Presets[cfg.Name] = cfg;
            }
        }

        /// <summary>
        /// Try to get a resilience pipeline configuration by name.
        /// </summary>
        public static bool TryGet(string name, out ResiliencePipelineOptions? cfg)
        {
            return Presets.TryGetValue(name, out cfg);
        }
    }

}
