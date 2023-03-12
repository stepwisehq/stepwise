import { createContext } from "react"
import { RootStore } from "./stores/Root.js"
import { OrgCtx } from "./stores/OrgCtx.js"
import { WorkspaceCtx } from "./stores/WorkspaceCtx.js"


export const RootContext = createContext<RootStore | null>(null)

export const OrgContext = createContext<OrgCtx | null>(null)

export const WorkspaceContext = createContext<WorkspaceCtx | null>(null)