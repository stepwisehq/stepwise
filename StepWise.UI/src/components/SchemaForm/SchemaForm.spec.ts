import { describe, expect, it } from 'vitest'
import { ErrorDto } from '@/client'
import { SchemaForm, swErrorToExtraErrors } from './SchemaForm'
import validator from '@rjsf/validator-ajv8'
import httpRequestSchema from './fixtures/http-request.json'
import { RJSFSchema, getDefaultFormState } from '@rjsf/utils'
import { embedTaskSchema, settingsDefaultFormStateBehavior } from './util'
import { createElement } from 'react'
import { renderToStaticMarkup } from 'react-dom/server'
describe('swErrorToExtraErrors', () => {
    it('maps simple, nested, and array validation paths', () => {
        const error: ErrorDto = {
            message: 'The form is invalid',
            code: 'validation',
            errors: [
                {property: 'name', message: 'Name is required', code: 'required'},
                {property: 'parameters.url', message: 'URL is invalid', code: 'format'},
                {property: 'steps[1].name', message: 'Step name is required', code: 'required'},
            ],
        }

        expect(swErrorToExtraErrors(error)).toEqual({
            __errors: ['The form is invalid'],
            name: {__errors: ['Name is required']},
            parameters: {
                url: {__errors: ['URL is invalid']},
            },
            steps: {
                1: {
                    name: {__errors: ['Step name is required']},
                },
            },
        })
    })

    it('collects multiple messages for the same field', () => {
        const error: ErrorDto = {
            message: 'The form is invalid',
            code: 'validation',
            errors: [
                {property: 'name', message: 'Name is required', code: 'required'},
                {property: 'name', message: 'Name is too short', code: 'length'},
            ],
        }

        expect(swErrorToExtraErrors(error).name.__errors).toEqual([
            'Name is required',
            'Name is too short',
        ])
    })
})


describe('HTTP request schema contract', () => {
    it('accepts saved headers and expression URLs with the standard AJV validator', () => {
        const data = {method: 'POST', url: '$.Target', headers: {'X-Trace/a~b': ['first', 'second']}}
        expect(validator.validateFormData(data, httpRequestSchema as RJSFSchema).errors).toEqual([])
        const schema = {type: 'object' as const, properties: {parameters: embedTaskSchema(httpRequestSchema as RJSFSchema)}}
        expect(validator.validateFormData({parameters: data}, schema).errors).toEqual([])
    })

    it.each([
        {},
        {method: 'GET'},
        {url: '$.Target'},
        {method: null, url: '$.Target'},
        {method: 'GET', url: null},
        {method: 'INVALID', url: '$.Target'},
        {method: 'GET', url: '$.Target', headers: {Accept: [null]}},
    ])('rejects invalid form parameters %j', data => {
        expect(validator.validateFormData(data, httpRequestSchema as RJSFSchema).errors.length).toBeGreaterThan(0)
    })

    it('defaults GET without synthesizing optional arrays', () => {
        const schema: RJSFSchema = {type: 'object', properties: {method: {default: 'GET', type: 'string'}, values: {type: 'array', items: {type: 'string'}}}}
        const actual = getDefaultFormState(validator, schema, {}, schema, false, settingsDefaultFormStateBehavior)
        expect(actual).toEqual({method: 'GET'})
    })
})


const freeze = <T extends object>(value: T): T => {
    Object.values(value).forEach(child => { if (child && typeof child === 'object') freeze(child) })
    return Object.freeze(value)
}

describe('SchemaField annotation wrapper', () => {
    it('renders referenced, nested, array, and dynamic property annotations with explicit overrides', () => {
        const schema: RJSFSchema = freeze({
            type: 'object',
            properties: {
                secret: {$ref: '#/$defs/text', title: 'Secret'},
                nested: {type: 'object', properties: {name: {type: 'string', 'ui:placeholder': 'Nested'}}},
                values: {type: 'array', items: {type: 'string', 'ui:placeholder': 'Item'}},
                headers: {type: 'object', additionalProperties: {type: 'array', items: {type: 'string', 'ui:placeholder': 'Header value'}}},
            },
            $defs: {text: {type: 'string', 'ui:widget': 'textarea', 'ui:placeholder': 'Embedded'}},
        })
        const uiSchema = freeze({secret: {'ui:placeholder': 'Explicit'}})
        const markup = renderToStaticMarkup(createElement(SchemaForm, {
            schema, uiSchema, validator,
            formData: {secret: 'two\nlines', nested: {name: ''}, values: ['one'], headers: {Accept: ['json']}},
        }))
        expect(markup).toContain('<textarea')
        for (const placeholder of ['Explicit', 'Nested', 'Item', 'Header value'])
            expect(markup).toContain(`placeholder="${placeholder}"`)
        expect(markup).not.toContain('placeholder="Embedded"')
        expect(uiSchema).toEqual({secret: {'ui:placeholder': 'Explicit'}})
        expect(schema.properties!.secret).toEqual({$ref: '#/$defs/text', title: 'Secret'})
    })

    it('honors root submit annotations and displays server field errors', () => {
        const schema: RJSFSchema = {type: 'object', 'ui:submitButtonOptions': {submitText: 'Create'}, properties: {name: {type: 'string', title: 'Name'}}}
        const markup = renderToStaticMarkup(createElement(SchemaForm, {
            schema, validator, formData: {name: 'Existing'},
            swError: {message: 'Rejected', code: 'validation', errors: [{property: 'name', message: 'Name already exists', code: 'duplicate'}]},
        }))
        expect(markup).toContain('Create')
        expect(markup).toContain('Rejected')
        expect(markup).toContain('Name already exists')
    })

    it.each(['anyOf', 'oneOf'])('renders annotations in the selected %s branch', keyword => {
        const schema: RJSFSchema = freeze({
            [keyword]: [
                {title: 'Text', type: 'object', properties: {text: {type: 'string', 'ui:placeholder': 'Selected branch'}}},
                {title: 'Count', type: 'object', properties: {count: {type: 'number'}}},
            ],
        })
        const markup = renderToStaticMarkup(createElement(SchemaForm, {schema, validator, formData: {text: 'hello'}}))
        expect(markup).toContain('placeholder="Selected branch"')
    })
})
