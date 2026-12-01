import { RadioGroup as AriaRadioGroup, Radio as AriaRadio } from 'react-aria-components'
import type {
    RadioGroupProps as AriaRadioGroupProps,
    RadioProps as AriaRadioProps
} from 'react-aria-components'
import {FieldError, Label, Text} from 'react-aria-components'

import './RadioGroup.css'

interface RadioGroupProps extends Omit<AriaRadioGroupProps, 'children'> {
    label?: string,
    description?: string,
    errorMessage?: string,
    children?: React.ReactNode
}

export const SwRadioGroup = ({
    label,
    description,
    errorMessage,
    children,
    ...props
}: RadioGroupProps) => {
    return (
        <AriaRadioGroup {...props}>
            {label && <Label>{label}</Label>}
            {children}
            {description && <Text slot="description">{description}</Text>}
            <FieldError className="text-sm text-danger">{errorMessage}</FieldError>
        </AriaRadioGroup>
    )
}

export const SwRadio = AriaRadio
