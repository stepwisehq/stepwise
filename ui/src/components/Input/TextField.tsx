import clsx from "clsx"
import React, { InputHTMLAttributes, LabelHTMLAttributes, ReactElement, ReactNode, RefObject, TextareaHTMLAttributes, useEffect, useRef } from "react"
import { AriaFieldProps, AriaTextFieldProps, useFocusRing, useTextField } from "react-aria"

export interface TextFieldProps extends AriaTextFieldProps {
    name?: string,
    placeholder?: string,
    defaultValue?: string,
    isRequired?: boolean,
    isReadOnly?: boolean,
    isDisabled?: boolean,
    tight?: boolean,
    icon?: ReactElement
}

const Styles = {
    focusRing: 'ring-gray-300 dark:ring-gray-800 ring-4 shadow-outline',
    focus: 'focus:ring-gray-300 focus:dark:ring-gray-800 focus:ring-2',
    border: 'border border-gray-200 rounded',
    transition: 'transition ease-in-out duration-150'
}


export const LegacyTextField = (props: TextFieldProps) => {
    const {label, tight, icon} = props
    let inputRef = useRef(null)
    let { labelProps, inputProps } = useTextField(props, inputRef)

    // let {focusProps, isFocusVisible} = useFocusRing({
    //   isTextInput: true,
    // })

    return (
    <TextFieldBase
        icon={icon}
        inputRef={inputRef}
        label={label}
        labelProps={labelProps}
        inputProps={inputProps} />
    )
}


export interface TextFieldBaseProps extends AriaTextFieldProps {
    icon?: ReactElement,
    inputRef:  RefObject<HTMLInputElement | HTMLTextAreaElement>,
    label?: ReactNode,
    labelProps?: LabelHTMLAttributes<HTMLLabelElement>,
    inputProps: InputHTMLAttributes<HTMLInputElement> | TextareaHTMLAttributes<HTMLTextAreaElement>,
    multiline?: boolean
    tight?: boolean
    wrapperChildren?: ReactElement,
}

export const TextFieldBase = (props: TextFieldBaseProps) => {
    const {icon, inputRef, label, labelProps, multiline, inputProps, tight, wrapperChildren} = props

    const ElementType: React.ElementType = multiline ? 'textarea' : 'input' as React.ElementType


    const {focusProps, isFocusVisible} = useFocusRing({
        isTextInput: true,
    })

    return (
    <div className={clsx(!tight && "mb-4")}>
      {label ? <label
          className="block text-gray-700 text-sm font-bold mb-2"
          {...labelProps}
      >
        {props.label}
      </label> : null }
      <div
          className={clsx(Styles.border, isFocusVisible && Styles.focusRing, Styles.transition, "relative bg-gray-200 appearance-none w-full text-gray-700 leading-tight")}
      >
        <ElementType
            className={clsx("form-input bg-transparent py-1 px-4 w-full outline-none rounded", Styles.focus, icon && "px-8")}
            {...inputProps}
            {...focusProps}
            ref={inputRef as any}
        />
        <div className="absolute top-0 bottom-0 my-auto left-1 max-h-fit text-slate-800">
        {icon}
        {wrapperChildren}
        </div>
      </div>
    </div>
    )
}