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
type Story = StoryObj<typeof meta>

export const BasicForm = {
    render: () => {
        const schema: RJSFSchema & any = {
            type: 'object',
            required: [
                "username",
                "password"
            ],
            properties: {
                username: {
                    type: "string",
                    title: "Username",
                    "ui:placeholder": "Name"
                },
                password: {
                    type: "string",
                    title: "Password",
                    "ui:placeholder": "Name"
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
                },
                // tags: {
                //     type: "array",
                //     items: {
                //         type: "object",
                //         properties: {
                //             id: { type: "string" },
                //             name: { type: "string" }
                //         }
                //     }
                // }
                headers: {
                    type: "object",
                    "ui:placeholder": "Foo",
                    additionalProperties: {
                        "ui:placeholder": "Foo",
                        title: "Header Values",
                        type: "array",
                        items: { type: "string"}
                    }
                }
            }}

        const uiSchema: UiSchema = {
            password: {
                "ui:widget": "password"
            },
            // tags: {
            //     "ui:widget": "TagFieldWidget"
            // },
            headers: {
                additionalProperties: {
                    "ui:label": true,
                    // items: {
                    //     "ui:label": false
                    // }
                }
            },
            "ui:submitButtonOptions": {
                submitText: "Login"
            }
        }

        const data = {
            headers: {
                "Content-Type": ["application/json"]
            }
        }

        return <div className="h-screen overflow-auto p-4">
            <SchemaForm readonly={false} schema={schema} uiSchema={uiSchema} formData={data} validator={validator} onChange={console.log} />
        </div>
    }
}
