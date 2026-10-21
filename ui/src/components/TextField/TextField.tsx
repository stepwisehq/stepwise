import { ReactNode, Ref, forwardRef } from 'react'
import {
    FieldError,
    Label,
    Text,
    TextField,
    TextFieldProps,
} from 'react-aria-components'
import { TablerIconsProps } from '@tabler/icons-react'

import { Icon } from '../Icon'
import { SwInput } from './Input'
import { SwTextArea } from './TextArea'

export interface SwTextFieldProps extends Omit<TextFieldProps, 'children'> {
    label?: ReactNode
    description?: ReactNode
    errorMessage?: ReactNode
    placeholder?: string
    icon?: React.ElementType<TablerIconsProps>
    fieldType?: 'input' | 'textarea'
}

export const SwTextField = forwardRef(({
    label,
    description,
    errorMessage,
    placeholder,
    icon,
    fieldType = 'input',
    isInvalid,
    validationBehavior = 'aria',
    ...fieldProps
}: SwTextFieldProps, ref: Ref<HTMLInputElement | HTMLTextAreaElement>) => (
    <TextField
        {...fieldProps}
        isInvalid={isInvalid ?? !!errorMessage}
        validationBehavior={validationBehavior}
    >
        {label && <Label>{label}</Label>}
        <div className="textfield__input-wrapper relative flex items-center">
            {fieldType === 'input'
                ? <SwInput
                    ref={ref as Ref<HTMLInputElement>}
                    withIcon={!!icon}
                    placeholder={placeholder}
                />
                : <SwTextArea
                    ref={ref as Ref<HTMLTextAreaElement>}
                    placeholder={placeholder}
                />}
            {icon && <Icon className="absolute left-1 text-content-muted" icon={icon}/>}
        </div>
        {description && <Text slot="description">{description}</Text>}
        <FieldError className="text-sm text-danger">{errorMessage}</FieldError>
    </TextField>
))
