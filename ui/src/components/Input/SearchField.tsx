import { IconSearch } from "@tabler/icons";
import { TextField, TextFieldProps } from "./TextField";



export const SearchField = (props: TextFieldProps) => {
    const {
        icon = <IconSearch/>,
        ...otherProps
    } = props

    return (
        <TextField {...otherProps} icon={icon} />
    )

}