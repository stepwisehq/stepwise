import { OverlayTriggerProps } from '@react-types/overlays'
import { Heading, Separator } from 'react-aria-components'
import { AriaButton } from '../AriaButton/AriaButton'
import { Modal } from '../Modal'
import { chain } from 'react-aria'

import './AlertDialog.css'
import { Content } from '../Content/Content'
import { Dialog, DialogProps } from '../Dialog/Dialog'

export interface AlertDialogProps extends DialogProps, OverlayTriggerProps {
    title?: string
    primaryActionLabel?: string
    secondaryActionLabel?: string
    onPrimaryAction?: () => void
    onSecondaryAction?: () => void
    onCancel?: () => void
    isOpen?: boolean
    children?: React.ReactNode
}

export const AlertDialog = (props: AlertDialogProps) => {

    const {
        title = 'Alert',
        primaryActionLabel = 'OK',
        secondaryActionLabel = 'Cancel',
        onPrimaryAction,
        onSecondaryAction,
        children,
        onOpenChange,
        isOpen = false,
        ...dialogProps
    } = props

    return (
        <Modal isOpen={isOpen} onOpenChange={onOpenChange}>
            <Dialog className='sw-AlertDialog' {...dialogProps}>
                {({close}) => <>
                    <Heading slot="heading">{title}</Heading>
                    <Separator slot="separator"/>
                        <Content>{children}</Content>
                    <div className="mt-8 flex flex-row-reverse gap-x-4">
                        <AriaButton onPress={() => chain(close(), onSecondaryAction?.())}>{secondaryActionLabel}</AriaButton>
                        <AriaButton variant="primary" onPress={() => chain(close(), onPrimaryAction?.())}>{primaryActionLabel}</AriaButton>
                    </div>
                </>}
            </Dialog>
        </Modal>
    )
}