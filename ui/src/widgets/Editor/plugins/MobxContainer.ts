import { MarkType, Node, NodeType } from "prosemirror-model";
import { ICacheContainer } from "./ProseCache";
import { action, observable } from "mobx";


export class MobxContainer implements ICacheContainer {
    activeMarks: Map<MarkType, boolean> = observable.map(new Map(), {deep: false})
    activeNodes: Map<NodeType, boolean> = observable.map(new Map(), {deep: false})
    containingNodes: Map<Node, boolean> = observable.map(new Map(), {deep: false})
    containingNodeTypes: Map<NodeType, boolean> = observable.map(new Map(), {deep: false})

    runInAction(fn: () => void) {
        action(fn)()
    }
}