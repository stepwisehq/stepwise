import React, { useContext, useEffect } from 'react'
import { StepWise } from '../client/stepWise.js'
import { Editor } from '../components/Editor.js'
import { StepSettings } from '../components/StepSettings.js'
import DndListHandle from '../components/Steps.js'
import { Runbook } from '../stores/Runbook.js'

import { IconBell, IconPlus } from '@tabler/icons'

import * as SignalR from "@microsoft/signalr"
import { RunbookR } from '../SignalR.js'
import { RunbookList } from '../components/RunbookList.js'
import { WorkflowStepList } from '@/components/WorkflowStepList.js'
import { Item, TabList, Tabs } from '@/components/Tabs/index.js'
import { observer } from 'mobx-react-lite'
import { OrgContext, RootContext, WorkspaceContext } from '@/contexts.js'
import { Button } from '@/components/Button/Button.js'
import { ModalTrigger } from '@/components/Modal/index.js'

import {Header} from './shell/Header'
import { SplitGroup } from '@/components/SplitGroup/SplitGroup.js'

// const runbook = new Runbook({
//   steps: [
//     {symbol: 'NU', label: 'Notify Users', description: 'Notify users', selected: true},
//     {symbol: 'PA', label: 'Pause alerts', description: 'Pause alerts', selected: false}
//   ]
// })

export const Shell: React.FunctionComponent = observer(() => {
    const orgCtx = useContext(OrgContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const rootStore = useContext(RootContext)!
    const runbooks = rootStore.runbooks
    useEffect(() => {
      console.log('Shell mount')
      const client = new StepWise('http://localhost:5001', {allowInsecureConnection: true})

      client.runbookListByOrg(1).then(l => console.log(l))

      client.authLogin({userName: 'admin@gmail.com', password: 'admin'}).then(e => {
        orgCtx.orgId = e.orgId
      }).catch(e => console.error(e))

      const signalR = new RunbookR('/hub/runbook')


      return () => {
        console.log('Unmounted')
      }
    }, [])

    return (
        <div style={{height: '100vh', width: '100vw', display: 'flex', flexDirection: 'column', overflow: 'hidden'}}>
          <Header/>
          <div style={{display: 'flex', flexDirection: 'row', flexGrow: 1, minHeight: 0}}>
            <div style={{width: '300px', padding: '20px', flexShrink: 0}}>
              <Tabs>
                <div className="flex justify-between w-full mb-1.5 items-center">
                    <TabList>
                      {tabsToInclude(!!runbooks.selectedRunbook)}
                    </TabList>
                    <Button variant="link" onClick={() => runbooks.create(orgCtx.orgId!, 1, 'Foo')}>
                        <IconPlus/>
                    </Button>
                </div>
              </Tabs>
            </div>
            <div style={{display: 'flex', flexDirection: 'column', minHeight: 0}}>
              <div style={{height: '50px', flexGrow: 0, flexShrink: 0, display: 'flex', justifyContent: 'space-around', alignItems: 'center'}}>
                  <SplitGroup>
                  <ul style={{listStyle: 'none', display: 'flex'}}>
                    <li className='underline' style={{display: 'inline-block', margin: '0 5px'}}>Edit</li>
                    <li style={{display: 'inline-block', margin: '0 5px'}}>Workflow</li>
                    <li style={{display: 'inline-block', margin: '0 5px'}}>Settings</li>
                  </ul>
                  <Button>Publish</Button>
                  </SplitGroup>
              </div>
              <div style={{flexGrow: 1, minHeight: 0, overflow: 'hidden'}}>
                <Editor/>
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