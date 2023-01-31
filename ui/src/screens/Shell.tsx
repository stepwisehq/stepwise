import { AppShell, Navbar, Header, Title, Aside } from '@mantine/core'
import { useEffect } from 'react'
import { Stepwise } from '../client/stepwise.js'
import Editor from '../components/Editor.js'
import StepSettings from '../components/Settings.js'
import DndListHandle from '../components/Steps.js'
import { Runbook } from '../stores/Runbook.js'

import * as SignalR from "@microsoft/signalr"
import { StepWiseR } from '../SignalR.js'

const runbook = new Runbook({
  steps: [
    {symbol: 'NU', label: 'Notify Users', description: 'Notify users', selected: true},
    {symbol: 'PA', label: 'Pause alerts', description: 'Pause alerts', selected: false}
  ]
})

export default function Shell() {

    useEffect(() => {
      const client = new Stepwise('http://localhost:5001', {allowInsecureConnection: true})

      client.runbookList().then(l => console.log(l))

      const signalR = new StepWiseR('/hub/runbook')

      signalR.start().then(() => {
        signalR.invoke('NewMessage', 'FooBarBaz')
      })
    }, [])

    return (
        <div style={{height: '100vh', width: '100vw'}}>
          <Header height={60}>
            <div style={{ display: 'flex', alignItems: 'center', height: '100%' }}>
            <Title className='text-3xl font-bold underline' style={{marginLeft: '30px'}}>StepWise</Title>
            </div>
          </Header>
          <div style={{display: 'flex', flexDirection: 'row'}}>
            <Navbar width={{sm: 300, lg: 300}} style={{padding: '10px'}}>
              <DndListHandle runbook={runbook} />
            </Navbar>
            <Editor/>
            <Aside width={{sm: 400, lg: 400}} style={{padding: '20px'}}><StepSettings/></Aside>
          </div>
          
        </div>
      )
}