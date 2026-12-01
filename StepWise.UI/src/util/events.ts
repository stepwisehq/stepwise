export type EvtListener<T extends CustomEvent> = (this: any, e: T) => void
export type EvtListenerObject<T extends CustomEvent> = { handleEvent(object: T): void }
export type EvtListenerOrEvtListenerObject<T extends CustomEvent> = EvtListener<T> | EvtListenerObject<T>

export type EvtHandler<T extends CustomEvent> = EvtListenerOrEvtListenerObject<T> | null
export type EvtOptions = AddEventListenerOptions | boolean