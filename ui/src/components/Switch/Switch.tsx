import type {SwitchProps as AriaSwitchProps} from 'react-aria-components'
import { Switch as AriaSwitch } from 'react-aria-components'

import './Switch.css'

export interface SwitchProps extends Omit<AriaSwitchProps, 'children'> {
    children: React.ReactNode
}

export const Switch = ({children, ...props}: SwitchProps) => {
    return (
        <AriaSwitch {...props}>
            <div className="indicator" />
            {children}
        </AriaSwitch>
    )
}
