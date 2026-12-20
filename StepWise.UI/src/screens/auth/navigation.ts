export function getAuthReturnPath(value: string | null | undefined) {
    if (!value?.startsWith('/') || value.startsWith('//') || value.includes('\\')) return '/'

    const base = new URL('https://stepwise.local')
    const target = URL.parse(value, base)

    return target?.origin == base.origin && !target.pathname.startsWith('//')
        ? `${target.pathname}${target.search}${target.hash}`
        : '/'
}

export function isSpaReturnPath(path: string) {
    // The router also matches server paths as /$org/$workspace, but both IDs must be numeric.
    const [pathname] = path.split(/[?#]/)
    return pathname === '/' || pathname.startsWith('/auth/') || /^\/\d+\/\d+(?:\/|$)/.test(pathname)
}
