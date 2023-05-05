import React, { useContext, useEffect } from 'react'
import { StepWise } from '../client/stepWise.js'
import { Editor } from '../widgets/Editor/Editor'
import { StepSettings } from '../components/Workflow/StepSettings.js'


import { IconBell, IconEdit, IconPlayerPlay, IconPlus, IconRun, IconWriting } from '@tabler/icons-react'


import { RunbookR } from '../SignalR.js'
import { RunbookList } from '../components/RunbookList.js'
import { WorkflowStepList } from '@/components/Workflow/WorkflowStepList.js'
import { Item, TabList, Tabs } from '@/components/Tabs/index.js'
import { observer } from 'mobx-react-lite'
import { OrgContext, RootContext, WorkspaceContext } from '@/contexts.js'
import { Button } from '@/components/Button/Button.js'

import {Header} from './shell/Header'
import { SplitGroup } from '@/components/SplitGroup/SplitGroup.js'
import { ActionButton } from '@/components/ActionButton/ActionButton.js'
import { Text } from '@/components/Text/Text.js'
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

        // client.authLogin({userName: 'admin@gmail.com', password: 'admin'}).then(e => {
        //   orgCtx.orgId = e.orgId
        // }).catch(e => console.error(e))

        const signalR = new RunbookR('/hub/runbook')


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