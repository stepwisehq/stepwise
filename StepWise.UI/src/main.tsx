import { createRoot } from 'react-dom/client'
import './main.css'
import '@/components/styles/global.css'


import { RootStore } from './stores/Root'
import { RootContext, WorkspaceContext, OrgContext } from './contexts'

import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { RouterProvider } from '@tanstack/react-router'
import { createAppRouter } from './routes'
import { RoutePath } from './routePaths'
import { IconForms, IconKey, IconSun } from '@tabler/icons-react'
import { ThemeQuickit } from './components/widgets/quickits/ThemePicker'
import { autorun } from 'mobx'
import { StepWiseClient } from './client'
import { ActivityQuickit } from './components/widgets/quickits/ActivityQuickit'
import { SecretsQuickit } from './components/widgets/quickits/SecretsQuickit'

const router = createAppRouter()
const queryClient = new QueryClient()

const client = new StepWiseClient(location.origin)
const rootStore = new RootStore(client, router)
autorun(() => {
    client.xSwOrgId = rootStore.orgCtx.orgId ?? 0
})

rootStore.auth.onDidLogin(() => queryClient.clear())
rootStore.auth.onDidLogout(({detail: evt}) => {
    queryClient.clear()
    router.navigate({
        to: RoutePath.AuthLogin,
        search: {returnUrl: evt.returnUrl ?? "/"}
    })
})
rootStore.init()
rootStore.utilityBar.addItems([
    {
        type: 'widget',
        id: 'Hello',
        visible: true,
        label: 'Foo',
        group: 'left',
        icon: IconSun,
        widget: <ThemeQuickit/>
    },
    {
        type: 'widget',
        id: 'Activity',
        visible: true,
        label: 'Foo',
        group: 'right',
        icon: IconForms,
        widget: <ActivityQuickit/>
    },
    {
        type: 'widget',
        id: 'Secrets',
        visible: true,
        label: 'Foo',
        group: 'right',
        icon: IconKey,
        widget: <SecretsQuickit/>
    }
])

const container = document.getElementById('root')
const root = createRoot(container!)

root.render(
    // <React.StrictMode>
    <RootContext.Provider value={rootStore}>
    <OrgContext.Provider value={rootStore.orgCtx}>
    <WorkspaceContext.Provider value={rootStore.workspaceCtx}>
      <QueryClientProvider client={queryClient}>
        <RouterProvider router={router}/>
      </QueryClientProvider>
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
