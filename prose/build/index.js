import { Schema } from 'prosemirror-model';
import { encode } from '@msgpack/msgpack';
import { applyCommitJSON } from '@stepwisehq/prosemirror-collab-commit/apply-commit';
export function mapCommitSteps(version, schemaSpec, doc, commits, commit) {
    const schema = new Schema(schemaSpec);
    const mappedCommit = applyCommitJSON(version, schema, doc, commits, commit);
    return mappedCommit;
}
export async function fooAsync(str) {
    return encode({ foo: str });
}
export function foo(str) {
    return encode({ fizz: str });
}
export async function main() {
    return encode({ foo: 'bar' });
}
