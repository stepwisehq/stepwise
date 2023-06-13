import {
  TemplatesType,
  BaseInputTemplateProps,
  FieldTemplateProps,
  SubmitButtonProps,
  getSubmitButtonOptions} from '@rjsf/utils'
import { ThemeProps, withTheme } from '@rjsf/core'
import { Button } from '../Button'
import { AriaTextField as TextField } from '../AriaTextField/TextField'

const templates: Partial<TemplatesType> = {
  BaseInputTemplate: (props: BaseInputTemplateProps) => {
    console.log('Base input', props)
    const _onChange = (value: string) => props.onChange(value === '' ? props.options.emptyValue : value)
    return (
      <TextField
        autoFocus={props.autofocus}
        label={props.label}
        id={props.id}
        name={props.id}
        type={props.type}
        value={props.value}
        defaultValue={props.value}
        onChange={_onChange}
        errorMessage={props.rawErrors?.join(', ')}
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
  // @ts-ignore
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

const theme: ThemeProps = {
  templates: templates,

}

export const SchemaForm = withTheme(theme)