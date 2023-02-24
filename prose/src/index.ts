import { EditorState } from 'prosemirror-state'
import { Node, Schema, SchemaSpec } from 'prosemirror-model'
import {Mapping, Step} from "prosemirror-transform"

import { encode } from '@msgpack/msgpack'


import { CommitJSON, NodeJSON } from '@stepwisehq/prosemirror-collab-commit/collab-commit'
import { applyCommitJSON } from '@stepwisehq/prosemirror-collab-commit/apply-commit'

interface MapCommitReq {
  version: number,
  schema: SchemaSpec,
  doc: NodeJSON,
  commits: CommitJSON[],
  commit: CommitJSON,
}

export function mapCommit(_req: string) {
  const {version, schema: SchemaSpec, doc, commits, commit} = JSON.parse(_req) as MapCommitReq

  const schema = new Schema(SchemaSpec)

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