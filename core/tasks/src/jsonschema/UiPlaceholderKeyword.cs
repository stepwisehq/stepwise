using System.Text.Json;
using System.Text.Json.Serialization;
using Json.Schema;
using Json.Schema.Generation;


namespace StepWise.Orchestration.Tasks.Json;


[JsonSerializable(typeof(UiPlaceholderKeyword))]
[JsonSerializable(typeof(string))]
public partial class UiPlaceholderSerializationContext : JsonSerializerContext;

[SchemaKeyword(Name)]
[JsonConverter(typeof(UiPlaceholderKeywordJsonConverter))]
public class UiPlaceholderKeyword : IJsonSchemaKeyword {
    public const string Name = "ui:placeholder";
    public string Value { get; }

    public UiPlaceholderKeyword(string value) {
        Value = value ?? throw new ArgumentNullException(nameof(value));
    }

    public KeywordConstraint GetConstraint(SchemaConstraint schemaConstraint, IReadOnlyList<KeywordConstraint> localConstraints, EvaluationContext context) =>
        KeywordConstraint.SimpleAnnotation(Name, Value);
}

public sealed class UiPlaceholderKeywordJsonConverter : WeaklyTypedJsonConverter<UiPlaceholderKeyword> {
    public override UiPlaceholderKeyword Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("Expected string");

        var str = reader.GetString()!;

        return new UiPlaceholderKeyword(str);
    }

    public override void Write(Utf8JsonWriter writer, UiPlaceholderKeyword value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Value);
}

[AttributeUsage(AttributeTargets.Property)]
public class UiPlaceholderAttribute : ConditionalAttribute, IAttributeHandler {
    public string Placeholder { get; }

    public UiPlaceholderAttribute(string placeholder) {
        Placeholder = placeholder;
    }

    void IAttributeHandler.AddConstraints(SchemaGenerationContextBase context, Attribute attribute) =>
        context.Intents.Add(new UiPlaceholderIntent(Placeholder));
}

public class UiPlaceholderIntent : ISchemaKeywordIntent
{
    public string Value { get; set; }

    public UiPlaceholderIntent(string value) {
        Value = value;
    }

    public void Apply(JsonSchemaBuilder builder) => builder.Add(new UiPlaceholderKeyword(Value));
}