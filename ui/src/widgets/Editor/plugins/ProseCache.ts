import { MarkType } from "prosemirror-model"
import { EditorState, Plugin, PluginKey } from "prosemirror-state"


export interface ICacheContainer {
    activeMarks: Map<MarkType, boolean>
}

export class CacheState {
    obj: ICacheContainer


    constructor(obj: ICacheContainer) {
        this.obj = obj
    }

    updateFromState(state: EditorState) {
        console.time('UpdateCache')
        this.getActiveMarks(state)
        console.timeEnd('UpdateCache')
    }

    getActiveMarks(state: EditorState) {
        const {activeMarks} = this.obj
        const {$from, empty, ranges} = state.selection

        const newActiveMarks = new Set<MarkType>()

        if (empty) {
            $from.marks().forEach( (mark) => newActiveMarks.add(mark.type))
        } else {
            ranges.forEach((range) => {
                state.doc.nodesBetween(range.$from.pos, range.$to.pos, (node) => {
                    node.marks.forEach( (mark) => newActiveMarks.add(mark.type))
                })
            })
        }

        newActiveMarks.forEach( (mark) => activeMarks.set(mark, true))
        activeMarks.forEach( (_, markType) => {
            if (!newActiveMarks.has(markType)) activeMarks.delete(markType)
        })
    }
}

export const cacheKey = new PluginKey<CacheState>("cache")


export interface CacheConfig {
    container: ICacheContainer
}

export function cache(config: CacheConfig): Plugin<CacheState> {
    return new Plugin({
        key: cacheKey,

        state: {
            init: () => new CacheState(config.container),
            apply(tr, cache, oldState, newState) {
                if (tr.docChanged || oldState.selection != newState.selection)
                    cache.updateFromState(newState)

                return cache
            }
        }
    })
}