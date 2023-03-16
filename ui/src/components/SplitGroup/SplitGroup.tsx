import { ReactElement } from "react"


interface Props {
    children: [ReactElement, ReactElement]
}

export const SplitGroup = ({children}: Props) => {
    return (
    <div className="flex justify-between items-center w-full h-full min-h-0">
        {children[0]}
        {children[1]}
    </div>)
}