import { Schema, Node } from "prosemirror-model"
import { EditorState } from "prosemirror-state"
import { Mapping, Step } from "prosemirror-transform"
import { Commit, CommitJSON } from "./collab-commit.js"

/**
 * Maps a JSON commit forward through commits newer than commit version. Attempts to apply steps and drops
 * any that fail. This version takes all plain JSON arguments.
 * @param version Current document version
 * @param schema Document schema
 * @param doc Current document
 * @param commitsJSON Commits since the commit base version
 * @param commitJSON Commit to apply forward
 * @returns A commit JSON with the version set to next and steps mapped forward.
 */
export function applyCommitJSON(version: number, schema: Schema, doc: Node, commitsJSON: CommitJSON[], commitJSON: CommitJSON) {
    const state = EditorState.create({schema, doc})

    const commits = commitsJSON.map(c => Commit.FromSpec(schema, c))
    const commit = Commit.FromSpec(schema, commitJSON)

    const steps = commits.reduce((steps, c) => steps = steps.concat(c.steps), [] as Step[])

    const map = new Mapping(steps.map(s => s.getMap()))

    const mappedSteps: Step[] = commit.steps.map(s => s.map(map)).filter(s => !!s) as Step[]

    const tr = state.tr

    
    for (let step of mappedSteps) {
      step = step.map(tr.mapping)!
      /** Remember steps may no longer be valid after mapping and could thus be deterministically dropped! */
      const result = tr.maybeStep(step)
    }

    const appliedCommit = new Commit(version + 1, commit.ref, tr.steps)

    return appliedCommit.toJSON()
}