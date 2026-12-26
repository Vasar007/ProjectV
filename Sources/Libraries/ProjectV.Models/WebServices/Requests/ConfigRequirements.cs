using System.Collections.Generic;
using Acolyte.Assertions;
using Newtonsoft.Json;

namespace ProjectV.Models.WebServices.Requests
{
    public sealed class ConfigRequirements
    {
        [JsonProperty(Required = Required.Always)]
        public IReadOnlyList<string> Input { get; private set; } = default!;

        [JsonProperty(Required = Required.Always)]
        public IReadOnlyList<string> Services { get; private set; } = default!;

        [JsonProperty(Required = Required.Always)]
        public IReadOnlyList<string> Appraisals { get; private set; } = default!;

        [JsonProperty(Required = Required.Always)]
        public IReadOnlyList<string> Output { get; private set; } = default!;


        // The JSON reader reports a missing list only after it creates the object, so this one must not throw.
        [JsonConstructor]
        private ConfigRequirements()
        {
        }

        public ConfigRequirements(
            IReadOnlyList<string> input,
            IReadOnlyList<string> services,
            IReadOnlyList<string> appraisals,
            IReadOnlyList<string> output)
        {
            Input = input.ThrowIfNull(nameof(input));
            Services = services.ThrowIfNull(nameof(services));
            Appraisals = appraisals.ThrowIfNull(nameof(appraisals));
            Output = output.ThrowIfNull(nameof(output));
        }
    }
}
