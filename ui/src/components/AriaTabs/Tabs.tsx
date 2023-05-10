import {
    Tabs as AriaTabs,
    TabList as AriaTabList,
    Tab as AriaTab,
    TabPanel as AriaTabPanel,
    TabPanels as AriaTabPanels,
} from 'react-aria-components'

import type {
    TabsProps as AriaTabsProps,
    TabListProps as AriaTabListProps,
    TabProps as AriaTabProps,
    TabPanelProps as AriaTabPanelProps,
    TabPanelsProps as AriaTabPanelsProps,
} from 'react-aria-components'

export interface TabsProps extends AriaTabsProps {}

export interface TabProps extends AriaTabProps {}

export interface TabListProps extends AriaTabListProps<TabProps> {}

export interface TabPanelsProps extends AriaTabPanelsProps<TabPanelProps> {}

export interface TabPanelProps extends AriaTabPanelProps {}

export const Tabs = (props: TabsProps) => {
    return <AriaTabs {...props} />
}

export const TabList = (props: TabListProps) => {
    return <AriaTabList {...props} />
}

export const Tab = (props: TabProps) => {
    return <AriaTab className="flex items-center gap-1" {...props} />
}

export const TabPanels = (props: TabPanelsProps) => {
    return <AriaTabPanels {...props} />
}

export const TabPanel = (props: TabPanelProps) => {
    return <AriaTabPanel {...props} />
}