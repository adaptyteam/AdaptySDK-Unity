using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AdaptySDK.Serialization
{
    /// <summary>
    /// Reads the JSON the contract does not type into plain
    /// <see cref="Dictionary{TKey,TValue}"/> and <see cref="List{T}"/> values, with every number as
    /// <see cref="double"/>.
    /// </summary>
    /// <remarks>
    /// Newtonsoft would hand back <c>JObject</c> / <c>JArray</c> and <c>long</c>. Three of the
    /// payloads this serves are public API that gave a CLR graph of doubles in 3.x, and the fourth,
    /// a custom action's arguments, matches the analytic event's params beside it. Each route
    /// follows from how the payload arrives:
    /// <list type="bullet">
    /// <item><c>AdaptyProfile.CustomAttributes</c> and <c>AdaptyUIUserAction.Arguments</c> are
    /// members and name this converter in a <c>[JsonConverter]</c> of their own - which is why the
    /// type needs <c>[Preserve]</c>, since Newtonsoft then constructs it by reflection;</item>
    /// <item><c>AdaptyRemoteConfig.Dictionary</c> is a string parsed on demand, through
    /// <c>AdaptyJson.DeserializeRemoteConfigDictionary</c>;</item>
    /// <item>the analytic event's <c>params</c> is a sub-token the dispatcher reads, through
    /// <c>AdaptyJson.CreateSerializerFor</c>, which covers every <c>Required</c> and
    /// <c>Optional</c> rather than that one event.</item>
    /// </list>
    /// It is not in the shared settings, so any other bare <c>object</c> keeps Newtonsoft's own
    /// shapes. The shared routes ask <see cref="CanConvert"/> what counts as loose - it is the only
    /// place the type list is written down. Verified to behave the same way on IL2CPP.
    /// </remarks>
    [UnityEngine.Scripting.Preserve]
    internal sealed class AdaptyConverterLooseJson : JsonConverter
    {
        /// <summary>
        /// Shared because every route to it has to agree on what "loose" means, and the converter
        /// holds no state.
        /// </summary>
        internal static readonly AdaptyConverterLooseJson Instance = new AdaptyConverterLooseJson();

        public override bool CanConvert(Type objectType) =>
            objectType == typeof(object)
            || objectType == typeof(IDictionary<string, object>)
            || objectType == typeof(Dictionary<string, object>)
            || objectType == typeof(IList<object>)
            || objectType == typeof(List<object>);

        public override bool CanWrite => false;

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) =>
            throw new NotSupportedException();

        public override object ReadJson(
            JsonReader reader,
            Type objectType,
            object existingValue,
            JsonSerializer serializer
        ) => Convert(JToken.Load(reader));

        private static object Convert(JToken token)
        {
            switch (token.Type)
            {
                case JTokenType.Object:
                    var map = new Dictionary<string, object>();
                    foreach (var property in (JObject)token)
                    {
                        map[property.Key] = Convert(property.Value);
                    }
                    return map;

                case JTokenType.Array:
                    var list = new List<object>();
                    foreach (var item in (JArray)token)
                    {
                        list.Add(Convert(item));
                    }
                    return list;

                case JTokenType.Integer:
                case JTokenType.Float:
                    return token.Value<double>();

                case JTokenType.Boolean:
                    return token.Value<bool>();

                case JTokenType.Null:
                case JTokenType.Undefined:
                    return null;

                default:
                    return token.Value<string>();
            }
        }
    }
}
