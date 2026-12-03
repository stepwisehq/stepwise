import type { RouterHistory } from '@tanstack/react-router'

const historyNavigations = new WeakMap<RouterHistory, boolean>()

export function trackHistoryNavigations(history: RouterHistory) {
    history.subscribe(({ action }) => {
        historyNavigations.set(history, action.type !== 'PUSH' && action.type !== 'REPLACE')
    })
}

export function isHistoryNavigation(history: RouterHistory) {
    return historyNavigations.get(history) ?? true
}
