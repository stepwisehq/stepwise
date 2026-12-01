import {GridList as AriaGridlist, GridListProps as AriaGridListProps, GridListItem as AriaItem} from 'react-aria-components'


export interface GridListProps<T> extends AriaGridListProps<T> {}

export const GridList = <T extends object,>(props: GridListProps<T>) => (<AriaGridlist {...props} />)

export const Item = AriaItem

import './GridList.css'