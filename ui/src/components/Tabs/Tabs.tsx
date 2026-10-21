import { ReactElement } from 'react'
import {
    Tabs as AriaTabs,
    TabList as AriaTabList,
    Tab as AriaTab,
    TabPanel as AriaTabPanel,
    composeRenderProps,
} from 'react-aria-components'

import { cn } from '@/util/cn'
import { TabsProps, TabProps, TabListProps, TabPanelProps } from './Props'
import './Tabs.css'

export const BaseTabsStyles = {
    outline: 'outline-hidden',
    focus: 'ring-2 ring-focus',
    size: {
        xs: 'text-xs py-0.5 px-3!',
        sm: 'text-sm py-0.5 px-3!',
        md: 'text-base py-1 px-4!',
        lg: 'text-lg py-2 px-4!',
    },
    variant: {
        primary: {
            tabs: 'sw-primary sw-aria-tabs',
            tabList: 'sw-primary sw-aria-tab-list flex',
            tab: 'sw-primary sw-aria-tab',
            tabPanel: 'sw-primary sw-aria-tab-panel h-full w-full overflow-hidden',
        },
        secondary: {
            tabs: 'sw-secondary sw-aria-tabs',
            tabList: 'sw-secondary sw-aria-tab-list flex justify-start',
            tab: 'sw-secondary sw-aria-tab cursor-pointer items-center space-x-4 rounded-control py-3 text-content no-underline hover:no-underline',
            tabPanel: 'sw-secondary sw-aria-tab-panel h-full overflow-hidden',
        },
        compact: {
            tabs: 'sw-compact sw-aria-tabs',
            tabList: 'sw-compact sw-aria-tab-list flex justify-start',
            tab: 'sw-compact sw-aria-tab cursor-pointer text-content no-underline transition duration-150 ease-out hover:no-underline hover:ease-in',
            tabPanel: 'sw-compact sw-aria-tab-panel h-full overflow-hidden',
        },
    },
}

export const SwTabs = ({variant = 'primary', size = 'md', className, ...props}: TabsProps) => (
    <AriaTabs
        {...props}
        data-size={size}
        className={composeRenderProps(className, className => cn(
            'sw-aria-tabs flex h-full flex-col',
            BaseTabsStyles.variant[variant].tabs,
            className,
        ))}
    />
)

export const SwTabList = ({variant = 'primary', className, ...props}: TabListProps) => (
    <AriaTabList
        {...props}
        className={composeRenderProps(className, className => cn(
            'sw-aria-tabs',
            BaseTabsStyles.variant[variant].tabList,
            className,
        ))}
    />
)

export const SwTab = ({variant = 'primary', size = 'md', className, ...props}: TabProps) => (
    <AriaTab
        {...props}
        className={composeRenderProps(className, (className, {isFocusVisible}) => cn(
            'sw-aria-tabs sw-aria-tab__indicator-elem',
            BaseTabsStyles.outline,
            isFocusVisible && BaseTabsStyles.focus,
            BaseTabsStyles.variant[variant].tab,
            BaseTabsStyles.size[size],
            className,
        ))}
    />
)

export interface TabStackedProps extends Omit<TabProps, 'children'> {
    children: [ReactElement, ReactElement]
}

export const SwTabStacked = ({
    variant = 'primary',
    size = 'md',
    children,
    className,
    ...props
}: TabStackedProps) => (
    <AriaTab
        {...props}
        className={composeRenderProps(className, (className, {isFocusVisible}) => cn(
            'sw-aria-tabs',
            BaseTabsStyles.outline,
            isFocusVisible && BaseTabsStyles.focus,
            BaseTabsStyles.variant[variant].tab,
            BaseTabsStyles.size[size],
            className,
        ))}
    >
        <div className='flex flex-col justify-center'>
            <div className="sw-aria-tab__indicator-elem flex justify-center pb-2 font-semibold">
                {children[0]}
            </div>
            <div className="flex justify-center pt-2 text-5xl font-semibold">
                {children[1]}
            </div>
        </div>
    </AriaTab>
)

export const SwTabPanel = ({
    variant = 'primary',
    className,
    children,
    ...props
}: TabPanelProps) => (
    <AriaTabPanel
        {...props}
        className={composeRenderProps(className, className => cn(
            BaseTabsStyles.variant[variant].tabPanel,
            className,
        ))}
    >
        {children}
    </AriaTabPanel>
)
