import React, { ReactElement, ReactNode, useRef } from 'react'
import {AriaModalOverlayProps, Overlay, useModalOverlay, useOverlayTrigger} from 'react-aria'
import { OverlayTriggerState, useOverlayTriggerState } from 'react-stately'
import { Button } from '../Button'


interface ModalProps extends React.PropsWithChildren, AriaModalOverlayProps {
  state: OverlayTriggerState
}


export const Modal = ({ state, children, ...props }: ModalProps) => {
  let ref = React.useRef(null);
  let { modalProps, underlayProps } = useModalOverlay(props, state, ref);

  return (
    <Overlay>
      <div
        className='backdrop-blur-sm'
        style={{
          position: 'fixed',
          zIndex: 10000,
          top: 0,
          left: 0,
          bottom: 0,
          right: 0,
          // background: 'rgba(0, 0, 0, 0.5)',
          // backdropFilter: 'blur(1.5px)',
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center'
        }}
        {...underlayProps}
      >
        <div
          {...modalProps}
          ref={ref}
        >
          {children}
        </div>
      </div>
    </Overlay>
  )
}

export interface ModalTriggerProps {
  label: ReactNode
  children: (close: () => void) => ReactElement
}

export const ModalTrigger = ({ label, children, ...props }: ModalTriggerProps) => {
  let state = useOverlayTriggerState(props);
  let { triggerProps, overlayProps } = useOverlayTrigger(
    { type: 'dialog' },
    state,
    useRef(null)
  );

  return (
    <>
      <Button {...triggerProps}>{label}</Button>
      {state.isOpen &&
        (
          <Modal {...props} state={state}>
            {React.cloneElement(children(state.close), overlayProps)}
          </Modal>
        )}
    </>
  );
}