// declare module '@tabler/icons' {
//     export const IconBell: any
//     export const IconGripVertical: any
//     export const IconPlus: any
//     export const IconSearch: any

//     export const IconBold: any
// }

declare module 'echarts/extension/dataTool' {
    export const prepareBoxplotData: any
}

declare type Newable<T> = { new (...args: any[]): T; }

declare type Nullable<T> = T | null

declare type Action = () => void