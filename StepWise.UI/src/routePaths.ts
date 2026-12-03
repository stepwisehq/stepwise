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

