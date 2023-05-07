import React, { useContext, useEffect } from 'react'
import { StepWise } from '../client/stepWise.js'

import { RunbookR } from '../SignalR.js'
import { observer } from 'mobx-react-lite'
import { OrgContext, RootContext, WorkspaceContext } from '@/contexts.js'

import {Header} from './shell/Header'
import { ContextBar } from './shell/ContextBar.js'
import { UtilityBar } from './shell/UtilityBar.js'
import { MainContent } from './shell/MainContent.js'


export const Shell: React.FunctionComponent = observer(() => {
    const orgCtx = useContext(OrgContext)!
    console.log(orgCtx)
    const workspaceCtx = useContext(WorkspaceContext)!
    const rootStore = useContext(RootContext)!
    const runbooks = rootStore.runbooks
    useEffect(() => {
        console.log('Shell mount')
        const client = new StepWise('http://localhost:5001', {allowInsecureConnection: true})

        client.runbookListByOrg(1).then(l => console.log(l))

        return () => {
            console.log('Unmounted')
        }
    }, [])

    return (
        <div style={{height: '100vh', width: '100vw', display: 'flex', flexDirection: 'column', overflow: 'hidden'}}>
            <Header/>
            <ContextBar/>
            <MainContent/>
            <UtilityBar/>
        </div>
      )
})
Shell.displayName = "Shell"