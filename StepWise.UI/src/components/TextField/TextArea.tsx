import { ForwardedRef, forwardRef } from 'react'
import { TextArea, TextAreaProps, composeRenderProps } from 'react-aria-components'

import { fieldStyles } from './Input'

export interface SWTextAreaProps extends TextAreaProps {
    withIcon?: boolean
}

export const SwTextArea = forwardRef(({
    className,
    withIcon = false,
    spellCheck = false,
    ...props
}: SWTextAreaProps, ref: ForwardedRef<HTMLTextAreaElement>) => (
    <TextArea
        {...props}
        ref={ref}
        spellCheck={spellCheck}
        className={composeRenderProps(className, className => fieldStyles({withIcon, className}))}
    />
))
