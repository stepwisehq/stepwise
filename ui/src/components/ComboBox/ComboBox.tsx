import * as React from "react"
import type { ComboBoxProps } from "@react-types/combobox"
import { useComboBoxState, useSearchFieldState } from "react-stately"
import { useComboBox, useFilter, useButton, useSearchField } from "react-aria"


import { Button } from "../Button"
import { IconSearch, IconX } from "@tabler/icons-react"
import { Popover } from "../Popover/Popover"
import { ListBox } from "./ListBox"
import { AriaSearchAutocompleteProps, useSearchAutocomplete } from "@react-aria/autocomplete"

export { Item } from "react-stately"

export function ComboBox<T extends object>(props: AriaSearchAutocompleteProps<T>) {
    let { contains } = useFilter({ sensitivity: "base" })
    let state = useComboBoxState({ ...props, defaultFilter: contains })

    let inputRef = React.useRef(null)
    let listBoxRef = React.useRef(null)
    let popoverRef = React.useRef(null)

    let { inputProps, listBoxProps, labelProps, clearButtonProps } = useSearchAutocomplete(
        {
            ...props,
            inputRef,
            listBoxRef,
            popoverRef
        },
        state
    )

    // Get props for the clear button from useSearchField
    let searchProps = {
        label: props.label,
        value: state.inputValue,
        onChange: (v: string) => state.setInputValue(v)
    }

    let clearButtonRef = React.useRef(null)
    let outerRef = React.useRef(null)

    return (
    <div className="inline-flex flex-col relative mt-4 w-52">
      <label
          {...labelProps}
          className="block text-sm font-medium text-gray-700 text-left"
      >
        {props.label}
      </label>
      <div
          ref={outerRef}
          className={`relative px-2 flex inline-flex flex-row items-center rounded-md overflow-hidden shadow-sm border-2 ${
          state.isFocused ? "border-pink-500" : "border-gray-300"
          }`}
      >

        <IconSearch aria-hidden="true" className="w-5 h-5 text-gray-500" />
        <input
            {...inputProps}
            ref={inputRef}
            className="w-full outline-none px-3 py-1 appearance-none"
        />
        <Button {...clearButtonProps}/>
        <button
            {...clearButtonProps}
            ref={clearButtonRef}
            style={{ visibility: state.inputValue !== "" ? "visible" : "hidden" }}
            className="cursor-default text-gray-500 hover:text-gray-600"
        >
          <IconX/>
        </button>
      </div>
    <Popover
        ref={popoverRef}
        triggerRef={outerRef}
        state={state}
        isOpen={state.isOpen}
        isNonModal
        placement="bottom start"
    >
        <ListBox {...listBoxProps} state={state} onSelectionChange={(e) => console.log(e)} selectionMode="none"/>
    </Popover>
    </div>
    )
}
