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
            /** Stored marks of [..] means use stored marks */
            if (state.storedMarks) {
                state.storedMarks.forEach( (mark) => newActiveMarks.add(mark.type))
            /** Undefined or Null means surrounding marks carry forward */
            } else {
                $from.marks().forEach( (mark) => newActiveMarks.add(mark.type))
            }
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

        console.log(newActiveMarks)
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
                    cache.updateFromState(newState)

                return cache
            }
        }
    })
}