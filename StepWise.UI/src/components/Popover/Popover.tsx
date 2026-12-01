import { PopoverProps as AriaPopoverProps, Popover as AriaPopover, composeRenderProps } from 'react-aria-components'

import './Popover.css'
import { cn } from '@/util/cn'

export interface PopoverProps extends AriaPopoverProps {}

export function SwPopover({children, className, offset = 0, ...props}: PopoverProps) {
    return (
    <AriaPopover
        {...props}
        offset={offset}
        className={composeRenderProps(className, className => cn('react-aria-Popover', className))}
    >
      {/* <OverlayArrow>
        <svg width={12} height={12}><path d="M0 0,L6 6,L12 0" /></svg>
      </OverlayArrow> */}
      {children}
      {/* <Dialog>
        {children}
      </Dialog> */}
    </AriaPopover>
    )
}
