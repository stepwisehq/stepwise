import { describe, expect, it } from 'vitest'

import { ErrorDto } from '@/client'
import { swErrorToExtraErrors } from './SchemaForm'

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
