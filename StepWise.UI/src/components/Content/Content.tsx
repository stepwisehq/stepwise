import { HTMLAttributes } from 'react'
import { Provider, TextContext } from 'react-aria-components'

import { IconContext } from '../Icon/Icon'

export interface ContentProps extends HTMLAttributes<HTMLElement> {
    slot?: string
}

export const Content = ({children, slot = 'content', ...props}: ContentProps) => (
    <section {...props} slot={slot}>
        <Provider values={[
            [TextContext, null],
            [IconContext, null],
        ]}>
            {children}
        </Provider>
    </section>
)
