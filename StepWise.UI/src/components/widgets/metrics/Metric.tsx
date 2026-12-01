import { SwText } from "@/components/Text/Text"
import { observer } from "mobx-react-lite"
import { useLabel } from "react-aria"
import { Label, LabelContext } from "react-aria-components"

export interface MetricProps {
    value: number
    label: string
}

export const Metric = observer((props: MetricProps) => {
    return <>
        <div className="flex items-center border border-[2px] rounded-lg border-control-border-hover h-full w-full">
            <MetricContent {...props}/>
        </div>
    </>
})

export const MetricContent = observer((props: MetricProps) => {
    const { label, value} = props

    return <>
        <div className="flex items-center justify-around w-full h-full relative">
            <Label className="text-xl font-bold top-2 absolute text-center">{label}</Label>
            <SwText className="text-7xl font-semibold">{value}</SwText>
        </div>
    </>
})