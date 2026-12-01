import { ExecutionReportDto } from '@/client'

export const workflowReportFixture: ExecutionReportDto[] = [
    {
        id: '101-first',
        startedAt: new Date('2026-09-29T14:00:00Z'),
        steps: [
            {key: 'collect', startedAt: new Date('2026-09-29T14:00:00Z'), duration: 1_200},
            {key: 'approve', startedAt: new Date('2026-09-29T14:00:02Z'), duration: 4_800},
        ],
    },
    {
        id: '102-second',
        startedAt: new Date('2026-09-29T15:00:00Z'),
        steps: [
            {key: 'collect', startedAt: new Date('2026-09-29T15:00:00Z'), duration: 2_100},
            {key: 'approve', startedAt: new Date('2026-09-29T15:00:03Z'), duration: 7_200},
        ],
    },
    {
        id: '103-third',
        startedAt: new Date('2026-09-29T16:00:00Z'),
        steps: [
            {key: 'collect', startedAt: new Date('2026-09-29T16:00:00Z'), duration: 1_700},
            {key: 'approve', startedAt: new Date('2026-09-29T16:00:02Z'), duration: 6_100},
        ],
    },
]
