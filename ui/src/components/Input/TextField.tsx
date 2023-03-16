import { IconBell } from "@tabler/icons";
import clsx from "clsx";
import React, { ReactElement, useEffect, useRef } from "react";
import { useFocusRing, useTextField } from "react-aria"

export interface TextFieldProps {
    label?: string,
    placeholder?: string,
    defaultValue?: string,
    isRequired?: boolean,
    isReadOnly?: boolean,
    isDisabled?: boolean,
    tight?: boolean,
    icon?: ReactElement
    onChange?: (value: string) => void
}

const Styles = {
    focusRing: 'ring-gray-300 dark:ring-gray-800 ring-4 shadow-outline',
    focus: 'focus:ring-gray-300 focus:dark:ring-gray-800 focus:ring-2',
    border: 'border border-gray-200 rounded',
    transition: 'transition ease-in-out duration-150'
}


export const TextField = (props: TextFieldProps) => {
  const {label, tight, icon} = props
  let ref = useRef(null)
  let { labelProps, inputProps } = useTextField(props, ref)

  let {focusProps, isFocusVisible} = useFocusRing({
    isTextInput: true,
  })

  useEffect(() => {
    console.log(isFocusVisible)
  }, [isFocusVisible])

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
        <input
          className={clsx("bg-transparent py-1 px-4 w-full outline-none rounded", Styles.focus, icon && "px-8")}
          {...inputProps}
          {...focusProps}
        />
        <div className="absolute top-0 bottom-0 my-auto left-1 max-h-fit text-slate-800">
        {icon}
        </div>
      </div>
    </div>
  );
}
