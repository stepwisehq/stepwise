using System;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

using DotNext;
using DotNext.Text.Json;
using Json.More;

using StepWise.Prose.Collections;

namespace StepWise.Prose.Model;

public class Attrs : Dictionary<string, JsonNode?> {
    public static bool CompareDeep(Attrs a, Attrs b) {
        if (a == b) return true;

        // Check for matching keys first.
        foreach (var (key, _) in a) if (!b.ContainsKey(key)) return false;
        foreach (var (key, _) in b) if (!a.ContainsKey(key)) return false;

        // Do basic reference equality check.
        if (a.Select(kv => kv.Key).All(k => a[k] == b[k])) return true;
        // Do deep equality check.
        if (a.Select(kv => kv.Key).All(k => JsonNodeEqualityComparer.Instance.Equals(a[k], b[k]))) return true;

        return false;
    }
}

public class AttributeList : Dictionary<string, Attribute> {
    public static AttributeList FromSpecList(Dictionary<string, AttributeSpec> specList) {
        var attrList = new AttributeList();
        foreach (var (name, spec) in specList) {
            attrList[name] = new Attribute(spec);
        }
        return attrList;
    }

    public Attrs? DefaultAttrs() {
        var defaultAttrs = new Attrs();
        foreach (var (name, attr) in this) {
            if (!attr.HasDefault) return null;
            defaultAttrs[name] = attr.Default;
        }
        return defaultAttrs;
    }
}

public class AttributeSpec {
    [JsonConverter(typeof(OptionalConverterFactory))]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public Optional<JsonNode> Default { get; init; }
}

public class Attribute {
    public bool HasDefault { get; init; }
    public JsonNode? Default { get; init; }
    public bool IsRequired => !HasDefault;

    public Attribute(AttributeSpec spec) {
        HasDefault =  !spec.Default.IsUndefined;
        Default = HasDefault ? spec.Default.Value : null;
    }
}

public enum WhiteSpace {
    Pre,
    Normal
}

public class NodeSpec {
    public string? Content { get; init; }
    public string? Marks { get; init; }
    public string? Group { get; init; }
    public bool? Inline { get; init; }
    public bool? Atom { get; init; }
    public Dictionary<string, AttributeSpec>? Attrs { get; init; }
    public bool? Selectable { get; init; }
    public bool? Draggable { get; init; }
    public bool? Code { get; init; }
    public WhiteSpace? Whitespace { get; init; }
    public bool? DefiningAsContext { get; init; }
    public bool? DefiningForContext { get; init; }
    public bool? Defining { get; init; }
    public bool? Isolating { get; init; }
}


public class NodeType {
    public string Name { get; init; }

    public List<string> Groups { get; init; }
    public AttributeList Attrs { get; init; }
    public NodeSpec Spec { get; init; }
    public Attrs? DefaultAttrs { get; init; }



    public NodeType(
        string name,
        Schema schema,
        NodeSpec spec
    ) {
        Name = name;
        Groups = spec.Group?.Split(' ').ToList() ?? new();
        Attrs = AttributeList.FromSpecList(spec.Attrs ?? new());
        DefaultAttrs = Attrs.DefaultAttrs();
        Spec = spec;
    }

    public bool InlineContent { get; init; }
    public bool IsBlock { get; init; }
    public bool IsText { get; init; }

    public bool IsInline => !IsBlock;
    public bool IsTextBlock => IsBlock && InlineContent;
    public bool IsLeaf => ContentMatch == ContentMatch.Empty;
    public bool IsAtom => IsLeaf || (Spec.Atom ?? false);

    public ContentMatch ContentMatch { get; init; }

    public List<MarkType>? MarkSet { get; init; }

    public WhiteSpace WhiteSpace => Spec.Whitespace ?? (Spec.Code ?? false ? WhiteSpace.Pre : WhiteSpace.Normal);

    public bool HasRequiredAttrs() {
        foreach (var (_, attr) in Attrs) if (attr.IsRequired) return true;
        return false;
    }

    public bool CompatibleContent(NodeType other) {
        return this == other || ContentMatch.Compatible(other.ContentMatch);
    }
}

public class MarkType {}

public class MarkSpec {
    public Dictionary<string, AttributeSpec>? Attrs { get; init; }
    public bool? InclusiveLeft { get; init; }
    public string? Excludes { get; init; }
    public string? Group { get; init; }
    public bool? Spanning { get; init; }
}

public interface ISchemaSpec {
    public OrderedDictionary<string, NodeSpec> Nodes { get; init; }
    public OrderedDictionary<string, MarkSpec>? Marks { get; }
    public string? TopNode { get; init; }
}

public class SchemaSpec: ISchemaSpec {
    public required OrderedDictionary<string, NodeSpec> Nodes { get; init; }
    public OrderedDictionary<string, MarkSpec>? Marks { get; init; }
    public string? TopNode { get; init; }
}

public class Schema {
    public ActiveSchemaSpec Spec { get; init; }
    public Dictionary<string, NodeType> Nodes{ get; init; }
    public Dictionary<string, MarkType> Marks { get; init; }

    public class ActiveSchemaSpec : ISchemaSpec {
        public required OrderedDictionary<string, NodeSpec> Nodes { get; init; }
        public required OrderedDictionary<string, MarkSpec> Marks { get; init; }
        public string? TopNode { get; init; }
    }

    public Schema(SchemaSpec spec) {
        Spec = new ActiveSchemaSpec {
            Nodes = spec.Nodes,
            Marks = spec.Marks ?? new(),
            TopNode = spec.TopNode
        };

        Nodes = NodeType.Compile(Spec.Nodes, this);
        // Marks = ;


    }
}


public static class NullableExtensions {
    public static bool AsBool(this bool? b) => b ?? false;
}