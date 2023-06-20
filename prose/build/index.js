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
export function snapshot(_req) {
    const req = JSON.parse(_req);
    const resp = _snapshot(req);
    return JSON.stringify(resp);
}
export function mapCommit(_req) {
    const req = JSON.parse(_req);
    const { commitJSON } = _mapCommit(req);
    return JSON.stringify(commitJSON);
}
export function mapCommitWithSnapshot(_req) {
    const req = JSON.parse(_req);
    const { docJSON, commitJSON } = _mapCommit(req);
    return JSON.stringify({
        docMaterial: {
            version: commitJSON.version,
            baseDoc: docJSON,
            commits: []
        },
        commit: commitJSON
    });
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
function _mapCommit(req) {
    const { version, schema: schemaName, docMaterial, commits, commit } = req;
    const schema = SchemaMap.get(schemaName);
    if (!schema)
        throw Error(`Schema [${schemaName}] not registered!`);
    const doc = constructDocument(schema, docMaterial);
    return applyCommitJSON(version, schema, doc, commits, commit);
}
function _snapshot(req) {
    const { docMaterial, schema: schemaName } = req;
    const lastCommit = docMaterial.commits.at(-1);
    if (!lastCommit)
        throw Error('No commits to snapshot!');
    const schema = SchemaMap.get(schemaName);
    if (!schema)
        throw Error(`Schema [${schemaName}] not registered!`);
    const doc = constructDocument(schema, docMaterial);
    const resp = {
        version: lastCommit.version,
        baseDoc: doc,
        commits: []
    };
    return resp;
}
function constructDocument(schema, { baseDoc, commits }) {
    const schemaCommits = commits.map(c => Commit.FromJSON(schema, c));
    let state = EditorState.create({ schema, doc: Node.fromJSON(schema, baseDoc) });
    const steps = schemaCommits.reduce((steps, c) => steps = steps.concat(c.steps), []);
    steps.forEach(s => state = state.apply(state.tr.step(s)));
    return state.doc.toJSON();
}
//# sourceMappingURL=index.js.map