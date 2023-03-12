import React from 'react'
import ReactDOM from 'react-dom'
import { createRoot } from 'react-dom/client';
import './main.css'
import { Shell } from './screens/Shell.js'
import { MantineProvider } from '@mantine/core'

import { StepWise } from './client/index.js'
import { RootStore } from './stores/Root.js'
import { createContext } from 'react'
import { RootContext, WorkspaceContext, OrgContext } from './contexts.js'
import { OrgCtx } from './stores/OrgCtx';
import { WorkspaceCtx } from './stores/WorkspaceCtx';

import {
  createBrowserRouter,
  RouterProvider,
} from "react-router-dom"
import { Wrapper } from './screens/Wrapper';

const router = createBrowserRouter([
  {
    path: "/",
    element: (<Wrapper/>)
  },
  {
    path: "/:org/:workspace/:runbook?",
    element: <Wrapper/>
  },
]);

const client = new StepWise(location.origin, {allowInsecureConnection: true})
const rootStore = new RootStore(client)

const container = document.getElementById('root')
const root = createRoot(container!)

root.render(
  // <React.StrictMode>
    <MantineProvider withGlobalStyles withNormalizeCSS>
    <RootContext.Provider value={rootStore}>
    <OrgContext.Provider value={new OrgCtx}>
    <WorkspaceContext.Provider value={rootStore.workspaceCtx}>
      <RouterProvider router={router}/>
    </WorkspaceContext.Provider>
    </OrgContext.Provider>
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
