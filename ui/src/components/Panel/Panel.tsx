import clsx from "clsx"
import { useRef, useState } from "react"
import { MoveResult, Orientation, PositionProps, useDrag, useMove } from "react-aria"
import { DOMAttributes } from '@react-types/shared'
import { Axis } from "../types"


export interface PanelProps extends React.PropsWithChildren<{}> {
    id: string
    className?: string
    initX?: number
    initY?: number
}

export function Panel({children, ...props}: PanelProps) {
    const {
        initX = 50,
        initY = 50,
    } = props

    const xRef = useRef(initX)
    const [x, setX] = useState(initX)


    const [isMoving, setMoving] = useState(false)
    const {moveProps} = useMove({
        onMove(e) {
            xRef.current += e.deltaX
            setX(xRef.current)
        },
        onMoveStart() {
            setMoving(true)
        },
        onMoveEnd() {
            setMoving(false)
        }
    })

    return (
    <div className={clsx("relative", props.className)} style={{width: `${x}px`}}>
        <ResizeHandle moveProps={moveProps} isMoving={isMoving}/>
        {children}
    </div>)
}

interface ResizeHandleProps {
    moveProps: DOMAttributes
    axis?: Axis
    isMoving?: boolean
}

const PlacementStyles = {
    left: "top-0 bottom-0 left-0 w-1 h-full",
    right: "top-0 bottom-0 right-0 w-1 h-full",
    top: "top-0 left-0 right-0 h-1 w-full",
    bottom: "bottom-0 left-0 right-0 h-1 w-full"
}

const ResizeHandle = ({moveProps, axis = "right", isMoving = false}: ResizeHandleProps) => (
    <div {...moveProps} className={clsx(
        PlacementStyles[axis],
        isMoving && "bg-blue-400 cursor-col-resize",
        "absolute bg-transparent hover:bg-blue-400 hover:cursor-col-resize",
        "transition transition-colors hover:delay-100"
    )}/>
)