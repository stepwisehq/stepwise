import { EditorState } from 'prosemirror-state'
import { Node, Schema, SchemaSpec } from 'prosemirror-model'
import {Mapping, Step} from "prosemirror-transform"

import { encode } from '@msgpack/msgpack'


import { Commit, CommitJSON, NodeJSON } from '@stepwisehq/prosemirror-collab-commit/collab-commit'
import { applyCommitJSON } from '@stepwisehq/prosemirror-collab-commit/apply-commit'

interface DocMaterial {
  baseDoc: NodeJSON,
  commits: CommitJSON[]
}

interface MapCommitReq {
  version: number,
  schema: SchemaSpec,
  docMaterial: DocMaterial,
  commits: CommitJSON[],
  commit: CommitJSON,
}

function constructDocument(schema: Schema, {baseDoc, commits}: DocMaterial): NodeJSON {
  const schemaCommits = commits.map(c => Commit.FromJSON(schema, c))

  let state = EditorState.create({schema, doc: Node.fromJSON(schema, baseDoc)})

  const steps = schemaCommits.reduce((steps, c) => steps = steps.concat(c.steps), [] as Step[])

  steps.forEach(s => state = state.apply(state.tr.step(s)))

  return state.doc.toJSON()
}

export function mapCommit(_req: string) {
  const {version, schema: SchemaSpec, docMaterial, commits, commit} = JSON.parse(_req) as MapCommitReq

  const schema = new Schema(SchemaSpec)

  const doc = constructDocument(schema, docMaterial)

  const mappedCommit = applyCommitJSON(version, schema, doc, commits, commit)

  return JSON.stringify(mappedCommit)
}

export async function fooAsync(str: string) {
    return encode({foo: str})
}

export function foo(str: string) {
  return encode({fizz: str})
}

export async function main() {
    return encode({foo: 'bar'})
}

export function callSync() {
  return true
}