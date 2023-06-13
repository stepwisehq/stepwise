import { observer } from "mobx-react-lite";
import { useCallback, useState } from 'react';


import {
  RJSFSchema,
  UiSchema} from '@rjsf/utils'
import { IChangeEvent } from '@rjsf/core'
import validator from '@rjsf/validator-ajv8'
import { SchemaForm } from "@/components/SchemaForm/SchemaForm";
import { useAuthStore } from "@/hooks/useStores";
import { ErrorDto } from "@/client";
import { JSONPath } from "jsonpath-plus";

const schema: RJSFSchema = {
  type: 'object',
  required: [
    "email",
    "password"
  ],
  properties: {
    email: {
      type: "string",
      title: "Email"
    },
    password: {
      type: "string",
      title: "Password"
    },
  }
};

const uiSchema: UiSchema = {
  password: {
    "ui:widget": "password"
  },
  "ui:submitButtonOptions": {
    submitText: "Register"
  }
}

export interface RegistrationFormProps {
  onLogin: () => void
}

export const RegistrationForm = observer(({onLogin}: RegistrationFormProps) => {
  const [formData, setFormData] = useState(null)
  const [extraErrors, setExtraErrors] = useState({})
  const auth = useAuthStore()

  const _onSubmit = useCallback(async (e: IChangeEvent<{email: string, password: string}>) => {
    if (!e.formData) return

    const {email, password} = e.formData
    try {
      const user = await auth.register(email, password)
      onLogin()
    } catch (e) {
      const ex = e as ErrorDto
      const errors = {} as any
      for (const err of ex.errors ?? []) {
          const path = JSONPath.toPathArray(err.property)
          let pointer = errors
          for (const part of path) {
            pointer[part] ??= {}
            pointer = pointer[part]
          }
          pointer["__errors"] ??= []
          pointer["__errors"].push(err.message)
      }
      console.log(errors)
      setExtraErrors(errors)
    }
  }, [])

  return (
    <SchemaForm
      onSubmit={_onSubmit}
      formData={formData}
      onChange={e => setFormData(e.formData)}
      schema={schema}
      validator={validator}
      uiSchema={uiSchema}
      extraErrors={extraErrors}/>
  )
})