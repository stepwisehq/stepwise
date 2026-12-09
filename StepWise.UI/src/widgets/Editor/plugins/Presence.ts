import { collabKey } from '@stepwisehq/prosemirror-collab-commit/collab-commit'
import { EditorState, Plugin, PluginKey } from 'prosemirror-state'
import { Mapping } from 'prosemirror-transform'
import { Decoration, DecorationSet } from 'prosemirror-view'
import './Presence.css'

export interface PresenceParticipant { sessionId: string; userId: string; name: string }
export interface PresenceRoster { revision: number; participants: PresenceParticipant[] }
export interface PresenceSelection { version: number; anchor: number; head: number }
export interface PresenceUpdate { sessionId: string; selection: PresenceSelection | null }
export type PresenceMeta =
    | { type: 'roster'; participants: PresenceParticipant[]; selfSessionId: string }
    | ({ type: 'selection' } & PresenceUpdate)
    | { type: 'reset' | 'refresh' }

interface Peer {
    participant: PresenceParticipant
    selection: PresenceSelection | null
    pending: PresenceSelection | null
}
interface PresenceState { peers: Map<string, Peer>; refresh: number }
export const presenceKey = new PluginKey<PresenceState>('presence')

export function presenceColor(userId: string): string {
    let hash = 0
    for (const character of userId) hash = (hash * 31 + character.charCodeAt(0)) | 0
    return `hsl(${((hash % 360) + 360) % 360} 65% 42%)`
}

function mapSelection(selection: PresenceSelection, mapping: Mapping): PresenceSelection {
    return { ...selection, anchor: mapping.map(selection.anchor), head: mapping.map(selection.head) }
}

function acceptSelection(peer: Peer, selection: PresenceSelection, state: EditorState): Peer {
    const collab = collabKey.getState(state)
    if (!collab || selection.version < collab.version) return peer
    if (selection.version > collab.version) {
        return !peer.pending || selection.version >= peer.pending.version ? { ...peer, pending: selection } : peer
    }
    const mapping = new Mapping(collab.unconfirmed.map(item => item.step.getMap()))
    const mapped = mapSelection(selection, mapping)
    if (Math.min(mapped.anchor, mapped.head) < 0 || Math.max(mapped.anchor, mapped.head) > state.doc.content.size) {
        return { ...peer, selection: null, pending: null }
    }
    return { ...peer, selection: mapped, pending: peer.pending && peer.pending.version > collab.version ? peer.pending : null }
}

export function presence(options: { onSelection: (selection: PresenceSelection | null) => void }): Plugin {
    return new Plugin<PresenceState>({
        key: presenceKey,
        state: {
            init: () => ({ peers: new Map(), refresh: 0 }),
            apply(tr, previous, _oldState, state) {
                const meta = tr.getMeta(presenceKey) as PresenceMeta | undefined
                if (meta?.type === 'reset') return { peers: new Map(), refresh: previous.refresh + 1 }
                let peers = new Map([...previous.peers].map(([id, peer]) => [id, {
                    ...peer, selection: peer.selection ? mapSelection(peer.selection, tr.mapping) : null,
                }]))
                if (meta?.type === 'roster') {
                    peers = new Map(meta.participants.filter(person => person.sessionId !== meta.selfSessionId).map(participant => [
                        participant.sessionId,
                        { ...(peers.get(participant.sessionId) ?? { selection: null, pending: null }), participant },
                    ]))
                }
                for (const [id, peer] of peers) {
                    if (peer.pending) {
                        const version = collabKey.getState(state)?.version
                        peers.set(id, version !== undefined && peer.pending.version < version
                            ? { ...peer, pending: null }
                            : acceptSelection(peer, peer.pending, state))
                    }
                }
                if (meta?.type === 'selection') {
                    const peer = peers.get(meta.sessionId)
                    if (peer) peers.set(meta.sessionId, meta.selection
                        ? acceptSelection(peer, meta.selection, state)
                        : { ...peer, selection: null, pending: null })
                }
                return { peers, refresh: previous.refresh + (meta?.type === 'refresh' ? 1 : 0) }
            },
        },
        props: {
            decorations(state) {
                const decorations: Decoration[] = []
                for (const { participant, selection } of presenceKey.getState(state)!.peers.values()) {
                    if (!selection) continue
                    const { anchor, head } = selection
                    const color = presenceColor(participant.userId)
                    if (anchor !== head) decorations.push(Decoration.inline(Math.min(anchor, head), Math.max(anchor, head), {
                        class: 'presence-selection', style: `--presence-color: ${color}`,
                    }))
                    decorations.push(Decoration.widget(head, () => {
                        const caret = document.createElement('span')
                        caret.className = 'presence-caret'
                        caret.style.setProperty('--presence-color', color)
                        caret.contentEditable = 'false'
                        caret.setAttribute('aria-label', `${participant.name}'s cursor`)
                        const label = document.createElement('span')
                        label.className = 'presence-label'
                        label.dataset.name = participant.name
                        caret.append(label)
                        return caret
                    }, { key: `${participant.sessionId}:${participant.name}:${color}`, side: 1 }))
                }
                return DecorationSet.create(state.doc, decorations)
            },
        },
        view(view) {
            let timer: ReturnType<typeof setTimeout> | undefined
            let lastSent: string | undefined
            let refresh = presenceKey.getState(view.state)!.refresh
            const ownerDocument = view.dom.ownerDocument
            const cancel = () => { clearTimeout(timer); timer = undefined }
            const observe = () => {
                const currentRefresh = presenceKey.getState(view.state)!.refresh
                if (currentRefresh !== refresh) { refresh = currentRefresh; lastSent = undefined }
                const active = view.hasFocus() && ownerDocument.visibilityState !== 'hidden'
                if (!active) {
                    cancel()
                    if (lastSent !== 'null') { lastSent = 'null'; options.onSelection(null) }
                    return
                }
                const collab = collabKey.getState(view.state)
                if (!collab || collab.unconfirmed.length) { cancel(); return }
                const selection = { version: collab.version, anchor: view.state.selection.anchor, head: view.state.selection.head }
                const signature = JSON.stringify(selection)
                if (signature === lastSent || timer !== undefined) return
                timer = setTimeout(() => {
                    timer = undefined
                    const collab = collabKey.getState(view.state)
                    if (!view.hasFocus() || ownerDocument.visibilityState === 'hidden' || !collab || collab.unconfirmed.length) return
                    const selection = { version: collab.version, anchor: view.state.selection.anchor, head: view.state.selection.head }
                    const signature = JSON.stringify(selection)
                    if (signature !== lastSent) { lastSent = signature; options.onSelection(selection) }
                }, 50)
            }
            view.dom.addEventListener('focus', observe)
            view.dom.addEventListener('blur', observe)
            ownerDocument.addEventListener('visibilitychange', observe)
            observe()
            return {
                update: observe,
                destroy() {
                    cancel()
                    view.dom.removeEventListener('focus', observe)
                    view.dom.removeEventListener('blur', observe)
                    ownerDocument.removeEventListener('visibilitychange', observe)
                },
            }
        },
    })
}
