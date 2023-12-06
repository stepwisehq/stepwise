import { EChart } from "@/components/EChart/EChart"
import { EChartsOption } from 'echarts'
import { ExecutionReportDto, StepReportDto } from '@/client/models'
import { DateTime, Duration } from 'luxon'
import humanizeDuration from 'humanize-duration'


let option = {
    aria: {
        show: true,
        decal: {show: true}
    },
    title: {
        text: "Workflow Step Timings",
    },
    tooltip: {
        trigger: 'item',
        axisPointer: {
            type: 'shadow',
        },
        valueFormatter(value) {
            return humanizeDuration(Number(value), {maxDecimalPoints: 2})
        },
    },
    legend: {
        top: 30,
        tooltip: {
            show: true,
        },
        formatter(value) {
            return `#${value}`
        }
    },
    toolbox: {
        show: true,
        orient: 'vertical',
        left: 'right',
        top: 'center',
        feature: {
            mark: { show: true },
            // dataView: { show: true, readOnly: false },
            // magicType: { show: true, type: ['line', 'bar', 'stack'] },
            // restore: { show: true },
            saveAsImage: { show: true }
        }
    },
    dataset: {
        source: []
    },
    xAxis: [
        {
            type: 'category',
            axisTick: { show: false },
        }
    ],
    yAxis: [
        {
            type: 'log',
            axisLabel: {
                formatter(value, index) {
                    const duration = Duration.fromMillis(value)
                    return duration.toFormat('hh:mm:ss')
                },
            }
        }
    ],
    series: []
} as EChartsOption

export interface WorkflowTimingProps {
    report: ExecutionReportDto[]
}

export const WorkflowTiming = ({report}: WorkflowTimingProps) => {

    console.log(report)

    const stepKeys = dataToXaxis(report ?? [])
    const series = dataToSeries(report ?? [], stepKeys)
    // @ts-ignore
    option.xAxis[0].data = stepKeys
    option.series = series

    // @ts-ignore
    option!.legend!.tooltip!.formatter = (value) => {
        const ex = report.find(e => e.id?.split('-')[0] == value.name)
        return `<b>#${value.name}</b> ${ex?.startedAt?.toLocaleString()}`
    }

    // const {data, series} = reportToDataSet(report ?? [])

    // console.log(data, series)

    // option.dataset!.source = data
    // option.series = series

    option = {...option}

    return <EChart option={option}/>
}


function dataToXaxis(data: ExecutionReportDto[]): string[] {
    const axis = [] as string[]

    const seen = new Set<string>()
    const steps = [] as StepReportDto[]

    data.forEach(e => {
        e.steps?.forEach(s => {
            if (seen.has(s.key!))
                return
            else {
                seen.add(s.key!)
                steps.push(s)
            }
        })
    })

    steps.sort((a, b) => a.startedAt! > b.startedAt! ? 1 : -1)

    const labels = steps.map(s => s.key!)
    console.log(labels)
    return labels
}

function dataToSeries(data: ExecutionReportDto[], stepkeys: string[]) {
    const series = [] as any[]

    data.sort((a, b) => a.startedAt! < b.startedAt! ? 1 : -1)

    for (const ex of data) {
        const stepMap = new Map<string, StepReportDto>()
        ex.steps?.forEach(s => stepMap.set(s.key!, s))

        const data = [] as Nullable<number>[]
        stepkeys.forEach(k => data.push(stepMap.get(k)?.duration ?? null))

        const dateTime = DateTime.fromJSDate(ex.startedAt!)

        series.push({
            name: `${ex.id?.split('-')[0]}`,
            type: 'bar',
            barGap: 0.1,
            emphasis: {
                focus: 'series'
            },
            data: data
        })
    }

    console.log("Series", series)

    return series
}

function reportToDataSet(report: ExecutionReportDto[]) {
    const data = [] as any[]
    const series = [] as any[]
    data.sort((a, b) => a.startedAt! < b.startedAt! ? 1 : -1)

    let maxSteps = 0

    for (const ex of report) {
        const row = {} as any
        row.execution = ex.id

        console.log(ex.steps?.length)

        ex.steps?.sort((a, b) => a.startedAt! > b.startedAt! ? 1 : -1)
        ex.steps?.forEach(s => row[s.key!] = s.duration ?? null)

        if (ex.steps?.length! > maxSteps)
            maxSteps = ex.steps!.length

        data.push(row)
    }

    console.log('Max steps', maxSteps)

    for (let x = 0;x < maxSteps;x++)
        series.push({type: 'bar'})

    return {data, series}
}