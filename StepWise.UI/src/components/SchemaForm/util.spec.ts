import { describe, expect, it } from 'vitest'
import { createSchemaUtils, RJSFSchema, getUiOptions } from '@rjsf/utils'
import validator from '@rjsf/validator-ajv8'
import { embedTaskSchema, schemaAnnotations, settingsFormDataChanged } from './util'

const freeze = <T extends object>(value: T): T => {
    Object.values(value).forEach(child => { if (child && typeof child === 'object') freeze(child) })
    return Object.freeze(value)
}

describe('schemaAnnotations', () => {
    it('preserves explicit UI settings without mutating either input', () => {
        const schema = freeze({type: 'string' as const, 'ui:placeholder': 'Embedded', 'ui:widget': 'textarea'})
        const ui = freeze({'ui:placeholder': 'Explicit', 'ui:options': {rows: 5}})
        expect(schemaAnnotations(schema, ui)).toEqual({
            'ui:placeholder': 'Explicit', 'ui:widget': 'textarea', 'ui:options': {placeholder: 'Explicit', widget: 'textarea', rows: 5},
        })
        expect(ui).toEqual({'ui:placeholder': 'Explicit', 'ui:options': {rows: 5}})
    })

    it('gives explicit UI options precedence across both annotation syntaxes', () => {
        const schema = freeze({'ui:placeholder': 'Embedded', 'ui:options': {placeholder: 'Embedded option', rows: 3}})
        const ui = freeze({'ui:placeholder': 'Explicit', 'ui:options': {rows: 5}})
        expect(getUiOptions(schemaAnnotations(schema, ui))).toEqual({placeholder: 'Explicit', rows: 5})
        expect(getUiOptions(schemaAnnotations(schema, {'ui:options': {placeholder: 'Explicit option'}}))).toEqual({placeholder: 'Explicit option', rows: 3})
    })
})

describe('embedTaskSchema', () => {
    it('resolves local definitions and property references inside the step form without hoisting', () => {
        const schema = freeze({
            type: 'object' as const,
            properties: {
                first: {type: 'array' as const, items: {type: 'string' as const, 'ui:placeholder': 'Value'}},
                second: {$ref: '#/properties/first'},
                headers: {type: 'object' as const, additionalProperties: {$ref: '#/$defs/values'}},
            },
            $defs: {values: {type: 'array' as const, items: {type: 'string' as const}}},
            default: {$ref: '#/a-data-value'},
        })
        const embedded = embedTaskSchema(schema)
        const root = {type: 'object' as const, properties: {parameters: embedded}}
        const utils = createSchemaUtils(validator, root)
        expect(JSON.parse(JSON.stringify(utils.retrieveSchema(embedded.properties!.second as RJSFSchema)))).toEqual(embedded.properties!.first)
        expect(JSON.parse(JSON.stringify(utils.retrieveSchema((embedded.properties!.headers as RJSFSchema).additionalProperties as RJSFSchema)))).toEqual(schema.$defs.values)
        expect(root).not.toHaveProperty('$defs')
        expect(embedded.default).toEqual(schema.default)
        expect(schema.properties.second.$ref).toBe('#/properties/first')
    })

    it('resolves repeated nested objects and escaped JSON pointer names', () => {
        const header: RJSFSchema = {type: 'object', properties: {value: {type: 'string'}}}
        const schema: RJSFSchema = {
            type: 'object',
            properties: {
                'a/b~c': {type: 'array', items: header},
                second: {type: 'array', items: {$ref: '#/properties/a~1b~0c/items'}},
            },
            examples: [{$ref: '#/properties/a~1b~0c/items'}],
        }
        const embedded = embedTaskSchema(schema)
        const root: RJSFSchema = {type: 'object', properties: {parameters: embedded}}
        const utils = createSchemaUtils(validator, root)
        const items = (embedded.properties!.second as RJSFSchema).items as RJSFSchema
        expect(JSON.parse(JSON.stringify(utils.retrieveSchema(items)))).toEqual(header)
        expect(embedded.examples).toEqual(schema.examples)
    })

    it('rebases recursive root references and combinators while retaining external references', () => {
        const actual = embedTaskSchema({
            anyOf: [{$ref: '#'}, {$ref: '#/$defs/a~1b~0c'}, {$ref: 'https://example.com/schema'}],
            $defs: {'a/b~c': {type: 'string'}},
            items: {$ref: '#/$defs/a~1b~0c'},
        })
        expect(actual).toEqual({
            anyOf: [{$ref: '#/properties/parameters'}, {$ref: '#/properties/parameters/$defs/a~1b~0c'}, {$ref: 'https://example.com/schema'}],
            $defs: {'a/b~c': {type: 'string'}},
            items: {$ref: '#/properties/parameters/$defs/a~1b~0c'},
        })
    })
})

describe('settingsFormDataChanged', () => {
    const schema: RJSFSchema = {type: 'object', properties: {
        method: {type: 'string', default: 'GET'}, values: {type: 'array', items: {type: 'string'}},
    }}
    it('ignores default reconciliation and accepts structural edits without an ID', () => {
        expect(settingsFormDataChanged(schema, {}, {method: 'GET'})).toBe(false)
        expect(settingsFormDataChanged(schema, {method: 'GET'}, {method: 'GET', values: ['first']})).toBe(true)
        expect(settingsFormDataChanged(schema, {method: 'GET', values: ['first']}, {method: 'GET', values: []})).toBe(true)
    })
})
