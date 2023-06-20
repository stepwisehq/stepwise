import { Schema, Node, SchemaSpec } from "prosemirror-model"
import { EditorState } from "prosemirror-state"
import { Mapping, Step } from "prosemirror-transform"
import { Commit, CommitJSON, NodeJSON } from "./collab-commit.js"

/**
 * Maps a JSON commit forward through commits newer than commit version. Attempts to apply steps and drops
 * any that fail. This version takes all plain JSON arguments.
 * @param version Current document version
 * @param schema Document schema
 * @param doc Current document
 * @param commitsJSON Commits since the commit base version
 * @param commitJSON Commit to apply forward
 * @returns New doc and mapped commit with the version set to next and steps mapped forward.
 */
export function applyCommitJSON(version: number, schema: Schema, docJSON: NodeJSON, commitsJSON: CommitJSON[], commitJSON: CommitJSON) {
    const doc = Node.fromJSON(schema, docJSON)
    const state = EditorState.create({schema, doc})

    const commits = commitsJSON.map(c => Commit.FromJSON(schema, c))
    const commit = Commit.FromJSON(schema, commitJSON)

    const steps = commits.reduce((steps, c) => steps = steps.concat(c.steps), [] as Step[])

    const map = new Mapping(steps.map(s => s.getMap()))

    const mappedSteps: Step[] = commit.steps.map(s => s.map(map)).filter(s => !!s) as Step[]

    const tr = state.tr

    for (let step of mappedSteps) {
      step = step.map(tr.mapping)!
      /** Remember steps may no longer be valid after mapping and could thus be deterministically dropped! */
      const result = tr.maybeStep(step)
    }

    const newState = state.apply(tr)
    const appliedCommit = new Commit(version + 1, commit.ref, tr.steps)

    return {
      docJSON: newState.doc.toJSON() as NodeJSON,
      commitJSON: appliedCommit.toJSON()
    }
}

export function schemaToJson(schema: Schema) {
    const spec = {
        nodes: {} as {[key: string]: any},
        marks: {} as {[key: string]: any},
      }

    schema.spec.nodes.forEach((key, value) => spec.nodes[key] = value)
    schema.spec.marks.forEach((key, value) => spec.marks[key] = value)

    return spec as SchemaSpec
}

export function schemaSerialize(schema: Schema) {
    return JSON.stringify(schemaToJson(schema))
}