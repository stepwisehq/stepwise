import { EditorState } from 'prosemirror-state';
import { Node, Schema } from 'prosemirror-model';
import { encode } from '@msgpack/msgpack';
import { Commit } from '@stepwisehq/prosemirror-collab-commit/collab-commit';
import { applyCommitJSON } from '@stepwisehq/prosemirror-collab-commit/apply-commit';
const SchemaMap = new Map();
export function registerSchema(req) {
    const dto = JSON.parse(req);
    SchemaMap.set(dto.schemaName, new Schema(dto.schema));
}
export function mapCommit(_req) {
    const { version, schema: schemaName, docMaterial, commits, commit } = JSON.parse(_req);
    const schema = SchemaMap.get(schemaName);
    if (!schema)
        throw Error(`Schema [${schemaName}] not registered!`);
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
export function echo(message) {
    return JSON.stringify({ foo: message });
}
export function callSync() {
    return true;
}
function constructDocument(schema, { baseDoc, commits }) {
    const schemaCommits = commits.map(c => Commit.FromJSON(schema, c));
    let state = EditorState.create({ schema, doc: Node.fromJSON(schema, baseDoc) });
    const steps = schemaCommits.reduce((steps, c) => steps = steps.concat(c.steps), []);
    steps.forEach(s => state = state.apply(state.tr.step(s)));
    return state.doc.toJSON();
}
//# sourceMappingURL=index.js.map