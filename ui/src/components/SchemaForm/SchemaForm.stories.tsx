import type { Meta, StoryObj } from '@storybook/react'

import { RJSFSchema, UiSchema } from "@rjsf/utils"
import validator from '@rjsf/validator-ajv8'
import { SchemaForm } from "./SchemaForm"



// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/SchemaForm',
    component: SchemaForm,
    tags: ['autodocs'],
} satisfies Meta<typeof SchemaForm>

export default meta
type Story = StoryObj<typeof meta>;

export const BasicForm = {
    render: () => {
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
                remember: {
                    title: "Remember Me",
                    type: "boolean"
                },
                parameters: {
                    title: "Parameters",
                    type: "object",
                    properties: {
                        "param1": { type: "string" },
                    }
                },
                color: {
                    title: "Color",
                    type: "string",
                    enum: [ "Red", "Green", "Blue" ]
                }
            }}

        const uiSchema: UiSchema = {
            password: {
                "ui:widget": "password"
            },
            "ui:submitButtonOptions": {
                submitText: "Login"
            }
        }

        return (
        <SchemaForm schema={schema} uiSchema={uiSchema} validator={validator} />
        )
    }
}