import { createMemoryHistory } from '@tanstack/react-router'
import { describe, expect, it, vi } from 'vitest'
import { createAppRouter } from './routes'
import { RoutePath } from './routePaths'
import { isHistoryNavigation } from './historyNavigation'

vi.mock('./screens/Wrapper', () => ({ Wrapper: () => null }))
vi.mock('./screens/Login', () => ({ LoginScreen: () => null }))
vi.mock('./screens/auth/Consent', () => ({ ConsentScreen: () => null }))
vi.mock('./screens/settings/Settings', () => ({ ConnectedAppsScreen: () => null }))
vi.mock('./screens/auth/Registration', () => ({ RegistrationScreen: () => null }))
vi.mock('./screens/auth/ConfirmEmail', () => ({ ConfirmEmailScreen: () => null }))
vi.mock('./screens/auth/ForgotPassword', () => ({ ForgotPasswordScreen: () => null }))
vi.mock('./screens/auth/ResetPassword', () => ({ ResetPasswordScreen: () => null }))

async function openPath(path: string) {
    const history = createMemoryHistory({ initialEntries: [path] })
    const router = createAppRouter(history)
    router.update({ isServer: false, origin: 'http://localhost' })
    history.subscribe(() => { void router.load() })
    await router.load()
    return { router, history }
}

describe('application routes', () => {
    it.each([
        ['/auth/consent', RoutePath.AuthConsent, {}],
        ['/settings/connected-apps', RoutePath.ConnectedApps, {}],
        ['/1/10', RoutePath.EditPage, { org: '1', workspace: '10' }],
        ['/1/10/page-a', RoutePath.EditPage, { org: '1', workspace: '10', page: 'page-a' }],
        ['/1/10/activity', RoutePath.WorkspaceActivity, { org: '1', workspace: '10' }],
        ['/1/10/runbook-execution/execution-a', RoutePath.Execution, { org: '1', workspace: '10', execution: 'execution-a' }],
        ['/1/10/a%20page%2Fsection', RoutePath.EditPage, { org: '1', workspace: '10', page: 'a page/section' }],
        ['/1/10/a%252Fpage', RoutePath.EditPage, { org: '1', workspace: '10', page: 'a%2Fpage' }],
    ])('matches %s to its intended screen', async (path, routePath, params) => {
        const { router } = await openPath(path)
        const match = router.state.matches.at(-1)!
        expect(match.fullPath).toBe(routePath)
        expect(match.params).toEqual(params)
    })

    it('preserves the full return URL through login search and href navigation', async () => {
        const returnUrl = '/1/10/a%20page?tag=one&tag=two&filter=%2B#step-2'
        const { router } = await openPath(returnUrl)
        expect(router.state.location.href).toBe(returnUrl)
        await router.navigate({ to: RoutePath.AuthLogin, search: { returnUrl } })
        expect(new URLSearchParams(router.state.location.searchStr).get('returnUrl')).toBe(returnUrl)
        await router.navigate({ href: returnUrl })
        expect(router.state.location.href).toBe(returnUrl)
    })

    it('retains raw authentication query values and duplicate keys', async () => {
        const search = '?code=123&userId=456&checkemail=true&email=%7B%22id%22%3A1%7D&token=a%2Bb%2Fc%3D&code=second'
        const { router } = await openPath(`${RoutePath.AuthConfirmEmail}${search}`)
        const values = new URLSearchParams(router.state.location.searchStr)
        expect(values.get('code')).toBe('123')
        expect(values.getAll('code')).toEqual(['123', 'second'])
        expect(values.get('token')).toBe('a+b/c=')
        expect(values.get('userId')).toBe('456')
        expect(values.get('checkemail')).toBe('true')
        expect(values.get('email')).toBe('{"id":1}')
        expect(router.state.matches.at(-1)!.search).toMatchObject({
            code: '123', userId: '456', checkemail: 'true', email: '{"id":1}',
        })
        await router.navigate({ to: RoutePath.AuthLogin, search: { code: '123', userId: '456', checkemail: 'true' } })
        expect(new URLSearchParams(router.state.location.searchStr).get('code')).toBe('123')
        expect(new URLSearchParams(router.state.location.searchStr).get('checkemail')).toBe('true')
    })

    it('distinguishes history restoration from push and replace navigation', () => {
        const history = createMemoryHistory({ initialEntries: ['/1/10'] })
        createAppRouter(history)
        expect(isHistoryNavigation(history)).toBe(true)
        history.push('/1/10/page-a')
        expect(isHistoryNavigation(history)).toBe(false)
        history.replace('/1/10/page-b')
        expect(isHistoryNavigation(history)).toBe(false)
        history.back()
        expect(isHistoryNavigation(history)).toBe(true)
        history.forward()
        expect(isHistoryNavigation(history)).toBe(true)
    })
})

function checkTypedNavigation(router: ReturnType<typeof createAppRouter>) {
    router.navigate({ to: RoutePath.EditPage, params: { org: '1', workspace: '10' } })
    router.navigate({ to: RoutePath.EditPage, params: { org: '1', workspace: '10', page: 'page-a' } })
    // @ts-expect-error Unknown application routes must not compile.
    router.navigate({ to: '/auth/logni' })
    // @ts-expect-error Execution navigation requires its execution identifier.
    router.navigate({ to: RoutePath.Execution, params: { org: '1', workspace: '10' } })
    // @ts-expect-error URL parameters are strings.
    router.navigate({ to: RoutePath.Execution, params: { org: 1, workspace: '10', execution: 'execution-a' } })
}
void checkTypedNavigation
