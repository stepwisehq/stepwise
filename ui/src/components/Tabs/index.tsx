import React, { MutableRefObject, Key, ReactNode, Ref, RefObject, useRef, useState, useId, useContext, useEffect, useCallback, useLayoutEffect, forwardRef } from 'react'
import {useLocale, useTab, useTabList, useTabPanel} from 'react-aria'
import { Item, TabListProps, TabListState, useTabListState} from 'react-stately'
import { DOMRef, Orientation } from '@react-types/shared'
import { SpectrumTabListProps } from '@react-types/tabs'
export { Item } from 'react-stately'

import './Tabs.css'
import { useDOMRef } from '@react-spectrum/utils'
import clsx from 'clsx'

interface TabsContext<T> {
  tabProps: TabsProps<T>,
  tabState: {
    tabListState: TabListState<T>,
    setTabListState: (state: TabListState<T>) => void,
    selectedTab: HTMLElement | undefined,
    collapsed: boolean
  },
  refs: {
    wrapperRef: RefObject<HTMLDivElement>,
    tablistRef: RefObject<HTMLDivElement>
  },
  tabPanelProps: {
    'aria-labelledby': string | undefined
  },
  tabLineState: Array<DOMRect>
}

const TabContext = React.createContext<TabsContext<any>>(null!)

interface TabsProps<T> {
    isDisabled?: boolean
    children: ReactNode,
    items?: Iterable<T>,
    orientation?: 'horizontal' | 'vertical'
    /** Whether the tabs are displayed in a quiet style. */
    isQuiet?: boolean,
    /** Whether the tabs are displayed in an emphasized style. */
    isEmphasized?: boolean,
    /** The amount of space between the tabs. */
    density?: 'compact' | 'regular'
    disabledKeys?: Iterable<Key>
}

export const Tabs = forwardRef(<T extends object>(props: TabsProps<T>, ref: DOMRef<HTMLDivElement>) => {
    const {
        orientation = 'horizontal',
        children
    } = props

    let [selectedTab, setSelectedTab] = useState<HTMLElement>()
    const [tabListState, setTabListState] = useState<TabListState<T>>(null!)
    let [tabPositions, setTabPositions] = useState([])
    let [collapsed, setCollapsed] = useState(false)

    let domRef = useDOMRef(ref)
    let tablistRef = useRef<HTMLDivElement>(null)
    let wrapperRef = useRef<HTMLDivElement>(null)

    let tabPanelProps = {
        'aria-labelledby': undefined as string | undefined
    }

    // When the tabs are collapsed, the tabPanel should be labelled by the Picker button element.
    let collapsibleTabListId = useId()
    if (collapsed && orientation !== 'vertical') {
        tabPanelProps['aria-labelledby'] = collapsibleTabListId
    }

    return (
    // <div class={`tabs ${props.orientation || ''}`}>
    <TabContext.Provider
        value={{
            tabProps: {...props},
            tabState: {tabListState, setTabListState, selectedTab, collapsed},
            refs: {tablistRef, wrapperRef},
            tabPanelProps,
            tabLineState: tabPositions
        }}>
      <div ref={domRef}>
        {/* <div {...tabListProps} ref={domRef}>
          {[...state.collection].map((item) => (
            <Tab
              key={item.key}
              item={item}
              state={state}
              orientation={props.orientation}
            />
          ))}
        </div> */}
        {children}
        <TabPanel key={tabListState?.selectedItem?.key} state={tabListState} />
      </div>
    </TabContext.Provider>
    )
})

export function TabList<T>(props: SpectrumTabListProps<T>) {
    const tabContext = useContext(TabContext)
    const {refs, tabState, tabProps, tabPanelProps} = tabContext
    const {isQuiet, density, isEmphasized, orientation} = tabProps
    const {selectedTab, collapsed, setTabListState} = tabState
    const {tablistRef, wrapperRef} = refs

    // Pass original Tab props but override children to create the collection.
    const state = useTabListState<any>({...tabProps, children: props.children})
    const {tabListProps} = useTabList({...tabProps, ...props}, state, tablistRef)

    useEffect(() => {
    // Passing back to root as useTabPanel needs the TabListState
        setTabListState(state)
    // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [state.disabledKeys, state.selectedItem, state.selectedKey, props.children])

    if (collapsed && orientation !== 'vertical') {
        tabListProps['aria-hidden'] = true
    }

    let tabListclassName = clsx('spectrum-TabsPanel-tabs')

    const tabContent = (
    <div
        {...tabListProps}
        ref={tablistRef}>
      {[...state.collection].map((item) => (
        <Tab key={item.key} item={item} state={state} orientation={orientation} />
      ))}
    </div>
    )

    if (orientation === 'vertical') {
        return tabContent
    } else {
        return (
      <div
          ref={wrapperRef}
          className={clsx(
              'spectrum-TabsPanel-collapseWrapper',
          )}>
        {tabContent}
      </div>
        )
    }
}

interface TabLineProps {
  orientation?: Orientation,
  selectedTab?: HTMLElement,
  selectedKey?: Key
}

interface TabLineStyleObj {
  transform?: string, width?: string, height?: string
}

function Tab({ item, state, orientation }: any) {
    let { key, rendered } = item
    let ref = React.useRef(null)
    let { tabProps, isSelected, isDisabled } = useTab({ key }, state, ref)
    return (
    <div {...tabProps} ref={ref}>
      {rendered}
    </div>
    )
}

function TabPanel({ state, ...props }: any) {
    let ref = React.useRef(null)
    let { tabPanelProps } = useTabPanel(props, state, ref)
    return (
    <div {...tabPanelProps} ref={ref}>
      {state?.selectedItem?.props.children}
    </div>
    )
}
