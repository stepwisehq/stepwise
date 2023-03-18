import {
    RJSFSchema,
    UiSchema,
    RegistryFieldsType,
    FieldProps,
    TemplatesType,
    BaseInputTemplateProps,
    FieldTemplateProps,
    SubmitButtonProps,
    getSubmitButtonOptions} from '@rjsf/utils'
import Form from '@rjsf/core'
import validator from '@rjsf/validator-ajv8'

const schema: RJSFSchema = {
  title: 'Login form',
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
};

const uiSchema: UiSchema = {
    password: {
        "ui:widget": "password"
    }
}

const templates: Partial<TemplatesType> = {
    BaseInputTemplate: (props: BaseInputTemplateProps) => {
        const _onChange = (value: string) => props.onChange(value === '' ? props.options.emptyValue : value);
        return (
            <TextField
                label={props.label}
                id={props.id}
                name={props.id}
                type={props.type}
                defaultValue={props.value}
                onChange={_onChange}
                />
        )
    },
    FieldTemplate: (props: FieldTemplateProps) => {
        return (
            <>
            {props.children}
            </>
        )
    },
    ButtonTemplates: {
        SubmitButton: (props: SubmitButtonProps) => {
            const { uiSchema } = props
            const { norender, submitText } = getSubmitButtonOptions(uiSchema);
            if (norender) {
              return null;
            }
            return (
              <Button type="submit">{submitText || 'Submit'}</Button>
            )
        }
    }
}

import { Button } from "@/components/Button";
import { TextField } from "@/components/Input/TextField";
import { User } from "@/stores/AuthStore";
import { observer } from "mobx-react-lite";
import { ChangeEvent } from 'react';



export interface LoginWidgetProps {
    onLogin: (user: User) => void
}

export const LoginWidget = observer(() => (
    <Form
        onSubmit={(e) => {console.log('Submit', e)}}
        onChange={(e) => {console.log('Change', e)}}
        schema={schema}
        validator={validator}
        templates={templates}
        uiSchema={uiSchema} />
    // <form onSubmit={() => {console.log('Submit'); close();}} style={{display: 'flex', flexDirection: 'column'}}>
    //     <TextField label="Username"/>
    //     <TextField label="Password" type="password"/>
    //     <input id="last-name" />
    //     <Button type="submit">
    //         Login
    //     </Button>
    // </form>
))