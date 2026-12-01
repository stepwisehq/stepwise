import { afterEach, expect, it, vi } from 'vitest'
import { StepWiseClient } from '@/client'
import { AuthStore } from './AuthStore'

afterEach(() => vi.unstubAllGlobals())

it('clears local credentials once on concurrent 401s without a logout request, then resets after login', async () => {
    vi.stubGlobal('document', { cookie: '' })
    vi.stubGlobal('location', { pathname: '/1/2/page', search: '?edit=true', hash: '#section' })
    const user = { id: 'user', userName: 'developer@example.com', orgId: 1 }
    let authorized = true
    const fetch = vi.fn(async (input: RequestInfo | URL) => {
        const request = input as Request
        const isLogin = request.url.endsWith('/dev-login')
        return new Response(JSON.stringify(isLogin ? user : {}), {
            status: isLogin || authorized ? 200 : 401, headers: { 'Content-Type': 'application/json' },
        })
    })
    const sw = new StepWiseClient('https://stepwise.test', { fetch })
    const store = new AuthStore(sw)
    store.init()
    const logout = vi.fn()
    store.onDidLogout(event => logout(event.detail))
    await store.developmentLogin('user')
    authorized = false
    await Promise.allSettled([sw.orgGetById({ orgId: 1 }), sw.orgGetById({ orgId: 1 })])
    expect(store.user).toBeNull()
    expect(logout).toHaveBeenCalledTimes(1)
    expect(logout).toHaveBeenCalledWith({ user: expect.objectContaining({ userName: user.userName }), returnUrl: '/1/2/page?edit=true#section' })
    expect(fetch.mock.calls.some(([input]) => (input as Request).url.endsWith('/logout'))).toBe(false)
    await store.developmentLogin('user')
    await Promise.allSettled([sw.orgGetById({ orgId: 1 })])
    expect(logout).toHaveBeenCalledTimes(2)
})
