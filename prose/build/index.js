import { EditorState } from 'prosemirror-state';
import { Schema } from 'prosemirror-model';
import { encode } from '@msgpack/msgpack';
import { receiveCommitTransaction } from '@stepwisehq/prosemirror-collab-commit/collab-commit';
const schema = new Schema({
    nodes: {
        text: {},
        doc: { content: "text*" }
    }
});
export async function foo(str) {
    console.log(receiveCommitTransaction);
    return encode({ foo: str });
}
export async function main() {
    const state = EditorState.create({ schema });
    return encode(state.toJSON());
}
