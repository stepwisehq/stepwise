import React from 'react'
import ReactDOM from 'react-dom'
import { createRoot } from 'react-dom/client';
import './main.css'
import { Shell } from './screens/Shell.js'
import { MantineProvider } from '@mantine/core'

import { StepWise } from './client/index.js'
import { RootStore } from './stores/Root.js'
import { createContext } from 'react'
import { RootContext } from './contexts.js'

const client = new StepWise('http://localhost:5001', {allowInsecureConnection: true})
const rootStore = new RootStore(client)

const container = document.getElementById('root')
const root = createRoot(container!)

root.render(
  // <React.StrictMode>
    <MantineProvider withGlobalStyles withNormalizeCSS>
    <RootContext.Provider value={rootStore}>
      <Shell />
    </RootContext.Provider>
    </MantineProvider>
  // </React.StrictMode>
)


// ReactDOM.render(
//   <React.StrictMode>
//     <MantineProvider withGlobalStyles withNormalizeCSS>
//     <RootContext.Provider value={root}>
//       <Shell />
//     </RootContext.Provider>
//     </MantineProvider>
//   </React.StrictMode>,
//   document.getElementById('root')
// )
