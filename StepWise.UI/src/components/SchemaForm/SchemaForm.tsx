import {
    TemplatesType,
    BaseInputTemplateProps,
    FieldTemplateProps,
    SubmitButtonProps,
    getSubmitButtonOptions,
    IconButtonProps,
    getUiOptions,
    getTemplate,
    WrapIfAdditionalTemplateProps,
    ADDITIONAL_PROPERTY_FLAG,
    labelValue,
    ArrayFieldItemTemplateProps,
    RegistryFieldsType,
    FieldProps,
    GenericObjectType} from '@rjsf/utils'
import { FormProps, IChangeEvent, ThemeProps, withTheme, getDefaultRegistry } from '@rjsf/core'

import { SwTextField, SwTextField as TextField } from '../TextField/TextField'
import { ErrorDto } from '@/client'
import { JSONPath } from 'jsonpath-plus'
import { SwButton } from '../Button/Button'
import { SwCheckbox } from '../Checkbox/Checkbox'

import "./SchemaForm.css"
import { SwSelectItem, SwSelect } from '../Select/Select'
import { FocusEvent, FormEvent, MouseEvent } from 'react'
import { SwIcon } from '../Icon/Icon'
import { IconTrash } from '@tabler/icons-react'
import { schemaAnnotations } from './util'
import { JSONSchema7 } from 'json-schema'

const templates: Partial<TemplatesType> = {
    BaseInputTemplate: (props: BaseInputTemplateProps) => {
        const _onChange = (value: string) => props.onChange(value === '' ? props.options.emptyValue : value)
        const label = labelValue(props.label, props.hideLabel, undefined)
        return (
            <TextField
                slot="rjsf"
                autoFocus={props.autofocus}
                id={props.id}
                label={label}
                aria-label={!label ? props.label || props.placeholder || 'Value' : undefined}
                name={props.id}
                placeholder={props.placeholder}
                type={props.type}
                value={props.value ?? ''}
                onChange={_onChange}
                isReadOnly={props.readonly}
                isDisabled={props.disabled}
                isRequired={props.required}
                errorMessage={props.rawErrors?.join(', ')}
            />
        )
    },
    FieldTemplate: (props: FieldTemplateProps) => {
        if (props.hidden) return <div hidden>{props.children}</div>
        const {registry, uiSchema} = props
        const uiOptions = getUiOptions(uiSchema)

        const WrapIfAdditionalTemplate = getTemplate(
            'WrapIfAdditionalTemplate',
            registry,
            uiOptions
        )

        return (
            <WrapIfAdditionalTemplate {...props}>
                {props.children}
                {props.description}
                {props.errors}
                {props.help}
            </WrapIfAdditionalTemplate>
        )
    },
    ArrayFieldItemTemplate: (props: ArrayFieldItemTemplateProps) => {
        const { readonly, disabled, hasToolbar, index, buttonsProps } = props
        return <div className='flex items-center gap-2'>
            {props.children}
            {!readonly && hasToolbar && buttonsProps.hasRemove && (
                <SwButton
                    aria-label={`Remove item ${index + 1}`}
                    isDisabled={disabled}
                    onPress={() => buttonsProps.onRemoveItem()}
                >
                    <SwIcon icon={IconTrash} />
                </SwButton>
            )}
        </div>
    },
    WrapIfAdditionalTemplate: (props: WrapIfAdditionalTemplateProps) => {
        const { id, label, disabled, onKeyRename, onRemoveProperty, schema, children, uiSchema = {}, registry, classNames, style, readonly } = props
        const additional = ADDITIONAL_PROPERTY_FLAG in schema

        if (!additional) return <>{children}</>


        const placeholder = getUiOptions(uiSchema).placeholder ?? ""

        const handleBlur = (event: FocusEvent<HTMLInputElement>) => onKeyRename(event.target.value)

        return (
            <div>
                <div className='flex gap-2'>
                    <TextField
                        slot="rjsf"
                        aria-label="Property name"
                        id={`${id}-key`}
                        name={`${id}-key`}
                        placeholder={placeholder}
                        key={label}
                        defaultValue={label}
                        type="text"
                        onBlur={!readonly ? handleBlur : undefined}
                        isReadOnly={readonly}
                        isDisabled={disabled}
                    />
                    <SwButton aria-label={`Remove ${label}`} isDisabled={disabled || readonly} onPress={() => onRemoveProperty()}><SwIcon icon={IconTrash}/></SwButton>
                </div>
                <div className="pl-4 pt-2">{children}</div>
            </div>
        )
    },
    ButtonTemplates: {
        ...getDefaultRegistry().templates.ButtonTemplates,
        SubmitButton: (props: SubmitButtonProps) => {
            const { uiSchema } = props
            const { norender, submitText } = getSubmitButtonOptions(uiSchema)
            if (norender) {
                return null
            }
            return (
            <SwButton type="submit" variant="primary" slot="rjsf">{submitText || 'Submit'}</SwButton>
            )
        },
        AddButton: (props: IconButtonProps) => {
            return (
            <SwButton aria-label={props["aria-label"]} isDisabled={props.disabled} slot="rjsf" onClick={event => props.onClick?.(event as MouseEvent<HTMLButtonElement>)}
            >
                Add
            </SwButton>
            )
        },
        RemoveButton: (props: IconButtonProps) => {
            return (
            <SwButton aria-label={props["aria-label"]} isDisabled={props.disabled} slot="rjsf" onClick={event => props.onClick?.(event as MouseEvent<HTMLButtonElement>)}>
                Remove
            </SwButton>
            )
        },
    },
}

