import React, { useEffect } from 'react'

import { observer } from 'mobx-react-lite'

import {Header} from './shell/Header'
import { UtilityBar } from './shell/UtilityBar.js'
import { MainContent } from './shell/MainContent'
import { useWorkspaceCtx } from '@/contexts'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'


const _Shell: React.FunctionComponent = () => {
    const workspaceCtx = useWorkspaceCtx()

    if (workspaceCtx.mode == WorkspaceMode.Write) return (
        <div className="h-screen w-screen flex flex-col overflow-hidden bg-[var(--sw-shell-canvas-color)] text-content">
            <MainContent key="MainContent" />
            <UtilityBar key="UtilityBar" />
        </div>
    )

    else return (
        <div className="h-screen w-screen flex flex-col overflow-hidden bg-[var(--sw-shell-canvas-color)] text-content">
            <Header/>
            <MainContent key="MainContent"/>
            <UtilityBar key="UtilityBar"/>
        </div>
    )
}
export const Shell = observer(_Shell)
