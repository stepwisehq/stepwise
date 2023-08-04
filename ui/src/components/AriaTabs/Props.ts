import type {
  TabsProps as AriaTabsProps,
  TabListProps as AriaTabListProps,
  TabProps as AriaTabProps,
  TabPanelProps as AriaTabPanelProps,
  TabPanelsProps as AriaTabPanelsProps,
} from 'react-aria-components'


export interface TabsProps extends AriaTabsProps{
  variant?: 'primary' | 'secondary' 
  size?: 'xs' | 'sm' | 'md' | 'lg' 
}

export interface TabProps extends AriaTabProps{
  variant?: 'primary' | 'secondary' 
  size?: 'xs' | 'sm' | 'md' | 'lg' 
}

export interface TabListProps extends AriaTabListProps<TabProps> {
  variant?: 'primary' | 'secondary' 
  size?: 'xs' | 'sm' | 'md' | 'lg' 
}

export interface TabPanelsProps extends AriaTabPanelsProps<TabPanelsProps> {}

export interface TabPanelProps extends AriaTabPanelProps {
  variant?: 'primary' | 'secondary'
  size?: 'xs' | 'sm' | 'md' | 'lg' 
}