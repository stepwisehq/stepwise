import { Schema } from 'prosemirror-model';
import { encode } from '@msgpack/msgpack';
import { applyCommitJSON } from '@stepwisehq/prosemirror-collab-commit/apply-commit';
export function mapCommit(_req) {
    const { version, schema: SchemaSpec, doc, commits, commit } = JSON.parse(_req);
    const schema = new Schema(SchemaSpec);
    const mappedCommit = applyCommitJSON(version, schema, doc, commits, commit);
    return JSON.stringify(mappedCommit);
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
export function callSync() {
    return true;
}
//# sourceMappingURL=index.js.map