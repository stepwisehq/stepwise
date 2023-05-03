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
          <div style={{display: 'flex', flexDirection: 'row', flexGrow: 1, minHeight: 0}}>
            <div className="px-4" style={{width: '300px', flexShrink: 0}}>
              <Tabs>
                <div className="flex justify-between w-full mb-1.5 items-center">
                    <TabList>
                      {tabsToInclude(!!workspaceCtx.activeRunbook)}
                    </TabList>
                    <Button variant="link" onClick={() => {
                      console.log("Creating runbook for org", orgCtx.orgId)
                      runbooks.create(orgCtx.orgId!, 1, 'Foo')
                    }}>
                        <IconPlus/>
                    </Button>
                </div>
              </Tabs>
            </div>
            <div className="mt-2" style={{display: 'flex', flexDirection: 'column', minHeight: 0}}>
              <div style={{flexGrow: 1, minHeight: 0, overflow: 'hidden', width: '700px'}} className='border-black border-t border-l border-r rounded-t'>
                <Editor doc={workspaceCtx?.activeRunbook?.doc}/>
              </div>
            </div>
            <div style={{width: '300px', padding: '20px', flexGrow: 0}}>
                <StepSettings/>
            </div>
          </div>
          <div className='bg-gray-100 border-gray-400' style={{borderTopWidth: '0.1em', flexBasis: '24px', flexGrow: 0, flexShrink: 0, display: 'flex', alignItems: 'center'}}>
            <IconBell size='16px' style={{marginLeft: 'auto'}} className='stroke-gray-500' strokeWidth='0.1em'/>
          </div>
        </div>
      )
})

function tabsToInclude(runbookSelected: boolean) {
  const tabs = [
    <Item key="RbL" title="Runbooks">
      <RunbookList/>
    </Item>
  ]

  runbookSelected && tabs.push(
    <Item key="WfS" title="Steps">
      <WorkflowStepList/>
    </Item>
  )

  return tabs
}
Shell.displayName = "Shell"