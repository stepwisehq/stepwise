import React from 'react'

import { observer } from 'mobx-react-lite'

import {Header} from './shell/Header'
import { UtilityBar } from './shell/UtilityBar.js'
import { MainContent } from './shell/MainContent'
import { useWorkspaceCtx } from '@/contexts'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'

import './Shell.css'


const _Shell: React.FunctionComponent = () => {
    const workspaceCtx = useWorkspaceCtx()

    return (
        <div className="app-shell">
            {workspaceCtx.mode !== WorkspaceMode.Write && <Header/>}
            <MainContent/>
            <UtilityBar/>
        </div>
    )
}
export const Shell = observer(_Shell)