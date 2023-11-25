using System.Text.Json;
using System.Text.Json.Nodes;

namespace StepWise.Json.Extensions;


public static class JsonExtensions {
    public static JsonNode LiftTypeDiscriminator(this JsonNode node, string discriminatorName = "$type") {
        switch ( node ) {
            case JsonArray array:
            {
                foreach ( var subNode in array )
                    subNode?.LiftTypeDiscriminator(discriminatorName);
                break;
            }
            case JsonObject obj:
            {
                if ( obj.Count == 0 || obj.First().Key == discriminatorName )
                    break;

                var sorted = obj.OrderBy(kv => kv.Key != discriminatorName).ToList();
                obj.Clear();

                foreach ( var (propName, propNode) in sorted ) {
                    if ( propNode != null )
                        propNode.LiftTypeDiscriminator(discriminatorName);
                    obj.Add(propName, propNode);
                }
                break;
            }
        }
        return node;
    }

    public static JsonNode? ToJsonNode(this JsonElement element) {
        return JsonSerializer.SerializeToNode(element);
    }
}