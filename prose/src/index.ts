import { EditorState } from 'prosemirror-state'
import { Node, Schema, SchemaSpec } from 'prosemirror-model'
import {Mapping, Step} from "prosemirror-transform"

import { encode } from '@msgpack/msgpack'


import { CommitJSON, NodeJSON } from '@stepwisehq/prosemirror-collab-commit/collab-commit'
import { applyCommitJSON } from '@stepwisehq/prosemirror-collab-commit/apply-commit'

export function mapCommitSteps(version: number, schemaSpec: SchemaSpec, doc: NodeJSON, commits: CommitJSON[], commit: CommitJSON) {
  const schema = new Schema(schemaSpec)

  const mappedCommit = applyCommitJSON(version, schema, doc, commits, commit)

  return mappedCommit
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