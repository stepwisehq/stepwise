import { EditorState } from 'prosemirror-state'
import { Node, Schema, SchemaSpec } from 'prosemirror-model'
import {Mapping, Step} from "prosemirror-transform"

import { encode } from '@msgpack/msgpack'


import { Commit, CommitJSON, NodeJSON } from '@stepwisehq/prosemirror-collab-commit/collab-commit'
import { applyCommitJSON } from '@stepwisehq/prosemirror-collab-commit/apply-commit'

interface DocMaterial {
  version: number,
  baseDoc: NodeJSON,
  commits: CommitJSON[]
}

interface RegisterSchemaDto {
  schemaName: string,
  schema: SchemaSpec
}

interface MapCommitDto {
  version: number,
  schema: string,
  docMaterial: DocMaterial,
  commits: CommitJSON[],
  commit: CommitJSON,
}

const SchemaMap = new Map<string, Schema>()

export function registerSchema(req: string) {
  const dto = JSON.parse(req) as RegisterSchemaDto

  SchemaMap.set(dto.schemaName, new Schema(dto.schema))
}

export function mapCommit(_req: string) {
  const {version, schema: schemaName, docMaterial, commits, commit} = JSON.parse(_req) as MapCommitDto

  const schema = SchemaMap.get(schemaName)

  if (!schema) throw Error(`Schema [${schemaName}] not registered!`)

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

export function echo(message: string) {
    return JSON.stringify({foo: message})
}

export function callSync() {
  return true
}


function constructDocument(schema: Schema, {baseDoc, commits}: DocMaterial): NodeJSON {
  const schemaCommits = commits.map(c => Commit.FromJSON(schema, c))

  let state = EditorState.create({schema, doc: Node.fromJSON(schema, baseDoc)})

  const steps = schemaCommits.reduce((steps, c) => steps = steps.concat(c.steps), [] as Step[])

  steps.forEach(s => state = state.apply(state.tr.step(s)))

  return state.doc.toJSON()
}