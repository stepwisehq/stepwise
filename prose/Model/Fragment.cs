namespace StepWise.Prose.Model;

public class Fragment {
    public List<Node> Content { get; init; }
    public int? Size { get; init; }

    public Fragment(List<Node> content, int? size = null) {
        Content = new List<Node>();
        Size = size;
        if (size is null) {
            foreach (var node in content)
                Size += node.NodeSize;
        }
    }
}