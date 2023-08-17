import { createContext } from "react"
import { RootStore } from "./stores/Root.js"
import { OrgCtx } from "./stores/OrgCtx.js"
import { WorkspaceCtx } from "./stores/WorkspaceCtx.js"
import { AuthStore } from "./stores/AuthStore.js"
import { StepWiseEditor } from "./stores/StepWiseEditor.js"
import { createUseCtx } from "./hooks/createUseCtx.js"


export const RootContext = createContext<RootStore | null>(null)

export const OrgContext = createContext<OrgCtx | null>(null)

export const [WorkspaceContext, useWorkspaceCtx] = createUseCtx<WorkspaceCtx>()

export const AuthContext = createContext<AuthStore | null>(null)

export const EditorContext = createContext<StepWiseEditor | null>(null)