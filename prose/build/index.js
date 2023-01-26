import { EditorState } from 'prosemirror-state';
import { Schema } from 'prosemirror-model';
import { encode } from '@msgpack/msgpack';
const schema = new Schema({
    nodes: {
        text: {},
        doc: { content: "text*" }
    }
});
export async function foo() {
    return encode({ foo: 'bar' });
}
export async function main() {
    const state = EditorState.create({ schema });
    return state.toJSON();
}
