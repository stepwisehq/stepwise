import { ElementType, HTMLAttributes, ReactNode } from "react"

export interface TextProps extends HTMLAttributes<HTMLElement> {
    children?: ReactNode
}

export const Text: React.FC<TextProps> = ({children, ...otherProps}) => {
    return <span {...otherProps}>{children}</span>
}