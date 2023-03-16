import { createRoot } from 'react-dom/client';
import './main.css'
import { MantineProvider } from '@mantine/core'

import { StepWise } from './client/index.js'
import { RootStore } from './stores/Root.js'
import { RootContext, WorkspaceContext, OrgContext } from './contexts.js'
import { OrgCtx } from './stores/OrgCtx';

import { Wrapper } from './screens/Wrapper';


import {
  createBrowserRouter,
  RouterProvider,
} from "react-router-dom"

import { RoutePath } from './routes';

const router = createBrowserRouter([
  {
    path: "/",
    element: (<Wrapper/>)
  },
  {
    path: RoutePath.EditRunbook,
    element: <Wrapper routePath={RoutePath.EditRunbook}/>
  },
]);

router.subscribe((state) => console.log(state))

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
      {/* <TanRouterProvider router={tanRouter} /> */}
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
