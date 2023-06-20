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

interface SnapShotDto {
  docMaterial: DocMaterial,
  schema: string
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

export function snapshot(_req: string) {
  const req = JSON.parse(_req) as SnapShotDto

  const resp = _snapshot(req)

  return JSON.stringify(resp)
}

export function mapCommit(_req: string) {
  const req = JSON.parse(_req) as MapCommitDto

  const { commitJSON } = _mapCommit(req)

  return JSON.stringify(commitJSON)
}

export function mapCommitWithSnapshot(_req: string) {
  const req = JSON.parse(_req) as MapCommitDto

  const {
    docJSON,
    commitJSON
  } = _mapCommit(req)

  return JSON.stringify({
    docMaterial: {
      version: commitJSON.version,
      baseDoc: docJSON,
      commits: []
    },
    commit: commitJSON
  })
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


function _mapCommit(req: MapCommitDto) {
  const {version, schema: schemaName, docMaterial, commits, commit} = req

  const schema = SchemaMap.get(schemaName)

  if (!schema) throw Error(`Schema [${schemaName}] not registered!`)

  const doc = constructDocument(schema, docMaterial)

  return applyCommitJSON(version, schema, doc, commits, commit)
}

function _snapshot(req: SnapShotDto): DocMaterial {
  const { docMaterial, schema: schemaName } = req

  const lastCommit = docMaterial.commits.at(-1)
  if (!lastCommit) throw Error('No commits to snapshot!')

  const schema = SchemaMap.get(schemaName)
  if (!schema) throw Error(`Schema [${schemaName}] not registered!`)

  const doc = constructDocument(schema, docMaterial)

  const resp: DocMaterial = {
    version: lastCommit.version,
    baseDoc: doc,
    commits: []
  }

  return resp
}


function constructDocument(schema: Schema, {baseDoc, commits}: DocMaterial): NodeJSON {
  const schemaCommits = commits.map(c => Commit.FromJSON(schema, c))

  let state = EditorState.create({schema, doc: Node.fromJSON(schema, baseDoc)})

  const steps = schemaCommits.reduce((steps, c) => steps = steps.concat(c.steps), [] as Step[])

  steps.forEach(s => state = state.apply(state.tr.step(s)))

  return state.doc.toJSON()
}