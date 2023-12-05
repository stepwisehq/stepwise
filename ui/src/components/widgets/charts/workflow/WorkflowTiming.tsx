import {
    // The series option types are defined with the SeriesOption suffix
    ScatterSeriesOption,
} from 'echarts/charts'
import type {
    // The component option types are defined with the ComponentOption suffix
    TitleComponentOption,
    SingleAxisComponentOption
} from 'echarts/components'

import { EChart } from "@/components/EChart/EChart"
import { EChartsOption } from 'echarts'
import { ExecutionReportDto, StepReportDto } from '@/client/models'
import { StepWise } from '@/client'
import { s } from 'vitest/dist/reporters-2ff87305.js'
import { DateTime, Duration } from 'luxon'


var app: any = {}
var option: EChartsOption

const posList = [
    'left',
    'right',
    'top',
    'bottom',
    'inside',
    'insideTop',
    'insideLeft',
    'insideRight',
    'insideBottom',
    'insideTopLeft',
    'insideTopRight',
    'insideBottomLeft',
    'insideBottomRight'
] as const

app.configParameters = {
    rotate: {
        min: -90,
        max: 90
    },
    align: {
        options: {
            left: 'left',
            center: 'center',
            right: 'right'
        }
    },
    verticalAlign: {
        options: {
            top: 'top',
            middle: 'middle',
            bottom: 'bottom'
        }
    },
    position: {
        options: posList.reduce(function (map, pos) {
            map[pos] = pos
            return map
        }, {} as Record<string, string>)
    },
    distance: {
        min: 0,
        max: 100
    }
}

var app: any = {}
app.config = {
    rotate: 90,
    align: 'left',
    verticalAlign: 'middle',
    position: 'insideBottom',
    distance: 15,
    onChange: function () {
        const labelOption: BarLabelOption = {
            rotate: app.config.rotate as BarLabelOption['rotate'],
            align: app.config.align as BarLabelOption['align'],
            verticalAlign: app.config
                .verticalAlign as BarLabelOption['verticalAlign'],
            position: app.config.position as BarLabelOption['position'],
            distance: app.config.distance as BarLabelOption['distance']
        }
        myChart.setOption<echarts.EChartsOption>({
            series: [
                {
                    label: labelOption
                },
                {
                    label: labelOption
                },
                {
                    label: labelOption
                },
                {
                    label: labelOption
                }
            ]
        })
    }
}

type BarLabelOption = NonNullable<echarts.BarSeriesOption['label']>

const labelOption: BarLabelOption = {
    show: false,
    position: app.config.position as BarLabelOption['position'],
    distance: app.config.distance as BarLabelOption['distance'],
    align: app.config.align as BarLabelOption['align'],
    verticalAlign: app.config.verticalAlign as BarLabelOption['verticalAlign'],
    rotate: app.config.rotate as BarLabelOption['rotate'],
    formatter: '{c}  {name|{a}}',
    fontSize: 16,
    rich: {
        name: {}
    }
}

option = {
    tooltip: {
        trigger: 'axis',
        axisPointer: {
            type: 'shadow'
        }
    },
    legend: {
        data: ['one', 'two']
    },
    toolbox: {
        show: true,
        orient: 'vertical',
        left: 'right',
        top: 'center',
        feature: {
            mark: { show: true },
            dataView: { show: true, readOnly: false },
            magicType: { show: true, type: ['line', 'bar', 'stack'] },
            restore: { show: true },
            saveAsImage: { show: true }
        }
    },
    xAxis: [
        {
            type: 'category',
            axisTick: { show: false },
            data: ['One', 'Two', '2014', '2015', '2016', "foo", "bar", "baz"]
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
    series: [
        {
            name: 'Forest',
            type: 'bar',
            barGap: 0,
            // label: labelOption,
            emphasis: {
                focus: 'series'
            },
            data: [320, 332, 301, 334, 390]
        },
        {
            name: 'Steppe',
            type: 'bar',
            label: labelOption,
            emphasis: {
                focus: 'series'
            },
            data: [220, 182, 191, 234, 290]
        },
        {
            name: 'Desert',
            type: 'bar',
            label: labelOption,
            emphasis: {
                focus: 'series'
            },
            data: [150, 232, 201, 154, 190]
        },
        {
            name: 'Wetland',
            type: 'bar',
            label: labelOption,
            emphasis: {
                focus: 'series'
            },
            data: [98, 77, 101, 99, 40]
        }
    ]
}

export interface WorkflowTimingProps {
    data: ExecutionReportDto[]
}

export const WorkflowTiming = ({data}: WorkflowTimingProps) => {

    console.log(data)

    const stepKeys = dataToXaxis(data ?? [])
    const series = dataToSeries(data ?? [], stepKeys)
    option.xAxis[0].data = stepKeys
    option.series = series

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
            name: ex.startedAt?.toISOString(),
            type: 'bar',
            barGap: 0,
            label: labelOption,
            emphasis: {
                focus: 'series'
            },
            data: data
        })
    }

    console.log("Series", series)

    return series
}