const DefaultSchemaField = getDefaultRegistry().fields.SchemaField

const fields: RegistryFieldsType = {
    SchemaField: (props: FieldProps) => {
        const resolvedSchema = props.registry.schemaUtils.retrieveSchema(props.schema, props.formData)
        return <DefaultSchemaField {...props} uiSchema={schemaAnnotations(resolvedSchema, props.uiSchema)} />
    },
    ArraySchemaField: (props: FieldProps) => {
        const { SchemaField } = props.registry.fields
        const name = props.schema.type === 'string' ? '' : props.name
        return <SchemaField {...props} name={name} />
    }
}

const theme: ThemeProps = {
    templates: templates,
    fields,
    widgets: {
        CheckboxWidget: (props) => {
            const { label, value, onChange, readonly, disabled } = props

            const _onChange = (e: boolean) => {
                onChange(e)
            }

            return (
                <SwCheckbox isDisabled={disabled} isReadOnly={readonly} isSelected={!!value} onChange={_onChange}>
                    {label}
                </SwCheckbox>
            )
        },
        TextareaWidget: (props) => {
            const _onChange = (value: string) => props.onChange(value === '' ? props.options.emptyValue : value)
            return (
                <SwTextField
                    fieldType='textarea'
                    slot="rjsf"
                    autoFocus={props.autofocus}
                    id={props.id}
                    label={labelValue(props.label, props.hideLabel, undefined)}
                    aria-label={props.hideLabel ? props.label || props.placeholder || 'Value' : undefined}
                    name={props.id}
                    placeholder={props.placeholder}
                    type={props.type}
                    value={props.value ?? ""}
                    onChange={_onChange}
                    isReadOnly={props.readonly}
                    isDisabled={props.disabled}
                    isRequired={props.required}
                    errorMessage={props.rawErrors?.join(', ')}
                />
            )
        },
        SelectWidget: (props) => {
            const { hideLabel, label, options, onChange, id } = props
            const { enumOptions, enumDisabled, emptyValue: optEmptyVal } = options
            return (
                <SwSelect
                    key={id}
                    label={!hideLabel ? label : undefined}
                    aria-label={hideLabel ? label || 'Value' : undefined}
                    isDisabled={props.readonly || props.disabled}
                    isRequired={props.required}
                    isInvalid={!!props.rawErrors?.length}
                    errorMessage={props.rawErrors?.join(', ')}
                    selectedKey={props.value}
                    onSelectionChange={onChange}
                >
                    {Array.isArray(enumOptions) &&
                    enumOptions.map(({ value, label }, i: number) => {
                        const disabled: boolean = Array.isArray(enumDisabled) && enumDisabled.indexOf(value) !== -1
                        return (
                        <SwSelectItem key={value} id={value} isDisabled={disabled}>
                        {label}
                        </SwSelectItem>
                        )
                    })}
                </SwSelect>
            )
        },
    }
}

export interface SchemaFormProps extends FormProps {
    swError?: ErrorDto
}

export const ThemedForm = withTheme(theme)

export const SchemaForm = ({extraErrors, ...props}: SchemaFormProps) => {
    extraErrors = props.swError ? swErrorToExtraErrors(props.swError) : extraErrors

    return <ThemedForm
        {...props}
        uiSchema={schemaAnnotations(props.schema, props.uiSchema)}
        extraErrors={extraErrors}
        noHtml5Validate
        className="sw-schemaform"
    />
}

export function swErrorToExtraErrors(error: ErrorDto) {
    const errors = {
        "__errors": [error.message]
    } as any
    for (const err of error.errors ?? []) {
        const path = JSONPath.toPathArray(err.property)
        let pointer = errors
        for (const part of path) {
            pointer[part] ??= {}
            pointer = pointer[part]
        }
        pointer["__errors"] ??= []
        pointer["__errors"].push(err.message)
    }
    return errors
}

export type SubmitHandler<T = any, S extends JSONSchema7 = any, F extends GenericObjectType = any> = (data: IChangeEvent<T, S, F>, event: FormEvent<any>) => void
