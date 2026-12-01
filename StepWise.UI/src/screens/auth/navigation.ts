export function getAuthReturnPath(value: string | null | undefined) {
    if (!value?.startsWith('/') || value.startsWith('//') || value.includes('\\')) return '/'

    const base = new URL('https://stepwise.local')
    const target = new URL(value, base)

    return target.origin == base.origin
        ? `${target.pathname}${target.search}${target.hash}`
        : '/'
}
