import { ForwardedRef, forwardRef } from 'react'
import { Input, InputProps, composeRenderProps } from 'react-aria-components'
import { tv } from 'tailwind-variants'

export const fieldStyles = tv({
    base: [
        'form-input relative w-full appearance-none rounded border border-control-border bg-surface py-1 leading-tight text-content',
        'transition duration-150 ease-in-out outline-hidden placeholder:text-content-muted',
        'focus-visible:border-focus focus-visible:ring-2 focus-visible:ring-focus/30',
        'disabled:cursor-not-allowed disabled:bg-surface-muted disabled:text-content-muted',
    ],
    variants: {
        withIcon: {
            true: 'px-10',
            false: 'px-4',
        },
    },
})

export interface SWInputProps extends InputProps {
    withIcon?: boolean
}

export const SwInput = forwardRef(({
    className,
    withIcon = false,
    spellCheck = false,
    ...props
}: SWInputProps, ref: ForwardedRef<HTMLInputElement>) => (
    <Input
        {...props}
        ref={ref}
        spellCheck={spellCheck}
        className={composeRenderProps(className, className => fieldStyles({withIcon, className}))}
    />
))
