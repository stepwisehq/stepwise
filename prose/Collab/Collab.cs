
using StepWise.Prose;
using StepWise.Prose.Model;
using StepWise.Prose.Transform;


namespace StepWise.Prose.Collab;

public record CommitRec(
    int Version,
    string Ref,
    List<Step> Steps
);

public static class Collab {

    // public static (Node, CommitRec) ApplyCommit(DocMaterial doc, )

    public static (Node, CommitRec) ApplyCommit(int version, Node doc, List<CommitRec> commits, CommitRec commit) {
        var steps = commits.Aggregate((List<Step>) new(), (steps, c) => steps.Concat(c.Steps).ToList());
        var map = new Mapping(steps.Select(s => s.GetMap()).ToList());

        var mappedSteps = commit.Steps.Select(s => s.Map(map)).Where(s => s != null).ToList();

        var tr = new Prose.Transform.Transform(doc);

        foreach (var step in mappedSteps) {
            var mappedStep = step!.Map(tr.Mapping)!;
            tr.MaybeStep(mappedStep);
        }

        CommitRec mappedCommit = new(version + 1, commit.Ref, tr.Steps);
        return (tr.Doc, mappedCommit);
    }

//     export function applyCommitJSON(version: number, schema: Schema, docJSON: NodeJSON, commitsJSON: CommitJSON[], commitJSON: CommitJSON) {
//     const doc = Node.fromJSON(schema, docJSON)
//     const state = EditorState.create({schema, doc})

//     const commits = commitsJSON.map(c => Commit.FromJSON(schema, c))
//     const commit = Commit.FromJSON(schema, commitJSON)

//     const steps = commits.reduce((steps, c) => steps = steps.concat(c.steps), [] as Step[])

//     const map = new Mapping(steps.map(s => s.getMap()))

//     const mappedSteps: Step[] = commit.steps.map(s => s.map(map)).filter(s => !!s) as Step[]

//     const tr = state.tr

//     for (let step of mappedSteps) {
//       step = step.map(tr.mapping)!
//       /** Remember steps may no longer be valid after mapping and could thus be deterministically dropped! */
//       const result = tr.maybeStep(step)
//     }

//     const newState = state.apply(tr)
//     const appliedCommit = new Commit(version + 1, commit.ref, tr.steps)

//     return {
//       docJSON: newState.doc.toJSON() as NodeJSON,
//       commitJSON: appliedCommit.toJSON()
//     }
// }

// export function schemaToJson(schema: Schema) {
//     const spec = {
//         nodes: {} as {[key: string]: any},
//         marks: {} as {[key: string]: any},
//       }

//     schema.spec.nodes.forEach((key, value) => spec.nodes[key] = value)
//     schema.spec.marks.forEach((key, value) => spec.marks[key] = value)

//     return spec as SchemaSpec
// }

// export function schemaSerialize(schema: Schema) {
//     return JSON.stringify(schemaToJson(schema))
// }
}