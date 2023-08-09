import {
    Tabs as AriaTabs,
    TabList as AriaTabList,
    Tab as AriaTab,
    TabPanel as AriaTabPanel,
    TabPanels as AriaTabPanels,
} from 'react-aria-components'
import clsx from 'clsx'

import { TabsProps, TabProps, TabListProps, TabPanelsProps, TabPanelProps } from './Props'

export const BaseTabsStyles = {
    outline: 'outline-none focus:outline-none',
    focus: 'focus:ring-2 focus:ring-indigo-300',
    size: {
        xs: 'text-xs py-0.2 !px-3',
        sm: 'text-sm py-0.5 !px-3',
        md: 'text-base py-1 !px-4',
        lg: 'text-lg py-2 !px-4',
    },
    variant: {
        primary: {
            tabs: 'primary sw-aria-tabs h-full',
            tabList: 'primary sw-aria-tab-list h-full flex justify-start dark:text-gray-100',
            tab: 'primary sw-aria-tab  py-3 cursor-pointer hover:bg-gray-100 dark:hover:bg-gray-900 !no-underline flex items-center space-x-2',
            tabPanels: 'primary sw-aria-tab-panels bg-yellow-500',
            tabPanel: 'primary sw-aria-tab-panel h-full overflow-hidden',
        },
        secondary: {
            tabs: 'secondary sw-aria-tabs',
            tabList: 'secondary sw-aria-tab-list flex justify-start ',
            tab: 'secondary sw-aria-tab  py-3 cursor-pointer dark:text-gray-200 no-underline hover:no-underline rounded flex items-center space-x-4',
            tabPanels: 'secondary sw-aria-tab-panels bg-yellow-500',
            tabPanel: 'secondary sw-aria-tab-panel h-full overflow-hidden',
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
            "flex flex-col h-full",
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
    className={({isFocusVisible}) =>
        clsx(
            "sw-aria-tabs",
            BaseTabsStyles.outline,
            isFocusVisible && BaseTabsStyles.focus,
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
        className,
        children,
        ...otherProps
    } = props
    return <AriaTabPanel className={clsx(BaseTabsStyles.variant[variant].tabPanel, className)}  {...props} />
}