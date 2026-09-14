import { RadioGroup as AriaRadioGroup, Radio as AriaRadio } from 'react-aria-components'
import type {
    RadioGroupProps as AriaRadioGroupProps,
    RadioProps as AriaRadioProps
} from 'react-aria-components'
import {Label, Text} from 'react-aria-components'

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
            {errorMessage && <Text slot="errorMessage">{errorMessage}</Text>}
        </AriaRadioGroup>
    )
}

export const SwRadio = ({children, ...props}: AriaRadioProps) => {
    return <AriaRadio

        {...props}>{children}</AriaRadio>
}
