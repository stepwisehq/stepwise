type ExtractRouteParams<T> = string extends T
    ? Record<string, string>
    : T extends `${infer _Start}:${infer Param}/${infer Rest}`
    ? { [k in Param | keyof ExtractRouteParams<Rest>]: string }
    : T extends `${infer _Start}:${infer Param}`
    ? { [k in Param]: string }
    : {};


export interface StepWiseRoute<T extends string> {
    path: T
    params: ExtractRouteParams<T>
}

export function getTypedParams<T extends string>(path: T, params: any) {
    return {
        path,
        params
    } as StepWiseRoute<T>
}

export const enum RoutePath {
    EditRunbook = "/:org/:workspace/:runbook?"
}

const route = getTypedParams(RoutePath.EditRunbook, {})

let runbook: string | null
let workspace: string
let org: string

org = route.params.org
workspace = route.params.workspace
runbook = route.params.runbook