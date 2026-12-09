import { useContext } from 'react'
import { observer } from 'mobx-react-lite'
import { StepWiseEditorContext } from './context'
import { presenceColor } from './plugins/Presence'
import './PresenceAvatars.css'

export const PresenceAvatars = observer(() => {
    const editor = useContext(StepWiseEditorContext)
    if (!editor?.participants.length) return null

    const visibleParticipants = editor.participants.slice(0, 5)
    const overflowParticipants = editor.participants.slice(5)
    const overflowLabel = `${overflowParticipants.length} more editing: ${overflowParticipants.map(participant => participant.name).join(', ')}`

    return (
        <div className="presence-avatars" role="group" aria-label="Others editing this document">
            {visibleParticipants.map(participant => (
                <span
                    key={participant.userId}
                    role="img"
                    className="presence-avatar"
                    style={{borderColor: presenceColor(participant.userId)}}
                    title={participant.name}
                    aria-label={participant.name}
                >
                    {participant.name.trim().split(/\s+/).slice(0, 2).map(part => [...part][0]).join('').toUpperCase()}
                </span>
            ))}
            {overflowParticipants.length > 0 && (
                <span role="img" className="presence-avatar presence-avatar--overflow" title={overflowLabel} aria-label={overflowLabel}>
                    +{overflowParticipants.length}
                </span>
            )}
        </div>
    )
})
