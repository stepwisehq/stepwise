import { SwText } from "@/components/Text/Text"
import { observer } from "mobx-react-lite"
import { useLabel } from "react-aria"
import { Label, LabelContext } from "react-aria-components"

export interface CountGroupProps {
    label: string
    counts: Count[]
}

export interface Count {
    value: number
    label: string
    color?: CountColor
}
type CountColor = 'black' | 'green' | 'red' | 'yellow'


export const CountGroup = observer((props: CountGroupProps) => {
    return <>
        <div className="flex items-center border border-[2px] rounded-lg border-control-border-hover h-full w-full">
            <MetricContent {...props}/>
        </div>
    </>
})

export const MetricContent = observer((props: CountGroupProps) => {
    const { label, counts} = props

    return <>
        <div className="flex flex-col justify-around w-full h-full relative p-4">
            <Label className="text-l font-bold">{label}</Label>
            {counts.map(c => {

                return <div>
                    <SwText className={`text-5xl font-semibold ${colorToClass(c.color ?? 'black')}`}>{c.value}</SwText>
                    <Label className={`text-l font-bold ml-2 ${colorToClass(c.color ?? 'black')}`}>{c.label}</Label>
                </div>
            })}

        </div>
    </>
})

const colorToClass = (color: CountColor) => {
    switch (color) {
    case 'black': return ''
    case 'green': return "text-positive"
    case 'red': return "text-danger"
    case 'yellow': return "text-warning"
    }
}