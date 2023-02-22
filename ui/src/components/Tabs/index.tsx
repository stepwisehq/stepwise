import React from 'react'
import {useTab, useTabList, useTabPanel} from 'react-aria'
import { Item, TabListProps, useTabListState} from 'react-stately'
export { Item } from 'react-stately'

import './Tabs.css'

interface Props extends TabListProps<typeof Item> {
    orientation?: 'horizontal' | 'vertical'
}

export function Tabs(props: Props) {
  let state = useTabListState(props)
  let ref = React.useRef(null)
  let { tabListProps } = useTabList(props, state, ref)
  return (
    // <div class={`tabs ${props.orientation || ''}`}>
    <div>
      <div {...tabListProps} ref={ref}>
        {[...state.collection].map((item) => (
          <Tab
            key={item.key}
            item={item}
            state={state}
            orientation={props.orientation}
          />
        ))}
      </div>
      <TabPanel key={state.selectedItem?.key} state={state} />
    </div>
  )
}

function Tab({ item, state, orientation }: any) {
  let { key, rendered } = item;
  let ref = React.useRef(null);
  let { tabProps, isSelected, isDisabled } = useTab({ key }, state, ref);
  return (
    <div {...tabProps} ref={ref}>
      {rendered}
    </div>
  );
}

function TabPanel({ state, ...props }: any) {
  let ref = React.useRef(null);
  let { tabPanelProps } = useTabPanel(props, state, ref);
  return (
    <div {...tabPanelProps} ref={ref}>
      {state.selectedItem?.props.children}
    </div>
  );
}
