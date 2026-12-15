import { FormEvent, useState } from 'react'
import { ClientError, ErrorDto } from '@/client'
import { SwButton } from '@/components'
import { SwTextField } from '@/components/TextField/TextField'
import { useAuthStore } from '@/hooks/useStores'

type SetupFields = { email: string, password: string, confirmPassword: string }

export function SetupForm({ onLogin, onUnavailable }: { onLogin: () => void, onUnavailable: () => void }) {
    const auth = useAuthStore()
    const [values, setValues] = useState<SetupFields>({ email: '', password: '', confirmPassword: '' })
    const [isSubmitting, setIsSubmitting] = useState(false)
    const [error, setError] = useState<ErrorDto>()
    const [isSetupUnavailable, setIsSetupUnavailable] = useState(false)
    const fieldError = (field: keyof SetupFields) => error?.errors
        ?.filter(error => error.property.replace(/^\$\.?/, '').toLowerCase() === field.toLowerCase())
        .map(error => error.message).join(' ')

    const changeField = (field: keyof SetupFields, value: string) => {
        setValues(values => ({ ...values, [field]: value }))
        setError(undefined)
    }

    const submit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault()
        if (isSubmitting) return
        setIsSubmitting(true)
        setError(undefined)
        try {
            await auth.setup(values)
            onLogin()
        } catch (error) {
            if (error instanceof ClientError && error.status === 409) {
                setIsSetupUnavailable(true)
            } else {
                setError(error as ErrorDto)
            }
        } finally {
            setIsSubmitting(false)
        }
    }

    if (isSetupUnavailable) return <div className="mt-6">
        <p role="alert" className="mb-4 text-content">Setup is no longer available. An administrator may have already created an account. Continue to sign in.</p>
        <SwButton onPress={onUnavailable}>Go to login</SwButton>
    </div>

    return <form onSubmit={submit} className="mt-6 flex flex-col gap-4 w-full max-w-sm" aria-busy={isSubmitting}>
        <SwTextField label="Email" type="email" autoComplete="username" isRequired validationBehavior="native"
            value={values.email} onChange={email => changeField('email', email)}
            isDisabled={isSubmitting} errorMessage={fieldError('email')} />
        <SwTextField label="Password" type="password" autoComplete="new-password" isRequired validationBehavior="native" minLength={8}
            description="Use at least 8 characters."
            value={values.password} onChange={password => changeField('password', password)}
            isDisabled={isSubmitting} errorMessage={fieldError('password')} />
        <SwTextField label="Confirm password" type="password" autoComplete="new-password" isRequired validationBehavior="native"
            value={values.confirmPassword} onChange={confirmPassword => changeField('confirmPassword', confirmPassword)}
            isDisabled={isSubmitting} errorMessage={fieldError('confirmPassword')} />
        {error && <p role="alert" className="text-sm text-danger">{error.message || 'Unable to create the administrator. Please try again.'}</p>}
        <SwButton type="submit" variant="primary" isDisabled={isSubmitting}>
            {isSubmitting ? 'Creating administrator…' : 'Create administrator'}
        </SwButton>
    </form>
}
