using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.Serialization;
using UnityEngine.Scripting;

namespace AdaptySDK
{
    /// <summary>
    /// Something the user did in a flow view, reported through
    /// <c>FlowViewDidPerformAction</c>. Nothing is done for you — a close does not dismiss the
    /// view.
    /// </summary>
    [DataContract]
    [Preserve]
    public sealed class AdaptyUIUserAction
    {
        private AdaptyUIUserAction() { }

        /// <summary>
        /// Which action it was.
        /// </summary>
        [DataMember(Name = "type", IsRequired = true)]
        public AdaptyUIUserActionType Type;

        /// <summary>
        /// What the action carries: the URL for <see cref="AdaptyUIUserActionType.OpenUrl"/>, the flow's
        /// own identifier for <see cref="AdaptyUIUserActionType.Custom"/>. Null for the rest.
        /// </summary>
        [DataMember(Name = "value")]
        public string Value;

        /// <summary>
        /// Where the flow asked for the URL to open. Set for
        /// <see cref="AdaptyUIUserActionType.OpenUrl"/> only.
        /// </summary>
        [DataMember(Name = "open_in")]
        public AdaptyWebPresentation? OpenIn;

        [DataMember(Name = "arguments")]
        [Newtonsoft.Json.JsonConverter(typeof(Serialization.AdaptyConverterLooseJson))]
        private readonly Dictionary<string, object> _Arguments;

        /// <summary>
        /// The object the flow's script passed with a <see cref="AdaptyUIUserActionType.Custom"/>
        /// action. Null when it passed none, and for every other action. Numbers arrive as
        /// <see cref="double"/>, objects as dictionaries, arrays as lists.
        /// </summary>
        /// <remarks>
        /// A key whose value is null may be missing altogether: iOS drops null fields of objects,
        /// while a null inside an array keeps its place.
        /// </remarks>
        [Preserve]
        public IReadOnlyDictionary<string, object> Arguments { get; private set; }

        [Preserve]
        [OnDeserialized]
        private void OnDeserialized(StreamingContext context) =>
            Arguments = _Arguments == null ? null : new ReadOnlyDictionary<string, object>(_Arguments);

        /// <summary>
        /// A description for logs and the debugger. The format is not part of the contract —
        /// read the members rather than parsing it.
        /// </summary>
        public override string ToString() =>
            $"{nameof(Type)}: {Type}, " +
            $"{nameof(Value)}: {Value}, " +
            $"{nameof(OpenIn)}: {OpenIn}, " +
            $"{nameof(Arguments)}: " +
            (Arguments == null
                ? "null"
                : "{" + string.Join(", ", Arguments.Select(kv => $"{kv.Key}: {kv.Value}")) + "}");
    }
}
