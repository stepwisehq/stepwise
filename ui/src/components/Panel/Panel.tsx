import clsx from "clsx"
import { memo, useMemo, useRef, useState } from "react"
import { MoveResult, Orientation, PositionProps, useDrag, useMove } from "react-aria"
import { DOMAttributes } from '@react-types/shared'
import { Axis } from "../types"
import { SizeAxis } from "@react-types/overlays"


export interface PanelProps extends React.PropsWithChildren<{}> {
    id: string
    className?: string
    initX?: number
    initY?: number
    axis: Axis
    sizeAxis?: SizeAxis
    offset?: 'inside' | 'outside'
}

interface userPrefs {
    xSize?: number
    ySize?: number
}

export function SwPanel({id, children, ...props}: PanelProps) {
    const userPrefsKey = `sw/ui/panel/prefs${id}`
    const userPrefs = useMemo(() => JSON.parse(localStorage.getItem(userPrefsKey) ?? "{}"), []) as userPrefs
    const {
        initX = 50,
        initY = 50,
        axis,
        offset = 'inside'
    } = props

    const xRef = useRef(userPrefs.xSize ?? initX)
    const [x, setX] = useState(userPrefs.xSize ?? initX)

    const [isMoving, setMoving] = useState(false)
    const {moveProps} = useMove({
        onMove(e) {
            if (axis == "left") xRef.current -= e.deltaX
            if (axis == "right") xRef.current += e.deltaX
            userPrefs.xSize = xRef.current
            localStorage.setItem(userPrefsKey, JSON.stringify(userPrefs))
            setX(xRef.current)
        },
        onMoveStart() {
            setMoving(true)
        },
        onMoveEnd() {
            setMoving(false)
        }
    })

    console.log(axis, offset)

    return (
    <div className={clsx("relative", props.className)} style={{width: `${x}px`}}>
        <ResizeHandle moveProps={moveProps} isMoving={isMoving} axis={axis} offset={offset} />
        {children}
    </div>)
}

interface ResizeHandleProps {
    moveProps: DOMAttributes
    axis: Axis
    offset: 'inside' | 'outside'
    isMoving?: boolean
}

const PlacementStyles = {
    left: {
        inside: "top-0 bottom-0 left-0 w-1 h-full",
        outside: "top-0 bottom-0 -left-1 w-1 h-full"
    },
    right: {
        inside: "top-0 bottom-0 right-0 w-1 h-full",
        outside: "top-0 bottom-0 -right-1 w-1 h-full"
    },
    top: {
        inside: "top-0 left-0 right-0 h-1 w-full",
        outside: "-top-1 left-0 right-0 h-1 w-full",
    },
    bottom: {
        inside: "bottom-0 left-0 right-0 h-1 w-full",
        outside: "bottom-0 left-0 right-0 h-1 w-full"
    }
}

const ResizeHandle = ({moveProps, axis, offset, isMoving = false}: ResizeHandleProps) => (
    <div {...moveProps} className={clsx(
        PlacementStyles[axis][offset],
        isMoving && "bg-blue-400 cursor-col-resize",
        "absolute bg-transparent hover:bg-blue-400 hover:cursor-col-resize",
        "transition transition-colors hover:delay-100"
    )}/>
)