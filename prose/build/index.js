import { EditorState } from 'prosemirror-state';
import { Schema } from 'prosemirror-model';
import { encode } from '@msgpack/msgpack';
console.log('foo');
const schema = new Schema({
    nodes: {
        text: {},
        doc: { content: "text*" }
    }
});
export async function foo(str) {
    return encode({ foo: str });
}
export async function main() {
    const state = EditorState.create({ schema });
    return encode(state.toJSON());
}
