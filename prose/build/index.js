import { EditorState } from 'prosemirror-state';
import { Node, Schema } from 'prosemirror-model';
import { encode } from '@msgpack/msgpack';
import { Commit } from '@stepwisehq/prosemirror-collab-commit/collab-commit';
import { applyCommitJSON } from '@stepwisehq/prosemirror-collab-commit/apply-commit';
function constructDocument(schema, { baseDoc, commits }) {
    const schemaCommits = commits.map(c => Commit.FromJSON(schema, c));
    let state = EditorState.create({ schema, doc: Node.fromJSON(schema, baseDoc) });
    const steps = schemaCommits.reduce((steps, c) => steps = steps.concat(c.steps), []);
    steps.forEach(s => state = state.apply(state.tr.step(s)));
    return state.doc.toJSON();
}
export function mapCommit(_req) {
    const { version, schema: SchemaSpec, docMaterial, commits, commit } = JSON.parse(_req);
    const schema = new Schema(SchemaSpec);
    const doc = constructDocument(schema, docMaterial);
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