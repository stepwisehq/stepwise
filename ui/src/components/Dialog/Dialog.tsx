import { Dialog as AriaDialog, DialogProps as AriaDialogProps } from 'react-aria-components'

import './Dialog.css'

export interface DialogProps extends AriaDialogProps {}

export const Dialog = (props: AriaDialogProps) => {

    const {
        children,
        ...dialogProps
    } = props

    return <AriaDialog className='sw-Dialog' {...dialogProps}>{children}</AriaDialog>
}