import { useEffect, useId, useState } from 'react'
import { NodeViewContent, NodeViewWrapper, type NodeViewProps } from '@tiptap/react'
import { observer } from 'mobx-react-lite'
import { SwSelect, SwSelectItem } from '@/components/Select/Select'
import { SwTab, SwTabList, SwTabPanel, SwTabs } from '@/components/Tabs'
import { useThemeCtx } from '@/stores/Theme'
import { languages, resolveLanguage } from './highlighting'
import { renderMermaid } from './mermaid'
import './styles.css'

export const Component = observer(({ node, editor, getPos, updateAttributes }: NodeViewProps) => {
    const language = node.attrs.language as string | null
    const mermaid = resolveLanguage(language) === 'mermaid'
    const theme = useThemeCtx().theme
    const editable = editor.isEditable
    const [mode, setMode] = useState<'code' | 'preview'>(editable ? 'code' : 'preview')
    const [preview, setPreview] = useState<{ source?: string, theme?: string, svg?: string, error?: string }>({})
    const id = useId()
    const showPreview = mermaid && mode === 'preview'
    const source = node.textContent
    const currentPreview = preview.source === source && preview.theme === theme ? preview : {}

    useEffect(() => {
        setMode(editable ? 'code' : 'preview')
    }, [editable])

    useEffect(() => {
        const revealSelection = () => {
            if (!editor.isFocused) return
            const pos = getPos()
            const { from, to } = editor.state.selection
            if (pos !== undefined && from > pos && to < pos + node.nodeSize) setMode('code')
        }
        editor.on('selectionUpdate', revealSelection)
        editor.on('focus', revealSelection)
        return () => {
            editor.off('selectionUpdate', revealSelection)
            editor.off('focus', revealSelection)
        }
    }, [editor, getPos, node.nodeSize])

    useEffect(() => {
        setPreview({})
        if (!showPreview) return
        let current = true
        // Queued Mermaid renders need an attached node until they finish, including after unmount.
        const staging = document.createElement('div')
        staging.className = 'sw-code-block-staging'
        staging.setAttribute('aria-hidden', 'true')
        document.body.append(staging)
        void renderMermaid(source, theme, staging).then(
            ({ svg }) => { if (current) setPreview({ source, theme, svg }) },
            error => { if (current) setPreview({ source, theme, error: error instanceof Error ? error.message : String(error) }) },
        ).finally(() => staging.remove())
        return () => {
            current = false
        }
    }, [source, theme, showPreview])

    const knownLanguage = languages.some(([value]) => value === language)
    const controls = <div className="sw-code-block-controls" contentEditable={false}>
        {editable ? <SwSelect aria-label="Code language" selectedKey={language || ''}
            onSelectionChange={key => updateAttributes({ language: String(key) || null })}>
            <SwSelectItem id="">Plain text</SwSelectItem>
            {languages.map(([value, label]) => <SwSelectItem key={value} id={value}>{label}</SwSelectItem>)}
            {language && !knownLanguage && <SwSelectItem id={language}>{language}</SwSelectItem>}
        </SwSelect> : <span>{languages.find(([value]) => value === language)?.[1] ?? language ?? 'Plain text'}</span>}
        <SwTabList aria-label="Mermaid view" variant="compact" style={mermaid ? undefined : { display: 'none' }}>
            <SwTab id="code" variant="compact" size="xs">Code</SwTab>
            <SwTab id="preview" variant="compact" size="xs">Preview</SwTab>
        </SwTabList>
    </div>

    return <NodeViewWrapper className="sw-code-block not-prose">
        <SwTabs selectedKey={mermaid ? mode : 'code'} onSelectionChange={key => setMode(key as 'code' | 'preview')} variant="compact">
            {controls}
            <SwTabPanel id="code" shouldForceMount className="sw-code-block-code-panel">
                <pre id={`${id}-source`} hidden={showPreview} className="sw-code-block-source">
                    <NodeViewContent<'code'> as="code" className={language ? `language-${language}` : undefined} />
                </pre>
            </SwTabPanel>
            {mermaid && <SwTabPanel id="preview" className="sw-code-block-preview" shouldForceMount>
                <div hidden={!showPreview} contentEditable={false}>
                    {showPreview && (currentPreview.error
                        ? <div role="alert"><strong>Unable to render diagram.</strong><p>{currentPreview.error}</p></div>
                        : currentPreview.svg
                            ? <div dangerouslySetInnerHTML={{ __html: currentPreview.svg }} />
                            : <div role="status">Rendering diagram…</div>)}
                </div>
            </SwTabPanel>}
        </SwTabs>
    </NodeViewWrapper>
})

Component.displayName = 'CodeBlockNodeView'
