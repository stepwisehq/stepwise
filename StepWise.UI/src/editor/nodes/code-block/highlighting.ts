import { createHighlightPlugin, type Parser } from 'prosemirror-highlight'
import { createParser } from 'prosemirror-highlight/shiki'
import type { HighlighterCore } from 'shiki/core'

export const languages = [
    ['csharp', 'C#'], ['javascript', 'JavaScript'], ['typescript', 'TypeScript'],
    ['json', 'JSON'], ['html', 'HTML'], ['css', 'CSS'], ['sql', 'SQL'],
    ['bash', 'Bash'], ['python', 'Python'], ['yaml', 'YAML'],
    ['markdown', 'Markdown'], ['mermaid', 'Mermaid'],
] as const

const grammars = {
    csharp: () => import('shiki/langs/csharp.mjs'),
    javascript: () => import('shiki/langs/javascript.mjs'),
    typescript: () => import('shiki/langs/typescript.mjs'),
    json: () => import('shiki/langs/json.mjs'),
    html: () => import('shiki/langs/html.mjs'),
    css: () => import('shiki/langs/css.mjs'),
    sql: () => import('shiki/langs/sql.mjs'),
    shellscript: () => import('shiki/langs/shellscript.mjs'),
    python: () => import('shiki/langs/python.mjs'),
    yaml: () => import('shiki/langs/yaml.mjs'),
    markdown: () => import('shiki/langs/markdown.mjs'),
    mermaid: () => import('shiki/langs/mermaid.mjs'),
}

// Shiki's aliases for the curated grammars, without importing its full grammar registry.
const aliases: Record<string, keyof typeof grammars> = {
    'c#': 'csharp', cs: 'csharp', js: 'javascript', cjs: 'javascript', mjs: 'javascript',
    ts: 'typescript', cts: 'typescript', mts: 'typescript', py: 'python',
    yml: 'yaml', md: 'markdown', mmd: 'mermaid', bash: 'shellscript', sh: 'shellscript',
    shell: 'shellscript', zsh: 'shellscript',
}

export function resolveLanguage(language: string | null | undefined) {
    if (!language) return undefined
    if (Object.hasOwn(grammars, language)) return language as keyof typeof grammars
    return Object.hasOwn(aliases, language) ? aliases[language] : undefined
}

let highlighter: HighlighterCore | undefined
let loading: Promise<void> | undefined

function loadHighlighter() {
    return loading ??= Promise.all([
        import('shiki/core'), import('shiki/engine/javascript'),
        import('shiki/themes/github-light.mjs'), import('shiki/themes/github-dark.mjs'),
    ]).then(async ([{ createHighlighterCore }, { createJavaScriptRegexEngine }, light, dark]) => {
        highlighter = await createHighlighterCore({
            themes: [light.default, dark.default], langs: [], engine: createJavaScriptRegexEngine(),
        })
    })
}

const parser: Parser = options => {
    const language = resolveLanguage(options.language)
    if (!language) return []
    if (!highlighter) return loadHighlighter()
    if (!highlighter.getLoadedLanguages().includes(language)) {
        return grammars[language]().then(grammar => highlighter!.loadLanguage(grammar.default))
    }

    return createParser(highlighter, {
        themes: { light: 'github-light', dark: 'github-dark' }, defaultColor: false,
    })({ ...options, language })
}

export const highlightingPlugin = () => createHighlightPlugin({ parser })
