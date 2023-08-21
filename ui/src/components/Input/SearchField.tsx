import { IconSearch } from "@tabler/icons-react"
import { LegacyTextField, TextFieldBase, TextFieldProps } from "./TextField"

import { AriaSearchFieldProps, useSearchField } from 'react-aria'
import { useRef } from "react"
import { useSearchFieldState } from "react-stately"

export interface SearchFieldProps extends AriaSearchFieldProps, TextFieldProps {}

export const SearchField = (props: SearchFieldProps) => {
    const inputRef = useRef(null)

    let state = useSearchFieldState(props)
    const { labelProps, inputProps } = useSearchField(props, state, inputRef)

    const {
        icon = <IconSearch/>,
        ...otherProps
    } = props

    return (
        <TextFieldBase
            {...otherProps}
            inputRef={inputRef}
            icon={icon}
            labelProps={labelProps}
            inputProps={inputProps}/>
    )

}