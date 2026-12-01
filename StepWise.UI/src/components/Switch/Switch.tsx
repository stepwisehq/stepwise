import type {SwitchProps as AriaSwitchProps} from 'react-aria-components'
import { Switch as AriaSwitch, composeRenderProps } from 'react-aria-components'

import './Switch.css'

export interface SwitchProps extends Omit<AriaSwitchProps, 'children'> {
    children: React.ReactNode
}

export const Switch = ({children, ...props}: SwitchProps) => {
    return (
        <AriaSwitch
            {...props}
            children={composeRenderProps(children, children => <>
                <div className="indicator" />
                {children}
            </>)}
        />
    )
}
