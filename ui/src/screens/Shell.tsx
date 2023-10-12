import React, { useEffect } from 'react'

import { observer } from 'mobx-react-lite'

import {Header} from './shell/Header'
import { UtilityBar } from './shell/UtilityBar.js'
import { MainContent } from './shell/mainContent/MainContent'


const _Shell: React.FunctionComponent = () => {
    return (
        <div style={{height: '100vh', width: '100vw', display: 'flex', flexDirection: 'column', overflow: 'hidden'}}>
            <Header/>

            <MainContent/>
            <UtilityBar/>
        </div>
    )
}
export const Shell = observer(_Shell)