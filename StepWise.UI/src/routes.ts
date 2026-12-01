import { createRootRoute, createRoute, createRouter, Outlet, type RouterHistory } from '@tanstack/react-router'
import { Wrapper } from './screens/Wrapper'
import { LoginScreen } from './screens/Login'
import { RegistrationScreen } from './screens/auth/Registration'
import { ConfirmEmailScreen } from './screens/auth/ConfirmEmail'
import { ForgotPasswordScreen } from './screens/auth/ForgotPassword'
import { ResetPasswordScreen } from './screens/auth/ResetPassword'

export const RoutePath = {
    EditPage: '/$org/$workspace/{-$page}',
    Execution: '/$org/$workspace/runbook-execution/$execution',
    AuthLogin: '/auth/login',
    AuthRegistration: '/auth/register',
    AuthConfirmEmail: '/auth/confirm-email',
    AuthResetPassword: '/auth/reset-password',
    AuthForgotPassword: '/auth/forgot-password',
    WorkspaceActivity: '/$org/$workspace/activity',
} as const
export type RoutePath = typeof RoutePath[keyof typeof RoutePath]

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
const loginRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.AuthLogin, validateSearch: authSearch, component: LoginScreen })
const registrationRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.AuthRegistration, validateSearch: authSearch, component: RegistrationScreen })
const confirmEmailRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.AuthConfirmEmail, validateSearch: authSearch, component: ConfirmEmailScreen })
const forgotPasswordRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.AuthForgotPassword, validateSearch: authSearch, component: ForgotPasswordScreen })
const resetPasswordRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.AuthResetPassword, validateSearch: authSearch, component: ResetPasswordScreen })
const indexRoute = createRoute({ getParentRoute: () => rootRoute, path: '/', component: Wrapper })
const pageRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.EditPage, component: Wrapper })
const executionRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.Execution, component: Wrapper })
const activityRoute = createRoute({ getParentRoute: () => rootRoute, path: RoutePath.WorkspaceActivity, component: Wrapper })
export const routeTree = rootRoute.addChildren([loginRoute, registrationRoute, confirmEmailRoute, forgotPasswordRoute, resetPasswordRoute, indexRoute, pageRoute, executionRoute, activityRoute])

const historyNavigations = new WeakMap<RouterHistory, boolean>()
export function isHistoryNavigation(history: RouterHistory) {
    return historyNavigations.get(history) ?? true
}
export function createAppRouter(history?: RouterHistory) {
    const router = createRouter({ routeTree, history, defaultPendingMinMs: 0, defaultHashScrollIntoView: false, parseSearch, stringifySearch })
    router.history.subscribe(({action}) => {
        historyNavigations.set(router.history, action.type !== 'PUSH' && action.type !== 'REPLACE')
    })
    return router
}
export type AppRouter = ReturnType<typeof createAppRouter>
declare module '@tanstack/react-router' {
    interface Register { router: AppRouter }
}
