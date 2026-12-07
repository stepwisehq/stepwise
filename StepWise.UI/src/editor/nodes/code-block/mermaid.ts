export async function renderMermaid(source: string, theme: string, container: HTMLElement) {
    const { default: mermaid } = await import('mermaid')
    mermaid.initialize({
        theme: theme === 'dark' ? 'dark' : 'default',
        startOnLoad: false, securityLevel: 'strict', htmlLabels: false,
        suppressErrorRendering: true,
        secure: ['secure', 'securityLevel', 'startOnLoad', 'maxTextSize', 'maxEdges', 'suppressErrorRendering', 'htmlLabels', 'theme', 'themeVariables'],
    })
    return mermaid.render(`sw-mermaid-${crypto.randomUUID()}`, source, container)
}
