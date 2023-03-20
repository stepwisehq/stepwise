import { MarkType } from "prosemirror-model";
import { ICacheContainer } from "./ProseCache";
import { observable } from "mobx";


export class MobxContainer implements ICacheContainer {
    activeMarks: Map<MarkType, boolean> = observable.map(new Map(), {deep: false})
}