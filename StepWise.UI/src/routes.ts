import { createRootRoute, createRoute, createRouter, Outlet, type RouterHistory } from '@tanstack/react-router'
import { Wrapper } from './screens/Wrapper'
import { LoginScreen } from './screens/Login'
import { ConsentScreen } from './screens/auth/Consent'
import { ConnectedAppsScreen } from './screens/settings/Settings'
import { RegistrationScreen } from './screens/auth/Registration'
import { ConfirmEmailScreen } from './screens/auth/ConfirmEmail'
import { ForgotPasswordScreen } from './screens/auth/ForgotPassword'
import { ResetPasswordScreen } from './screens/auth/ResetPassword'

import { RoutePath } from './routePaths'
import { trackHistoryNavigations } from './historyNavigation'

type AuthSearch = { code?: string; userId?: string; email?: string; returnUrl?: string; continueTo?: string; checkemail?: string }

function authSearch(search: Record<string, unknown>): AuthSearch {
    const value = (key: string) => {
        const value = Array.isArray(search[key]) ? search[key][0] : search[key]
        return typeof value === 'string' ? value : undefined
    }
    return {
        code: value('code'), userId: value('userId'), email: value('email'),
        returnUrl: value('returnUrl'), continueTo: value('continueTo'), checkemail: value('checkemail'),
    }
}

function parseSearch(search: string) {
    const params = new URLSearchParams(search)
    return Object.fromEntries([...new Set(params.keys())].map(key => {
        const values = params.getAll(key)
        return [key, values.length === 1 ? values[0] : values]
    }))
}

function stringifySearch(search: Record<string, unknown>) {
    const params = new URLSearchParams()
    for (const [key, value] of Object.entries(search)) {
        if (value === undefined) continue
        for (const item of Array.isArray(value) ? value : [value]) params.append(key, String(item))
    }
    const query = params.toString()
    return query ? `?${query}` : ''
}

const rootRoute = createRootRoute({ component: Outlet })
const consentRoute = createRoute({
    getParentRoute: () => rootRoute,
    path: RoutePath.AuthConsent,
    validateSearch: (search: Record<string, unknown>) => ({
        client_id: typeof search.client_id === 'string' ? search.client_id : '',
        request_uri: typeof search.request_uri === 'string' ? search.request_uri : '',
    }),
    component: ConsentScreen,
})
const connectedAppsRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.ConnectedApps, component: ConnectedAppsScreen })
const loginRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.AuthLogin, validateSearch: authSearch, component: LoginScreen })
const registrationRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.AuthRegistration, validateSearch: authSearch, component: RegistrationScreen })
const confirmEmailRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.AuthConfirmEmail, validateSearch: authSearch, component: ConfirmEmailScreen })
const forgotPasswordRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.AuthForgotPassword, validateSearch: authSearch, component: ForgotPasswordScreen })
const resetPasswordRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.AuthResetPassword, validateSearch: authSearch, component: ResetPasswordScreen })
const indexRoute = createRoute({ getParentRoute: () => rootRoute, path: '/', component: Wrapper })
const pageRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.EditPage, component: Wrapper })
const executionRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.Execution, component: Wrapper })
const activityRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.WorkspaceActivity, component: Wrapper })
export const routeTree = rootRoute.addChildren([
    loginRoute, registrationRoute, confirmEmailRoute, forgotPasswordRoute, resetPasswordRoute,
    consentRoute, connectedAppsRoute, indexRoute, pageRoute, executionRoute, activityRoute,
])

export function createAppRouter(history?: RouterHistory) {
    const router = createRouter({ routeTree, history, defaultPendingMinMs: 0, defaultHashScrollIntoView: false, parseSearch, stringifySearch })
    trackHistoryNavigations(router.history)
    return router
}
export type AppRouter = ReturnType<typeof createAppRouter>
declare module '@tanstack/react-router' {
    interface Register { router: AppRouter }
}
