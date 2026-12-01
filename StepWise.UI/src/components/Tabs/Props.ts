import type {
    TabsProps as AriaTabsProps,
    TabListProps as AriaTabListProps,
    TabProps as AriaTabProps,
    TabPanelProps as AriaTabPanelProps,
} from 'react-aria-components'


export interface TabsProps extends AriaTabsProps{
    variant?: 'primary' | 'secondary' | 'compact'
    size?: 'xs' | 'sm' | 'md' | 'lg'
}

export interface TabProps extends AriaTabProps{
    variant?: 'primary' | 'secondary' | 'compact'
    size?: 'xs' | 'sm' | 'md' | 'lg'
}

export interface TabListProps extends AriaTabListProps<TabProps> {
    variant?: 'primary' | 'secondary' | 'compact'
    size?: 'xs' | 'sm' | 'md' | 'lg'
}

export interface TabPanelProps extends AriaTabPanelProps {
    variant?: 'primary' | 'secondary' | 'compact'
    size?: 'xs' | 'sm' | 'md' | 'lg'
}