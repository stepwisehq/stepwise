import React from 'react'
import { Decorator } from '@storybook/react'
import { DecoratorHelpers } from '@storybook/addon-themes'
import { ThemeCtx, ThemeStore, UserPreference } from '../src/stores/Theme'

const { initializeThemeState, pluckThemeFromContext } = DecoratorHelpers;


export const withStepWiseTheme = () => {
    initializeThemeState([UserPreference.dark, UserPreference.light], UserPreference.light);
    return (Story, context) => {
    const selectedTheme = pluckThemeFromContext(context)
    console.log(context, selectedTheme)
    const { themeOverride } = context.parameters.themes ?? {};

    const selected = themeOverride || selectedTheme

    const themeStore = new ThemeStore()
    themeStore.setUserPreference(selected as UserPreference)

    return <ThemeCtx.Provider value={themeStore}><Story/></ThemeCtx.Provider>
    }
}
