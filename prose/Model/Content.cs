using System.Data;
using System.Text.RegularExpressions;
using OneOf;
using OneOf.Types;

namespace StepWise.Prose.Model;

public record MatchEdge(NodeType type, ContentMatch next);

public class ContentMatch {
    public static ContentMatch Empty { get; } = new(true);

    public List<MatchEdge> Next { get; init; } = new();
    public List<OneOf<NodeType, List<NodeType>, None>> WrapCache { get; init; } = new();
    public bool ValidEnd { get; init; }

    public ContentMatch(bool validEnd) {
        ValidEnd = validEnd;
    }

    // static ContentMatch Parse(string _string, Dictionary<string, NodeType> nodeTypes) {
    //     var stream = new TokenStream(_string, nodeTypes);
    //     if (stream.Next is null) return ContentMatch.Empty;

    //     return
    // }
}

public partial class TokenStream {
    [GeneratedRegex(@"\s*(?=\b|\W|$)", RegexOptions.IgnoreCase, "en-US")]
    private static partial Regex TokenSplitRegex();

    private readonly string _string;
    public Dictionary<string, NodeType> NodeTypes { get; }

    public bool? Inline { get; init; }
    public int Pos { get; set; }
    public List<string> Tokens { get; init; }


    public TokenStream(string _string, Dictionary<string, NodeType> nodeTypes) {
        this._string = _string;
        NodeTypes = nodeTypes;
        Tokens = TokenSplitRegex().Split(_string).ToList();
        if (Tokens.Last() == string.Empty) Tokens.RemoveAt(Tokens.Count - 1);
        if (Tokens.First() == string.Empty) Tokens.RemoveAt(0);
    }

    public string? Next => Pos < Tokens.Count ? Tokens[Pos] : null;

    public bool Eat(string token) {
        if (Next == token) {
            Pos++;
            return true;
        }
        return false;
    }

    public void Err(string msg) {
        throw new SyntaxException($"{msg} (in content expression '{_string}')");
    }
}


public class SyntaxException : Exception {
    public SyntaxException() {}
    public SyntaxException(string message) : base(message) {}
    public SyntaxException(string message, Exception inner) : base(message, inner) {}
}
