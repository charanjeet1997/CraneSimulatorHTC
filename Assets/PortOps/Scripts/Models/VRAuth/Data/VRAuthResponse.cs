using System;
using Newtonsoft.Json;

namespace PortOps.VRAuth
{
    /// <summary>Body of GET /vr/auth.</summary>
    public sealed class VRAuthResponse
    {
        [JsonProperty("authorized", Required = Required.Always)]
        [JsonConverter(typeof(StrictBoolConverter))]
        public bool Authorized;

        /// <summary>Json.NET also reads 1 and "true" as true. Only a real true may open the app.</summary>
        private sealed class StrictBoolConverter : JsonConverter<bool>
        {
            public override bool CanWrite => false;

            public override bool ReadJson(JsonReader reader, Type objectType, bool existingValue, bool hasExistingValue,
                JsonSerializer serializer)
            {
                if (reader.TokenType != JsonToken.Boolean)
                    throw new JsonSerializationException("\"authorized\" is not true or false.");
                return (bool)reader.Value;
            }

            public override void WriteJson(JsonWriter writer, bool value, JsonSerializer serializer) =>
                throw new NotSupportedException();
        }
    }
}
