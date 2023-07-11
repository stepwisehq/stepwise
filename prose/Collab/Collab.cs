
using StepWise.Prose;
using StepWise.Prose.Collections;
using StepWise.Prose.Model;
using StepWise.Prose.Transform;


namespace StepWise.Prose.Collab;

public record CommitRec(
    int Version,
    string Ref,
    List<Step> Steps
) : ICommit;

public static class Collab {

    public static (DocMaterial, CommitRec) ApplyCommit(DocMaterial material, List<CommitRec> commits, CommitRec commit) {
        var steps = material.Commits.Aggregate((List<Step>) new(), (steps, c) => steps.Concat(c.Steps).ToList());
        var tr = new Transform.Transform(material.BaseDoc);
        steps.ForEach(s => tr.Step(s));
        var (doc, mappedCommit) = ApplyCommit(material.Version, tr.Doc, commits, commit);

        return (
            material with {
                Version = mappedCommit.Version,
                BaseDoc = doc,
                Commits = new()
            },
            mappedCommit
        );
    }

    public static (Node, CommitRec) ApplyCommit(int version, Node doc, List<CommitRec> commits, CommitRec commit) {
        var newSteps = commits.Aggregate((List<Step>) new(), (steps, c) => steps.Concat(c.Steps).ToList());
        var newStepMap = new Mapping(newSteps.Select(s => s.GetMap()).ToList());

        var commitSteps = commit.Steps;
        var mapping = new Mapping(commitSteps.Select(s => s.GetMap()).ToList()).Invert();
        mapping.AppendMapping(newStepMap);

        var tr = new Prose.Transform.Transform(doc);

        for (int i = 0, mapFrom = commitSteps.Count; i < commitSteps.Count; i++) {
            var step = commitSteps[i];
            var sliced = mapping.Slice(mapFrom);
            var mapped = step!.Map(sliced)!;
            mapFrom--;
            if (mapped is not null && tr.MaybeStep(mapped).Failed is null) {
                // @ts-ignore
                mapping.AppendMapping(new (tr.Mapping.Maps.Slice(tr.Steps.Count - 1)));
                mapping.SetMirror(mapFrom, mapping.Maps.Count - 1);
            }
        }

        version++;
        CommitRec mappedCommit = new(version, commit.Ref, tr.Steps);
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