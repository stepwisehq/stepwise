import { createRoot } from 'react-dom/client';
import './main.css'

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
import { LoginScreen } from './screens/Login';

const router = createBrowserRouter([
  {
    path: "/login",
    element: (<LoginScreen/>)
  },
  {
    path: "/",
    element: (<Wrapper/>)
  },
  {
    path: RoutePath.EditRunbook,
    element: <Wrapper routePath={RoutePath.EditRunbook}/>
  },
]);

router.subscribe((state) => console.log('Router', state))

const client = new StepWise(location.origin, {allowInsecureConnection: true})
const rootStore = new RootStore(client)
const orgCtx = new OrgCtx(rootStore.auth)

rootStore.auth.onDidLogout((evt) => {
  router.navigate('/login')
})

const container = document.getElementById('root')
const root = createRoot(container!)

root.render(
  // <React.StrictMode>
    <RootContext.Provider value={rootStore}>
    <OrgContext.Provider value={orgCtx}>
    <WorkspaceContext.Provider value={rootStore.workspaceCtx}>
      <RouterProvider router={router}/>
      {/* <TanRouterProvider router={tanRouter} /> */}
    </WorkspaceContext.Provider>
    </OrgContext.Provider>
    </RootContext.Provider>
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
