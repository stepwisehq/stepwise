import clsx from "clsx"
import React, { InputHTMLAttributes, LabelHTMLAttributes, ReactElement, ReactNode, RefObject, TextareaHTMLAttributes, useEffect, useRef } from "react"
import { useFocusRing } from "react-aria"
import { Input, InputContext, Label, Text, TextField, TextFieldProps } from "react-aria-components"

import './TextField.css'
import { Icon } from "../Icon"
import { TablerIconsProps } from "@tabler/icons-react"

const Styles = {
        focusRing: 'ring-gray-300 dark:ring-gray-800 ring-4 shadow-outline',
        focus: 'focus:ring-gray-300 focus:dark:ring-gray-800 focus:ring-2',
        border: 'border border-gray-400 rounded',
        transition: 'transition ease-in-out duration-150'
}

export interface AriaTextFieldProps extends TextFieldProps {
    label?: string
    description?: string
    errorMessage?: string
    placeholder?: string
    icon?: (props: TablerIconsProps) => React.ReactElement
}

export const AriaTextField = (props: AriaTextFieldProps) => {
    const {
        label,
        description,
        errorMessage,
        ...otherProps
    } = props

    return (
        <TextField {...otherProps}>
            <InputInternals {...props}/>
        </TextField>
    )
}

function InputInternals(props: AriaTextFieldProps) {
    const {
        label,
        description,
        errorMessage,
        icon,
        ...otherProps
    } = props

    const inputContext = React.useContext(InputContext)
    // console.log("Input context", inputContext)

    return (<>
        <Label>{label}</Label>
        <div className={clsx(
            "textfield__input-wrapper relative flex items-center",
        )}>
            <Input
                className={({isFocusVisible}) => clsx(
                    isFocusVisible ? Styles.focusRing : Styles.focus,
                    Styles.border,
                    Styles.transition,
                    "relative bg-gray-100 appearance-none w-full text-gray-700 leading-tight",
                    "form-input bg-transparent py-1 w-full outline-none rounded",
                    icon ? "px-8" : "px-4",
            )}/>
            {icon && <Icon className="absolute left-1 text-gray-500" icon={icon}/>}
        </div>
        {description && <Text slot="description">{description}</Text>}
        {errorMessage && <Text slot="errorMessage">{errorMessage}</Text>}
    </>)
}