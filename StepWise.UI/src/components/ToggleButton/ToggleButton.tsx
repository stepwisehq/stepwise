import { ForwardedRef, forwardRef } from 'react'
import { ToggleButton, composeRenderProps } from 'react-aria-components'

import { buttonStyles, composeButtonChildren } from '../Button/Button'
import { ToggleButtonProps } from './Props'

export const SwToggleButton = forwardRef((props: ToggleButtonProps, ref: ForwardedRef<HTMLButtonElement>) => {
    const {
        isQuiet = false,
        size = 'md',
        variant = 'secondary',
        appearance = 'fill',
        children,
        className,
        ...buttonProps
    } = props

    return <ToggleButton
        {...buttonProps}
        ref={ref}
        className={composeRenderProps(className, (className, {isSelected}) => buttonStyles({
            size,
            variant,
            appearance,
            isQuiet,
            isSelected,
            className,
        }))}
    >
        {composeButtonChildren(children, size)}
    </ToggleButton>
})
