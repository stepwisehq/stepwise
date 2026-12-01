import { observer } from "mobx-react-lite"
import { useCallback } from 'react'


import {
    RJSFSchema,
    UiSchema } from '@rjsf/utils'
import { IChangeEvent } from '@rjsf/core'
import validator from '@rjsf/validator-ajv8'
import { SchemaForm } from "@/components/SchemaForm/SchemaForm"
import { useAuthStore } from "@/hooks/useStores"

const schema: RJSFSchema = {
    type: 'object',
    required: [
        "username",
        "password"
    ],
    properties: {
        username: {
            type: "string",
            title: "Username"
        },
        password: {
            type: "string",
            title: "Password"
        },
    }
}

const uiSchema: UiSchema = {
    password: {
        "ui:widget": "password"
    },
    "ui:submitButtonOptions": {
        submitText: "Login"
    }
}

export interface LoginWidgetProps {
    onLogin: () => void
}

export const LoginWidget = observer(({onLogin}: LoginWidgetProps) => {
    const auth = useAuthStore()

    const _onSubmit = useCallback(async (e: IChangeEvent<{username: string, password: string}>) => {
        if (!e.formData) return

        console.log("Login:", e)

        const {username, password} = e.formData
        const user = await auth.login(username, password)
        onLogin()
    }, [])

    return (
    <SchemaForm
        onSubmit={_onSubmit}
        onChange={(e) => {console.log('Change', e)}}
        schema={schema}
        validator={validator}
        uiSchema={uiSchema} />
    )
})