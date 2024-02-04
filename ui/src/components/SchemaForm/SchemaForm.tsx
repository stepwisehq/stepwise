import {
    TemplatesType,
    BaseInputTemplateProps,
    FieldTemplateProps,
    SubmitButtonProps,
    getSubmitButtonOptions,
    IconButtonProps,
    WidgetProps} from '@rjsf/utils'
import { FormProps, ThemeProps, withTheme } from '@rjsf/core'

import { SwTextField as TextField } from '../TextField/TextField'
import { ErrorDto } from '@/client'
import { JSONPath } from 'jsonpath-plus'
import { SwButton } from '../Button/Button'
import { SwCheckbox } from '../Checkbox/Checkbox'

import "./SchemaForm.css"
import { SwSelectItem, Select } from '../Select/Select'
import { SwTagField } from '../TagField/TagField'
import { useListData } from 'react-stately'
import { Tag } from 'react-aria-components'

const templates: Partial<TemplatesType> = {
    BaseInputTemplate: (props: BaseInputTemplateProps) => {
    // console.log('Base input', props)
        const _onChange = (value: string) => props.onChange(value === '' ? props.options.emptyValue : value)
        return (
      <TextField
          slot="rjsf"
          autoFocus={props.autofocus}
          label={props.label}
          id={props.id}
          name={props.id}
          type={props.type}
          value={props.value ?? ''}
          defaultValue={props.value}
          onChange={_onChange}
          isReadOnly={props.readonly}
          errorMessage={props.rawErrors?.join(', ')}
      />
        )
    },
    FieldTemplate: (props: FieldTemplateProps) => {
    // console.log("Field", props)
        return (
            <>
                {props.children}
            </>
        )
    },
    // @ts-ignore
    ButtonTemplates: {
        SubmitButton: (props: SubmitButtonProps) => {
            const { uiSchema } = props
            const { norender, submitText } = getSubmitButtonOptions(uiSchema)
            if (norender) {
                return null
            }
            return (
            //<Button type="submit">{submitText || 'Submit'}</Button>
            <SwButton type="submit" variant="primary" size="lg" slot="rjsf">{submitText || 'Submit'}</SwButton>
            )
        },
        AddButton: (props: IconButtonProps) => {
            return (
            <SwButton slot="rjsf" onPress={(e) => {
                const event = e as any
                event.preventDefault = () => {}
                props.onClick!(e as any)
            }}
            >
                Add
            </SwButton>
            )
        },
        RemoveButton: (props: IconButtonProps) => {
            return (
            <SwButton slot="rjsf" onPress={(e) => {
                const event = e as any
                event.preventDefault = () => {}
                props.onClick!(e as any)
            }}>
                Remove
            </SwButton>
            )
        },
    },
}

const theme: ThemeProps = {
    templates: templates,
    widgets: {
        // TagFieldWidget: (props: WidgetProps) => {

        //     const items = useListData({initialItems: [{id: "foo", name: "foo"}]})

        //     console.log('value', props.value)

        //     return <SwTagField onChange={(data) => {console.log('data', data); props.onChange(data) }} items={items.items} >
        //         {item => <Tag id={item.id}><div>{item.name}</div></Tag>}
        //         {item => <Item id={item.id}>{item.name}</Item>}
        //     </SwTagField>
        // },
        // UserTagFieldWidget: (props: WidgetProps) => {

        //     const items = useListData({initialItems: [{id: "foo", name: "foo"}]})

        //     console.log('value', props.value)

        //     return <SwTagField onChange={(data) => {console.log('data', data); props.onChange(data) }} items={items.items} >
        //         {item => <Tag id={item.id}><div>{item.name}</div></Tag>}
        //         {item => <Item id={item.id}>{item.name}</Item>}
        //     </SwTagField>
        // },
        CheckboxWidget: (props) => {
            const { label, value, onChange } = props
            console.log("Checkbox", props)

            const _onChange = (e: boolean) => {
                console.log("Checkbox changed", e)
                onChange(e)
            }

            return (
                <SwCheckbox isSelected={!!value} onChange={_onChange}>
                    {label}
                </SwCheckbox>
            )
        },
        SelectWidget: (props) => {
            const { hideLabel, label, options, onChange, id } = props
            console.log("Select ID", id)
            const { enumOptions, enumDisabled, emptyValue: optEmptyVal } = options
            console.log("select props", props)
            return (
                <Select
                    key={id}
                    label={!hideLabel ? label : undefined}
                    isDisabled={props.readonly}
                    selectedKey={props.value}
                    onSelectionChange={onChange}
                >
                    {Array.isArray(enumOptions) &&
                    enumOptions.map(({ value, label }, i: number) => {
                        const disabled: boolean = Array.isArray(enumDisabled) && enumDisabled.indexOf(value) !== -1
                        return (
                        <SwSelectItem key={value} id={value}>
                        {label}
                        </SwSelectItem>
                        )
                    })}
                </Select>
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

    return <ThemedForm {...props} extraErrors={extraErrors} className="sw-schemaform" />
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