import { RJSFSchema, UiSchema, getUiOptions, deepEquals, getDefaultFormState } from '@rjsf/utils'
import validator from '@rjsf/validator-ajv8'
import { cloneDeep } from 'lodash-es'

export function schemaAnnotations(schema: RJSFSchema, uiSchema: UiSchema = {}): UiSchema {
    const annotations = Object.fromEntries(Object.entries(schema).filter(([key]) => key.startsWith('ui:')))
    return {
        ...annotations,
        ...uiSchema,
        'ui:options': {...getUiOptions(annotations), ...getUiOptions(uiSchema)},
    }
}

// Exporter references are relative to the task schema root, which moves when embedded in a step form.
export function embedTaskSchema(schema: RJSFSchema): RJSFSchema {
    const embedded = cloneDeep(schema)
    const visit = (node: RJSFSchema) => {
        if (node.$ref === '#' || node.$ref?.startsWith('#/')) {
            node.$ref = `#/properties/parameters${node.$ref.slice(1)}`
        }
        for (const keyword of ['properties', 'patternProperties', '$defs', 'definitions', 'dependentSchemas'] as const) {
            Object.values(node[keyword] ?? {}).forEach(child => {
                if (child && typeof child === 'object') visit(child)
            })
        }
        for (const keyword of ['items', 'additionalProperties', 'additionalItems', 'contains', 'not', 'if', 'then', 'else', 'propertyNames'] as const) {
            const child = node[keyword]
            if (Array.isArray(child)) child.forEach(item => { if (typeof item === 'object') visit(item) })
            else if (child && typeof child === 'object') visit(child)
        }
        for (const keyword of ['allOf', 'anyOf', 'oneOf', 'prefixItems'] as const) {
            node[keyword]?.forEach((child: RJSFSchema) => { if (child && typeof child === 'object') visit(child) })
        }
    }
    visit(embedded)
    return embedded
}

export const settingsDefaultFormStateBehavior = {
    arrayMinItems: {populate: 'requiredOnly'},
} as const

export function settingsFormDataChanged(schema: RJSFSchema, current: unknown, updated: unknown): boolean {
    const defaults = getDefaultFormState(validator, schema, current, schema, false, settingsDefaultFormStateBehavior)
    return !deepEquals(defaults, updated)
}
