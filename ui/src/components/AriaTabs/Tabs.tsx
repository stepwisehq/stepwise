import {
    Tabs as AriaTabs,
    TabList as AriaTabList,
    Tab as AriaTab,
    TabPanel as AriaTabPanel,
    TabPanels as AriaTabPanels,
} from 'react-aria-components'
import clsx from 'clsx'

import { TabsProps, TabProps, TabListProps, TabPanelsProps, TabPanelProps } from './Props'

// export interface TabsProps extends AriaTabsProps {}

// export interface TabProps extends AriaTabProps {}
// 
// export interface TabListProps extends AriaTabListProps<TabProps> {}
// 
// export interface TabPanelsProps extends AriaTabPanelsProps<TabPanelProps> {}
// 
// export interface TabPanelProps extends AriaTabPanelProps {}

export const BaseTabsStyles = {
    size: {
        xs: 'text-xs py-0.2 !px-2 ',
        sm: 'text-sm py-0.5 !px-3 ',
        md: 'text-base py-1 !px-3 ',
        lg: 'text-lg py-2 !px-4 ',
    },
    variant: {
        primary: {
            tabs: 'primary sw-aria-tabs',
            tabList: 'primary sw-aria-tab-list flex justify-start  mb-4 dark:text-gray-100',
            tab: 'primary sw-aria-tab px-5 py-3 cursor-pointer hover:bg-gray-100 dark:hover:bg-gray-900 !no-underline',
            tabPanels: 'primary sw-aria-tab-panels bg-yellow-500 p-12',
            tabPanel: 'primary sw-aria-tab-panel bg-purple-100 !p-4',
        },
        secondary: {
            tabs: 'secondary sw-aria-tabs',
            tabList: 'secondary sw-aria-tab-list flex justify-start  mb-4 ',
            tab: 'secondary sw-aria-tab px-5 py-3 cursor-pointer dark:text-gray-200 no-underline hover:no-underline rounded',
            tabPanels: 'secondary sw-aria-tab-panels bg-yellow-500 p-12',
            tabPanel: 'secondary sw-aria-tab-panel bg-purple-100 !p-4',
        },
    }
}
export const Tabs = (props: TabsProps) => {
    const {
        variant = 'primary',
  
        children,
        ...otherProps
    } = props

    return <AriaTabs 
    //className={`${BaseTabsStyles.variant[variant].tabs}`} 
    className={() => 
        clsx(
            "sw-aria-tabs",
            BaseTabsStyles.variant[variant].tabs,
     
        )
    } 
    {...props} 
    />
}

export const TabList = (props: TabListProps) => {
    const {
        variant = 'primary',
     
        children,
        ...otherProps
    } = props
    return <AriaTabList 
        //className={`${BaseTabsStyles.variant[variant].tabList}`} 
    className={() => 
        clsx(
            "sw-aria-tabs",
            BaseTabsStyles.variant[variant].tabList,
          
        )
    } 
    {...props} 
    />
}

export const Tab = (props: TabProps) => {
    const {
        variant = 'primary',
        size = 'md',
        children,
        ...otherProps
    } = props
    return <AriaTab 
    className={() => 
        clsx(
            "sw-aria-tabs",
            BaseTabsStyles.variant[variant].tab,
            BaseTabsStyles.size[size],
          
        )
    }
    {...props} 
    />
}

export const TabPanels = (props: TabPanelsProps) => {
    return <AriaTabPanels  {...props} />
}

export const TabPanel = (props: TabPanelProps) => {
    const {
        variant = 'primary',
        children,
        ...otherProps
    } = props
    return <AriaTabPanel className={`${BaseTabsStyles.variant[variant].tabPanel}`}  {...props} />
}